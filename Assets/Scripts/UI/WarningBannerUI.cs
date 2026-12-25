using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TowerDefence.UI
{
    public class WarningBannerUI : MonoBehaviour
    {
        public static WarningBannerUI Instance { get; private set; }

        private RectTransform bannerRoot;
        private TextMeshProUGUI warningText;
        private CanvasGroup canvasGroup;
        private Coroutine activeRoutine;
        private AudioClip warningSFX;
        private AudioClip rewardSFX;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadResources();
            BuildUI();
        }

        private void OnDisable()
        {
            HideBanner();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void HideBanner()
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (warningText != null) warningText.text = "";
        }

        public void SetClips(AudioClip warning, AudioClip reward)
        {
            if (warning != null) warningSFX = warning;
            if (reward != null) rewardSFX = reward;
        }

        private void LoadResources()
        {
#if UNITY_EDITOR
            warningSFX = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/WrongAction.wav");
            rewardSFX = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/GoldCollect.wav");
#endif
        }

        private void BuildUI()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null)
            {
                parentCanvas = FindObjectOfType<Canvas>();
                if (parentCanvas != null)
                    transform.SetParent(parentCanvas.transform, false);
            }

            RectTransform rootRT = GetComponent<RectTransform>();
            if (rootRT == null) rootRT = gameObject.AddComponent<RectTransform>();

            rootRT.anchorMin = new Vector2(0.5f, 0.72f);
            rootRT.anchorMax = new Vector2(0.5f, 0.72f);
            rootRT.pivot = new Vector2(0.5f, 0.5f);
            rootRT.anchoredPosition = Vector2.zero;

            SpawnVisual();
        }

        private bool SpawnVisual()
        {
            if (warningText != null) return true;

            GameObject prefab = TowerDefence.Core.GameManager.Instance != null
                ? TowerDefence.Core.GameManager.Instance.WarningBannerPrefab
                : null;
            if (prefab == null) return false;

            GameObject visual = Instantiate(prefab, transform, false);
            visual.name = "WarningBg";
            RectTransform visualRT = visual.GetComponent<RectTransform>();
            bannerRoot = visualRT != null ? visualRT : GetComponent<RectTransform>();

            warningText = visual.GetComponentInChildren<TextMeshProUGUI>(true);
            if (warningText != null) warningText.text = "";

            Image background = visual.GetComponent<Image>();
            if (background != null) background.raycastTarget = false;

            canvasGroup = visual.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = visual.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            return warningText != null;
        }

        public static void Show(string message, float duration = 2.0f, Color? textColor = null, bool isReward = false, bool playSound = true)
        {
            if (Instance == null)
            {
                Canvas mainCanvas = FindObjectOfType<Canvas>();
                if (mainCanvas == null) return;

                GameObject go = new GameObject("WarningBannerUI", typeof(RectTransform), typeof(WarningBannerUI));
                go.transform.SetParent(mainCanvas.transform, false);
            }

            if (Instance != null)
            {
                Instance.DisplayWarning(message, duration, textColor, isReward, playSound);
            }
        }

        private void DisplayWarning(string message, float duration, Color? textColor, bool isReward, bool playSound)
        {
            if (!SpawnVisual() || warningText == null) return;

            transform.SetAsLastSibling();
            StatIcons.Set(warningText, message);
            warningText.color = textColor ?? (isReward ? new Color(1f, 0.84f, 0f, 1f) : new Color(1f, 0.3f, 0.25f, 1f));

            if (playSound && TowerDefence.Core.AudioManager.Instance != null)
            {
                AudioClip sfx = isReward ? (rewardSFX != null ? rewardSFX : warningSFX) : warningSFX;
                if (sfx != null) TowerDefence.Core.AudioManager.Instance.PlaySFX(sfx);
            }

            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
            }
            activeRoutine = StartCoroutine(AnimateBanner(duration));
        }

        private IEnumerator AnimateBanner(float stayDuration)
        {
            // Fade In & Scale Pop
            float elapsed = 0f;
            float fadeInTime = 0.15f;
            Vector3 startScale = Vector3.one * 0.85f;
            Vector3 targetScale = Vector3.one;

            bannerRoot.anchoredPosition = Vector2.zero;
            while (elapsed < fadeInTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeInTime);
                canvasGroup.alpha = t;
                bannerRoot.localScale = Vector3.Lerp(startScale, targetScale, t);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            bannerRoot.localScale = targetScale;

            // Bekleme suresi
            yield return new WaitForSecondsRealtime(stayDuration);

            // Fade Out & Yukselme
            elapsed = 0f;
            float fadeOutTime = 0.35f;
            Vector2 startPos = Vector2.zero;
            Vector2 endPos = new Vector2(0f, 25f);

            while (elapsed < fadeOutTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeOutTime);
                canvasGroup.alpha = 1f - t;
                bannerRoot.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                yield return null;
            }

            canvasGroup.alpha = 0f;
            bannerRoot.anchoredPosition = startPos;
            activeRoutine = null;
        }
    }
}
