#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;
using WobbleBrawl.Core;

namespace WobbleBrawl.Monetization
{
    internal sealed class GooglePlayPurchaseService : IPurchaseService
    {
        private readonly ProductDef[] _products;
        private readonly EconomyService _economy;
        private readonly CrossPlatformValidator _validator;
        private readonly StoreController _store;
        private bool _disposed;
        private bool _ready;
        private bool _busy;
        private int _pendingConfirmations;
        public event Action Changed;
        public string Status { get; private set; } = "Connecting to Google Play…";
        public bool CanRestore => !_disposed && _ready && !_busy && _pendingConfirmations == 0;

        internal GooglePlayPurchaseService(ProductDef[] products, EconomyService economy, string key)
        {
            _products = products;
            _economy = economy;
            try
            {
                if (!string.IsNullOrEmpty(key))
                {
                    _validator = new CrossPlatformValidator(Convert.FromBase64String(key), Application.identifier);
                }
            }
            catch (Exception error) when (error is FormatException || error is IAPSecurityException)
            {
                Status = "Google Play receipt validation is unavailable.";
            }

            if (_validator == null)
            {
                Status = "Google Play receipt validation is unavailable.";
                return;
            }

            _store = UnityIAPServices.StoreController();
            _store.ProcessPendingOrdersOnPurchasesFetched(false);
            _store.OnProductsFetched += OnProductsFetched;
            _store.OnProductsFetchFailed += OnProductsFetchFailed;
            _store.OnPurchasesFetched += OnPurchasesFetched;
            _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            _store.OnPurchasePending += OnPurchasePending;
            _store.OnPurchaseFailed += OnPurchaseFailed;
            _store.OnPurchaseDeferred += OnPurchaseDeferred;
            _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _store.OnStoreDisconnected += OnStoreDisconnected;
        }

        public async void Open()
        {
            if (_disposed || _ready || _busy || _store == null)
            {
                return;
            }

            _busy = true;
            SetStatus("Connecting to Google Play…");
            try
            {
                await _store.Connect();
                if (_disposed || !_busy)
                {
                    return;
                }

                var definitions = new List<ProductDefinition>(_products.Length);
                foreach (var product in _products)
                {
                    definitions.Add(new ProductDefinition(product.ProductId,
                        product.RemovesAds ? ProductType.NonConsumable : ProductType.Consumable));
                }
                _store.FetchProductsWithNoRetries(definitions);
            }
            catch (Exception)
            {
                if (!_disposed)
                {
                    Fail("Could not connect to Google Play. Reopen the shop to retry.");
                }
            }
        }

        public string Price(ProductDef product)
        {
            var item = _store?.GetProductById(product.ProductId);
            return item?.availableToPurchase == true ? item.metadata.localizedPriceString : "";
        }

        public bool CanPurchase(ProductDef product) =>
            CanRestore && (!product.RemovesAds || !_economy.HasRemovedAds) && !string.IsNullOrEmpty(Price(product));

        public void Purchase(ProductDef product)
        {
            if (CanPurchase(product))
            {
                _busy = true;
                SetStatus("Waiting for Google Play…");
                _store.PurchaseProduct(product.ProductId);
            }
        }

        public void Restore()
        {
            if (CanRestore)
            {
                FetchOrders();
            }
        }

        private void OnProductsFetched(List<Product> products) => FetchOrders();

        private void FetchOrders()
        {
            _busy = true;
            SetStatus("Checking Google Play purchases…");
            _store.FetchPurchases();
        }

