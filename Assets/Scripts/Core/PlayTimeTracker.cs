using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TowerDefence.Core
{
    /// <summary>
    /// Counts foreground play time and stores one row per player per local day.
    /// </summary>
    public class PlayTimeTracker : MonoBehaviour
    {
        const string Endpoint = "https://csdwzqkyaprxicnnvogl.supabase.co/rest/v1/player_daily_play?on_conflict=player_id,played_on";
        const string PublishableKey = "sb_publishable_bO49BalyQAJBdTQ18UM0lg_E_Of_CTo";
        const string IdPref = "PlayTimePlayerId";
        const string DayPref = "PlayTimeDay";
        const string SecondsPref = "PlayTimeSeconds";
        const float FlushInterval = 60f;

        static PlayTimeTracker instance;

        string playerId;
        float pendingSeconds;
        float sinceFlush;
        bool focused = true;
        bool uploadRunning;
        bool uploadDirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("PlayTimeTracker");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PlayTimeTracker>();
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            playerId = PlayerPrefs.GetString(IdPref, "");
            if (string.IsNullOrEmpty(playerId))
            {
                playerId = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(IdPref, playerId);
                PlayerPrefs.Save();
            }

            string today = Today();
            if (PlayerPrefs.GetString(DayPref, "") != today && PlayerPrefs.GetInt(SecondsPref, 0) == 0)
            {
                PlayerPrefs.SetString(DayPref, today);
                PlayerPrefs.Save();
            }
        }

        void Start()
        {
            if (PlayerPrefs.GetInt(SecondsPref, 0) > 0)
            {
                uploadDirty = true;
                StartUpload();
            }
        }

        void Update()
        {
            if (!focused) return;

            float step = Mathf.Min(Time.unscaledDeltaTime, 1f);
            pendingSeconds += step;
            sinceFlush += step;
            if (sinceFlush >= FlushInterval)
                Flush();
        }

        void OnApplicationPause(bool paused)
        {
            focused = !paused;
            if (paused)
                Flush();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus)
                Flush();
        }

        void OnApplicationQuit()
        {
            Flush();
        }

        void Flush()
        {
            sinceFlush = 0f;
            int whole = Mathf.FloorToInt(pendingSeconds);
            if (whole <= 0 && PlayerPrefs.GetInt(SecondsPref, 0) <= 0)
                return;

            string savedDay = PlayerPrefs.GetString(DayPref, Today());
            if (string.IsNullOrEmpty(savedDay))
                savedDay = Today();

            int total = PlayerPrefs.GetInt(SecondsPref, 0) + Mathf.Max(0, whole);
            pendingSeconds -= Mathf.Max(0, whole);
            PlayerPrefs.SetString(DayPref, savedDay);
            PlayerPrefs.SetInt(SecondsPref, total);
            PlayerPrefs.Save();
            uploadDirty = true;
            StartUpload();
        }

        void StartUpload()
        {
            if (!uploadRunning)
                StartCoroutine(Upload());
        }

        IEnumerator Upload()
        {
            uploadRunning = true;
            while (uploadDirty)
            {
                uploadDirty = false;
                string day = PlayerPrefs.GetString(DayPref, "");
                int seconds = PlayerPrefs.GetInt(SecondsPref, 0);
                if (seconds <= 0 || string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(day))
                    break;

                string json = "{\"player_id\":\"" + playerId + "\",\"played_on\":\"" + day + "\",\"seconds\":" + seconds + "}";
                byte[] body = Encoding.UTF8.GetBytes(json);
                bool saved = false;
                using (var request = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST))
                {
                    request.uploadHandler = new UploadHandlerRaw(body);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.SetRequestHeader("apikey", PublishableKey);
                    request.SetRequestHeader("Authorization", "Bearer " + PublishableKey);
                    request.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=minimal");
                    yield return request.SendWebRequest();
                    saved = request.result == UnityWebRequest.Result.Success;
                    if (!saved)
                        Debug.LogWarning("Play time was not saved: " + request.responseCode + " " + request.downloadHandler.text);
                }

                if (!saved)
                    break;

                if (!uploadDirty && day != Today())
                {
                    PlayerPrefs.SetString(DayPref, Today());
                    PlayerPrefs.SetInt(SecondsPref, 0);
                    PlayerPrefs.Save();
                }
            }

            uploadRunning = false;
        }

        static string Today()
        {
            return DateTime.Now.ToString("yyyy-MM-dd");
        }
    }
}
