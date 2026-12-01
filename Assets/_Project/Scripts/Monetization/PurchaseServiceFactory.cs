using UnityEngine;
using WobbleBrawl.Core;

namespace WobbleBrawl.Monetization
{
    public static class PurchaseServiceFactory
    {
        public static IPurchaseService Create(ProductDef[] products, EconomyService economy)
        {
#if UNITY_EDITOR
            return new FakePurchaseService(economy);
#elif UNITY_ANDROID
            var key = Resources.Load<TextAsset>("GooglePlayBilling.local");
            return new GooglePlayPurchaseService(products, economy, key != null ? key.text.Trim() : null);
#else
            return new FakePurchaseService(null);
#endif
        }
    }
}
