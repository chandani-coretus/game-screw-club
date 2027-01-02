// Screw Club - real-money purchases (Phase 3): coin packs, the Starter Pack, Remove Ads and the booster bundles, with the
// product ids fixed on 1 Jan 2027 (Docs/Phase1/Phase1_Decisions.md, section 7).
//
// Two stores:
//   * the real store (Google Play or the App Store) through Unity In-App Purchasing 5 (com.unity.purchasing);
//   * a TEST store in development builds and the Editor: nothing is paid, every window says "Test store", and purchases
//     are given at once. It lets the shop be tested before the products exist in Play Console / App Store Connect.
// Development builds use the test store unless the hidden test panel switches to the real one.
//
// Flow (the store's two steps): purchase -> store says "pending" -> contents given and saved (once per transaction) ->
// purchase confirmed to the store. A purchase that was paid but not confirmed (app closed in between) is delivered again at
// the next start (FetchPurchases) and given then, in full. One-time products the store lists as already finished (e.g. after
// a reinstall) give back only what lasts (skin, no ads), like Restore Purchases. When the player is signed in, the receipt is also sent to the BlueFeral Game Platform
// (IPurchaseVerifier) for its records; the server's answer does not hold back the contents yet (see Docs/BackendHandover.md).

using System;
using System.Collections.Generic;
using System.Linq;
using ScrewClub.Core;
using ScrewClub.Services.Online;
using UnityEngine;
using UnityEngine.Purchasing;

namespace ScrewClub.Services
{
    public enum StoreStatus { Connecting, Ready, Unavailable }

    public interface IStoreBackend
    {
        string Name { get; }
        bool IsTest { get; }
        void Init(Action<bool, string> done);
        /// <summary>Local price text from the store, or null before the store answered.</summary>
        string Price(string productId);
        void Buy(string productId);
        void Confirm(object order);
        void Restore(Action<bool, string> done);
        /// <summary>productId, transactionId, receipt, the store's order object (pass it to Confirm).</summary>
        event Action<string, string, string, object> Pending;
        /// <summary>productId, reason, cancelled by the player.</summary>
        event Action<string, string, bool> Failed;
        /// <summary>A one-time product the store says this player already owns (finished earlier, e.g. before a reinstall).</summary>
        event Action<string> Owned;
        /// <summary>The store finished listing the player's purchases (at start and after Restore).</summary>
        event Action PurchasesListed;
    }

    public sealed class StoreService
    {
        private readonly Wallet _wallet;
        private IStoreBackend _store;
        private Action<bool, string> _buyDone;
        private string _buying;
        private bool _restoring;
        private int _restored;
        private Action _restoreFinish;
        private float _restoreRouteUntil = -1f;   // a slow App Store may still send restored purchases after the window closed

        public StoreStatus Status { get; private set; }
        public string StatusText { get; private set; }
        public bool IsTest { get { return _store != null && _store.IsTest; } }
        public string StoreName { get { return _store != null ? _store.Name : ""; } }
        public bool Busy { get { return _buying != null || _restoring; } }
        public event Action Changed;

        public const string RealStorePref = "sc_store_real";

        public StoreService(Wallet wallet) { _wallet = wallet; }

        /// <summary>Development builds and the Editor use the test store unless the test panel chose the real one.</summary>
        public static bool UseTestStore
        {
            get { return (Debug.isDebugBuild || Application.isEditor) && PlayerPrefs.GetInt(RealStorePref, 0) == 0; }
        }

        public void Init()
        {
            _store = UseTestStore ? (IStoreBackend)new TestStore() : new UnityIapStore();
            _store.Pending += OnPending;
            _store.Failed += OnFailed;
            _store.Owned += OnOwned;
            _store.PurchasesListed += delegate { if (_restoreFinish != null) _restoreFinish(); };
            Status = StoreStatus.Connecting;
            StatusText = "Connecting to the store...";
            _store.Init(delegate (bool ok, string message)
            {
                Status = ok ? StoreStatus.Ready : StoreStatus.Unavailable;
                StatusText = ok ? "" : message;
                if (Debug.isDebugBuild) Debug.Log("Screw Club test: store " + _store.Name + " " + Status + (ok ? "" : " (" + message + ")"));
                Fire();
            });
        }

