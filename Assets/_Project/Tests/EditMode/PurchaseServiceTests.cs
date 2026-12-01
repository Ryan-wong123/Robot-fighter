using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WobbleBrawl.Core;
using WobbleBrawl.Monetization;

public sealed class PurchaseServiceTests
{
    private string directory;
    private string path;
    private SaveService saves;
    private SaveData data;
    private EconomyService economy;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "WobblePurchases-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        path = Path.Combine(directory, "save.json");
        saves = new SaveService(path);
        data = saves.Load();
        economy = new EconomyService(saves, data);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(directory, true);

    [Test]
    public void RedeliveredCoinPurchaseCreditsExactlyOnceAcrossRestarts()
    {
        Assert.That(economy.TryGrantStorePurchase("test-token", 100, false), Is.True);
        var reloaded = saves.Load();
        var restoredEconomy = new EconomyService(saves, reloaded);

        Assert.That(restoredEconomy.TryGrantStorePurchase("test-token", 100, false), Is.True);
        Assert.That(restoredEconomy.Balance, Is.EqualTo(100));
    }

    [Test]
    public void RemoveAdsBlocksInterstitialsAndKeepsRewardedAdsOptional()
    {
        var consent = new ConsentService(AdPrivacyChoice.AdultOptIn, _ => true);
        using var ads = AdServiceFactory.Create(null, consent, economy);
        Assert.That(ads.TryLoad(AdFormat.Interstitial), Is.True);
        Assert.That(economy.TryGrantStorePurchase("test-entitlement", 0, true), Is.True);

        Assert.That(saves.Load().HasRemovedAds, Is.True);
        Assert.That(ads.IsReady(AdFormat.Interstitial), Is.False);
        Assert.That(ads.TryLoad(AdFormat.Interstitial), Is.False);
        Assert.That(ads.TryShow(AdFormat.Interstitial, null, null), Is.False);
        Assert.That(ads.TryLoad(AdFormat.Rewarded), Is.True);
    }

    [Test]
    public void SaveFailureRollsBackGrantAndDeliveryRecord()
    {
        File.WriteAllText(path, "{\"Version\":99}");
        saves.Load();

        Assert.That(economy.TryGrantStorePurchase("retryable-coin", 100, false), Is.False);
        Assert.That(economy.TryGrantStorePurchase("retryable-entitlement", 0, true), Is.False);
        Assert.That(economy.Balance, Is.Zero);
        Assert.That(economy.HasRemovedAds, Is.False);
        Assert.That(data.DeliveredPurchaseIds, Is.Empty);
    }

    [Test]
    public void EditorStoreLoadsBothProductsAndPurchasesWithoutBilling()
    {
        var products = Resources.LoadAll<ProductDef>("StoreProducts");
        var coins = Array.Find(products, product => product.ProductId == "coins_100");
        var noAds = Array.Find(products, product => product.ProductId == "remove_ads");
        Assert.That(coins, Is.Not.Null);
        Assert.That(noAds, Is.Not.Null);
        using var store = PurchaseServiceFactory.Create(products, economy);

        store.Open();
        store.Purchase(coins);
        store.Purchase(noAds);
        store.Restore();

        Assert.That(economy.Balance, Is.EqualTo(100));
        Assert.That(economy.HasRemovedAds, Is.True);
        Assert.That(store.CanPurchase(noAds), Is.False);
        Assert.That(store.Status, Is.EqualTo("Remove Ads is active."));
    }
}
