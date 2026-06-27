using Game.Backend;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>
    /// Main menu: top currency HUD (coins/gems/keys) + bottom nav (Play, Avatar, Shop, Leaderboard,
    /// Settings). The animated 3D background scene and glassmorphism panels are authored in the
    /// scene/USS; this controller only drives data + navigation through the GameManager.
    /// </summary>
    public sealed class MainMenuUI : UIScreen
    {
        private Label _coins, _gems, _keys;
        private Button _play, _avatar, _shop, _leaderboard, _settings;
        private ISaveService _save = NullSave.Instance;

        public void Bind(ISaveService save)
        {
            _save = save ?? NullSave.Instance;
            RefreshCurrency(_save.Coins, _save.Gems, _save.Keys);
        }

        protected override void OnBound()
        {
            _coins = Q<Label>("coin-count");
            _gems = Q<Label>("gem-count");
            _keys = Q<Label>("key-count");

            _play = Q<Button>("play-button");
            _avatar = Q<Button>("avatar-button");
            _shop = Q<Button>("shop-button");
            _leaderboard = Q<Button>("leaderboard-button");
            _settings = Q<Button>("settings-button");

            if (_play != null) _play.clicked += () => GameManager.Instance.BeginCountdown();
            if (_avatar != null) _avatar.clicked += () => GameManager.Instance.OpenAvatarCreator();
            if (_shop != null) _shop.clicked += OpenShop;
            if (_leaderboard != null) _leaderboard.clicked += OpenLeaderboard;
        }

        protected override bool ShouldShow(GameState state) => state == GameState.MainMenu;

        protected override void OnEnable()
        {
            base.OnEnable();
            EventBus.Subscribe<CurrencyChanged>(OnCurrency);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus.Unsubscribe<CurrencyChanged>(OnCurrency);
        }

        private void OnCurrency(CurrencyChanged e) => RefreshCurrency(e.Coins, e.Gems, e.Keys);

        private void RefreshCurrency(long coins, int gems, int keys)
        {
            if (_coins != null) _coins.text = coins.ToString("N0");
            if (_gems != null) _gems.text = gems.ToString("N0");
            if (_keys != null) _keys.text = $"{keys}/5";
        }

        // These open overlay panels handled by their own controllers (Shop/Leaderboard screens).
        private void OpenShop() { /* surfaced via a UI panel toggle event if desired */ }
        private void OpenLeaderboard() { }
    }
}
