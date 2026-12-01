using NUnit.Framework;
using WobbleBrawl.Core;
using WobbleBrawl.Monetization;

public sealed class ConsentServiceTests
{
    [TestCase(AdPrivacyChoice.Unanswered)]
    [TestCase(AdPrivacyChoice.NoAds)]
    [TestCase((AdPrivacyChoice)100)]
    public void OnlyAdultOptInEnablesAdOperations(AdPrivacyChoice choice)
    {
        var consent = new ConsentService(choice, _ => true);
        using var ads = AdServiceFactory.Create(null, consent);

        Assert.That(consent.CanCollectAnalytics, Is.False);
        Assert.That(consent.AllowPersonalizedAds(false), Is.False);
        Assert.That(ads.IsReady(AdFormat.Rewarded), Is.False);
        Assert.That(ads.TryLoad(AdFormat.Rewarded), Is.False);
        Assert.That(ads.TryShow(AdFormat.Interstitial, null, null), Is.False);
    }

    [Test]
    public void RevocationStopsAnAlreadyCreatedFakeUntilNextSession()
    {
        AdPrivacyChoice stored = AdPrivacyChoice.Unanswered;
        var consent = new ConsentService(stored, value => { stored = value; return true; });
        using var ads = AdServiceFactory.Create(null, consent);

        Assert.That(consent.AllowPersonalizedAds(true), Is.True);
        Assert.That(stored, Is.EqualTo(AdPrivacyChoice.AdultOptIn));
        Assert.That(ads.TryLoad(AdFormat.Rewarded), Is.True);
        Assert.That(ads.IsReady(AdFormat.Rewarded), Is.True);

        Assert.That(consent.DeclineAds(), Is.True);
        Assert.That(stored, Is.EqualTo(AdPrivacyChoice.NoAds));
        Assert.That(ads.TryShow(AdFormat.Rewarded, null, null), Is.False);
        Assert.That(consent.AllowPersonalizedAds(true), Is.True);
        Assert.That(ads.TryLoad(AdFormat.Rewarded), Is.False);
    }

    [Test]
    public void WriteFailurePreventsOptInButStillAllowsSessionRevocation()
    {
        var firstRun = new ConsentService(AdPrivacyChoice.Unanswered, _ => false);
        Assert.That(firstRun.AllowPersonalizedAds(true), Is.False);
        Assert.That(firstRun.CanRequestAds, Is.False);

        var previouslyAllowed = new ConsentService(AdPrivacyChoice.AdultOptIn, _ => false);
        Assert.That(previouslyAllowed.DeclineAds(), Is.False);
        Assert.That(previouslyAllowed.CanRequestAds, Is.False);
    }
}
