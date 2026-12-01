using UnityEngine;

namespace WobbleBrawl.Monetization
{
    [CreateAssetMenu(menuName = "Wobble Brawl/Monetization/Product")]
    public sealed class ProductDef : ScriptableObject
    {
        [SerializeField] private string productId;
        [SerializeField] private string displayName;
        [SerializeField, Min(0)] private int coins;
        [SerializeField] private bool removesAds;

        public string ProductId => productId;
        public string DisplayName => displayName;
        public int Coins => coins;
        public bool RemovesAds => removesAds;
    }
}