        private void Fire() { if (Changed != null) Changed(); }

        public string PriceText(ShopProduct p)
        {
            string s = _store != null ? _store.Price(p.Id) : null;
            return string.IsNullOrEmpty(s) ? "$" + p.PriceUsd : s;
        }

        public void Buy(ShopProduct p, Action<bool, string> done)
        {
            if (p == null) return;
            if (Status != StoreStatus.Ready) { done(false, string.IsNullOrEmpty(StatusText) ? "The store is not ready yet." : StatusText); return; }
            if (Busy) { done(false, "Another purchase is still going on."); return; }
            if (!p.Consumable && _wallet.OwnsProduct(p.Id)) { done(false, "You already own this."); return; }
            _buying = p.Id;
            _buyDone = done;
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: buy " + p.Id + " (" + _store.Name + ")");
            _store.Buy(p.Id);
        }

        public void Restore(Action<bool, string> done)
        {
            if (_store == null || Status != StoreStatus.Ready) { done(false, "The store is not available right now."); return; }
            if (Busy) { done(false, "Please wait for the purchase to finish."); return; }
            _restoring = true;
            _restored = 0;
            _restoreRouteUntil = Time.realtimeSinceStartup + 120f;
            bool finished = false;
            bool storeOk = true;
            string storeError = null;
            Action finish = delegate
            {
                if (finished) return;
                finished = true;
                _restoring = false;
                _restoreFinish = null;
                if (!storeOk) done(false, string.IsNullOrEmpty(storeError) ? "Restore failed. Please try again." : storeError);
                else done(true, _restored > 0 ? "Your purchases are back!" : "Nothing to restore: everything you bought is already here.");
                Fire();
            };
            // Google Play answers Restore by listing the purchases again (Owned, then PurchasesListed); the App Store sends each
            // as "pending" (OnPending). Finish when the list has come, or after 6 seconds.
            _restoreFinish = delegate { ScrewClub.Game.Tween.Delay(0.3f, finish); };
            _store.Restore(delegate (bool ok, string error)
            {
                storeOk = ok; storeError = error;
                if (!ok) finish();
                else ScrewClub.Game.Tween.Delay(6f, finish);
            });
        }

        private void OnPending(string productId, string transactionId, string receipt, object order)
        {
            ShopProduct p = ShopCatalog.Find(productId);
            bool forThisBuy = _buying == productId;
            if (p == null)
            {
                Debug.LogWarning("Screw Club: unknown product " + productId + " from the store; confirmed without a reward.");
                _store.Confirm(order);
                return;
            }
            bool given;
            if (!forThisBuy && !p.Consumable && (_restoring || Time.realtimeSinceStartup < _restoreRouteUntil)) { given = _wallet.RestoreProduct(p); if (given) _restored++; }  // Restore Purchases (App Store)
            else given = _wallet.GrantPurchase(p, transactionId);   // a new purchase, or one paid but not finished last time (given in full, once)
            _store.Confirm(order);      // after saving the contents: the store then finishes the purchase
            SendReceipt(productId, transactionId, receipt);
            if (forThisBuy)
            {
                Action<bool, string> done = _buyDone;
                _buying = null; _buyDone = null;
                if (done != null) done(true, given ? "Thank you! " + p.Reward.Describe() + "." : "Already given.");
            }
            Fire();
        }

        private void OnOwned(string productId)
        {
            ShopProduct p = ShopCatalog.Find(productId);
            if (p == null || p.Consumable) return;
            if (_wallet.RestoreProduct(p) && _restoring) _restored++;
            Fire();
        }

        private void OnFailed(string productId, string reason, bool cancelled)
        {
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: purchase failed " + productId + " " + reason + (cancelled ? " (cancelled)" : ""));
            if (_buying == null) return;
            Action<bool, string> done = _buyDone;
            _buying = null; _buyDone = null;
            if (done != null) done(false, cancelled ? null : "The purchase did not go through. No money was taken.");
            Fire();
        }

