using UnityEngine;

namespace BotPack.Monetization
{
    /// <summary>
    /// Firebase Analytics + Remote Config wrapper.
    /// After importing Firebase SDK, add scripting define symbol: BOTPACK_FIREBASE
    /// </summary>
    public static class AnalyticsService
    {
        public static void LogLevelStart(int level, bool isBoss)
        {
#if BOTPACK_FIREBASE
            // Firebase.Analytics.FirebaseAnalytics.LogEvent("level_start", ...);
#else
            Debug.Log($"[Analytics] level_start | level={level}, boss={isBoss}");
#endif
        }

        public static void LogLevelWin(int level, int streak)
        {
#if BOTPACK_FIREBASE
            // Firebase.Analytics.FirebaseAnalytics.LogEvent("level_win", ...);
#else
            Debug.Log($"[Analytics] level_win | level={level}, streak={streak}");
#endif
        }

        public static void LogLevelFail(int level)
        {
#if BOTPACK_FIREBASE
            // Firebase.Analytics.FirebaseAnalytics.LogEvent("level_fail", ...);
#else
            Debug.Log($"[Analytics] level_fail | level={level}");
#endif
        }

        public static void LogAdEvent(string eventName, string placement)
        {
#if BOTPACK_FIREBASE
            // Firebase.Analytics.FirebaseAnalytics.LogEvent(eventName, "placement", placement);
#else
            Debug.Log($"[Analytics] {eventName} | placement={placement}");
#endif
        }
    }
}
