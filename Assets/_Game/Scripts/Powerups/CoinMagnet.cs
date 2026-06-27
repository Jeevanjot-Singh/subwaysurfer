using Game.Core;
using Game.Data;
using Game.Player;
using UnityEngine;

namespace Game.Powerups
{
    /// <summary>
    /// Pulls nearby coins toward the player and collects them. Magnet radius scales with the
    /// Magnet powerup; the Jetpack's "auto-collect" is modeled as a very large radius while flying.
    /// Owns the coin-streak counter (consecutive pickups within a timeout) and publishes
    /// <see cref="CoinCollected"/> with the running streak.
    /// </summary>
    public sealed class CoinMagnet : MonoBehaviour
    {
        [SerializeField] private GameConfigSO _config;
        [SerializeField] private PlayerController _player;
        [SerializeField] private LayerMask _coinMask;
        [Tooltip("Distance at which a coin is considered collected.")]
        [SerializeField] private float _collectDistance = 0.6f;
        [SerializeField] private float _pullSpeed = 14f;

        /// <summary>Set by the Magnet powerup (×3); 1 = no powerup.</summary>
        public float RadiusMultiplier { get; set; } = 1f;
        /// <summary>Coin value multiplier from shop upgrades (×2/×3/×5).</summary>
        public int CoinValueMultiplier { get; set; } = 1;

        private readonly Collider[] _hits = new Collider[64];
        private int _streak;
        private float _lastCoinTime;
        private bool _running;

        /// <summary>Composition-root / bootstrap injection for the private serialized config.</summary>
        public void Bind(GameConfigSO config, PlayerController player, LayerMask coinMask)
        {
            _config = config; _player = player; _coinMask = coinMask;
        }

        private void OnEnable()  => EventBus.Subscribe<GameStateChanged>(OnState);
        private void OnDisable() => EventBus.Unsubscribe<GameStateChanged>(OnState);

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Countdown) { _streak = 0; }
            _running = e.Current == GameState.Running;
        }

        private float CurrentRadius =>
            _player != null && _player.Flying
                ? _config.MagnetBaseRadius * 12f                       // jetpack auto-collect
                : _config.MagnetBaseRadius * RadiusMultiplier;

        private void Update()
        {
            if (!_running) return;

            if (_streak > 0 && Time.time - _lastCoinTime > _config.CoinStreakTimeout) _streak = 0;

            float radius = CurrentRadius;
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, _hits, _coinMask, QueryTriggerInteraction.Collide);
            float dt = Time.deltaTime;

            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].TryGetComponent<Coin>(out var coin)) continue;

                Vector3 toPlayer = transform.position - coin.transform.position;
                if (toPlayer.sqrMagnitude <= _collectDistance * _collectDistance)
                {
                    Collect(coin);
                }
                else
                {
                    coin.transform.position += toPlayer.normalized * _pullSpeed * dt;
                }
            }
        }

        private void Collect(Coin coin)
        {
            if (!coin.TryConsume()) return;

            _streak++;
            _lastCoinTime = Time.time;
            int amount = coin.Value * Mathf.Max(1, CoinValueMultiplier);

            EventBus.Publish(new CoinCollected(amount, _streak));
            coin.Despawn();
        }
    }
}
