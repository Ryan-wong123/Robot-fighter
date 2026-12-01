using System;

namespace WobbleBrawl.Monetization
{
    public sealed class FakeAdService : IAdService
    {
        private bool disposed;

        public bool IsReady(AdFormat format, string placement = null)
        {
            return !disposed && (format == AdFormat.Rewarded || format == AdFormat.Interstitial);
        }

        public bool TryLoad(AdFormat format) => IsReady(format);

        public bool TryShow(AdFormat format, string placement, Action<AdShowOutcome> completed, Action earnedReward = null)
        {
            if (!IsReady(format, placement))
                return false;

            if (format == AdFormat.Rewarded)
                earnedReward?.Invoke();

            completed?.Invoke(AdShowOutcome.Closed);
            return true;
        }

        public void Dispose()
        {
            disposed = true;
        }
    }
}
