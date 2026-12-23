using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefence.Core;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public class ShopUI : MonoBehaviour
    {
        [Header("Optional Pre-wired References")]
        [SerializeField] private TextMeshProUGUI karmaText;
        [SerializeField] private TextMeshProUGUI crystalText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Transform contentContainer;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button restoreButton;

        [Header("Offer Icons")]
        [SerializeField] private Sprite karmaIcon;
        [SerializeField] private Sprite crystalIcon;
        [SerializeField] private Sprite removeAdsIcon;
        [SerializeField] private Sprite skillSlotIcon;
        [SerializeField] private Sprite starterPackIcon;
        [SerializeField] private Sprite commanderBundleIcon;
        [SerializeField] private Sprite warChestIcon;
        [SerializeField] private Sprite bundleIcon;
        [SerializeField] private ShopCardView cardPrefab;

        private const float StatusVisibleSeconds = 3f;

        private readonly List<ShopCardView> cardViews = new List<ShopCardView>();
        private bool purchaseInFlight;
        private bool uiBuilt;
        private Coroutine statusClearRoutine;

        private void OnEnable()
        {
            IAPManager.EnsureInstance();
            EnsureUI();

            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSucceeded += HandlePurchaseSucceeded;
                IAPManager.Instance.OnPurchaseFailedEvent += HandlePurchaseFailed;
                IAPManager.Instance.OnStoreInitialized += RefreshAll;
                IAPManager.Instance.OnInfoMessage += HandleInfo;
            }

            ShowStatus(string.Empty);
            RefreshAll();
        }

        private void OnDisable()
        {
            if (statusClearRoutine != null)
            {
                StopCoroutine(statusClearRoutine);
                statusClearRoutine = null;
            }

            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSucceeded -= HandlePurchaseSucceeded;
                IAPManager.Instance.OnPurchaseFailedEvent -= HandlePurchaseFailed;
                IAPManager.Instance.OnStoreInitialized -= RefreshAll;
                IAPManager.Instance.OnInfoMessage -= HandleInfo;
            }
        }

        private void EnsureUI()
        {
            if (uiBuilt) return;
            uiBuilt = true;

            if (contentContainer == null)
            {
                Debug.LogError("[ShopUI] ShopPanel Content is not assigned.");
                return;
            }

            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePanel);
            if (restoreButton != null)
                restoreButton.onClick.AddListener(() =>
                {
                    ShowStatus(GameLoc.T("Checking previous purchases..."));
                    IAPManager.Instance?.RestorePurchases();
                });

            PopulateCatalog();
        }

        private void PopulateCatalog()
        {
            if (contentContainer == null || IAPManager.Instance == null) return;

            cardViews.Clear();
            foreach (Transform child in contentContainer)
                Destroy(child.gameObject);

            var catalog = IAPManager.Instance.GetCatalog();
            CreateCategorySection(GameLoc.T("BUNDLES & UPGRADES"), ShopCategory.Bundles, catalog);
            CreateCategorySection(GameLoc.T("KARMA PACKS"), ShopCategory.Karma, catalog);
            CreateCategorySection(GameLoc.T("CRYSTAL PACKS"), ShopCategory.Crystals, catalog);
        }

        private void CreateCategorySection(string headerTitle, ShopCategory category, IReadOnlyList<ShopProductDefinition> catalog)
        {
            List<ShopProductDefinition> items = new List<ShopProductDefinition>();
            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog[i].category == category)
                    items.Add(catalog[i]);
            }
            if (items.Count == 0) return;

            GameObject headerGo = new GameObject("Header_" + category, typeof(RectTransform), typeof(LayoutElement));
            headerGo.transform.SetParent(contentContainer, false);
            headerGo.GetComponent<LayoutElement>().preferredHeight = 42f;
            CreateText(headerGo.transform, "Text", headerTitle, 26f, FontStyles.Bold, new Color(1f, 0.85f, 0.4f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 40f), TextAlignmentOptions.Left);

            GameObject gridGo = new GameObject("Grid_" + category, typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            gridGo.transform.SetParent(contentContainer, false);
            GridLayoutGroup grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(400f, 268f);
            grid.spacing = new Vector2(18f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            gridGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < items.Count; i++)
                CreateProductCard(gridGo.transform, items[i]);
        }

        private void CreateProductCard(Transform parent, ShopProductDefinition def)
        {
            if (cardPrefab == null)
            {
                Debug.LogError("[ShopUI] ShopCard prefab is not assigned.");
                return;
            }

            ShopCardView card = Instantiate(cardPrefab, parent);
            card.productId = def.productId;
            card.name = "Card_" + def.productId;
            card.gameObject.SetActive(true);
            if (card.title != null) card.title.text = GameLoc.T(def.title);
            if (card.description != null) card.description.text = GameLoc.T(def.description);
            ApplyReward(card.karmaReward, card.karmaRewardText, def.karmaReward);
            ApplyReward(card.crystalReward, card.crystalRewardText, def.crystalReward);
            bool showBadge = !string.IsNullOrEmpty(def.badgeText);
            if (card.badge != null) card.badge.SetActive(showBadge);
            if (showBadge && card.badgeText != null) card.badgeText.text = GameLoc.T(def.badgeText);

            Sprite offerIcon = GetOfferIcon(def);
            if (card.icon != null)
            {
                card.icon.sprite = offerIcon;
                card.icon.color = offerIcon != null ? Color.white : GetFallbackIconColor(def);
            }

            string capturedId = def.productId;
            if (card.buyButton != null)
            {
                card.buyButton.onClick.RemoveAllListeners();
                card.buyButton.onClick.AddListener(() =>
                {
                    if (purchaseInFlight) return;
                    purchaseInFlight = true;
                    ShowStatus(GameLoc.F("{0} {1}...", GameLoc.T("Processing"), GameLoc.T(def.title)));
                    if (IAPManager.Instance == null)
                    {
                        purchaseInFlight = false;
                        ShowStatus(GameLoc.T("Store is still connecting. Please try again."));
                        return;
                    }
                    IAPManager.Instance.BuyProduct(capturedId);
                });
            }

            cardViews.Add(card);
        }

        private void RefreshAll()
        {
            if (MetaProgressionManager.Instance != null)
            {
                if (karmaText != null)
                    karmaText.text = MetaProgressionManager.Instance.GetTotalKarma().ToString("N0");
                if (crystalText != null)
                    crystalText.text = MetaProgressionManager.Instance.GetTotalCrystals().ToString("N0");
            }

            if (IAPManager.Instance == null) return;

            for (int i = 0; i < cardViews.Count; i++)
            {
                ShopCardView view = cardViews[i];
                if (view == null) continue;
                bool owned = IAPManager.Instance.IsOwned(view.productId);
                if (view.buyButton != null)
                    view.buyButton.interactable = !owned && !purchaseInFlight;
                if (view.priceText != null)
                    view.priceText.text = owned ? GameLoc.T("OWNED") : IAPManager.Instance.GetLocalizedPrice(view.productId);
                if (view.buttonImage != null)
                    view.buttonImage.color = owned ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;
            }
        }

        private void HandlePurchaseSucceeded(string productId)
        {
            purchaseInFlight = false;
            ShowStatus(GameLoc.T("Purchase successful!"));
            RefreshAll();
        }

        private void HandlePurchaseFailed(string productId, string reason)
        {
            purchaseInFlight = false;
            ShowStatus(reason);
            RefreshAll();
        }

        private void HandleInfo(string message)
        {
            purchaseInFlight = false;
            ShowStatus(message);
            RefreshAll();
        }

        private void ShowStatus(string message)
        {
            if (statusClearRoutine != null)
            {
                StopCoroutine(statusClearRoutine);
                statusClearRoutine = null;
            }

            if (statusText == null) return;
            statusText.text = message ?? string.Empty;
            if (string.IsNullOrEmpty(statusText.text)) return;
            statusClearRoutine = StartCoroutine(ClearStatusAfterDelay());
        }

        private IEnumerator ClearStatusAfterDelay()
        {
            yield return new WaitForSecondsRealtime(StatusVisibleSeconds);
            statusClearRoutine = null;
            if (statusText != null) statusText.text = string.Empty;
        }

        private void ClosePanel()
        {
            gameObject.SetActive(false);
        }

        private Sprite GetOfferIcon(ShopProductDefinition def)
        {
            switch (def.productId)
            {
                case "remove_ads": return removeAdsIcon != null ? removeAdsIcon : bundleIcon;
                case "skill_slots_2": return skillSlotIcon != null ? skillSlotIcon : bundleIcon;
                case "starter_pack": return starterPackIcon != null ? starterPackIcon : bundleIcon;
                case "ultimate_bundle": return commanderBundleIcon != null ? commanderBundleIcon : bundleIcon;
                case "war_chest": return warChestIcon != null ? warChestIcon : bundleIcon;
            }
            if (def.category == ShopCategory.Karma) return karmaIcon;
            if (def.category == ShopCategory.Crystals) return crystalIcon;
            return bundleIcon != null ? bundleIcon : karmaIcon;
        }

        private static void ApplyReward(GameObject root, TextMeshProUGUI label, int amount)
        {
            if (root != null) root.SetActive(amount > 0);
            if (amount > 0 && label != null) label.text = amount.ToString("N0");
        }

        private static Color GetFallbackIconColor(ShopProductDefinition def)
        {
            if (def.category == ShopCategory.Karma) return new Color(1f, 0.82f, 0.25f, 1f);
            if (def.category == ShopCategory.Crystals) return new Color(0.35f, 0.85f, 1f, 1f);
            return new Color(0.75f, 0.5f, 1f, 1f);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float fontSize, FontStyles style, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
