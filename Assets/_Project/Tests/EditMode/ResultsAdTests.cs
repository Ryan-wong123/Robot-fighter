using System;
using System.IO;
using NUnit.Framework;
using WobbleBrawl.Core;
using WobbleBrawl.Monetization;

public sealed class ResultsAdTests
{
    private string directory;
    private SaveService saves;
    private EconomyService wallet;
    private ConsentService consent;
    private TestAds ads;
    private ResultsAdSession results;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "WobbleResultsAds-" + Guid.NewGuid().ToString("N"));
        saves = new SaveService(Path.Combine(directory, "save.json"));
        wallet = new EconomyService(saves, saves.Load());
        consent = new ConsentService(AdPrivacyChoice.AdultOptIn, _ => true);
        ads = new TestAds();
        results = new ResultsAdSession(ads, consent, wallet);
    }

    [TearDown]
    public void TearDown()
    {
        results.Dispose();
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    [Test]
    public void LateRewardAfterLeavingResultsCreditsOriginalBonusExactlyOnce()
    {
        results.Enter(30, 0, 1000);
        results.Tick(0, 1000);
        Assert.That(results.CanClaim, Is.True);
        Assert.That(wallet.Balance, Is.Zero);

        results.Claim();
        Assert.That(results.IsPresenting, Is.True);
        var originalReward = ads.Reward;
        ads.Close(AdShowOutcome.Closed);

        Assert.That(wallet.Balance, Is.Zero);
        results.Leave();
        results.Enter(10, 10, 1010);
        results.Tick(10, 1010);
        results.Claim();
        originalReward();
        originalReward();
        Assert.That(wallet.Balance, Is.EqualTo(30));
        ads.Reward();
        Assert.That(wallet.Balance, Is.EqualTo(40));
    }

    [Test]
    public void InterstitialRequiresThreeResultsAndPersistsCooldown()
    {
        for (int index = 0; index < 3; index++)
        {
            results.Enter(30, 0, 1000);
            results.Tick(2.75, 1002);
            Assert.That(ads.InterstitialShows, Is.Zero);
            results.Tick(3, 1003);
            if (index < 2)
            {
                results.Leave();
            }
        }
        Assert.That(ads.InterstitialShows, Is.EqualTo(1));
        ads.Close(AdShowOutcome.Closed);

        var loadedWallet = new EconomyService(saves, saves.Load());
        Assert.That(loadedWallet.LastInterstitialAttemptUtc, Is.EqualTo(1003));
        Assert.That(loadedWallet.AdResultsSinceInterstitial, Is.Zero);
        using var reloaded = new ResultsAdSession(ads, consent, loadedWallet);
        for (int index = 0; index < 3; index++)
        {
            reloaded.Enter(30, 0, 1050);
            reloaded.Tick(4, 1054);
            reloaded.Leave();
        }
        Assert.That(ads.InterstitialShows, Is.EqualTo(1));
        reloaded.Enter(30, 0, 1120);
        reloaded.Tick(3, 1123);
        Assert.That(ads.InterstitialShows, Is.EqualTo(2));
    }

    [Test]
    public void DecliningAdsPreventsLoadAndLeavingResultsPreventsDelayedShow()
    {
        consent.DeclineAds();
        results.Enter(30, 0, 1000);
        results.Tick(10, 1010);
        Assert.That(ads.Loads, Is.Zero);

        consent.AllowPersonalizedAds(true);
        wallet.TryRecordAdResult(3);
        wallet.TryRecordAdResult(3);
        results.Enter(30, 0, 1000);
        results.Tick(0, 1000);
        results.Leave();
        results.Tick(10, 1010);
        Assert.That(ads.InterstitialShows, Is.Zero);
        Assert.That(results.IsPresenting, Is.False);
    }

    [Test]
    public void RemoveAdsStillAllowsRewardedAds()
    {
        wallet.TryGrantStorePurchase("remove-ads", 0, true);
        for (int index = 0; index < 4; index++)
        {
            results.Enter(30, 0, 1000);
            results.Tick(3, 1003);
        }

        Assert.That(ads.InterstitialShows, Is.Zero);
        Assert.That(results.CanClaim, Is.True);
        results.Claim();
        ads.Reward();
        Assert.That(wallet.Balance, Is.EqualTo(30));
    }

    [Test]
    public void NoReadyAdDoesNotBlockNavigationOrAwardCoins()
    {
        ads.Ready = false;
        wallet.TryRecordAdResult(3);
        wallet.TryRecordAdResult(3);
        results.Enter(30, 0, 1000);
        results.Tick(4, 1004);
        results.Claim();
        Assert.That(ads.InterstitialShows, Is.Zero);
        Assert.That(results.IsPresenting, Is.False);
        Assert.That(wallet.Balance, Is.Zero);

        ads.Ready = true;
        results.Tick(8, 1008);
        Assert.That(ads.InterstitialShows, Is.Zero, "Do not show unexpectedly later on the same Results screen.");
    }

    private sealed class TestAds : IAdService
    {
        public int Loads;
        public int InterstitialShows;
        public bool Ready = true;
        public Action Reward;
        public Action<AdShowOutcome> Close;

        public bool IsReady(AdFormat format, string placement = null) => Ready;

        public bool TryLoad(AdFormat format)
        {
            Loads++;
            return true;
        }

        public bool TryShow(AdFormat format, string placement, Action<AdShowOutcome> completed, Action earnedReward = null)
        {
            Close = completed;
            Reward = earnedReward;
            if (format == AdFormat.Interstitial)
            {
                InterstitialShows++;
            }
            return true;
        }

        public void Dispose() { }
    }
}
