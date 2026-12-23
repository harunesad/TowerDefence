using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefence.Core;
using TowerDefence.Localization;
using TowerDefence.Data;

namespace TowerDefence.UI
{
    public class HeroDetailPanelUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image heroIcon;
        [SerializeField] private TextMeshProUGUI heroNameText;
        [SerializeField] private TextMeshProUGUI sideText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private TextMeshProUGUI speedText;
        [SerializeField] private TextMeshProUGUI rangeText;
        [SerializeField] private TextMeshProUGUI attackRateText;
        [SerializeField] private TextMeshProUGUI abilityNameText;
        [SerializeField] private TextMeshProUGUI abilityDescText;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionLabel;
        [SerializeField] private Button closeButton;

        private HeroData currentHero;
        private HeroShopUI shopUI;
        bool opening;

        public RectTransform ActionTarget => actionButton != null ? actionButton.transform as RectTransform : null;

        [Header("Audio")]
        [SerializeField] private AudioClip unlockSFX;

        private void Awake()
        {
            if (unlockSFX == null)
            {
#if UNITY_EDITOR
                unlockSFX = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/HeroUnlock.mp3");
#endif
            }

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            if (actionButton != null)
                actionButton.onClick.AddListener(OnActionClicked);

            if (!opening)
                Hide();
        }

        private void LateUpdate()
        {
            if (closeButton == null || TutorialDirector.Instance == null) return;
            bool buying = TutorialDirector.Instance.Current() == "heroes_tell" && TutorialDirector.Instance.HeroShopPage == 1;
            closeButton.interactable = !buying;
        }

        private void OnEnable()
        {
            if (MetaProgressionManager.Instance != null)
                MetaProgressionManager.Instance.OnHeroProgressChanged += RefreshCurrent;
        }

        private void OnDisable()
        {
            if (MetaProgressionManager.Instance != null)
                MetaProgressionManager.Instance.OnHeroProgressChanged -= RefreshCurrent;
        }

        public void BindShop(HeroShopUI shop) => shopUI = shop;

        public void Show(HeroData hero)
        {
            currentHero = hero;
            opening = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            opening = false;
            
            // Do not show hero icon in info panel - hidden per user request
            // Set sprite to null + preserve toggle state (stays hidden after repair)
            if (heroIcon != null)
            {
                heroIcon.sprite = null;
                heroIcon.enabled = false; // Disable Image component
            }
            
            RefreshCurrent();
        }

        public void Hide()
        {
            currentHero = null;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void RefreshCurrent()
        {
            if (currentHero == null || MetaProgressionManager.Instance == null) return;

            // Do not show hero icon in info panel - hidden per user request
            // Preserve icon sprite and enabled state (stays hidden after repair)
            // if (heroIcon != null) heroIcon.sprite = currentHero.GetIcon();  // Commented out
            // if (heroIcon != null) heroIcon.enabled = true;  // Commented out
            
            if (heroNameText != null) heroNameText.text = GameLoc.T(currentHero.displayName);
            if (sideText != null) sideText.text = GameLoc.T(currentHero.side.ToString().ToUpperInvariant());

            bool unlocked = MetaProgressionManager.Instance.IsHeroUnlocked(currentHero.heroID);
            int level = MetaProgressionManager.Instance.GetHeroLevel(currentHero.heroID);

            if (levelText != null)
                levelText.text = unlocked ? GameLoc.F("Level {0} / {1}", level, currentHero.maxUpgradeLevel) : GameLoc.T("Locked");

            MetaProgressionManager.Instance.GetHeroCombatStats(currentHero, out float hp, out float dmg, out float spd, out float rng, out float rate);

            if (healthText != null) StatIcons.Set(healthText, $"{StatIcons.Health} {hp:0}");
            if (damageText != null) StatIcons.Set(damageText, $"{StatIcons.Damage} {dmg:0}");
            if (speedText != null) StatIcons.Set(speedText, $"{StatIcons.Move} {spd:0.00}");
            if (rangeText != null) StatIcons.Set(rangeText, $"{StatIcons.Range} {rng:0.0}");
            if (attackRateText != null) StatIcons.Set(attackRateText, $"{StatIcons.Attack} {GameLoc.Rate(rate.ToString("0.00"))}");

            if (abilityNameText != null) abilityNameText.text = GameLoc.F("Ability: {0}", GameLoc.T(currentHero.abilityName));
            if (abilityDescText != null)
            {
                int shownLevel = unlocked ? level : 1;
                abilityDescText.text = $"{currentHero.AbilityDescriptionAtLevel(shownLevel)}\n{StatIcons.Time} {GameLoc.Seconds(HeroData.FormatSeconds(currentHero.AbilityCooldownAtLevel(shownLevel)))}";
                StatIcons.Set(abilityDescText, abilityDescText.text);
            }

            int karma = MetaProgressionManager.Instance.GetTotalKarma();
            int crystals = MetaProgressionManager.Instance.GetTotalCrystals();

            if (!unlocked)
            {
                ShowHeroCost(currentHero.unlockKarmaCost, currentHero.unlockCrystalCost);
                if (actionLabel != null) actionLabel.text = GameLoc.T("UNLOCK HERO");
                if (actionButton != null) actionButton.interactable = karma >= currentHero.unlockKarmaCost && crystals >= currentHero.unlockCrystalCost;
            }
            else if (level >= currentHero.maxUpgradeLevel)
            {
                ShowHeroCost(0, 0);
                if (costText != null) costText.text = GameLoc.T("Maximum level reached");
                if (actionLabel != null) actionLabel.text = GameLoc.T("MAX LEVEL");
                if (actionButton != null) actionButton.interactable = false;
            }
            else
            {
                int karmaCost = currentHero.KarmaCostForNextLevel(level);
                int crystalCost = currentHero.CrystalCostForNextLevel(level);
                ShowHeroCost(karmaCost, crystalCost);
                if (actionLabel != null) actionLabel.text = GameLoc.T("UPGRADE");
                if (actionButton != null) actionButton.interactable = karma >= karmaCost && crystals >= crystalCost;
            }

            shopUI?.RefreshListHighlights();
        }

        private void OnActionClicked()
        {
            if (currentHero == null || MetaProgressionManager.Instance == null) return;

            bool wasLocked = !MetaProgressionManager.Instance.IsHeroUnlocked(currentHero.heroID);
            bool success = false;
            if (wasLocked)
                success = MetaProgressionManager.Instance.TryUnlockHero(currentHero);
            else
                success = MetaProgressionManager.Instance.TryUpgradeHero(currentHero);

            if (success && AudioManager.Instance != null && unlockSFX != null)
            {
                AudioManager.Instance.PlaySFX(unlockSFX);
            }

            if (success && wasLocked && TutorialDirector.Instance != null)
            {
                TutorialDirector.Instance.OnHeroUnlocked(currentHero.heroID);
                if (TutorialDirector.Instance.HeroShopPage >= 2)
                {
                    Hide();
                    return;
                }
            }

            RefreshCurrent();
        }

        private void ShowHeroCost(int karma, int crystals)
        {
            if (costText == null) return;
            Transform row = costText.transform.Find("CurrencyRow");
            if (row != null) row.gameObject.SetActive(karma > 0 || crystals > 0);
            costText.text = "";
            CurrencyRowView.Apply(costText.transform, karma, crystals, false);
        }
    }
}
