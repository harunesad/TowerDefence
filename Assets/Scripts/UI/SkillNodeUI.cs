using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TowerDefence.Data;
using TowerDefence.Core;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public class SkillNodeUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("Data")]
        [SerializeField] private SkillNodeData skillData;

        [Header("UI Elements")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Button buyButton;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private Image lockedOverlay;
        [SerializeField] private Image purchasedOverlay;
        [SerializeField] private TextMeshProUGUI typeText;

        [Header("Audio")]
        [SerializeField] private AudioClip unlockSFX;
        [SerializeField] private AudioClip errorSFX;

        private float lastClickTime;
        private const float DoubleClickThreshold = 0.3f;
        Selectable.Transition restingTransition;
        bool transitionCaptured;

        private void LateUpdate()
        {
            if (buyButton == null) return;
            if (!transitionCaptured)
            {
                restingTransition = buyButton.transition;
                transitionCaptured = true;
            }
            bool lesson = TutorialDirector.Instance != null && TutorialDirector.Instance.SkillHoverLocked();
            bool lessonTarget = lesson && skillData != null && skillData.skillID == TutorialDirector.Instance.CurrentSkillId();
            buyButton.transition = lesson ? Selectable.Transition.None : restingTransition;
            if (lessonTarget && MetaProgressionManager.Instance != null && !MetaProgressionManager.Instance.IsSkillUnlocked(skillData.skillID))
                buyButton.interactable = true;
        }

        private void Start()
        {
            if (skillData == null)
            {
                gameObject.SetActive(false);
                return;
            }

            SetupUI(skillData);

            buyButton.onClick.RemoveAllListeners();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnNodePointerClick(eventData);
        }

        public void SetupUI(SkillNodeData data)
        {
            skillData = data;
            iconImage.sprite = data.icon;

            bool showKarma = data.karmaCost > 0;
            bool showCrystal = data.crystalCost > 0;
            Transform karmaIcon = costText.transform.Find("KarmaIcon");
            Transform crystalIcon = costText.transform.Find("CrystalIcon");
            if (karmaIcon != null) karmaIcon.gameObject.SetActive(showKarma);
            if (crystalIcon != null) crystalIcon.gameObject.SetActive(showCrystal);

            if (showKarma && showCrystal)
                costText.text = $"{data.karmaCost}   {data.crystalCost}";
            else if (showCrystal)
                costText.text = data.crystalCost.ToString();
            else
                costText.text = data.karmaCost.ToString();

            if (typeText != null)
            {
                bool isActive = data.upgradeType == UpgradeType.UnlockSpell;
                bool isImportant = data.crystalCost > 0;
                
                string typeStr = isActive ? "ACTIVE" : "PASSIVE";
                typeText.text = GameLoc.T(typeStr);

                if (isImportant)
                    typeText.color = new Color(0.2f, 0.8f, 1f);
                else
                    typeText.color = isActive ? new Color(1f, 0.8f, 0.2f) : Color.white;
            }

            RefreshStatus();
        }

        public void RefreshStatus()
        {
            if (skillData == null) return;

            bool isUnlocked = MetaProgressionManager.Instance.IsSkillUnlocked(skillData.skillID);
            bool spellUnlock = skillData.upgradeType == UpgradeType.UnlockSpell;
            bool selected = isUnlocked && MetaProgressionManager.Instance.IsSkillSelected(skillData.skillID);

            purchasedOverlay.gameObject.SetActive(selected);
            if (iconImage != null)
            {
                bool choiceLocked = TutorialDirector.Instance != null && TutorialDirector.Instance.SkillChoiceLocked(skillData.skillID);
                if (choiceLocked)
                    iconImage.color = new Color(1f, 1f, 1f, 0.35f);
                else if (isUnlocked && !spellUnlock && !selected)
                    iconImage.color = new Color(0.55f, 0.55f, 0.55f, 1f);
                else
                    iconImage.color = Color.white;
            }
            bool lessonTarget = TutorialDirector.Instance != null
                && TutorialDirector.Instance.SkillHoverLocked()
                && skillData.skillID == TutorialDirector.Instance.CurrentSkillId();
            buyButton.interactable = lessonTarget || !isUnlocked || !spellUnlock;

            bool requirementsMet = true;
            foreach (var req in skillData.requiredSkills)
            {
                if (!MetaProgressionManager.Instance.IsSkillUnlocked(req.skillID))
                {
                    requirementsMet = false;
                    break;
                }
            }

            lockedOverlay.gameObject.SetActive(!requirementsMet && !isUnlocked);

            bool showPrice = !isUnlocked || spellUnlock;
            Transform karmaIcon = costText.transform.Find("KarmaIcon");
            Transform crystalIcon = costText.transform.Find("CrystalIcon");
            if (karmaIcon != null) karmaIcon.gameObject.SetActive(showPrice && skillData.karmaCost > 0);
            if (crystalIcon != null) crystalIcon.gameObject.SetActive(showPrice && skillData.crystalCost > 0);

            if (!isUnlocked)
            {
                bool showKarma = skillData.karmaCost > 0;
                bool showCrystal = skillData.crystalCost > 0;
                if (showKarma && showCrystal)
                    costText.text = $"{skillData.karmaCost}   {skillData.crystalCost}";
                else if (showCrystal)
                    costText.text = skillData.crystalCost.ToString();
                else
                    costText.text = skillData.karmaCost.ToString();

                bool canAffordKarma = true;
                bool canAffordCrystals = true;
                if (skillData.karmaCost > 0)
                    canAffordKarma = MetaProgressionManager.Instance.GetTotalKarma() >= skillData.karmaCost;
                if (skillData.crystalCost > 0)
                    canAffordCrystals = MetaProgressionManager.Instance.GetTotalCrystals() >= skillData.crystalCost;

                costText.color = (canAffordKarma && canAffordCrystals) ? new Color(0.6f, 1f, 0.6f) : Color.red;
            }
            else if (!spellUnlock)
            {
                costText.text = GameLoc.T(selected ? "ON" : "OFF");
                costText.color = selected ? new Color(0.6f, 1f, 0.6f) : new Color(0.75f, 0.75f, 0.75f);
            }
        }

        private void OnNodePointerClick(BaseEventData eventData)
        {
            if (eventData is PointerEventData pointerData && pointerData.button != PointerEventData.InputButton.Left) return;
            if (skillData != null && TutorialDirector.Instance != null && TutorialDirector.Instance.SkillChoiceLocked(skillData.skillID))
                return;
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
            SkillTreeUI treeUI = GetComponentInParent<SkillTreeUI>();
            if (treeUI == null || skillData == null) return;

            bool ownedPassive = skillData.upgradeType != UpgradeType.UnlockSpell
                && MetaProgressionManager.Instance != null
                && MetaProgressionManager.Instance.IsSkillUnlocked(skillData.skillID);
            if (ownedPassive)
                treeUI.TogglePassiveSkill(skillData);
            else
                treeUI.OnNodeClicked(skillData);
        }

        private void ShowInfoPanel()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            if (canvas.GetComponentInChildren<SkillInfoPanelUI>(true) != null) return;

            GameObject go = new GameObject("SkillInfoPanelUI", typeof(RectTransform), typeof(SkillInfoPanelUI));
            go.transform.SetParent(canvas.transform, false);
            go.GetComponent<SkillInfoPanelUI>().Setup(skillData, GetComponent<RectTransform>());
            if (TutorialDirector.Instance != null)
            {
                string step = TutorialDirector.Instance.Current();
                if ((step == "skill_info" || step == "skill_info_top")
                    && skillData != null && skillData.skillID == TutorialDirector.Instance.CurrentSkillId())
                    TutorialDirector.Instance.Notify(step);
            }
        }

        public SkillNodeData GetSkillData() => skillData;
        public RectTransform IconRect => iconImage != null ? iconImage.rectTransform : transform as RectTransform;

        private void OnDisable()
        {
            CancelInvoke(nameof(ExecuteSingleClick));
        }
    }
}
