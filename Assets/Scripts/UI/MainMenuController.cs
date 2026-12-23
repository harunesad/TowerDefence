using UnityEngine;
using TowerDefence.Localization;
using UnityEngine.UI;
using DG.Tweening;
using TowerDefence.Core;

namespace TowerDefence.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject skillTreePanel;
        [SerializeField] private GameObject heroShopPanel;
        [SerializeField] private GameObject sideSelectionPanel;
        [SerializeField] private GameObject compendiumPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button skillTreeButton;
        [SerializeField] private Button heroesButton;
        [SerializeField] private Button compendiumButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Audio")]
        [SerializeField] private AudioClip menuBGM;

        [Header("Animation Settings")]
        [SerializeField] private float fadeDuration = 0.3f;
        [SerializeField] private Vector3 startScale = new Vector3(0.8f, 0.8f, 0.8f);

        private GameObject currentActivePanel;

        [Header("Currency Display")]
        [SerializeField] private TMPro.TextMeshProUGUI karmaText;
        [SerializeField] private TMPro.TextMeshProUGUI crystalText;

        [Header("Daily Reward")]
        [SerializeField] private GameObject dailyRewardPanel;
        [SerializeField] private GameObject dailyRewardBackdrop;
        [SerializeField] private Button dailyRewardButton;
        [SerializeField] private TMPro.TextMeshProUGUI dailyRewardTimerText;

        [Header("Fortune Wheel")]
        [SerializeField] private GameObject fortuneWheelPanel;
        [SerializeField] private GameObject fortuneWheelBackdrop;
        [SerializeField] private Button fortuneWheelButton;
        [SerializeField] private TMPro.TextMeshProUGUI fortuneWheelTimerText;

        [Header("Shop")]
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button currencyShopButton;


        private void ShowSettings()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
                SettingsUI ui = settingsPanel.GetComponent<SettingsUI>();
                if (ui != null) ui.Open();
            }
        }

        public void CloseSettings()
        {
            if (settingsPanel != null)
            {
                SettingsUI ui = settingsPanel.GetComponent<SettingsUI>();
                if (ui != null) ui.Close();
                else settingsPanel.SetActive(false);
            }
        }

        private void Update()
        {
            UpdateCurrencyUI();
            UpdateDailyRewardUI();
            UpdateFortuneWheelUI();
            ApplyTutorialButtons();
            ReleaseCoveredMenuButton(dailyRewardPanel, dailyRewardButton);
            ReleaseCoveredMenuButton(fortuneWheelPanel, fortuneWheelButton);
        }

        static void ReleaseCoveredMenuButton(GameObject panel, Button button)
        {
            if (button == null) return;
            bool covered = panel != null && panel.activeInHierarchy;
            if (covered) button.interactable = false;
            if (button.targetGraphic != null)
                button.targetGraphic.raycastTarget = !covered;
        }

        private void UpdateCurrencyUI()
        {
            if (karmaText != null) karmaText.text = MetaProgressionManager.Instance.GetTotalKarma().ToString();
            if (crystalText != null) crystalText.text = MetaProgressionManager.Instance.GetTotalCrystals().ToString();
        }

        private void UpdateDailyRewardUI()
        {
            if (dailyRewardButton == null) return;

            bool available = DailyRewardManager.Instance.IsRewardAvailable();
            dailyRewardButton.interactable = true; // Buton her zaman tiklanabilir, panelde sure yazar

            if (dailyRewardTimerText != null)
            {
                if (available)
                {
                    dailyRewardTimerText.text = GameLoc.T("CLAIM NOW!");
                    dailyRewardTimerText.color = Color.green;
                }
                else
                {
                    dailyRewardTimerText.text = DailyRewardManager.Instance.GetTimeToNextReward();
                    dailyRewardTimerText.color = Color.white;
                }
            }
        }

        private void UpdateFortuneWheelUI()
        {
            if (fortuneWheelButton == null || fortuneWheelTimerText == null || MetaProgressionManager.Instance == null) return;
            
            long lastTimeTicks = MetaProgressionManager.Instance.GetLastFortuneWheelTime();
            bool available = true;

            if (lastTimeTicks > 0)
            {
                System.DateTime lastTime = new System.DateTime(lastTimeTicks);
                System.DateTime nextTime = lastTime.AddDays(1).Date;
                System.DateTime now = TowerDefence.Core.NetworkTimeManager.Instance != null ? TowerDefence.Core.NetworkTimeManager.Instance.GetCurrentLocalTime() : System.DateTime.Now;
                if (now < nextTime)
                    available = false;
            }

            if (available)
            {
                fortuneWheelTimerText.text = GameLoc.T("SPIN NOW!");
                fortuneWheelTimerText.color = Color.green;
            }
            else
            {
                System.DateTime lastTime = new System.DateTime(lastTimeTicks);
                System.DateTime nextTime = lastTime.AddDays(1).Date;
                System.DateTime now = TowerDefence.Core.NetworkTimeManager.Instance != null ? TowerDefence.Core.NetworkTimeManager.Instance.GetCurrentLocalTime() : System.DateTime.Now;
                System.TimeSpan remaining = nextTime - now;
                
                fortuneWheelTimerText.text = GameLoc.Clock(remaining.Hours, remaining.Minutes, remaining.Seconds);
                fortuneWheelTimerText.color = Color.white;
            }
        }

        public void ShowDailyRewardPanel()
        {
            if (dailyRewardPanel != null)
            {
                dailyRewardPanel.SetActive(true);
                if (dailyRewardBackdrop != null) dailyRewardBackdrop.SetActive(true);
            }
        }

        public void CloseDailyRewardPanel()
        {
            if (dailyRewardPanel != null) dailyRewardPanel.SetActive(false);
            if (dailyRewardBackdrop != null) dailyRewardBackdrop.SetActive(false);
        }

        public void ShowFortuneWheelPanel()
        {
            if (fortuneWheelPanel != null) fortuneWheelPanel.SetActive(true);
            if (fortuneWheelBackdrop != null) fortuneWheelBackdrop.SetActive(true);
        }

        public void CloseFortuneWheelPanel()
        {
            if (fortuneWheelPanel != null) fortuneWheelPanel.SetActive(false);
            if (fortuneWheelBackdrop != null) fortuneWheelBackdrop.SetActive(false);
        }

        private void Start()
        {
            // Referans yoksa isimle bul (prefab baglantisi kopsa bile calisir)
            if (mainMenuPanel   == null) mainMenuPanel   = FindChild("MainMenuPanel");
            if (levelSelectPanel == null) levelSelectPanel = FindChild("LevelSelectionPanel");
            if (skillTreePanel   == null) skillTreePanel   = FindChild("SkillTreePanel");

            if (playButton      == null) playButton      = FindChildButton("PlayButton");
            if (skillTreeButton == null) skillTreeButton = FindChildButton("SkillTreeButton");
            if (quitButton      == null) quitButton      = FindChildButton("QuitButton");

            // Para birimi metinlerini bul
            if (karmaText == null) karmaText = transform.Find("TopPanel/CurrencyContainer/Karma/Value")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (crystalText == null) crystalText = transform.Find("TopPanel/CurrencyContainer/Crystals/Value")?.GetComponent<TMPro.TextMeshProUGUI>();

            // Gunluk odul butonunu bul
            if (dailyRewardButton == null) dailyRewardButton = transform.Find("MainMenuPanel/DailyRewardButton")?.GetComponent<Button>();
            if (dailyRewardButton != null) dailyRewardButton.onClick.AddListener(ShowDailyRewardPanel);

            // Tum panelleri kapat
            InitPanel(mainMenuPanel);
            InitPanel(levelSelectPanel);
            InitPanel(skillTreePanel);
            InitPanel(heroShopPanel);
            InitPanel(sideSelectionPanel);
            InitPanel(compendiumPanel);
            if (dailyRewardPanel != null) dailyRewardPanel.SetActive(false);
            if (dailyRewardBackdrop != null) dailyRewardBackdrop.SetActive(false);
            
            if (fortuneWheelBackdrop == null) fortuneWheelBackdrop = FindChild("FortuneWheelBackdrop");
            if (fortuneWheelPanel != null) fortuneWheelPanel.SetActive(false);
            if (fortuneWheelBackdrop != null) fortuneWheelBackdrop.SetActive(false);
            
            GameObject settingsBackdrop = FindChild("SettingsBackdrop");
            if (settingsBackdrop != null) settingsBackdrop.SetActive(false);

            // Buton olaylarini bagla
            if (playButton != null)
                playButton.onClick.AddListener(ShowLevelSelect);
            ApplyTutorialButtons();
            if (skillTreeButton != null) skillTreeButton.onClick.AddListener(ShowSkillTree);
            if (heroesButton != null) heroesButton.onClick.AddListener(ShowHeroShop);
            if (compendiumButton != null) compendiumButton.onClick.AddListener(ShowCompendium);
            if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
            
            if (dailyRewardButton != null)
                dailyRewardButton.onClick.AddListener(ShowDailyRewardPanel);

            if (fortuneWheelButton != null)
                fortuneWheelButton.onClick.AddListener(ShowFortuneWheelPanel);

            EnsureShopSetup();

            if (quitButton != null)
                quitButton.onClick.AddListener(QuitGame);

            // Ana menuyu hemen gorunur olarak ac (fade yok, aninda)
            if (mainMenuPanel != null)
            {
                currentActivePanel = mainMenuPanel;
                mainMenuPanel.SetActive(true);
                AnimatePanelIn(mainMenuPanel, instant: true);
            }

            // Muzik cal
            if (AudioManager.Instance != null && menuBGM != null)
            {
                AudioManager.Instance.PlayBGM(menuBGM);
            }
        }

        private GameObject FindChild(string childName)
        {
            Transform t = transform.Find(childName);
            return t != null ? t.gameObject : null;
        }

        private Button FindChildButton(string path)
        {
            Transform t = transform.Find("MainMenuPanel/ButtonContainer/" + path);
            return t != null ? t.GetComponent<Button>() : null;
        }

        private void InitPanel(GameObject panel)
        {
            if (panel == null) return;
            panel.SetActive(false);
            
            // Eger CanvasGroup yoksa ekle (opsiyonel ama onerilir)
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.AddComponent<CanvasGroup>();
            group.alpha = 0;
            panel.transform.localScale = startScale;
        }

        void ApplyTutorialButtons()
        {
            TutorialDirector tutorial = TutorialDirector.Instance;
            bool finished = tutorial == null;
            SetLessonButton(playButton, finished || tutorial.MenuButtonAllowed("play"));
            SetLessonButton(skillTreeButton, finished || tutorial.MenuButtonAllowed("skill"));
            SetLessonButton(heroesButton, finished || tutorial.MenuButtonAllowed("heroes"));
            SetLessonButton(compendiumButton, finished || tutorial.MenuButtonAllowed("compendium"));
            SetLessonButton(fortuneWheelButton, finished || tutorial.MenuButtonAllowed("fortune"));
            SetLessonButton(dailyRewardButton, finished || tutorial.MenuButtonAllowed("daily"));
            SetLessonButton(settingsButton, finished || !tutorial.SettingsLocked());
            SetLessonButton(quitButton, finished || tutorial.MenuButtonAllowed("quit"));
        }

        static void SetLessonButton(Button button, bool allowed)
        {
            if (button != null) button.interactable = allowed;
        }

        public void ShowMainMenu() => TransitionToPanel(mainMenuPanel);
        public void ShowLevelSelect()
        {
            if (TutorialDirector.Instance != null)
                TutorialDirector.Instance.Notify("war_intro");
            TransitionToPanel(levelSelectPanel);
        }
        public void ShowSkillTree() => TransitionToPanel(skillTreePanel);
        public void ShowHeroShop() => TransitionToPanel(heroShopPanel);
        public void ShowSideSelection() => TransitionToPanel(sideSelectionPanel);
        public void ShowCompendium() => TransitionToPanel(compendiumPanel);

        private void TransitionToPanel(GameObject targetPanel)
        {
            if (targetPanel == null || targetPanel == currentActivePanel) return;

            // Mevcut paneli kapat
            if (currentActivePanel != null)
            {
                GameObject panelToClose = currentActivePanel;
                CanvasGroup group = panelToClose.GetComponent<CanvasGroup>();
                
                group.DOFade(0, fadeDuration).SetUpdate(true);
                panelToClose.transform.DOScale(startScale, fadeDuration).SetUpdate(true).OnComplete(() => {
                    panelToClose.SetActive(false);
                });
            }

            // Yeni paneli ac
            currentActivePanel = targetPanel;
            targetPanel.SetActive(true);
            AnimatePanelIn(targetPanel);
        }

        private void AnimatePanelIn(GameObject panel, bool instant = false)
        {
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.AddComponent<CanvasGroup>();

            if (instant)
            {
                group.alpha = 1f;
                panel.transform.localScale = Vector3.one;
                return;
            }

            group.alpha = 0;
            panel.transform.localScale = startScale;
            group.DOFade(1, fadeDuration).SetUpdate(true);
            panel.transform.DOScale(Vector3.one, fadeDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }

        public void QuitGame()
        {
            if (TutorialDirector.Instance != null && !TutorialDirector.Instance.MenuButtonAllowed("quit"))
                return;
            Application.Quit();
        }

        public bool IsRootMenu()
        {
            return mainMenuPanel != null && currentActivePanel == mainMenuPanel && mainMenuPanel.activeInHierarchy;
        }

        public RectTransform ButtonTarget(string key)
        {
            Button button = null;
            switch (key)
            {
                case "play": button = playButton; break;
                case "skill": button = skillTreeButton; break;
                case "heroes": button = heroesButton; break;
                case "compendium": button = compendiumButton; break;
                case "fortune": button = fortuneWheelButton; break;
                case "daily": button = dailyRewardButton; break;
            }
            return button != null ? button.transform as RectTransform : null;
        }

        public bool IsPanelOpen(string key)
        {
            switch (key)
            {
                case "skill": return skillTreePanel != null && skillTreePanel.activeInHierarchy;
                case "fortune": return fortuneWheelPanel != null && fortuneWheelPanel.activeInHierarchy;
                case "daily": return dailyRewardPanel != null && dailyRewardPanel.activeInHierarchy;
                case "compendium": return compendiumPanel != null && compendiumPanel.activeInHierarchy;
                case "heroes": return heroShopPanel != null && heroShopPanel.activeInHierarchy;
                case "side": return sideSelectionPanel != null && sideSelectionPanel.activeInHierarchy;
                case "level": return levelSelectPanel != null && levelSelectPanel.activeInHierarchy;
                case "shop": return shopPanel != null && shopPanel.activeInHierarchy;
                default: return false;
            }
        }

        public void ShowShopPanel()
        {
            EnsureShopSetup();
            if (shopPanel != null)
            {
                shopPanel.transform.SetAsLastSibling();
                shopPanel.SetActive(true);
            }
        }

        private void EnsureShopSetup()
        {
            if (shopPanel == null)
            {
                GameObject existing = FindChild("ShopPanel");
                if (existing != null)
                {
                    shopPanel = existing;
                }
                else
                {
                    shopPanel = new GameObject("ShopPanel", typeof(RectTransform), typeof(ShopUI));
                    shopPanel.transform.SetParent(transform, false);
                }
            }

            if (shopPanel != null)
            {
                if (shopPanel.GetComponent<ShopUI>() == null)
                    shopPanel.AddComponent<ShopUI>();
                shopPanel.SetActive(false);
            }

            if (shopButton == null)
            {
                Transform found = mainMenuPanel != null ? mainMenuPanel.transform.Find("ShopButton") : null;
                if (found != null)
                    shopButton = found.GetComponent<Button>();
            }

            if (shopButton == null && mainMenuPanel != null)
            {
                GameObject btnGo = new GameObject("ShopButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(mainMenuPanel.transform, false);
                RectTransform rt = btnGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-40f, 40f);
                rt.sizeDelta = new Vector2(160f, 64f);
                btnGo.GetComponent<Image>().color = new Color(0.85f, 0.55f, 0.12f, 1f);

                GameObject lbl = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                lbl.transform.SetParent(btnGo.transform, false);
                RectTransform lRt = lbl.GetComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
                var tmp = lbl.GetComponent<TMPro.TextMeshProUGUI>();
                tmp.text = GameLoc.T("SHOP");
                tmp.fontSize = 26f;
                tmp.fontStyle = TMPro.FontStyles.Bold;
                tmp.color = Color.white;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;

                shopButton = btnGo.GetComponent<Button>();
            }

            if (shopButton != null)
            {
                shopButton.onClick.RemoveListener(ShowShopPanel);
                shopButton.onClick.AddListener(ShowShopPanel);
            }

            if (currencyShopButton != null)
            {
                currencyShopButton.onClick.RemoveListener(ShowShopPanel);
                currencyShopButton.onClick.AddListener(ShowShopPanel);
            }
        }

    }
}
