using System;
using UnityEngine;
using UnityEngine.UI;
using WobbleBrawl.Core;
using WobbleBrawl.Monetization;

namespace WobbleBrawl.UI
{
    public sealed partial class AppFlowView
    {
        private bool shopOpen;
        private RectTransform shopPanel;
        private Button shopEntry;
        private Button restorePurchases;
        private Button shopBack;
        private Text shopStatus;
        private Text shopBalance;
        private ProductDef[] shopProducts;
        private Button[] purchaseButtons;
        private Text[] purchaseCaptions;
        private IPurchaseService purchases;

        private void BuildShop()
        {
            shopProducts = Resources.LoadAll<ProductDef>("StoreProducts");
            Array.Sort(shopProducts, (first, second) =>
                string.CompareOrdinal(first.ProductId, second.ProductId));
            purchases = PurchaseServiceFactory.Create(shopProducts, GameSettings.Economy);
            purchases.Changed += RenderShop;

            shopEntry = CreateButton("Shop Settings Action", -165f, Cream, out var entryCaption);
            shopEntry.transform.SetParent(settingsPanel.transform, false);
            var rect = (RectTransform)shopEntry.transform;
            Place(rect, 210f, 48f, -165f);
            rect.anchoredPosition += Vector2.left * 405f;
            entryCaption.text = "Shop";
            shopEntry.onClick.AddListener(() =>
            {
                shopOpen = true;
                purchases.Open();
                Render();
            });

            shopPanel = (RectTransform)Child(panel.transform, "Shop Screen", typeof(RectTransform)).transform;
            Stretch(shopPanel, Vector2.zero, Vector2.one);
            Label(shopPanel, "Shop Title", 52, 245f).text = "Shop";
            shopBalance = Label(shopPanel, "Balance", 26, 187f);
            shopStatus = Label(shopPanel, "Store Status", 23, -128f);
            Place(shopStatus.rectTransform, 790f, 65f, -128f);

            purchaseButtons = new Button[shopProducts.Length];
            purchaseCaptions = new Text[shopProducts.Length];
            for (int index = 0; index < shopProducts.Length; index++)
            {
                var product = shopProducts[index];
                purchaseButtons[index] = MakeShopButton(product.ProductId, 105f - index * 66f,
                    () => purchases.Purchase(product), out purchaseCaptions[index]);
            }

            restorePurchases = MakeShopButton("Restore Purchases", -200f, purchases.Restore, out var restoreCaption);
            restoreCaption.text = "Restore Purchases";
            shopBack = MakeShopButton("Back to Settings", -270f, CloseShop, out var backCaption);
            backCaption.text = "Back";
            shopPanel.gameObject.SetActive(false);
        }

        private Button MakeShopButton(string label, float y, Action onClick, out Text caption)
        {
            var button = CreateButton(label, y, Cream, out caption);
            button.transform.SetParent(shopPanel, false);
            Place((RectTransform)button.transform, 520f, 58f, y);
            button.onClick.AddListener(() => onClick());
            return button;
        }

        private void RenderShop()
        {
            shopBalance.text = $"Coins: {GameSettings.Economy.Balance}";
            shopStatus.text = purchases.Status;
            for (int index = 0; index < shopProducts.Length; index++)
            {
                var product = shopProducts[index];
                string price = purchases.Price(product);
                string detail = product.RemovesAds && GameSettings.Economy.HasRemovedAds
                    ? "Owned"
                    : string.IsNullOrEmpty(price) ? "Unavailable" : price;
                purchaseCaptions[index].text = $"{product.DisplayName} · {detail}";
                purchaseButtons[index].interactable = purchases.CanPurchase(product);
            }

            restorePurchases.interactable = purchases.CanRestore;
        }

        private void CloseShop()
        {
            shopOpen = false;
            Render();
        }

        private void OnDestroy()
        {
            if (purchases != null)
            {
                purchases.Changed -= RenderShop;
                purchases.Dispose();
            }
        }
    }
}
