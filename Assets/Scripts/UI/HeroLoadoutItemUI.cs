using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TowerDefence.Data;
using TowerDefence.Core;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public class HeroLoadoutItemUI : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image selectionHighlight;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Button button;

        private HeroData heroData;
        public string ItemId => heroData != null ? heroData.heroID : null;
        private GameObject activePanel;
        private float lastClickTime;
        private const float DoubleClickThreshold = 0.3f;

        public void Setup(HeroData data)
        {
            heroData = data;
            if (iconImage != null)
            {
                iconImage.sprite = data.GetIcon();
                data.loadoutIcon.ApplyTo(iconImage);
            }
            if (nameText != null) nameText.text = GameLoc.T(data.displayName);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }
            RefreshUI();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (TutorialDirector.Instance != null && TutorialDirector.Instance.BlocksLoadoutClick("hero", ItemId)) return;
            UIButtonSound.Play();

            float timeSinceLastClick = Time.unscaledTime - lastClickTime;
            lastClickTime = Time.unscaledTime;

            if (timeSinceLastClick < DoubleClickThreshold)
            {
                CancelInvoke(nameof(ExecuteSingleClick));
                ShowInfoPanel();
            }
            else
            {
                Invoke(nameof(ExecuteSingleClick), DoubleClickThreshold);
            }
        }

        private void ExecuteSingleClick()
        {
            ToggleSelection();
        }

        private void ShowInfoPanel()
        {
            if (activePanel != null)
            {
                Destroy(activePanel);
                activePanel = null;
                return;
            }

            var existing = FindObjectOfType<HeroInfoPanelUI>();
            if (existing != null)
            {
                Destroy(existing.gameObject);
                activePanel = null;
                return;
            }

            if (TutorialDirector.Instance != null)
                TutorialDirector.Instance.OnLoadoutRead("hero", ItemId);

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            GameObject go = new GameObject("HeroInfoPanelUI", typeof(RectTransform), typeof(HeroInfoPanelUI));
            go.transform.SetParent(canvas.transform, false);
            go.GetComponent<HeroInfoPanelUI>().Setup(heroData, GetComponent<RectTransform>());
            activePanel = go;
        }

        private void ToggleSelection()
        {
            if (heroData == null || MetaProgressionManager.Instance == null) return;
            TutorialDirector tutorial = TutorialDirector.Instance;
            if (tutorial != null && tutorial.IsDarkLoadoutLesson())
            {
                if (tutorial.BlocksLoadoutSelect("hero", ItemId)) return;
                if (!MetaProgressionManager.Instance.GetEquippedHeroIDs().Contains(heroData.heroID))
                    MetaProgressionManager.Instance.EquipHero(heroData.heroID);
                RefreshAllLoadoutItems();
                tutorial.OnLoadoutPicked("hero", ItemId);
                return;
            }

            if (MetaProgressionManager.Instance.GetEquippedHeroIDs().Contains(heroData.heroID))
            {
                MetaProgressionManager.Instance.UnequipHero(heroData.heroID);
            }
            else
            {
                if (MetaProgressionManager.Instance.GetEquippedHeroIDs().Count >= 2)
                {
                    WarningBannerUI.Show(GameLoc.T("MAX 2 HEROES ALLOWED!"));
                    return;
                }
                MetaProgressionManager.Instance.EquipHero(heroData.heroID);
            }

            RefreshAllLoadoutItems();
        }

        public void RefreshUI()
        {
            if (heroData == null || MetaProgressionManager.Instance == null) return;

            bool isEquipped = MetaProgressionManager.Instance.GetEquippedHeroIDs().Contains(heroData.heroID);
            if (selectionHighlight != null)
                selectionHighlight.gameObject.SetActive(isEquipped);

            if (levelText != null)
            {
                int level = MetaProgressionManager.Instance.GetHeroLevel(heroData.heroID);
                levelText.text = GameLoc.F("Lv.{0}", level);
            }
        }

        private void RefreshAllLoadoutItems()
        {
            var items = transform.parent.GetComponentsInChildren<HeroLoadoutItemUI>(true);
            foreach (var item in items)
                item.RefreshUI();
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(ExecuteSingleClick));
        }
    }
}
