using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefence.Data;
using TowerDefence.Core;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public class HeroShopItemUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Image lockedOverlay;
        [SerializeField] private Image highlightFrame;
        [SerializeField] private Button cardButton;

        private HeroData heroData;
        private HeroShopUI shopUI;

        public HeroData HeroData => heroData;

        public void Setup(HeroData data, HeroShopUI shop)
        {
            heroData = data;
            shopUI = shop;

            if (iconImage != null)
            {
                iconImage.sprite = data.GetIcon();
                data.rosterIcon.ApplyTo(iconImage);
            }
            if (nameText != null) nameText.text = GameLoc.T(data.displayName);

            if (cardButton != null)
            {
                cardButton.onClick.RemoveAllListeners();
                cardButton.onClick.AddListener(OnCardClicked);
                UIButtonSound.Attach(cardButton);
            }

            RefreshUI();
        }

        private void OnCardClicked()
        {
            if (heroData == null || shopUI == null) return;
            if (TutorialDirector.Instance != null)
                TutorialDirector.Instance.OnHeroCardChosen(heroData.heroID);
            shopUI.ShowHeroDetail(heroData);
        }

        public void RefreshUI()
        {
            if (heroData == null || MetaProgressionManager.Instance == null) return;

            bool unlocked = MetaProgressionManager.Instance.IsHeroUnlocked(heroData.heroID);
            int level = MetaProgressionManager.Instance.GetHeroLevel(heroData.heroID);

            if (levelText != null)
                levelText.text = unlocked ? GameLoc.F("Lv.{0}", level) : GameLoc.T("Locked");

            if (lockedOverlay != null)
                lockedOverlay.gameObject.SetActive(!unlocked);

            SetHighlighted(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlightFrame != null)
                highlightFrame.gameObject.SetActive(highlighted);
        }

        public void SetCardInteractable(bool interactable)
        {
            if (cardButton != null)
                cardButton.interactable = interactable;
        }
    }
}
