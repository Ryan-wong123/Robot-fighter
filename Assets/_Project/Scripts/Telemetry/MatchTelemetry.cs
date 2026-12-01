using System;
using WobbleBrawl.Core;

namespace WobbleBrawl.Telemetry
{
    public sealed class MatchTelemetry : IDisposable
    {
        private readonly ConsentService _consent;
        private readonly IMatchTelemetrySink _sink;
        private MatchMode _mode;
        private string _arenaId;
        private bool _tracking;
        private bool _disposed;

        public MatchTelemetry(ConsentService consent, IMatchTelemetrySink sink)
        {
            _consent = consent;
            _sink = sink;
            _consent.Changed += OnConsentChanged;
            OnConsentChanged();
        }

        public void Start(MatchMode mode, string arenaId)
        {
            _tracking = !_disposed && _consent.CanCollectAnalytics && !string.IsNullOrEmpty(arenaId) &&
                _sink.TryRecord("wb_match_started", mode, arenaId, null);
            _mode = mode;
            _arenaId = _tracking ? arenaId : null;
        }

        public void Complete(string outcome)
        {
            if (!_tracking)
            {
                return;
            }

            _tracking = false;
            _sink.TryRecord("wb_match_completed", _mode, _arenaId, outcome);
            _arenaId = null;
        }

        private void OnConsentChanged()
        {
            if (!_consent.CanCollectAnalytics)
            {
                _tracking = false;
                _arenaId = null;
            }

            _sink.SetCollectionAllowed(_consent.CanCollectAnalytics);
        }

        public void Dispose()
        {
            _disposed = true;
            _tracking = false;
            _arenaId = null;
            _consent.Changed -= OnConsentChanged;
            _sink.Dispose();
        }
    }
}
