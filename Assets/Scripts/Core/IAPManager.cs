#pragma warning disable 0618
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using TowerDefence.Localization;

namespace TowerDefence.Core
{
    public enum ShopCategory
    {
        Bundles,
        Karma,
        Crystals
    }

    [Serializable]
    public class ShopProductDefinition
    {
        public string productId;
        public string title;
        public string description;
        public ShopCategory category;
        public ProductType productType;
        public string fallbackPrice;
        public string badgeText;

        [Header("Rewards")]
        public int karmaReward;
        public int crystalReward;
        public int bonusSkillSlots;
        public bool removesAds;
    }

    public class IAPManager : MonoBehaviour, IDetailedStoreListener
    {
        public static IAPManager Instance { get; private set; }

        public event Action<string> OnPurchaseSucceeded;
        public event Action<string, string> OnPurchaseFailedEvent;
        public event Action OnStoreInitialized;

        private IStoreController storeController;
        private IExtensionProvider extensionProvider;
        private bool isInitializing;
        private bool ownershipSynced;
        private readonly List<Product> pendingPurchases = new List<Product>();

        public event Action<string> OnInfoMessage;

        enum GrantResult
        {
            Failed,
            Already,
            Granted
        }

        private readonly List<ShopProductDefinition> catalog = new List<ShopProductDefinition>
        {
            // Bundles & Upgrades (Non-Consumable)
            new ShopProductDefinition
            {
                productId = "remove_ads",
                title = "Remove Ads",
                description = "Removes interstitial ads after battles. Rewarded ads stay optional.",
                category = ShopCategory.Bundles,
                productType = ProductType.NonConsumable,
                fallbackPrice = "$1.99",
                badgeText = "POPULAR",
                removesAds = true
            },
            new ShopProductDefinition
            {
                productId = "skill_slots_2",
                title = "Skill Mastery",
                description = "Adds 2 passive skill slots. Already included in the Commander Bundle.",
                category = ShopCategory.Bundles,
                productType = ProductType.NonConsumable,
                fallbackPrice = "$2.99",
                badgeText = "+2 SLOTS",
                bonusSkillSlots = 2
            },
            new ShopProductDefinition
            {
                productId = "starter_pack",
                title = "Starter Pack",
                description = "Removes interstitial ads after battles.",
                category = ShopCategory.Bundles,
                productType = ProductType.NonConsumable,
                fallbackPrice = "$2.99",
                badgeText = "BEST VALUE",
                karmaReward = 500,
                crystalReward = 100,
                removesAds = true
            },
            new ShopProductDefinition
            {
                productId = "ultimate_bundle",
                title = "Commander Bundle",
                description = "Removes ads and adds 2 skill slots.",
                category = ShopCategory.Bundles,
                productType = ProductType.NonConsumable,
                fallbackPrice = "$7.99",
                badgeText = "ULTIMATE",
                karmaReward = 2500,
                crystalReward = 500,
                bonusSkillSlots = 2,
                removesAds = true
            },
            new ShopProductDefinition
            {
                productId = "war_chest",
                title = "War Chest",
                description = "Can be bought again.",
                category = ShopCategory.Bundles,
                productType = ProductType.Consumable,
                fallbackPrice = "$4.99",
                badgeText = "COMBO",
                karmaReward = 2000,
                crystalReward = 300
            },

            // Karma Packs (Consumable)
            new ShopProductDefinition
            {
                productId = "karma_small",
                title = "Pouch of Karma",
                description = "For the skill tree and upgrades.",
                category = ShopCategory.Karma,
                productType = ProductType.Consumable,
                fallbackPrice = "$0.99",
                karmaReward = 500
            },
            new ShopProductDefinition
            {
                productId = "karma_medium",
                title = "Chest of Karma",
                description = "For the skill tree and upgrades.",
                category = ShopCategory.Karma,
                productType = ProductType.Consumable,
                fallbackPrice = "$2.49",
                badgeText = "+20%",
                karmaReward = 1500
            },
            new ShopProductDefinition
            {
                productId = "karma_large",
                title = "Vault of Karma",
                description = "For the skill tree and upgrades.",
                category = ShopCategory.Karma,
                productType = ProductType.Consumable,
                fallbackPrice = "$6.99",
                badgeText = "BEST",
                karmaReward = 5000
            },

            // Crystal Packs (Consumable)
            new ShopProductDefinition
            {
                productId = "crystals_small",
                title = "Handful of Crystals",
                description = "For heroes and elite skills.",
                category = ShopCategory.Crystals,
                productType = ProductType.Consumable,
                fallbackPrice = "$0.99",
                crystalReward = 100
            },
            new ShopProductDefinition
            {
                productId = "crystals_medium",
                title = "Bag of Crystals",
                description = "For heroes and elite skills.",
                category = ShopCategory.Crystals,
                productType = ProductType.Consumable,
                fallbackPrice = "$2.99",
                badgeText = "+15%",
                crystalReward = 350
            },
            new ShopProductDefinition
            {
                productId = "crystals_large",
                title = "Mountain of Crystals",
                description = "For heroes and elite skills.",
                category = ShopCategory.Crystals,
                productType = ProductType.Consumable,
                fallbackPrice = "$7.99",
                badgeText = "BEST",
                crystalReward = 1000
            }
        };

