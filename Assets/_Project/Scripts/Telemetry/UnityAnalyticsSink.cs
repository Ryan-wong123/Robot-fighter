using System;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;
using WobbleBrawl.Core;

namespace WobbleBrawl.Telemetry
{
    public sealed class UnityAnalyticsSink : IMatchTelemetrySink
    {
        private bool _allowed;
        private bool _ready;
        private bool _initializing;
        private bool _disposed;

        public void SetCollectionAllowed(bool allowed)
        {
            if (_disposed)
            {
                return;
            }

            _allowed = allowed && !string.IsNullOrEmpty(Application.cloudProjectId);
            ApplySdkConsent(_allowed);
            if (_allowed && !_ready && !_initializing)
            {
                Initialize();
            }
        }

        private async void Initialize()
        {
            _initializing = true;
            try
            {
                await UnityServices.InitializeAsync();
                _ready = !_disposed;
            }
            catch (Exception)
            {
                if (!_disposed)
                {
                    Debug.LogWarning("Unity Analytics could not initialize. Check Unity Cloud project setup.");
                }
            }
            finally
            {
                _initializing = false;
            }
        }

        public bool TryRecord(string eventName, MatchMode mode, string arenaId, string outcome)
        {
            if (!_ready || !_allowed)
            {
                return false;
            }

            var data = new CustomEvent(eventName)
            {
                { "matchMode", ModeId(mode) },
                { "arenaId", arenaId }
            };
            if (outcome != null)
            {
                data.Add("matchOutcome", outcome);
            }

            try
            {
                AnalyticsService.Instance.RecordEvent(data);
                return true;
            }
            catch (Exception)
            {
                // An Analytics SDK error must never stop a match.
                return false;
            }
        }

        private static string ModeId(MatchMode mode) => mode switch
        {
            MatchMode.Arcade => "arcade",
            MatchMode.Versus => "versus",
            _ => "quick_fight"
        };

        private static void ApplySdkConsent(bool allowed)
        {
            var state = EndUserConsent.GetConsentState();
            var intent = allowed ? ConsentStatus.Granted : ConsentStatus.Denied;
            if (state.AnalyticsIntent != intent)
            {
                state.AnalyticsIntent = intent;
                EndUserConsent.SetConsentState(state);
            }
        }

        public void Dispose()
        {
            _allowed = false;
            _disposed = true;
        }
    }
}
