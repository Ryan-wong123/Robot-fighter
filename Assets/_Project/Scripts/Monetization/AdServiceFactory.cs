using System;
using WobbleBrawl.Core;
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
        // Own one instance for the app session. The first allowed load starts the SDK.
        public static IAdService Create(LevelPlaySettings settings, ConsentService consent, EconomyService economy = null)
        {
            return new ConsentAdService(consent ?? throw new ArgumentNullException(nameof(consent)),
                () => CreatePlatformService(settings), economy ?? GameSettings.Economy);
        }

        public static IAdService CreateForGame(ConsentService consent, EconomyService economy)
        {
            LevelPlaySettings settings = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            var config = Resources.Load<TextAsset>("LevelPlayGameplay.local");
#if DEVELOPMENT_BUILD
            // The diagnostics build owns the SDK session while its local test config is present.
            if (Resources.Load<TextAsset>("LevelPlayTest.local") != null)
            {
                return Create(null, consent, economy);
            }
#endif
            if (config != null)
            {
                try
                {
                    settings = JsonUtility.FromJson<LevelPlaySettings>(config.text);
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning("The local gameplay LevelPlay configuration is invalid.");
                }
            }
#endif
            return Create(settings, consent, economy);
        }

        private static IAdService CreatePlatformService(LevelPlaySettings settings)
        {
#if UNITY_EDITOR
            return new FakeAdService();
#elif UNITY_ANDROID
            if (settings == null || !settings.IsComplete)
                return null;

            return new LevelPlayAdService(settings);
#else
            return null;
#endif
        }
    }
}
