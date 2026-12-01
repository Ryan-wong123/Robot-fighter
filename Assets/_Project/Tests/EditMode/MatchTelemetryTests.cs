using System.Collections.Generic;
using NUnit.Framework;
using WobbleBrawl.Core;
using WobbleBrawl.Telemetry;

public sealed class MatchTelemetryTests
{
    [Test]
    public void MatchEventsRequireSeparateAdultOptIn()
    {
        var consent = new ConsentService(AdPrivacyChoice.AdultOptIn, _ => true, saveAnalytics: _ => true);
        var sink = new FakeSink();
        using var telemetry = new MatchTelemetry(consent, sink);

        Assert.That(consent.SetAnalyticsAllowed(true, isAdult: false), Is.False);
        telemetry.Start(MatchMode.QuickFight, "KitchenCounter");
        telemetry.Complete("win");
        Assert.That(sink.Events, Is.Empty);

        Assert.That(consent.SetAnalyticsAllowed(true, isAdult: true), Is.True);
        telemetry.Start(MatchMode.Arcade, "ToyChestShowdown");
        telemetry.Complete("draw");
        telemetry.Complete("draw");
        Assert.That(sink.Events, Is.EqualTo(new[]
        {
            "wb_match_started:Arcade:ToyChestShowdown:",
            "wb_match_completed:Arcade:ToyChestShowdown:draw"
        }));
    }

    [Test]
    public void WithdrawalStopsCollectionEvenIfSaveFails()
    {
        var consent = new ConsentService(AdPrivacyChoice.NoAds, _ => true, true, _ => false);
        var sink = new FakeSink();
        using var telemetry = new MatchTelemetry(consent, sink);
        telemetry.Start(MatchMode.QuickFight, "BathtubBrawl");

        Assert.That(consent.SetAnalyticsAllowed(false, isAdult: false), Is.False);
        Assert.That(sink.Allowed, Is.False);
        telemetry.Complete("loss");
        Assert.That(sink.Events, Has.Count.EqualTo(1));
    }

    [Test]
    public void EventsMissedDuringInitializationAreNotSentLater()
    {
        var consent = new ConsentService(AdPrivacyChoice.NoAds, _ => true, true, _ => true);
        var sink = new FakeSink { IsReady = false };
        using var telemetry = new MatchTelemetry(consent, sink);
        telemetry.Start(MatchMode.QuickFight, "BathtubBrawl");

        sink.IsReady = true;
        telemetry.Complete("win");
        Assert.That(sink.Events, Is.Empty);
    }

    private sealed class FakeSink : IMatchTelemetrySink
    {
        public List<string> Events { get; } = new List<string>();
        public bool Allowed { get; private set; }
        public bool IsReady { get; set; } = true;

        public void SetCollectionAllowed(bool allowed) => Allowed = allowed;

        public bool TryRecord(string eventName, MatchMode mode, string arenaId, string outcome)
        {
            if (!Allowed || !IsReady)
            {
                return false;
            }

            Events.Add($"{eventName}:{mode}:{arenaId}:{outcome}");
            return true;
        }

        public void Dispose() { }
    }
}
