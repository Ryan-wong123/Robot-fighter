using System;

namespace WobbleBrawl.Monetization
{
    public interface IPurchaseService : IDisposable
    {
        event Action Changed;
        string Status { get; }
        string Price(ProductDef product);
        bool CanPurchase(ProductDef product);
        bool CanRestore { get; }
        void Open();
        void Purchase(ProductDef product);
        void Restore();
    }
}
