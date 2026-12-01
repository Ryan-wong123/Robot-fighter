using System;
using System.Collections.Generic;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace WobbleBrawl.Monetization
{
    internal sealed class LevelPlayAdService : IAdService
    {
        private readonly LevelPlaySettings settings;
        private readonly HashSet<string> rewardedAuctions = new HashSet<string>();
        private LevelPlayRewardedAd rewarded;
        private LevelPlayInterstitialAd interstitial;
        private Action<AdShowOutcome> showCompleted;
        private bool initializing;
        private bool showing;
        private bool rewardedLoading;
        private bool interstitialLoading;
        private bool disposed;
        private bool launchTestSuite;

        public event Action<string> RewardEarned;

        internal LevelPlayAdService(LevelPlaySettings settings)
        {
            this.settings = settings;
        }

        internal void Initialize(bool gdprConsent, bool ccpaOptOut, bool testSuite = false)
        {
            if (disposed || initializing || rewarded != null)
                return;

            initializing = true;
            launchTestSuite = testSuite;
            LevelPlay.OnInitSuccess += OnInitialized;
            LevelPlay.OnInitFailed += OnInitializationFailed;
            LevelPlayPrivacySettings.SetGDPRConsent(gdprConsent);
            LevelPlayPrivacySettings.SetCCPA(ccpaOptOut);
            if (testSuite)
                LevelPlay.SetMetaData("is_test_suite", "enable");

            LevelPlay.Init(settings.appKey.Trim());
        }

        public bool IsReady(AdFormat format, string placement = null)
        {
            if (disposed || showing || launchTestSuite)
                return false;

            return format switch
            {
                AdFormat.Rewarded => rewarded != null && rewarded.IsAdReady() &&
                    (string.IsNullOrEmpty(placement) || !LevelPlayRewardedAd.IsPlacementCapped(placement)),
                AdFormat.Interstitial => interstitial != null && interstitial.IsAdReady() &&
                    (string.IsNullOrEmpty(placement) || !LevelPlayInterstitialAd.IsPlacementCapped(placement)),
                _ => false
            };
        }

        public bool TryLoad(AdFormat format)
        {
            if (disposed || showing || launchTestSuite || IsReady(format))
                return false;

            switch (format)
            {
                case AdFormat.Rewarded when rewarded != null && !rewardedLoading:
                    rewardedLoading = true;
                    rewarded.LoadAd();
                    return true;
                case AdFormat.Interstitial when interstitial != null && !interstitialLoading:
                    interstitialLoading = true;
                    interstitial.LoadAd();
                    return true;
                default:
                    return false;
            }
        }

        public bool TryShow(AdFormat format, string placement, Action<AdShowOutcome> completed)
        {
            if (!IsReady(format, placement))
                return false;

            showing = true;
            showCompleted = completed;
            if (format == AdFormat.Rewarded)
                rewarded.ShowAd(placement);
            else
                interstitial.ShowAd(placement);

            return true;
        }

        private void OnInitialized(LevelPlayConfiguration configuration)
        {
            DetachInitializationHandlers();
            if (launchTestSuite)
            {
                LevelPlay.LaunchTestSuite();
                return;
            }

            rewarded = new LevelPlayRewardedAd(settings.rewardedAdUnitId.Trim());
            rewarded.OnAdLoaded += _ => rewardedLoading = false;
            rewarded.OnAdLoadFailed += _ => rewardedLoading = false;
            rewarded.OnAdClosed += _ => FinishShow(AdShowOutcome.Closed);
            rewarded.OnAdDisplayFailed += (_, _) => FinishShow(AdShowOutcome.Failed);
            rewarded.OnAdRewarded += OnRewarded;

            interstitial = new LevelPlayInterstitialAd(settings.interstitialAdUnitId.Trim());
            interstitial.OnAdLoaded += _ => interstitialLoading = false;
            interstitial.OnAdLoadFailed += _ => interstitialLoading = false;
            interstitial.OnAdClosed += _ => FinishShow(AdShowOutcome.Closed);
            interstitial.OnAdDisplayFailed += (_, _) => FinishShow(AdShowOutcome.Failed);
        }

        private void OnInitializationFailed(LevelPlayInitError error)
        {
            DetachInitializationHandlers();
            Debug.LogWarning("LevelPlay initialization failed. Check the Android app configuration and connection.");
        }

        private void OnRewarded(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            // Use the auction ID so a late reward is independent of the current fullscreen ad.
            if (!disposed && !string.IsNullOrEmpty(info.AuctionId) && rewardedAuctions.Add(info.AuctionId))
                RewardEarned?.Invoke(info.PlacementName);
        }

        private void FinishShow(AdShowOutcome outcome)
        {
            if (!showing)
                return;

            showing = false;
            var callback = showCompleted;
            showCompleted = null;
            callback?.Invoke(outcome);
        }

        private void DetachInitializationHandlers()
        {
            initializing = false;
            LevelPlay.OnInitSuccess -= OnInitialized;
            LevelPlay.OnInitFailed -= OnInitializationFailed;
        }

        internal void WithdrawConsent()
        {
            LevelPlayPrivacySettings.SetGDPRConsent(false);
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            DetachInitializationHandlers();
            rewarded?.Dispose();
            interstitial?.Dispose();
            RewardEarned = null;
            FinishShow(AdShowOutcome.Failed);
        }
    }
}
