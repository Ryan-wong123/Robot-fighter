using System.Collections.Generic;
using NUnit.Framework;
using WobbleBrawl.Monetization;
using WobbleBrawl.Core;

public sealed class AdServiceTests
{
    [Test]
    public void EditorUsesFakeOnlyWhenAdsAreAllowed()
    {
        var consent = new ConsentService(AdPrivacyChoice.Unanswered, _ => true);
        using var service = AdServiceFactory.Create(null, consent);
        Assert.That(service.TryLoad(AdFormat.Rewarded), Is.False);
        Assert.That(consent.AllowPersonalizedAds(true), Is.True);
        Assert.That(service.TryLoad(AdFormat.Rewarded), Is.True);
    }

    [Test]
    public void RewardedAdReportsOneRewardAndASeparateClose()
    {
        using var service = new FakeAdService();
        var events = new List<string>();
        service.RewardEarned += events.Add;

        Assert.That(service.TryLoad(AdFormat.Rewarded), Is.True);
        Assert.That(service.TryShow(AdFormat.Rewarded, "double-coins", outcome => events.Add(outcome.ToString())), Is.True);
        Assert.That(events, Is.EqualTo(new[] { "double-coins", "Closed" }));
    }

    [Test]
    public void InterstitialClosesWithoutRewardAndDisposedServiceRejectsRequests()
    {
        using var service = new FakeAdService();
        service.RewardEarned += _ => Assert.Fail("Interstitial unexpectedly rewarded.");
        AdShowOutcome? outcome = null;

        Assert.That(service.TryShow(AdFormat.Interstitial, null, result => outcome = result), Is.True);
        Assert.That(outcome, Is.EqualTo(AdShowOutcome.Closed));

        service.Dispose();
        Assert.That(service.IsReady(AdFormat.Rewarded), Is.False);
        Assert.That(service.TryLoad(AdFormat.Interstitial), Is.False);
        Assert.That(service.TryShow(AdFormat.Rewarded, null, _ => Assert.Fail("Disposed service unexpectedly completed a show.")), Is.False);
    }
}