        public static void EnsureInstance()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("IAPManager");
            go.AddComponent<IAPManager>();
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                InitializePurchasing();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public bool IsInitialized() => storeController != null && extensionProvider != null;

        public IReadOnlyList<ShopProductDefinition> GetCatalog() => catalog;

        public void InitializePurchasing()
        {
            if (IsInitialized() || isInitializing) return;
            isInitializing = true;

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            foreach (var item in catalog)
            {
                builder.AddProduct(item.productId, item.productType);
            }

            UnityPurchasing.Initialize(this, builder);
        }

        public string GetLocalizedPrice(string productId)
        {
            var def = catalog.Find(p => p.productId == productId);
            string fallback = def != null ? def.fallbackPrice : "$0.99";

            if (!IsInitialized()) return fallback;

            Product product = storeController.products.WithID(productId);
            if (product != null && product.availableToPurchase && !string.IsNullOrEmpty(product.metadata.localizedPriceString))
            {
                // The editor fake store prices every product at $0.01. Show the catalog price until a device returns a real one.
                if (Application.isEditor && product.metadata.localizedPrice <= 0.02m)
                    return fallback;
                return MakePriceRenderable(product.metadata.localizedPriceString);
            }
            return fallback;
        }

        static string MakePriceRenderable(string price)
        {
            if (string.IsNullOrEmpty(price) || price.IndexOf('₺') < 0)
                return price;
            return price.Replace("₺", "").Trim() + " TL";
        }

        public bool IsOwned(string productId)
        {
            var def = catalog.Find(p => p.productId == productId);
            if (def == null || def.productType != ProductType.NonConsumable) return false;

            if (MetaProgressionManager.Instance != null)
            {
                if (MetaProgressionManager.Instance.IsNonConsumablePurchased(productId))
                    return true;
                if (productId == "remove_ads" && MetaProgressionManager.Instance.IsAdsRemoved())
                    return true;
                if (productId == "skill_slots_2" && MetaProgressionManager.Instance.IsNonConsumablePurchased("ultimate_bundle"))
                    return true;
            }

            if (IsInitialized())
            {
                Product p = storeController.products.WithID(productId);
                if (p != null && p.hasReceipt) return true;
            }

            return false;
        }

        public void BuyProduct(string productId)
        {
            if (IsOwned(productId))
            {
                Debug.Log($"[IAPManager] Product already owned: {productId}");
                OnInfoMessage?.Invoke(GameLoc.T("Already owned."));
                return;
            }

            if (!IsInitialized())
            {
                Debug.LogWarning("[IAPManager] Store not initialized yet. Retrying...");
                InitializePurchasing();
                OnPurchaseFailedEvent?.Invoke(productId, GameLoc.T("Store is still connecting. Please try again."));
                return;
            }

            Product product = storeController.products.WithID(productId);
            if (product != null && product.availableToPurchase)
            {
                Debug.Log($"[IAPManager] Initiating purchase: {productId}");
                storeController.InitiatePurchase(product);
            }
            else
            {
                Debug.LogWarning($"[IAPManager] Product not available: {productId}");
                OnPurchaseFailedEvent?.Invoke(productId, GameLoc.T("Product is currently unavailable."));
            }
        }

        public void RestorePurchases()
        {
            if (!IsInitialized())
            {
                InitializePurchasing();
                OnInfoMessage?.Invoke(GameLoc.T("Store is still connecting. Please try again."));
                return;
            }

            if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.OSXPlayer)
            {
                var apple = extensionProvider.GetExtension<IAppleExtensions>();
                OnInfoMessage?.Invoke(GameLoc.T("Checking previous purchases..."));
                apple.RestoreTransactions((result, error) =>
                {
                    Debug.Log($"[IAPManager] Apple restore result: {result}, error: {error}");
                    OnInfoMessage?.Invoke(result ? GameLoc.T("Purchases restored.") : GameLoc.T("No purchases to restore."));
                });
            }
            else
            {
                int granted = SyncOwnedNonConsumables();
                OnInfoMessage?.Invoke(granted > 0 ? GameLoc.T("Purchases restored.") : GameLoc.T("No purchases to restore."));
                OnStoreInitialized?.Invoke();
            }
        }

