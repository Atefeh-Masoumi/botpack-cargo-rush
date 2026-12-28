using System;
using System.Collections;
using BotPack.Core;
using UnityEngine;

namespace BotPack.Monetization
{
    /// <summary>
    /// International Google Play monetization layer (Google AdMob + UMP Consent ready).
    /// Out of the box runs a clean Mock Ad simulator so you can test all ad economy rules immediately.
    /// After importing Google Mobile Ads Unity Plugin, add scripting define symbol: BOTPACK_ADMOB
    /// </summary>
    public class AdService : MonoBehaviour
    {
        public static AdService Instance { get; private set; }

        [Header("Google AdMob Unit IDs (Replace with real IDs ONLY before release!)")]
        public string AndroidRewardedUnitId = "ca-app-pub-3940256099942544/5224354917"; // Official Test ID
        public string AndroidInterstitialUnitId = "ca-app-pub-3940256099942544/1033173712"; // Official Test ID

        [Header("GDD Economy Guardrails (overrideable via Firebase Remote Config)")]
        public int InterstitialGraceMaxLevel = 7;
        public int InterstitialCooldownSeconds = 50;
        public int InterstitialDailyCap = 5;

        public Action<string, string, float, Action> OnMockAdRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            InitializeAds();
        }

        private void InitializeAds()
        {
#if BOTPACK_ADMOB
            // 1. Run Google UMP GDPR consent check first (required for EEA/UK users)
            // 2. MobileAds.Initialize(initStatus => { LoadRewarded(); LoadInterstitial(); });
            Debug.Log("[AdService] BOTPACK_ADMOB enabled — wire MobileAds SDK calls here.");
#else
            Debug.Log("[AdService] Running in Mock Ad Mode (zero SDK errors).");
#endif
        }

        public void ShowRewarded(string placement, string title, Action onRewardEarned)
        {
            AnalyticsService.LogAdEvent("rv_show", placement);

#if BOTPACK_ADMOB
            // Replace with your loaded RewardedAd.Show callback:
            // rewardedAd.Show(reward => { SaveService.Data.rvViews++; SaveService.Save(); onRewardEarned?.Invoke(); });
            onRewardEarned?.Invoke();
#else
            if (OnMockAdRequested != null)
            {
                OnMockAdRequested.Invoke("REWARDED VIDEO", $"{title}\n({placement})", 1.5f, () =>
                {
                    SaveService.Data.rvViews += 1;
                    SaveService.Save();
                    AnalyticsService.LogAdEvent("rv_complete", placement);
                    onRewardEarned?.Invoke();
                });
            }
            else
            {
                StartCoroutine(AutoComplete(1f, onRewardEarned));
            }
#endif
        }

        public void TryShowInterstitial(string placement, Action onFinished)
        {
            var data = SaveService.Data;
            long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool gracePassed = data.level > InterstitialGraceMaxLevel;
            bool cooldownOk = (nowSec - data.lastInterstitialUnixSec) >= InterstitialCooldownSeconds;
            bool capOk = data.interstitialToday < InterstitialDailyCap;

            if (data.noAds || !gracePassed || !cooldownOk || !capOk)
            {
                Debug.Log($"[AdService] Interstitial skipped | noAds={data.noAds}, lvl={data.level}, cdOk={cooldownOk}, cap={data.interstitialToday}/{InterstitialDailyCap}");
                onFinished?.Invoke();
                return;
            }

            AnalyticsService.LogAdEvent("interstitial_show", placement);

#if BOTPACK_ADMOB
            // Replace with loaded InterstitialAd.Show() and invoke onFinished on close
            data.interstitialViews++;
            data.interstitialToday++;
            data.lastInterstitialUnixSec = nowSec;
            SaveService.Save();
            onFinished?.Invoke();
#else
            if (OnMockAdRequested != null)
            {
                OnMockAdRequested.Invoke("INTERSTITIAL AD", $"Break Transition\n({placement})", 1.0f, () =>
                {
                    data.interstitialViews++;
                    data.interstitialToday++;
                    data.lastInterstitialUnixSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    SaveService.Save();
                    onFinished?.Invoke();
                });
            }
            else
            {
                onFinished?.Invoke();
            }
#endif
        }

        private IEnumerator AutoComplete(float sec, Action cb)
        {
            yield return new WaitForSecondsRealtime(sec);
            cb?.Invoke();
        }
    }
}
