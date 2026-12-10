using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefence.Core;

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
        [SerializeField] private Sprite bundleIcon;

        private readonly List<ShopCardView> cardViews = new List<ShopCardView>();
        private bool uiBuilt;

        private class ShopCardView
        {
            public ShopProductDefinition def;
            public Button buyButton;
            public TextMeshProUGUI priceText;
            public Image buttonImage;
        }

        private void OnEnable()
        {
            IAPManager.EnsureInstance();
            EnsureUI();

            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSucceeded += HandlePurchaseSucceeded;
                IAPManager.Instance.OnPurchaseFailedEvent += HandlePurchaseFailed;
                IAPManager.Instance.OnStoreInitialized += RefreshAll;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSucceeded -= HandlePurchaseSucceeded;
                IAPManager.Instance.OnPurchaseFailedEvent -= HandlePurchaseFailed;
                IAPManager.Instance.OnStoreInitialized -= RefreshAll;
            }
        }

        private void EnsureUI()
        {
            if (uiBuilt) return;
            uiBuilt = true;

            if (contentContainer != null && closeButton != null)
            {
                closeButton.onClick.AddListener(ClosePanel);
                if (restoreButton != null)
                    restoreButton.onClick.AddListener(() => IAPManager.Instance?.RestorePurchases());
                PopulateCatalog();
                return;
            }

            BuildFallbackUI();
            PopulateCatalog();
        }

        private void BuildFallbackUI()
        {
            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image bg = GetComponent<Image>();
            if (bg == null) bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.11f, 0.96f);

            // Top Header
            GameObject header = new GameObject("Header", typeof(RectTransform));
            header.transform.SetParent(transform, false);
            RectTransform hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 100f);

            CreateText(header.transform, "Title", "SHOP", 40f, FontStyles.Bold, new Color(1f, 0.85f, 0.3f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 60f), TextAlignmentOptions.Center);

            karmaText = CreateText(header.transform, "KarmaBalance", "Karma: 0", 24f, FontStyles.Bold, new Color(1f, 0.82f, 0.35f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, 0f), new Vector2(240f, 50f), TextAlignmentOptions.Left);

            crystalText = CreateText(header.transform, "CrystalBalance", "Crystals: 0", 24f, FontStyles.Bold, new Color(0.4f, 0.85f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(400f, 0f), new Vector2(240f, 50f), TextAlignmentOptions.Left);

            restoreButton = CreateButton(header.transform, "RestoreButton", "RESTORE", new Color(0.22f, 0.28f, 0.4f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-210f, 0f), new Vector2(150f, 50f), 20f);
            restoreButton.onClick.AddListener(() =>
            {
                if (statusText != null) statusText.text = "Checking previous purchases...";
                IAPManager.Instance?.RestorePurchases();
            });

            closeButton = CreateButton(header.transform, "CloseButton", "BACK", new Color(0.65f, 0.2f, 0.2f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-75f, 0f), new Vector2(110f, 50f), 22f);
            closeButton.onClick.AddListener(ClosePanel);

            // Status bar
            statusText = CreateText(transform, "StatusText", "", 20f, FontStyles.Normal, new Color(0.8f, 0.9f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(900f, 36f), TextAlignmentOptions.Center);

            // ScrollView
            GameObject scrollObj = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollObj.transform.SetParent(transform, false);
            RectTransform sRt = scrollObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.05f, 0.08f);
            sRt.anchorMax = new Vector2(0.95f, 0.88f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            scrollObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform vRt = viewport.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 20, 20);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.viewport = vRt;
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            contentContainer = content.transform;
        }

        private void PopulateCatalog()
        {
            if (contentContainer == null || IAPManager.Instance == null) return;

            cardViews.Clear();
            foreach (Transform child in contentContainer)
                Destroy(child.gameObject);

            var catalog = IAPManager.Instance.GetCatalog();
            CreateCategorySection("BUNDLES & UPGRADES", ShopCategory.Bundles, catalog);
            CreateCategorySection("KARMA PACKS", ShopCategory.Karma, catalog);
            CreateCategorySection("CRYSTAL PACKS", ShopCategory.Crystals, catalog);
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
            grid.cellSize = new Vector2(360f, 190f);
            grid.spacing = new Vector2(18f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            gridGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int i = 0; i < items.Count; i++)
                CreateProductCard(gridGo.transform, items[i]);
        }

        private void CreateProductCard(Transform parent, ShopProductDefinition def)
        {
            GameObject card = new GameObject("Card_" + def.productId, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            card.GetComponent<Image>().color = new Color(0.13f, 0.15f, 0.22f, 0.96f);

            if (!string.IsNullOrEmpty(def.badgeText))
            {
                GameObject badge = new GameObject("Badge", typeof(RectTransform), typeof(Image));
                badge.transform.SetParent(card.transform, false);
                RectTransform bRt = badge.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 1f);
                bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(1f, 1f);
                bRt.anchoredPosition = new Vector2(-10f, -10f);
                bRt.sizeDelta = new Vector2(110f, 26f);
                badge.GetComponent<Image>().color = new Color(0.85f, 0.45f, 0.1f, 1f);
                CreateText(badge.transform, "BadgeText", def.badgeText, 14f, FontStyles.Bold, Color.white,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            }

            CreateText(card.transform, "Title", def.title, 22f, FontStyles.Bold, Color.white,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(82f, -26f), new Vector2(-190f, 34f), TextAlignmentOptions.Left);

            Sprite offerIcon = GetOfferIcon(def);
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(card.transform, false);
            RectTransform iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 1f);
            iRt.anchorMax = new Vector2(0f, 1f);
            iRt.pivot = new Vector2(0f, 1f);
            iRt.anchoredPosition = new Vector2(14f, -14f);
            iRt.sizeDelta = new Vector2(56f, 56f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = offerIcon;
            iconImg.preserveAspect = true;
            iconImg.color = offerIcon != null ? Color.white : GetFallbackIconColor(def);

            CreateText(card.transform, "Desc", def.description, 16f, FontStyles.Normal, new Color(0.8f, 0.85f, 0.92f),
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(34f, 2f), new Vector2(-96f, 64f), TextAlignmentOptions.Left);

            Button buyBtn = CreateButton(card.transform, "BuyButton", def.fallbackPrice, new Color(0.18f, 0.62f, 0.32f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(220f, 44f), 20f);
            string capturedId = def.productId;
            buyBtn.onClick.AddListener(() =>
            {
                if (statusText != null) statusText.text = $"Processing {def.title}...";
                IAPManager.Instance?.BuyProduct(capturedId);
            });

            cardViews.Add(new ShopCardView
            {
                def = def,
                buyButton = buyBtn,
                priceText = buyBtn.GetComponentInChildren<TextMeshProUGUI>(),
                buttonImage = buyBtn.GetComponent<Image>()
            });
        }

        private void RefreshAll()
        {
            if (MetaProgressionManager.Instance != null)
            {
                if (karmaText != null)
                    karmaText.text = $"Karma: {MetaProgressionManager.Instance.GetTotalKarma()}";
                if (crystalText != null)
                    crystalText.text = $"Crystals: {MetaProgressionManager.Instance.GetTotalCrystals()}";
            }

            if (IAPManager.Instance == null) return;

            for (int i = 0; i < cardViews.Count; i++)
            {
                var view = cardViews[i];
                bool owned = IAPManager.Instance.IsOwned(view.def.productId);
                view.buyButton.interactable = !owned;
                if (view.priceText != null)
                    view.priceText.text = owned ? "OWNED" : IAPManager.Instance.GetLocalizedPrice(view.def.productId);
                if (view.buttonImage != null)
                    view.buttonImage.color = owned ? new Color(0.35f, 0.35f, 0.38f) : new Color(0.18f, 0.62f, 0.32f);
            }
        }

        private void HandlePurchaseSucceeded(string productId)
        {
            if (statusText != null) statusText.text = "Purchase successful!";
            RefreshAll();
        }

        private void HandlePurchaseFailed(string productId, string reason)
        {
            if (statusText != null) statusText.text = $"Purchase failed: {reason}";
            RefreshAll();
        }

        private void ClosePanel()
        {
            gameObject.SetActive(false);
        }

        private Sprite GetOfferIcon(ShopProductDefinition def)
        {
            if (def.category == ShopCategory.Karma) return karmaIcon;
            if (def.category == ShopCategory.Crystals) return crystalIcon;
            if (def.bonusSkillSlots > 0 && def.karmaReward == 0) return skillSlotIcon != null ? skillSlotIcon : bundleIcon;
            if (def.removesAds && def.karmaReward == 0) return removeAdsIcon != null ? removeAdsIcon : bundleIcon;
            return bundleIcon != null ? bundleIcon : (crystalIcon != null ? crystalIcon : karmaIcon);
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

        private static Button CreateButton(Transform parent, string name, string label, Color bgColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, float fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            go.GetComponent<Image>().color = bgColor;

            Button btn = go.GetComponent<Button>();
            CreateText(go.transform, "Label", label, fontSize, FontStyles.Bold, Color.white,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
