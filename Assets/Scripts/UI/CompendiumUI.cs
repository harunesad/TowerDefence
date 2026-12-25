using UnityEngine;
using TMPro;
using TowerDefence.Combat;
using TowerDefence.Core;
using TowerDefence.Data;
using TowerDefence.Localization;
using System.Collections.Generic;
using UnityEngine.UI;

namespace TowerDefence.UI
{
    public class CompendiumUI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private List<UnitData> allUnits = new List<UnitData>();

        [Header("Item Prefab")]
        [SerializeField] private GameObject compendiumItemPrefab;

        [Header("UI Elements")]
        [SerializeField] private RectTransform heroContent;
        [SerializeField] private RectTransform unitContent;
        [SerializeField] private GameObject detailPanel;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TextMeshProUGUI detailName;
        [SerializeField] private TextMeshProUGUI detailStats;
        [SerializeField] private TextMeshProUGUI detailLore;
        [SerializeField] private Button backButton;
        [SerializeField] private Button lightButton;
        [SerializeField] private Button darkButton;

        public RectTransform FirstUnitTarget => firstUnit;
        public string FirstUnitName { get; private set; }
        public RectTransform BackTarget => backButton != null ? backButton.transform as RectTransform : null;

        RectTransform firstUnit;
        Side shownSide = Side.Light;
        ScrollRect unitScroll;
        bool started;

        [Header("Audio")]
        [SerializeField] private AudioClip pageSFX;

        private void Start()
        {
            if (pageSFX == null)
            {
#if UNITY_EDITOR
                pageSFX = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/WaveInfo.wav");
#endif
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(() => {
                    if (TutorialDirector.Instance != null && TutorialDirector.Instance.BlocksCompendiumBack())
                        return;
                    if (TutorialDirector.Instance != null)
                        TutorialDirector.Instance.OnCompendiumBack();
                    MainMenuController mc = GetComponentInParent<MainMenuController>();
                    if (mc != null) mc.ShowMainMenu();
                });
            }
            
            BindSideButtons();
            EnsureGridLayout();
            ShowSide(Side.Light);
            started = true;
            if (detailPanel != null) detailPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (!started) return;
            ShowSide(shownSide);
        }

        private void LateUpdate()
        {
            TutorialDirector tutorial = TutorialDirector.Instance;
            bool lesson = tutorial != null && tutorial.Current() == "compendium_tell";
            int page = lesson ? tutorial.CompendiumPage : -1;
            if (backButton != null)
                backButton.interactable = true;
            if (lightButton != null) lightButton.interactable = !lesson;
            if (darkButton != null) darkButton.interactable = !lesson;

            RectTransform contentParent = GetContentParent();
            if (contentParent == null) return;
            foreach (Transform child in contentParent)
            {
                Button button = child.GetComponent<Button>();
                if (button == null) continue;
                bool first = firstUnit != null && child == firstUnit;
                button.interactable = !lesson || (page == 0 && first);
            }
        }

        private RectTransform GetContentParent()
        {
            if (unitContent != null) return unitContent;
            return heroContent;
        }