        private void Update()
        {
            if (IsInitialized() && MetaProgressionManager.Instance != null && !ownershipSynced)
            {
                int granted = SyncOwnedNonConsumables();
                ownershipSynced = true;
                if (granted > 0)
                    OnInfoMessage?.Invoke(GameLoc.T("Purchases restored."));
            }

            if (pendingPurchases.Count == 0 || storeController == null || MetaProgressionManager.Instance == null)
                return;

            for (int i = pendingPurchases.Count - 1; i >= 0; i--)
            {
                Product product = pendingPurchases[i];
                GrantResult result = GrantProduct(product);
                if (result == GrantResult.Failed) continue;
                pendingPurchases.RemoveAt(i);
                storeController.ConfirmPendingPurchase(product);
                if (result == GrantResult.Granted)
                    OnPurchaseSucceeded?.Invoke(product.definition.id);
            }
        }

        private int SyncOwnedNonConsumables()
        {
            int granted = 0;
            foreach (var item in catalog)
            {
                if (item.productType != ProductType.NonConsumable) continue;
                Product product = storeController.products.WithID(item.productId);
                if (product == null || !product.hasReceipt) continue;
                if (GrantProduct(product) == GrantResult.Granted)
                    granted++;
            }
            return granted;
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            isInitializing = false;
            storeController = controller;
            extensionProvider = extensions;
            Debug.Log("[IAPManager] Store initialized successfully.");
            ownershipSynced = false;
            OnStoreInitialized?.Invoke();
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            isInitializing = false;
            Debug.LogWarning($"[IAPManager] Initialization failed: {error}");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            isInitializing = false;
            Debug.LogWarning($"[IAPManager] Initialization failed: {error} - {message}");
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            Product product = args.purchasedProduct;
            GrantResult result = GrantProduct(product);
            if (result == GrantResult.Failed)
            {
                if (!pendingPurchases.Contains(product))
                    pendingPurchases.Add(product);
                return PurchaseProcessingResult.Pending;
            }

            if (result == GrantResult.Granted)
                OnPurchaseSucceeded?.Invoke(product.definition.id);
            return PurchaseProcessingResult.Complete;
        }

        private GrantResult GrantProduct(Product product)
        {
            if (product == null || product.definition == null) return GrantResult.Failed;
            ShopProductDefinition def = catalog.Find(p => p.productId == product.definition.id);
            if (def == null)
            {
                Debug.LogWarning($"[IAPManager] Unknown product purchased: {product.definition.id}");
                return GrantResult.Already;
            }

            MetaProgressionManager meta = MetaProgressionManager.Instance;
            if (meta == null) return GrantResult.Failed;

            if (def.productType == ProductType.Consumable)
            {
                if (meta.HasIapTransaction(product.transactionID))
                    return GrantResult.Already;
            }
            else if (meta.IsNonConsumablePurchased(def.productId))
            {
                return GrantResult.Already;
            }

            if (def.removesAds)
                meta.SetAdsRemoved(true);
            if (def.bonusSkillSlots > 0)
                meta.EnsureBonusSkillSlots(def.bonusSkillSlots);
            if (def.karmaReward > 0)
                meta.AddKarma(def.karmaReward);
            if (def.crystalReward > 0)
                meta.AddCrystals(def.crystalReward);
            if (def.productType == ProductType.Consumable)
                meta.RememberIapTransaction(product.transactionID);
            else
                meta.MarkNonConsumablePurchased(def.productId);
            return GrantResult.Granted;
        }

        static string PurchaseFailureText(PurchaseFailureReason reason, string message)
        {
            if (reason == PurchaseFailureReason.UserCancelled)
                return GameLoc.T("Purchase cancelled.");
            if (reason == PurchaseFailureReason.ProductUnavailable)
                return GameLoc.T("Product is currently unavailable.");
            return GameLoc.T("Purchase failed.");
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            Debug.LogWarning($"[IAPManager] Purchase failed: {product.definition.id}, reason: {failureReason}");
            OnPurchaseFailedEvent?.Invoke(product.definition.id, PurchaseFailureText(failureReason, null));
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            Debug.LogWarning($"[IAPManager] Purchase failed: {product.definition.id}, reason: {failureDescription.reason} ({failureDescription.message})");
            OnPurchaseFailedEvent?.Invoke(product.definition.id, PurchaseFailureText(failureDescription.reason, failureDescription.message));
        }
    }
}
#pragma warning restore 0618
