using System;
using WobbleBrawl.Core;

namespace WobbleBrawl.Monetization
{
    internal sealed class ConsentAdService : IAdService
    {
        private readonly ConsentService _consent;
        private readonly Func<IAdService> _create;
        private IAdService _service;
        private bool _stopped;

        public event Action<string> RewardEarned;

        internal ConsentAdService(ConsentService consent, Func<IAdService> create)
        {
            _consent = consent;
            _create = create;
            _consent.Changed += OnConsentChanged;
        }

        public bool IsReady(AdFormat format, string placement = null) =>
            !_stopped && _consent.CanRequestAds && _service?.IsReady(format, placement) == true;

        public bool TryLoad(AdFormat format)
        {
            if (_stopped || !_consent.CanRequestAds)
            {
                return false;
            }

            if (_service == null)
            {
                _service = _create();
                if (_service == null)
                {
                    return false;
                }

                _service.RewardEarned += OnRewarded;
            }

            return _service.TryLoad(format);
        }

        public bool TryShow(AdFormat format, string placement, Action<AdShowOutcome> completed) =>
            !_stopped && _consent.CanRequestAds && _service?.TryShow(format, placement, completed) == true;

        private void OnRewarded(string placement) => RewardEarned?.Invoke(placement);

        private void OnConsentChanged()
        {
            if (!_consent.CanRequestAds && _service != null)
            {
                if (_service is LevelPlayAdService levelPlay)
                {
                    levelPlay.WithdrawConsent();
                }

                Dispose();
            }
        }

        public void Dispose()
        {
            _stopped = true;
            _consent.Changed -= OnConsentChanged;
            var service = _service;
            _service = null;
            if (service != null)
            {
                service.RewardEarned -= OnRewarded;
                service.Dispose();
            }

            RewardEarned = null;
        }
    }
}
