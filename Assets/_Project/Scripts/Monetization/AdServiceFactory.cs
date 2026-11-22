using System;
using UnityEngine;

namespace WobbleBrawl.Monetization
{
    [Serializable]
    public sealed class LevelPlaySettings
    {
        public string appKey;
        public string rewardedAdUnitId;
        public string interstitialAdUnitId;

        internal bool IsComplete =>
            !string.IsNullOrWhiteSpace(appKey) &&
            !string.IsNullOrWhiteSpace(rewardedAdUnitId) &&
            !string.IsNullOrWhiteSpace(interstitialAdUnitId);
    }

    public static class AdServiceFactory
    {
        // Call once per app session, after the caller resolves age eligibility and privacy.
        // A null result means ads are disabled or unavailable on this platform.
        public static IAdService Create(
            LevelPlaySettings settings, bool adsAllowed, bool gdprConsent, bool ccpaOptOut)
        {
            if (!adsAllowed)
                return null;

#if UNITY_EDITOR
            return new FakeAdService();
#elif UNITY_ANDROID
            if (settings == null || !settings.IsComplete)
                return null;

            var service = new LevelPlayAdService(settings);
            service.Initialize(gdprConsent, ccpaOptOut);
            return service;
#else
            return null;
#endif
        }
    }
}
