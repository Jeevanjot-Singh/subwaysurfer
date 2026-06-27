using System;
using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    /// <summary>
    /// Game-over screen: digit-by-digit score count-up, a "new best" banner, a revive button with
    /// a 5s countdown before it fades, and share. The slow camera pullback on the knocked-out
    /// avatar is the camera's job; this drives the panel. Revive is delegated via callbacks so the
    /// screen stays decoupled from the key/ad economy.
    /// </summary>
    public sealed class GameOverScreen : UIScreen
    {
        [SerializeField] private float _countUpSeconds = 1.2f;
        [SerializeField] private float _reviveWindowSeconds = 5f;

        private Label _scoreLabel, _bestBanner, _coinsLabel, _reviveCountdown;
        private Button _reviveButton, _shareButton, _menuButton;

        private IVisualElementScheduledItem _countUp, _reviveTick;
        private Action _onReviveRequested;
        private Action _onShareRequested;
        private float _reviveRemaining;
        private bool _reviveAvailable;

        public void Configure(Action onRevive, Action onShare)
        {
            _onReviveRequested = onRevive;
            _onShareRequested = onShare;
        }

        protected override void OnBound()
        {
            _scoreLabel = Q<Label>("final-score");
            _bestBanner = Q<Label>("best-banner");
            _coinsLabel = Q<Label>("coins-collected");
            _reviveCountdown = Q<Label>("revive-countdown");
            _reviveButton = Q<Button>("revive-button");
            _shareButton = Q<Button>("share-button");
            _menuButton = Q<Button>("menu-button");

            if (_reviveButton != null) _reviveButton.clicked += RequestRevive;
            if (_shareButton != null) _shareButton.clicked += () => _onShareRequested?.Invoke();
            if (_menuButton != null) _menuButton.clicked += () => GameManager.Instance.ReturnToMenu();
        }

        protected override bool ShouldShow(GameState state) => state == GameState.GameOver;

        protected override void OnEnable()
        {
            base.OnEnable();
            EventBus.Subscribe<RunEnded>(OnRunEnded);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus.Unsubscribe<RunEnded>(OnRunEnded);
        }

        private void OnRunEnded(RunEnded e)
        {
            AnimateCountUp(e.FinalScore);
            if (_coinsLabel != null) _coinsLabel.text = e.CoinsCollected.ToString("N0");

            _bestBanner?.EnableInClassList("hidden", !e.IsNewBest);

            StartReviveCountdown();
        }

        private void AnimateCountUp(long target)
        {
            _countUp?.Pause();
            if (_scoreLabel == null) { return; }

            long start = 0;
            double t0 = Time.unscaledTimeAsDouble;
            _countUp = _scoreLabel.schedule.Execute(() =>
            {
                float p = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - t0) / _countUpSeconds));
                long val = (long)Mathf.Lerp(start, target, p * p); // ease-in for a satisfying ramp
                _scoreLabel.text = val.ToString("N0");
                if (p >= 1f) { _scoreLabel.text = target.ToString("N0"); _countUp.Pause(); }
            }).Every(16);
        }

        private void StartReviveCountdown()
        {
            _reviveAvailable = true;
            _reviveRemaining = _reviveWindowSeconds;
            _reviveButton?.RemoveFromClassList("hidden");

            _reviveTick?.Pause();
            _reviveTick = Root.schedule.Execute(() =>
            {
                _reviveRemaining -= 0.1f;
                if (_reviveCountdown != null) _reviveCountdown.text = Mathf.CeilToInt(Mathf.Max(0f, _reviveRemaining)).ToString();
                if (_reviveRemaining <= 0f)
                {
                    _reviveAvailable = false;
                    _reviveButton?.AddToClassList("hidden");
                    _reviveTick.Pause();
                }
            }).Every(100);
        }

        private void RequestRevive()
        {
            if (!_reviveAvailable) return;
            _reviveAvailable = false;
            _reviveTick?.Pause();
            _onReviveRequested?.Invoke();
        }
    }
}