        private void OnPurchasesFetched(Orders orders)
        {
            bool deliveryFailed = false;
            foreach (var pending in orders.PendingOrders)
            {
                if (TryDeliver(pending, false))
                {
                    Confirm(pending);
                }
                else
                {
                    deliveryFailed = true;
                }
            }

            foreach (var confirmed in orders.ConfirmedOrders)
            {
                // Google Play restores active non-consumables. Consumed coin packs are local progress.
                if (FindProduct(confirmed)?.RemovesAds == true && !TryDeliver(confirmed, true))
                {
                    deliveryFailed = true;
                }
            }

            _ready = true;
            _busy = false;
            SetStatus(deliveryFailed ? "Some purchases could not be restored. Try again."
                : _pendingConfirmations > 0 ? "Purchases delivered. Confirming with Google Play…"
                : _economy.HasRemovedAds ? "Remove Ads is active." : "No current purchases to restore.");
        }

        private void OnPurchasePending(PendingOrder order)
        {
            if (TryDeliver(order, false))
            {
                SetStatus("Purchase saved. Confirming with Google Play…");
                Confirm(order);
            }
            else
            {
                Fail("Purchase could not be verified or saved. Try Restore Purchases.");
            }
        }

        private void Confirm(PendingOrder order)
        {
            _pendingConfirmations++;
            _store.ConfirmPurchase(order);
        }

        private bool TryDeliver(Order order, bool isRestore)
        {
            var product = FindProduct(order);
            if (product == null || (isRestore && !product.RemovesAds) ||
                order.Info.Google == null || string.IsNullOrEmpty(order.Info.Receipt))
            {
                return false;
            }

            try
            {
                var receipts = _validator.Validate(order.Info.Receipt);
                if (receipts.Length != 1 || receipts[0] is not GooglePlayReceipt receipt ||
                    receipt.purchaseState != GooglePurchaseState.Purchased || receipt.productID != product.ProductId ||
                    string.IsNullOrWhiteSpace(receipt.purchaseToken) || receipt.purchaseToken != order.Info.TransactionID)
                {
                    return false;
                }

                // Keep the idempotency key, without storing the raw billing token.
                using var hash = SHA256.Create();
                var tokenDigest = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(receipt.purchaseToken)));
                return _economy.TryGrantStorePurchase(tokenDigest, product.Coins, product.RemovesAds);
            }
            catch (IAPSecurityException)
            {
                return false;
            }
        }

        private ProductDef FindProduct(Order order)
        {
            var items = order.CartOrdered.Items();
            if (items.Count != 1 || items[0].Quantity != 1)
            {
                return null;
            }

            foreach (var product in _products)
            {
                if (product.ProductId == items[0].Product.definition.id)
                {
                    return product;
                }
            }

            return null;
        }

        private void OnPurchaseConfirmed(Order order)
        {
            if (_pendingConfirmations > 0)
            {
                _pendingConfirmations--;
            }

            Fail(order is ConfirmedOrder
                ? "Purchase complete."
                : "Purchase saved. Use Restore Purchases to retry confirmation.");
        }
        private void OnPurchaseFailed(FailedOrder order) => Fail("Purchase canceled or declined.");
        private void OnPurchaseDeferred(DeferredOrder order) => Fail("Purchase is awaiting approval.");
        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure) => Fail("Could not load purchases. Try again.");
        private void OnProductsFetchFailed(ProductFetchFailed failure) => Fail("Store products are unavailable. Reopen the shop to retry.");

        private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            _ready = false;
            _pendingConfirmations = 0;
            Fail("Google Play disconnected. Reopen the shop to retry.");
        }

        private void Fail(string status)
        {
            _busy = false;
            SetStatus(status);
        }

        private void SetStatus(string status)
        {
            Status = status;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            _disposed = true;
            Changed = null;
            if (_store == null)
            {
                return;
            }

            _store.OnProductsFetched -= OnProductsFetched;
            _store.OnProductsFetchFailed -= OnProductsFetchFailed;
            _store.OnPurchasesFetched -= OnPurchasesFetched;
            _store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
            _store.OnPurchasePending -= OnPurchasePending;
            _store.OnPurchaseFailed -= OnPurchaseFailed;
            _store.OnPurchaseDeferred -= OnPurchaseDeferred;
            _store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
            _store.OnStoreDisconnected -= OnStoreDisconnected;
        }
    }
}
#endif
