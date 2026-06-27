using Game.Backend;
using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Scoring
{
    /// <summary>
    /// Computes the live run score and the end-of-run summary, implementing the design formula:
    ///   base  = Σ distanceΔ × speedScoreMultiplier(speed)
    ///   bonus = nearMisses×10 + coins×coinScore + missionBonus
    ///   gains are scaled by the active multiplier (×2/×3/×5 powerups/upgrades)
    /// Reacts to bus events for coins/near-misses; reads distance from the player each frame.
    /// </summary>
    public sealed class ScoreService : MonoBehaviour
    {
        [SerializeField] private GameConfigSO _config;
        [SerializeField] private Transform _player;

        private ISaveService _save = NullSave.Instance;

        private double _score;
        private long _displayScore = -1;
        private int _activeMultiplier = 1;
        private float _lastZ;

        private int _coins;
        private int _nearMisses;
        private int _missionBonus;
        private bool _running;

        // Coin streak tracking.
        private int _streak;
        private float _lastCoinTime;

        public long Score => (long)_score;
        public int Coins => _coins;
        public int NearMisses => _nearMisses;

        /// <summary>Inject the persistence layer (local or Firebase-backed). Defaults to no-op.</summary>
        public void SetSaveService(ISaveService save) => _save = save ?? NullSave.Instance;

        /// <summary>Composition-root / bootstrap injection for the private serialized config.</summary>
        public void Bind(GameConfigSO config, Transform player) { _config = config; _player = player; }
        public void AddMissionBonus(int points) => _missionBonus += points;

        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChanged>(OnState);
            EventBus.Subscribe<CoinCollected>(OnCoin);
            EventBus.Subscribe<NearMiss>(OnNearMiss);
            EventBus.Subscribe<ScoreMultiplierChanged>(OnMultiplier);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChanged>(OnState);
            EventBus.Unsubscribe<CoinCollected>(OnCoin);
            EventBus.Unsubscribe<NearMiss>(OnNearMiss);
            EventBus.Unsubscribe<ScoreMultiplierChanged>(OnMultiplier);
        }

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Countdown) ResetRun();
            if (e.Current == GameState.GameOver && e.Previous == GameState.Running) FinishRun();
            _running = e.Current == GameState.Running;
        }

        private void ResetRun()
        {
            _score = 0; _displayScore = -1; _activeMultiplier = 1;
            _coins = _nearMisses = _missionBonus = _streak = 0;
            _lastZ = _player != null ? _player.position.z : 0f;
        }

        private void Update()
        {
            if (!_running || _player == null) return;

            float z = _player.position.z;
            float delta = z - _lastZ;
            _lastZ = z;
            if (delta <= 0f) return;

            float speed = delta / Mathf.Max(Time.deltaTime, 1e-5f);
            float speedMult = _config.SpeedScoreMultiplier.Evaluate(_config.NormalizedSpeed(speed));
            _score += delta * speedMult * _activeMultiplier;

            PublishIfChanged();

            // Streak timeout.
            if (_streak > 0 && Time.time - _lastCoinTime > _config.CoinStreakTimeout) _streak = 0;
        }

        private void OnCoin(CoinCollected e)
        {
            _coins += e.Amount;
            _score += (double)e.Amount * _config.CoinScoreValue * _activeMultiplier;
            _streak = e.StreakCount;
            _lastCoinTime = Time.time;
            PublishIfChanged();
        }

        private void OnNearMiss(NearMiss e)
        {
            _nearMisses++;
            _score += (double)e.BonusPoints * _activeMultiplier;
            PublishIfChanged();
        }

        private void OnMultiplier(ScoreMultiplierChanged e) => _activeMultiplier = Mathf.Max(1, e.Multiplier);

        private void PublishIfChanged()
        {
            long s = (long)_score;
            if (s == _displayScore) return;
            _displayScore = s;
            EventBus.Publish(new ScoreChanged(s, _activeMultiplier));
        }

        private void FinishRun()
        {
            long finalScore = (long)_score + _missionBonus * _activeMultiplier;
            bool isBest = _save.SubmitRunScore(finalScore);
            _save.AddXp(finalScore / Mathf.Max(1, _config.XpPerScore));
            _save.AddCurrency(coins: _coins);
            EventBus.Publish(new RunEnded(finalScore, _player.position.z, _coins, isBest));
        }
    }

    /// <summary>Null-object save service so the score system runs before backend is wired.</summary>
    public sealed class NullSave : ISaveService
    {
        public static readonly NullSave Instance = new();
        private long _best;
        public long BestScore => _best;
        public long Coins => 0;
        public int Gems => 0;
        public int Keys => 0;
        public int Level => 1;
        public long Xp => 0;
        public bool SubmitRunScore(long score) { bool b = score > _best; if (b) _best = score; return b; }
        public void AddCurrency(long coins = 0, int gems = 0, int keys = 0) { }
        public void AddXp(long xp) { }
        public System.DateTime? NextKeyRefillUtc => null;
        public void Save() { }
        public void Load() { }
    }
}
