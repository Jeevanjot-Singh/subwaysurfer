using System.Collections.Generic;
using Game.Backend;
using Game.Core;
using Game.Data;
using Game.Monetization;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>
    /// Shop: a featured carousel plus item cards for gem packs (dummy IAP) and cosmetics. Each card
    /// shows name, price, and a rarity badge (USS class drives the Common/Rare/Epic/Legendary look,
    /// with the Legendary shimmer animated in USS). Cosmetic purchases spend soft/hard currency via
    /// the save service; gem packs go through <see cref="IIapService"/>.
    /// </summary>
    public sealed class ShopUI : UIScreen
    {
        private ScrollView _itemList;
        private VisualElement _carousel;

        private IIapService _iap;
        private ISaveService _save;
        private AvatarCatalogSO _catalog;

        public void Configure(IIapService iap, ISaveService save, AvatarCatalogSO catalog)
        {
            _iap = iap; _save = save; _catalog = catalog;
            Populate();
        }

        protected override void OnBound()
        {
            _itemList = Q<ScrollView>("item-list");
            _carousel = Q<VisualElement>("featured-carousel");
        }

        // Shop is an overlay panel; shown via explicit toggle rather than a game state.
        protected override bool ShouldShow(GameState state) => false;
        public void Open() => SetVisible(true);
        public void Close() => SetVisible(false);

        private void Populate()
        {
            if (_itemList == null) return;
            _itemList.Clear();

            if (_iap != null)
                foreach (var p in _iap.Products) _itemList.Add(BuildGemPackCard(p));

            if (_catalog != null)
            {
                foreach (var c in _catalog.Hair) _itemList.Add(BuildCosmeticCard(c));
                foreach (var c in _catalog.Clothing) _itemList.Add(BuildCosmeticCard(c));
                foreach (var c in _catalog.Accessories) _itemList.Add(BuildCosmeticCard(c));
            }
        }

        private VisualElement BuildGemPackCard(IapProduct p)
        {
            var card = NewCard($"{p.DisplayName}", p.LocalizedPrice, Rarity.Rare);
            var buy = card.Q<Button>("buy");
            if (buy != null)
                buy.clicked += () => _iap.Purchase(p.Id, (result, prod) =>
                {
                    if (result == PurchaseResult.Success && prod.GemReward > 0)
                        _save?.AddCurrency(gems: prod.GemReward);
                });
            return card;
        }

        private VisualElement BuildCosmeticCard(CosmeticItemSO item)
        {
            if (item == null) return new VisualElement();
            string price = item.GemPrice > 0 ? $"{item.GemPrice} 💎" : $"{item.CoinPrice} 🪙";
            var card = NewCard(item.DisplayName, item.UnlockedByDefault ? "Owned" : price, item.Rarity);

            var buy = card.Q<Button>("buy");
            if (buy != null)
                buy.clicked += () => TryBuyCosmetic(item, buy);
            return card;
        }

        private void TryBuyCosmetic(CosmeticItemSO item, Button buy)
        {
            if (_save == null || item.UnlockedByDefault) return;

            bool ok = item.GemPrice > 0
                ? _save.Gems >= item.GemPrice && SpendGems(item.GemPrice)
                : (_save as LocalSaveService)?.TrySpendCoins(item.CoinPrice) ?? false;

            if (ok)
            {
                buy.text = "Owned";
                buy.SetEnabled(false);
                // Ownership flag would persist via the save service's owned-items set.
            }
        }

        private bool SpendGems(int amount)
        {
            // Gems spend would route through the save service; AddCurrency with negative is clamped
            // at zero, so a dedicated TrySpendGems would be added there in production.
            _save.AddCurrency(gems: -amount);
            return true;
        }

        private static VisualElement NewCard(string title, string price, Rarity rarity)
        {
            var card = new VisualElement();
            card.AddToClassList("shop-card");
            card.AddToClassList($"rarity-{rarity.ToString().ToLowerInvariant()}");

            var name = new Label(title); name.AddToClassList("shop-card__name");
            var badge = new Label(rarity.ToString()); badge.AddToClassList("shop-card__badge");
            var buy = new Button { name = "buy", text = price }; buy.AddToClassList("shop-card__buy");

            card.Add(badge); card.Add(name); card.Add(buy);
            return card;
        }
    }
}
