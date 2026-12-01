using System;
using WobbleBrawl.Core;

namespace WobbleBrawl.Monetization
{
    internal sealed class FakePurchaseService : IPurchaseService
    {
        private readonly EconomyService _economy;
        public event Action Changed;
        public string Status { get; private set; }
        public bool CanRestore => _economy != null;

        internal FakePurchaseService(EconomyService economy)
        {
            _economy = economy;
            Status = economy == null ? "The store is unavailable on this platform." : "Editor test store. No charges.";
        }

        public string Price(ProductDef product) => _economy != null ? "Test purchase" : "";
        public bool CanPurchase(ProductDef product) => _economy != null && (!product.RemovesAds || !_economy.HasRemovedAds);
        public void Open() { }

        public void Purchase(ProductDef product)
        {
            if (CanPurchase(product))
            {
                bool granted = _economy.TryGrantStorePurchase(Guid.NewGuid().ToString("N"), product.Coins, product.RemovesAds);
                Status = granted ? "Test purchase delivered." : "Could not save your purchase.";
                Changed?.Invoke();
            }
        }

        public void Restore()
        {
            if (CanRestore)
            {
                Status = _economy.HasRemovedAds ? "Remove Ads is active." : "No purchases to restore.";
                Changed?.Invoke();
            }
        }

        public void Dispose() => Changed = null;
    }
}
