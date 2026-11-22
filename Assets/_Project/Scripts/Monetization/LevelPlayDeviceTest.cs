#if UNITY_ANDROID && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using UnityEngine;

namespace WobbleBrawl.Monetization
{
    internal static class LevelPlayDeviceTest
    {
        private const string ConfigName = "LevelPlayTest.local";
        private static LevelPlayAdService service;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            var config = Resources.Load<TextAsset>(ConfigName);
            if (config == null)
                return;

            LevelPlaySettings settings;
            try
            {
                settings = JsonUtility.FromJson<LevelPlaySettings>(config.text);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("LevelPlay device test config is invalid JSON.");
                return;
            }

            if (settings == null || !settings.IsComplete)
            {
                Debug.LogWarning("LevelPlay device test config is missing one or more IDs.");
                return;
            }

            service = new LevelPlayAdService(settings);
            Application.quitting += service.Dispose;
            service.Initialize(gdprConsent: false, ccpaOptOut: true, testSuite: true);
        }
    }
}
#endif
