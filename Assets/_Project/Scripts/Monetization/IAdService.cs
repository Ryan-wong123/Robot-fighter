using System;

namespace WobbleBrawl.Monetization
{
    public enum AdFormat { Rewarded, Interstitial }
    public enum AdShowOutcome { Closed, Failed }

    public interface IAdService : IDisposable
    {
        // Reward confirmation may arrive after the ad closes.
        event Action<string> RewardEarned;
        bool IsReady(AdFormat format, string placement = null);
        bool TryLoad(AdFormat format);
        bool TryShow(AdFormat format, string placement, Action<AdShowOutcome> completed);
    }
}