        private static void SendReceipt(string productId, string transactionId, string receipt)
        {
            var account = OnlineServices.Account as PlatformAccount;
            if (account == null || !account.SignedIn) return;
            var r = new PurchaseReceipt();
            r.ProductId = productId;
            r.TransactionId = transactionId;
            r.Payload = receipt;
            r.Store = Application.platform == RuntimePlatform.IPhonePlayer ? "AppStore" : "GooglePlay";
            OnlineServices.Purchases.Verify(r, delegate (bool ok)
            {
                if (Debug.isDebugBuild) Debug.Log("Screw Club test: server purchase check " + productId + ": " + (ok ? "granted" : "not confirmed"));
            });
        }
    }

    // ====================================================================== test store

    /// <summary>Development builds only: purchases are free and given at once. One-time products are remembered on this
    /// phone (like a store account) so Restore Purchases can be tested.</summary>
    public sealed class TestStore : IStoreBackend
    {
        private const string OwnedPref = "sc_test_store_owned";
        public string Name { get { return "Test store"; } }
        public bool IsTest { get { return true; } }
        public event Action<string, string, string, object> Pending;
        public event Action<string, string, bool> Failed;
        public event Action<string> Owned;
        public event Action PurchasesListed;

        public void Init(Action<bool, string> done) { ScrewClub.Game.Tween.Delay(0.3f, delegate { done(true, ""); }); }
        public string Price(string productId) { return null; }

        public void Buy(string productId)
        {
            ShopProduct p = ShopCatalog.Find(productId);
            ScrewClub.Game.Tween.Delay(0.7f, delegate
            {
                if (p == null) { if (Failed != null) Failed(productId, "unknown product", false); return; }
                if (!p.Consumable)
                {
                    string owned = PlayerPrefs.GetString(OwnedPref, "");
                    if (!owned.Contains("|" + productId + "|")) PlayerPrefs.SetString(OwnedPref, owned + "|" + productId + "|");
                    PlayerPrefs.Save();
                }
                if (Pending != null) Pending(productId, "test-" + Guid.NewGuid().ToString("N").Substring(0, 12), "test receipt", null);
            });
        }

        public void Confirm(object order) { }

        public void Restore(Action<bool, string> done)
        {
            string owned = PlayerPrefs.GetString(OwnedPref, "");
            foreach (ShopProduct p in ShopCatalog.Products)
                if (!p.Consumable && owned.Contains("|" + p.Id + "|") && Owned != null) Owned(p.Id);   // like Google Play
            done(true, null);
            if (PurchasesListed != null) PurchasesListed();
        }
    }

    // ====================================================================== real store (Unity IAP 5)

    public sealed class UnityIapStore : IStoreBackend
    {
        private PurchasingController _c;
        private string _store;
        private Action<bool, string> _initDone;
        private readonly Dictionary<string, Product> _products = new Dictionary<string, Product>();

        public string Name
        {
            get { return Application.platform == RuntimePlatform.IPhonePlayer ? "App Store" : "Google Play"; }
        }
        public bool IsTest { get { return false; } }
        public event Action<string, string, string, object> Pending;
        public event Action<string, string, bool> Failed;
        public event Action<string> Owned;
        public event Action PurchasesListed;

