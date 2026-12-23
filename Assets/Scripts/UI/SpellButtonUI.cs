using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefence.Data;
using TowerDefence.Core;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public class SpellButtonUI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private SpellData spellData;

        [Header("UI Elements")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private Button button;
        
        private Outline selectionOutline;

        private void Start()
        {
            if (spellData != null) Setup(spellData);
            button.onClick.AddListener(OnClicked);
            UIButtonSound.Attach(button);
            
            // Secim (Selected) parlamasi icin Outline ekle
            selectionOutline = gameObject.GetComponent<Outline>();
            if (selectionOutline == null) selectionOutline = gameObject.AddComponent<Outline>();
            
            selectionOutline.effectColor = Color.green;
            selectionOutline.effectDistance = new Vector2(4f, -4f);
            selectionOutline.enabled = false;
        }

        public string SpellId => spellData != null ? spellData.spellID : null;
        public int ManaCost => spellData != null ? spellData.manaCost : 0;

        public void Setup(SpellData data)
        {
            spellData = data;
            iconImage.sprite = data.icon;
            costText.text = data.manaCost.ToString();
        }

        void LateUpdate()
        {
            bool focus = TutorialDirector.Instance != null && TutorialDirector.Instance.FocusesSpellButton(this);
            if (focus) RaiseAboveShade(gameObject);
            else DropShade(gameObject);
        }

        static void RaiseAboveShade(GameObject go)
        {
            Canvas canvas = go.GetComponent<Canvas>();
            if (canvas == null) canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 560;
            if (go.GetComponent<GraphicRaycaster>() == null)
                go.AddComponent<GraphicRaycaster>();
        }

        static void DropShade(GameObject go)
        {
            Canvas canvas = go.GetComponent<Canvas>();
            if (canvas == null) return;
            canvas.overrideSorting = false;
        }

        private void Update()
        {
            if (spellData == null) return;

            float remaining = SpellManager.Instance.GetRemainingCooldown(spellData.spellID);
            float total = spellData.cooldown;
            bool canAfford = CurrencyManager.Instance.CanAfford(SideController.Instance.GetPlayerSide(), spellData.manaCost);
            bool isSelected = SpellManager.Instance.SelectedSpell == spellData;

            if (SpellManager.Instance.HasBeenUsed(spellData))
            {
                cooldownOverlay.fillAmount = 1f; // Tamamen karart
                button.interactable = false;
                
                costText.text = GameLoc.T("USED");
                costText.color = Color.red;
                iconImage.color = new Color(0.3f, 0.3f, 0.3f, 1f); // Koyu karart
            }
            else if (remaining > 0)
            {
                cooldownOverlay.fillAmount = remaining / total;
                button.interactable = false;
                
                // Bekleme suresindeyken saniye yazsin
                costText.text = GameLoc.Seconds(remaining.ToString("F1"));
                costText.color = Color.yellow;
                iconImage.color = new Color(0.6f, 0.6f, 0.6f, 1f); // Hafif karart
            }
            else
            {
                cooldownOverlay.fillAmount = 0;
                button.interactable = canAfford;
                
                // Bekleme bitince mana miktarini yazsin
                costText.text = spellData.manaCost.ToString();
                
                if (canAfford)
                {
                    costText.color = Color.white;
                    iconImage.color = Color.white; // Normal
                }
                else
                {
                    costText.color = Color.red; // Display red if insufficient mana
                    iconImage.color = new Color(0.6f, 0.6f, 0.6f, 1f); // Hafif karart
                }
            }
            
            // Secim durumu (Outline'i ac/kapat)
            if (selectionOutline != null)
            {
                selectionOutline.enabled = isSelected;
            }
        }

        private void OnClicked()
        {
            if (SpellManager.Instance != null && spellData != null)
            {
                if (SpellManager.Instance.HasBeenUsed(spellData))
                {
                    WarningBannerUI.Show(GameLoc.T("SPELL ALREADY USED!"));
                    return;
                }

                if (SpellManager.Instance.GetRemainingCooldown(spellData.spellID) > 0f)
                {
                    WarningBannerUI.Show(GameLoc.T("SPELL IS ON COOLDOWN!"));
                    return;
                }

                Side side = SideController.Instance.GetPlayerSide();
                if (!CurrencyManager.Instance.CanAfford(side, spellData.manaCost))
                {
                    WarningBannerUI.Show(StatIcons.NotEnough(side));
                    return;
                }

                // Aninda cast edilecek buyuler
                if (spellData.spellType == SpellType.GoldBoost)
                {
                    SpellManager.Instance.CastSpell(spellData, Vector3.zero);
                    return;
                }

                // Eger zaten seciliyse secimi iptal et, degilse sec
                if (SpellManager.Instance.SelectedSpell == spellData)
                {
                    SpellManager.Instance.ClearSelectedSpell();
                }
                else
                {
                    SpellManager.Instance.SelectSpell(spellData);
                    if (TutorialDirector.Instance != null)
                        TutorialDirector.Instance.Notify("spell_cast");
                }
            }
        }
    }
}
