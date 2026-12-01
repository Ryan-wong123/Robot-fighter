using System;
using WobbleBrawl.Core;

namespace WobbleBrawl.Telemetry
{
    public interface IMatchTelemetrySink : IDisposable
    {
        void SetCollectionAllowed(bool allowed);
        bool TryRecord(string eventName, MatchMode mode, string arenaId, string outcome);
    }
}
