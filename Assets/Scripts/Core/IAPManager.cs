#pragma warning disable 0618
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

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

        private readonly List<ShopProductDefinition> catalog = new List<ShopProductDefinition>
        {
            // Bundles & Upgrades (Non-Consumable)
            new ShopProductDefinition
            {
                productId = "remove_ads",
                title = "Remove Ads",
                description = "Permanently removes all mandatory interstitial ads.",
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
                description = "Permanently increases max passive Skill Tree slots by +2.",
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
                description = "Remove Ads + 500 Karma + 100 Crystals.",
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
                description = "Remove Ads +2 Skill Slots + 2,500 Karma + 500 Crystals.",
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
                description = "2,000 Karma + 300 Crystals.",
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
                description = "500 Karma for Skill Tree & upgrades.",
                category = ShopCategory.Karma,
                productType = ProductType.Consumable,
                fallbackPrice = "$0.99",
                karmaReward = 500
            },
            new ShopProductDefinition
            {
                productId = "karma_medium",
                title = "Chest of Karma",
                description = "1,500 Karma for Skill Tree & upgrades.",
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
                description = "5,000 Karma for Skill Tree & upgrades.",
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
                description = "100 Crystals for Heroes & elite skills.",
                category = ShopCategory.Crystals,
                productType = ProductType.Consumable,
                fallbackPrice = "$0.99",
                crystalReward = 100
            },
            new ShopProductDefinition
            {
                productId = "crystals_medium",
                title = "Bag of Crystals",
                description = "350 Crystals for Heroes & elite skills.",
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
                description = "1,000 Crystals for Heroes & elite skills.",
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
                return product.metadata.localizedPriceString;
            }
            return fallback;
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
                return;
            }

            if (!IsInitialized())
            {
                Debug.LogWarning("[IAPManager] Store not initialized yet. Retrying...");
                InitializePurchasing();
                OnPurchaseFailedEvent?.Invoke(productId, "Store is still connecting. Please try again.");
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
                OnPurchaseFailedEvent?.Invoke(productId, "Product is currently unavailable.");
            }
        }

        public void RestorePurchases()
        {
            if (!IsInitialized())
            {
                InitializePurchasing();
                return;
            }

            if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.OSXPlayer)
            {
                var apple = extensionProvider.GetExtension<IAppleExtensions>();
                apple.RestoreTransactions((result, error) =>
                {
                    Debug.Log($"[IAPManager] Apple restore result: {result}, error: {error}");
                });
            }
            else
            {
                // On Google Play, receipts are automatically restored on initialization.
                // Re-apply any owned non-consumables from storeController.products.
                foreach (var item in catalog)
                {
                    if (item.productType == ProductType.NonConsumable)
                    {
                        Product p = storeController.products.WithID(item.productId);
                        if (p != null && p.hasReceipt && !IsOwned(item.productId))
                        {
                            GrantProductRewards(item, isRestore: true);
                        }
                    }
                }
                OnStoreInitialized?.Invoke();
            }
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            isInitializing = false;
            storeController = controller;
            extensionProvider = extensions;
            Debug.Log("[IAPManager] Store initialized successfully.");

            // Sync any already-owned non-consumables (e.g. after reinstall)
            foreach (var item in catalog)
            {
                if (item.productType == ProductType.NonConsumable)
                {
                    Product p = storeController.products.WithID(item.productId);
                    if (p != null && p.hasReceipt && (MetaProgressionManager.Instance == null || !MetaProgressionManager.Instance.IsNonConsumablePurchased(item.productId)))
                    {
                        GrantProductRewards(item, isRestore: true);
                    }
                }
            }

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
            string id = args.purchasedProduct.definition.id;
            var def = catalog.Find(p => p.productId == id);
            if (def != null)
            {
                GrantProductRewards(def, isRestore: false);
                OnPurchaseSucceeded?.Invoke(id);
            }
            else
            {
                Debug.LogWarning($"[IAPManager] Unknown product purchased: {id}");
            }

            return PurchaseProcessingResult.Complete;
        }

        private void GrantProductRewards(ShopProductDefinition def, bool isRestore)
        {
            if (MetaProgressionManager.Instance == null) return;

            if (def.productType == ProductType.NonConsumable)
            {
                if (MetaProgressionManager.Instance.IsNonConsumablePurchased(def.productId))
                    return;
                MetaProgressionManager.Instance.MarkNonConsumablePurchased(def.productId);
            }

            if (def.removesAds)
                MetaProgressionManager.Instance.SetAdsRemoved(true);

            if (def.bonusSkillSlots > 0)
                MetaProgressionManager.Instance.AddBonusSkillSlots(def.bonusSkillSlots);

            if (!isRestore)
            {
                if (def.karmaReward > 0)
                    MetaProgressionManager.Instance.AddKarma(def.karmaReward);
                if (def.crystalReward > 0)
                    MetaProgressionManager.Instance.AddCrystals(def.crystalReward);
            }
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            Debug.LogWarning($"[IAPManager] Purchase failed: {product.definition.id}, reason: {failureReason}");
            OnPurchaseFailedEvent?.Invoke(product.definition.id, failureReason.ToString());
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            Debug.LogWarning($"[IAPManager] Purchase failed: {product.definition.id}, reason: {failureDescription.reason} ({failureDescription.message})");
            OnPurchaseFailedEvent?.Invoke(product.definition.id, failureDescription.message);
        }
    }
}
#pragma warning restore 0618