        public async void Init(Action<bool, string> done)
        {
            _initDone = done;
            try
            {
                _store = UnityIAPServices.GetDefaultStore();
                _c = new PurchasingController(_store);
                _c.OnStoreConnected += delegate (string store)
                {
                    var defs = new List<ProductDefinition>();
                    foreach (ShopProduct p in ShopCatalog.Products)
                        defs.Add(new ProductDefinition(p.Id, p.Consumable ? ProductType.Consumable : ProductType.NonConsumable));
                    _c.FetchProducts(defs, store);
                };
                _c.OnStoreDisconnected += delegate (string store, StoreConnectionFailureDescription f)
                {
                    Finish(false, "The store is not available right now. Check the internet and try again later.");
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: store disconnected: " + (f != null ? f.message : ""));
                };
                _c.OnProductsFetched += delegate (string store, List<Product> products)
                {
                    foreach (Product p in products) if (p != null && p.definition != null) _products[p.definition.id] = p;
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: store products " + products.Count);
                    Finish(_products.Count > 0, "The shop's products are not set up in the store yet.");
                    // after the products: purchases paid but not finished come back as "pending", finished ones as confirmed
                    _c.FetchPurchases(store);
                };
                _c.OnProductsFetchFailed += delegate (string store, ProductFetchFailed f)
                {
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: products failed: " + (f != null ? f.FailureReason : "") + ", got " + _products.Count);
                    Finish(_products.Count > 0, "The shop's products are not set up in the store yet.");
                };
                _c.OnPurchasePending += delegate (string store, PendingOrder order)
                {
                    string id = ProductId(order);
                    string tx = order.Info != null ? order.Info.TransactionID : "";
                    string receipt = order.Info != null ? (order.Info.Apple != null && !string.IsNullOrEmpty(order.Info.Apple.jwsRepresentation) ? order.Info.Apple.jwsRepresentation : order.Info.TransactionID) : "";
                    if (Pending != null) Pending(id, tx, receipt, order);
                };
                _c.OnPurchaseConfirmed += delegate (string store, Order order)
                {
                    var failed = order as FailedOrder;
                    if (failed != null) Debug.LogWarning("Screw Club: purchase confirmation failed: " + failed.FailureReason + " " + failed.Details);
                };
                _c.OnPurchaseFailed += delegate (string store, FailedOrder order)
                {
                    if (Failed != null) Failed(ProductId(order), order.FailureReason + " " + order.Details, order.FailureReason == PurchaseFailureReason.UserCancelled);
                };
                _c.OnPurchaseDeferred += delegate (string store, DeferredOrder order)
                {
                    // waiting for approval (Ask to Buy, or a pending payment): nothing is given until it arrives as pending
                    if (Failed != null) Failed(ProductId(order), "waiting for approval", false);
                };
                _c.OnPurchasesFetched += delegate (string store, Orders orders)
                {
                    if (orders != null && orders.ConfirmedOrders != null)
                        foreach (ConfirmedOrder o in orders.ConfirmedOrders)
                        {
                            string id = ProductId(o);
                            if (!string.IsNullOrEmpty(id) && Owned != null) Owned(id);
                        }
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: store purchases listed: " + (orders != null && orders.ConfirmedOrders != null ? orders.ConfirmedOrders.Count : 0) + " finished, " + (orders != null && orders.PendingOrders != null ? orders.PendingOrders.Count : 0) + " unfinished");
                    if (PurchasesListed != null) PurchasesListed();
                };
                _c.OnPurchasesFetchFailed += delegate (string store, PurchasesFetchFailureDescription f)
                {
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: store purchases list failed: " + (f != null ? f.Message : ""));
                    if (PurchasesListed != null) PurchasesListed();
                };
                await _c.Connect();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Screw Club: store could not start: " + e.Message);
                Finish(false, "The store is not available on this device.");
            }
        }

        private void Finish(bool ok, string message)
        {
            if (_initDone == null) return;
            Action<bool, string> d = _initDone;
            _initDone = null;
            d(ok, ok ? "" : message);
        }

        private static string ProductId(Order order)
        {
            if (order == null || order.CartOrdered == null) return "";
            CartItem item = order.CartOrdered.Items().FirstOrDefault();
            return item != null && item.Product != null && item.Product.definition != null ? item.Product.definition.id : "";
        }

        public string Price(string productId)
        {
            Product p;
            return _products.TryGetValue(productId, out p) && p.metadata != null ? p.metadata.localizedPriceString : null;
        }

        public void Buy(string productId)
        {
            Product p;
            if (_c == null || !_products.TryGetValue(productId, out p)) { if (Failed != null) Failed(productId, "not available in the store", false); return; }
            _c.PurchaseProduct(p);
        }

        public void Confirm(object order)
        {
            var pending = order as PendingOrder;
            if (_c != null && pending != null) _c.ConfirmPurchase(pending);
        }

        public void Restore(Action<bool, string> done)
        {
            if (_c == null) { done(false, "The store is not available."); return; }
            _c.RestoreTransactions(delegate (string store, bool ok, string error) { done(ok, error); });
        }
    }
}
