using System.Collections;
using UnityEngine;

namespace TowerDefence.Core
{
    /// <summary>
    /// Asks for a Play review once, on the first Level 3 victory.
    /// </summary>
    public static class PlayReviewPrompt
    {
        const string AskedPref = "PlayReviewAsked";
        static bool running;

        public static void TryAfterLevelThreeVictory(MonoBehaviour host, string levelId)
        {
            if (host == null || levelId != "Level3" || running)
                return;
            if (PlayerPrefs.GetInt(AskedPref, 0) == 1)
                return;
            if (Application.platform != RuntimePlatform.Android)
                return;

            running = true;
            host.StartCoroutine(Launch());
        }

        static IEnumerator Launch()
        {
#if UNITY_ANDROID
            var manager = new Google.Play.Review.ReviewManager();
            var request = manager.RequestReviewFlow();
            yield return request;
            if (request.Error != Google.Play.Review.ReviewErrorCode.NoError)
            {
                running = false;
                yield break;
            }

            var info = request.GetResult();
            var launch = manager.LaunchReviewFlow(info);
            yield return launch;
            if (launch.Error == Google.Play.Review.ReviewErrorCode.NoError)
            {
                PlayerPrefs.SetInt(AskedPref, 1);
                PlayerPrefs.Save();
            }
            else
            {
                running = false;
            }
#else
            running = false;
            yield break;
#endif
        }
    }
}
