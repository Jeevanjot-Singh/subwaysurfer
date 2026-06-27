using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Monetization
{
    public enum ProductKind { Consumable, NonConsumable, Subscription }

    [Serializable]
    public struct IapProduct
    {
        public string Id;
        public ProductKind Kind;
        public string DisplayName;
        public string LocalizedPrice;   // filled from the store at runtime
        public int GemReward;           // for gem packs
    }

    public enum PurchaseResult { Success, Cancelled, Failed, AlreadyOwned }

    /// <summary>In-app purchases. Shop UI depends only on this; the dummy impl lets the full
    /// purchase flow be demoed without a store connection (per the deliverables checklist).</summary>
    public interface IIapService
    {
        IReadOnlyList<IapProduct> Products { get; }
        bool IsInitialized { get; }
        void Purchase(string productId, Action<PurchaseResult, IapProduct> onResult);
        void RestorePurchases(Action<bool> onDone);
    }

    /// <summary>Dummy IAP that always succeeds — satisfies "Shop UI with dummy IAP integration".</summary>
    public sealed class DummyIapService : IIapService
    {
        private readonly List<IapProduct> _products = new()
        {
            new IapProduct { Id = "gems_small",  Kind = ProductKind.Consumable, DisplayName = "Pile of Gems",   LocalizedPrice = "$0.99", GemReward = 100 },
            new IapProduct { Id = "gems_medium", Kind = ProductKind.Consumable, DisplayName = "Sack of Gems",   LocalizedPrice = "$4.99", GemReward = 600 },
            new IapProduct { Id = "gems_large",  Kind = ProductKind.Consumable, DisplayName = "Chest of Gems",  LocalizedPrice = "$9.99", GemReward = 1400 },
            new IapProduct { Id = "remove_ads",  Kind = ProductKind.NonConsumable, DisplayName = "Remove Ads",  LocalizedPrice = "$2.99", GemReward = 0 },
        };

        public IReadOnlyList<IapProduct> Products => _products;
        public bool IsInitialized => true;

        public void Purchase(string productId, Action<PurchaseResult, IapProduct> onResult)
        {
            var p = _products.Find(x => x.Id == productId);
            Debug.Log($"[DummyIap] Purchased {productId} (dummy success).");
            onResult?.Invoke(PurchaseResult.Success, p);
        }

        public void RestorePurchases(Action<bool> onDone) => onDone?.Invoke(true);
    }

    // A real UnityPurchasingService : IStoreListener would live here behind a UNITY_PURCHASING
    // define, mapping IStoreController callbacks onto the same interface.
}
