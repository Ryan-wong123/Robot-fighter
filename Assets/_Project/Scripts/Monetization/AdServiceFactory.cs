using System;
using WobbleBrawl.Core;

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
        // Own one instance for the app session. The first allowed load starts the SDK.
        public static IAdService Create(LevelPlaySettings settings, ConsentService consent, EconomyService economy = null)
        {
            return new ConsentAdService(consent ?? throw new ArgumentNullException(nameof(consent)),
                () => CreatePlatformService(settings), economy ?? GameSettings.Economy);
        }

        private static IAdService CreatePlatformService(LevelPlaySettings settings)
        {
#if UNITY_EDITOR
            return new FakeAdService();
#elif UNITY_ANDROID
            if (settings == null || !settings.IsComplete)
                return null;

            var service = new LevelPlayAdService(settings);
            service.Initialize(gdprConsent: true, ccpaOptOut: true);
            return service;
#else
            return null;
#endif
        }
    }
}
