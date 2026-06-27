using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>
    /// In-run HUD: score (animates on multiplier change), distance, coin count, active-powerup icon
    /// with a countdown ring, and a coin-streak counter that appears at 10+. Pure event subscriber.
    /// </summary>
    public sealed class HUDController : UIScreen
    {
        private Label _score, _distance, _coins, _streak, _powerupTimer;
        private VisualElement _powerupIcon, _powerupRing, _streakGroup;

        private long _displayedScore;
        private int _coinTotal;
        private float _distMeters;

        protected override void OnBound()
        {
            _score = Q<Label>("score-label");
            _distance = Q<Label>("distance-label");
            _coins = Q<Label>("coin-count");
            _streak = Q<Label>("streak-count");
            _streakGroup = Q<VisualElement>("streak-group");
            _powerupIcon = Q<VisualElement>("powerup-icon");
            _powerupRing = Q<VisualElement>("powerup-ring");
            _powerupTimer = Q<Label>("powerup-timer");

            _streakGroup?.AddToClassList("hidden");
            _powerupIcon?.AddToClassList("hidden");
        }

        protected override bool ShouldShow(GameState state) =>
            state is GameState.Running or GameState.Paused or GameState.Reviving;

        protected override void OnEnable()
        {
            base.OnEnable();
            EventBus.Subscribe<ScoreChanged>(OnScore);
            EventBus.Subscribe<CoinCollected>(OnCoin);
            EventBus.Subscribe<DistanceChanged>(OnDistance);
            EventBus.Subscribe<PowerupActivated>(OnPowerup);
            EventBus.Subscribe<PowerupTick>(OnPowerupTick);
            EventBus.Subscribe<PowerupExpired>(OnPowerupExpired);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus.Unsubscribe<ScoreChanged>(OnScore);
            EventBus.Unsubscribe<CoinCollected>(OnCoin);
            EventBus.Unsubscribe<DistanceChanged>(OnDistance);
            EventBus.Unsubscribe<PowerupActivated>(OnPowerup);
            EventBus.Unsubscribe<PowerupTick>(OnPowerupTick);
            EventBus.Unsubscribe<PowerupExpired>(OnPowerupExpired);
        }

        private void OnScore(ScoreChanged e)
        {
            _displayedScore = e.Score;
            if (_score != null)
            {
                _score.text = e.Score.ToString("N0");
                // Pop the score when a multiplier is active (USS animates the added class out).
                if (e.ActiveMultiplier > 1) PulseClass(_score, "score-pop");
            }
        }

        private void OnCoin(CoinCollected e)
        {
            _coinTotal += e.Amount;
            if (_coins != null) _coins.text = _coinTotal.ToString("N0");

            if (e.StreakCount >= 10)
            {
                _streakGroup?.RemoveFromClassList("hidden");
                if (_streak != null) _streak.text = $"x{e.StreakCount}";
            }
            else
            {
                _streakGroup?.AddToClassList("hidden");
            }
        }

        private void OnDistance(DistanceChanged e)
        {
            _distMeters = e.Meters;
            if (_distance != null) _distance.text = $"{e.Meters} m";
        }

        private void OnPowerup(PowerupActivated e)
        {
            _powerupIcon?.RemoveFromClassList("hidden");
            // The icon's USS class encodes which sprite to show.
            if (_powerupIcon != null)
            {
                _powerupIcon.ClearClassList();
                _powerupIcon.AddToClassList("powerup-icon");
                _powerupIcon.AddToClassList($"powerup-{e.Type.ToString().ToLowerInvariant()}");
            }
        }

        private void OnPowerupTick(PowerupTick e)
        {
            if (_powerupTimer != null) _powerupTimer.text = Mathf.CeilToInt(e.Remaining01 * 100f).ToString();
            // Radial ring approximated by scaling; a real ring uses a custom VisualElement painter.
            if (_powerupRing != null) _powerupRing.style.scale = new Scale(new Vector2(e.Remaining01, e.Remaining01));
        }

        private void OnPowerupExpired(PowerupExpired _) => _powerupIcon?.AddToClassList("hidden");

        private static void PulseClass(VisualElement el, string cls)
        {
            el.RemoveFromClassList(cls);
            el.schedule.Execute(() => el.AddToClassList(cls)).ExecuteLater(1);
        }
    }
}