        private void EnsureGridLayout()
        {
            RectTransform contentParent = GetContentParent();
            if (contentParent == null) return;

            GridLayoutGroup glg = contentParent.GetComponent<GridLayoutGroup>();
            if (glg == null)
            {
                glg = contentParent.gameObject.AddComponent<GridLayoutGroup>();
                glg.cellSize = new Vector2(240, 240);
                glg.spacing = new Vector2(15, 15);
                glg.padding = new RectOffset(10, 10, 10, 10);
                glg.childAlignment = TextAnchor.UpperCenter;
                glg.startAxis = GridLayoutGroup.Axis.Horizontal;
                glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = 3;
            }

            ContentSizeFitter csf = contentParent.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = contentParent.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private void BindSideButtons()
        {
            if (lightButton == null)
                lightButton = transform.Find("LightButton")?.GetComponent<Button>();
            if (darkButton == null)
                darkButton = transform.Find("DarkButton")?.GetComponent<Button>();

            if (lightButton != null)
            {
                lightButton.onClick.RemoveAllListeners();
                lightButton.onClick.AddListener(() => ShowSide(Side.Light));
                SetButtonLabel(lightButton, "LIGHT");
            }
            if (darkButton != null)
            {
                darkButton.onClick.RemoveAllListeners();
                darkButton.onClick.AddListener(() => ShowSide(Side.Dark));
                SetButtonLabel(darkButton, "DARK");
            }

            if (unitScroll == null)
                unitScroll = GetComponentInChildren<ScrollRect>(true);
        }

        private static void SetButtonLabel(Button button, string english)
        {
            if (button == null) return;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = GameLoc.T(english);
        }

        private void ShowSide(Side side)
        {
            shownSide = side;
            if (detailPanel != null) detailPanel.SetActive(false);
            PopulateCompendium();
            RefreshSideButtons();
            if (unitScroll != null) unitScroll.verticalNormalizedPosition = 1f;
        }

        private void RefreshSideButtons()
        {
            SetSideButtonState(lightButton, shownSide == Side.Light);
            SetSideButtonState(darkButton, shownSide == Side.Dark);
        }

        private static void SetSideButtonState(Button button, bool selected)
        {
            if (button == null) return;
            Image image = button.targetGraphic as Image;
            if (image == null) image = button.GetComponent<Image>();
            if (image != null)
                image.color = selected ? Color.white : new Color(0.62f, 0.62f, 0.62f, 1f);
        }

        private void PopulateCompendium()
        {
            RectTransform contentParent = GetContentParent();
            if (contentParent == null) return;

            for (int i = contentParent.childCount - 1; i >= 0; i--)
            {
                Transform child = contentParent.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            HashSet<string> seen = new HashSet<string>();
            firstUnit = null;
            FirstUnitName = null;

            if (allUnits != null && allUnits.Count > 0)
            {
                foreach (UnitData data in allUnits)
                {
                    if (data == null || data.side != shownSide) continue;
                    if (!seen.Add(data.unitName)) continue;
                    CreateItem(data, contentParent);
                }
                return;
            }

#if UNITY_EDITOR
            string[] unitGuids = UnityEditor.AssetDatabase.FindAssets("t:UnitData", new string[] { "Assets/Data/Units" });
            foreach (string guid in unitGuids)
            {
                UnitData data = UnityEditor.AssetDatabase.LoadAssetAtPath<UnitData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.side != shownSide) continue;
                if (!seen.Add(data.unitName)) continue;
                CreateItem(data, contentParent);
            }
#endif
        }

        private void CreateItem(UnitData data, Transform parent)
        {
            if (data == null) return;

            GameObject item = null;
            if (compendiumItemPrefab != null)
            {
                item = Instantiate(compendiumItemPrefab, parent);
            }
#if UNITY_EDITOR
            else
            {
                compendiumItemPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CompendiumItem.prefab");
                if (compendiumItemPrefab != null)
                {
                    item = Instantiate(compendiumItemPrefab, parent);
                }
            }
#endif

            if (item == null)
            {
                Debug.LogError("[CompendiumUI] compendiumItemPrefab not found or unassigned!");
                return;
            }

            item.name = "CompendiumItem_" + data.unitName;
            if (firstUnit == null)
            {
                firstUnit = item.transform as RectTransform;
                FirstUnitName = data.unitName;
            }

            Image iconImg = item.transform.Find("Icon")?.GetComponent<Image>();
            TextMeshProUGUI nameTxt = item.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            Button btn = item.GetComponent<Button>();

            if (iconImg != null)
            {
                iconImg.sprite = data.icon;
                data.compendiumIcon.ApplyTo(iconImg);
            }
            if (nameTxt != null) nameTxt.text = GameLoc.T(data.unitName);
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => ShowUnitDetail(data));
            }
        }

        private void ShowUnitDetail(UnitData data)
        {
            if (data == null) return;
            if (detailPanel != null) detailPanel.SetActive(true);
            if (AudioManager.Instance != null && pageSFX != null) AudioManager.Instance.PlaySFX(pageSFX);
            if (detailIcon != null) detailIcon.sprite = data.icon;
            if (detailName != null) detailName.text = GameLoc.T(data.unitName);
            if (detailStats != null)
            {
                float strike = Unit.ResolveAttackDamage(data, 1f / 3f);
                detailStats.text = $"{StatIcons.Health} {data.maxHealth}\n{StatIcons.Damage} {strike.ToString("0.#")}\n{StatIcons.Move} {data.moveSpeed}\n{StatIcons.Attack} {GameLoc.Rate(data.attackRate.ToString("F2"))}";
                StatIcons.Set(detailStats, detailStats.text);
            }
            if (detailLore != null)
            {
                if (!string.IsNullOrEmpty(data.loreDescription))
                {
                    detailLore.text = GameLoc.T(data.loreDescription);
                }
                else
                {
                    detailLore.text = GameLoc.T(data.side == Side.Light ? "A brave defender of the light." : "A corrupted creature of the dark.");
                }
            }
            if (TutorialDirector.Instance != null)
                TutorialDirector.Instance.OnCompendiumUnit(data.unitName);
        }
    }
}
