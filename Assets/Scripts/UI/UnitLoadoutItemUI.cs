using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TowerDefence.Data;
using TowerDefence.Core;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public class UnitLoadoutItemUI : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image selectionHighlight;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private Button button;

        private UnitData unitData;
        public string ItemId => unitData != null ? unitData.unitName : null;
        private UnitInfoPanelUI activePanel;
        private float lastClickTime;
        private const float DoubleClickThreshold = 0.3f;

        public void Setup(UnitData data)
        {
            unitData = data;
            if (iconImage != null)
            {
                iconImage.sprite = data.icon;
                data.loadoutIcon.ApplyTo(iconImage);
            }
            if (nameText != null) nameText.text = GameLoc.T(data.unitName);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }
            RefreshUI();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (TutorialDirector.Instance != null && TutorialDirector.Instance.BlocksLoadoutClick("unit", ItemId)) return;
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
                Destroy(activePanel.gameObject);
                activePanel = null;
                return;
            }

            var existing = FindObjectOfType<UnitInfoPanelUI>();
            if (existing != null) Destroy(existing.gameObject);

            if (TutorialDirector.Instance != null)
                TutorialDirector.Instance.OnLoadoutRead("unit", ItemId);

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            GameObject go = new GameObject("UnitInfoPanelUI", typeof(RectTransform), typeof(UnitInfoPanelUI));
            go.transform.SetParent(canvas.transform, false);

            UnitInfoPanelUI panel = go.GetComponent<UnitInfoPanelUI>();
            panel.Setup(unitData, GetComponent<RectTransform>());
            activePanel = panel;

            RectTransform panelRT = go.GetComponent<RectTransform>();
            Vector3 btnPos = GetComponent<RectTransform>().position;
            panelRT.position = new Vector3(btnPos.x, btnPos.y + panelRT.sizeDelta.y * 0.5f + 10f, btnPos.z);
        }

        private void ToggleSelection()
        {
            if (unitData == null || MetaProgressionManager.Instance == null) return;
            TutorialDirector tutorial = TutorialDirector.Instance;
            if (tutorial != null && tutorial.IsDarkLoadoutLesson())
            {
                if (tutorial.BlocksLoadoutSelect("unit", ItemId)) return;
                if (!MetaProgressionManager.Instance.IsUnitEquipped(unitData.unitName))
                    MetaProgressionManager.Instance.EquipUnit(unitData.unitName);
                RefreshAllLoadoutItems();
                SideSelectionUI lessonUi = GetComponentInParent<SideSelectionUI>();
                if (lessonUi != null) lessonUi.RefreshStartMatchButton();
                tutorial.OnLoadoutPicked("unit", ItemId);
                return;
            }

            if (MetaProgressionManager.Instance.IsUnitEquipped(unitData.unitName))
                MetaProgressionManager.Instance.UnequipUnit(unitData.unitName);
            else
                MetaProgressionManager.Instance.EquipUnit(unitData.unitName);

            RefreshAllLoadoutItems();

            SideSelectionUI parentUI = GetComponentInParent<SideSelectionUI>();
            if (parentUI != null) parentUI.RefreshStartMatchButton();
        }

        public void RefreshUI()
        {
            if (unitData == null || MetaProgressionManager.Instance == null) return;

            bool isEquipped = MetaProgressionManager.Instance.IsUnitEquipped(unitData.unitName);
            if (selectionHighlight != null)
                selectionHighlight.gameObject.SetActive(isEquipped);
        }

        private void RefreshAllLoadoutItems()
        {
            var items = transform.parent.GetComponentsInChildren<UnitLoadoutItemUI>(true);
            foreach (var item in items)
                item.RefreshUI();
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(ExecuteSingleClick));
        }
    }
}
