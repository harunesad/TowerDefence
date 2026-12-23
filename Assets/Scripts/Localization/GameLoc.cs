using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TowerDefence.Localization
{
    public static class GameLoc
    {
        public static string Code { get; private set; } = "en";

        static Dictionary<string, string> table;
        static bool loaded;
        static TMP_FontAsset fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Code = LanguageOf(Application.systemLanguage);
            Load();
            InstallFallbackFont();
            LocalizationApplier.Ensure();
        }

        public static string LanguageOf(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Vietnamese: return "vi";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                default: return "en";
            }
        }

        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || Code == "en") return english;
            string hit = Lookup(english);
            return hit ?? english;
        }

        public static string F(string english, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(english), args);
        }

        public static string Seconds(object value)
        {
            return F("{0}s", value);
        }

        public static string Rate(object value)
        {
            return F("{0}/s", value);
        }

        public static string Clock(int hours, int minutes, int seconds)
        {
            return F("{0:D2}h {1:D2}m {2:D2}s", hours, minutes, seconds);
        }

        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text) || Code == "en") return text;
            string exact = Lookup(text);
            if (exact != null) return exact;
            if (text.IndexOf('\n') < 0) return text;

            string[] lines = text.Split('\n');
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string hit = Lookup(lines[i]);
                if (hit == null) continue;
                lines[i] = hit;
                changed = true;
            }
            return changed ? string.Join("\n", lines) : text;
        }

        static string Lookup(string text)
        {
            if (table == null || string.IsNullOrEmpty(text)) return null;
            string key = Collapse(text);
            if (key.Length == 0) return null;
            if (table.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
                return value;
            return null;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            table = new Dictionary<string, string>();
            if (Code == "en") return;

            int column = Column(Code);
            if (column < 1) return;
            TextAsset[] assets = Resources.LoadAll<TextAsset>("Localization");
            for (int a = 0; a < assets.Length; a++)
            {
                if (assets[a] == null) continue;
                string[] lines = assets[a].text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] parts = line.Split('\t');
                    if (parts.Length <= column) continue;
                    string key = Collapse(parts[0]);
                    string value = parts[column].Trim();
                    if (key.Length == 0 || value.Length == 0) continue;
                    table[key] = value;
                }
            }
        }

        static string Collapse(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var chars = new char[text.Length];
            int n = 0;
            bool space = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ' || c == '\n' || c == '\r' || c == '\t')
                {
                    space = n > 0;
                    continue;
                }
                if (space)
                {
                    chars[n++] = ' ';
                    space = false;
                }
                chars[n++] = c;
            }
            return n == 0 ? "" : new string(chars, 0, n);
        }

        static int Column(string code)
        {
            switch (code)
            {
                case "tr": return 1;
                case "id": return 2;
                case "vi": return 3;
                case "es": return 4;
                case "pt": return 5;
                default: return 0;
            }
        }

        static void InstallFallbackFont()
        {
            if (fallback != null) return;
            Font font = Resources.Load<Font>("Fonts/NotoSans-Regular");
            if (font == null) return;

            fallback = TMP_FontAsset.CreateFontAsset(font);
            if (fallback == null) return;
            fallback.name = "Noto Sans Fallback";
            fallback.atlasPopulationMode = AtlasPopulationMode.Dynamic;

            List<TMP_FontAsset> existing = TMP_Settings.fallbackFontAssets;
            var copy = existing != null ? new List<TMP_FontAsset>(existing) : new List<TMP_FontAsset>();
            copy.RemoveAll(item => item == null);
            if (!copy.Contains(fallback)) copy.Insert(0, fallback);
            TMP_Settings.fallbackFontAssets = copy;
        }
    }

    public class LocalizationApplier : MonoBehaviour
    {
        static LocalizationApplier instance;
        readonly List<TMP_Text> texts = new List<TMP_Text>();
        readonly Dictionary<int, string> seen = new Dictionary<int, string>();
        float refreshIn;

        public static void Ensure()
        {
            if (instance != null) return;
            GameObject go = new GameObject("Localization");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<LocalizationApplier>();
            SceneManager.sceneLoaded += instance.OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                instance = null;
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            refreshIn = 0f;
            seen.Clear();
        }

        void LateUpdate()
        {
            if (GameLoc.Code == "en") return;
            refreshIn -= Time.unscaledDeltaTime;
            if (refreshIn <= 0f)
            {
                refreshIn = 0.25f;
                texts.Clear();
                TMP_Text[] found = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < found.Length; i++)
                {
                    if (found[i] != null) texts.Add(found[i]);
                }
            }

            for (int i = 0; i < texts.Count; i++)
            {
                TMP_Text text = texts[i];
                if (text == null) continue;
                string current = text.text;
                if (string.IsNullOrEmpty(current)) continue;
                int id = text.GetInstanceID();
                if (seen.TryGetValue(id, out string previous) && previous == current) continue;
                string next = GameLoc.Apply(current);
                seen[id] = next;
                if (next != current) text.text = next;
            }
        }
    }
}
