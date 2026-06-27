using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Implements the 3-hit collision model, shield absorption, and near-miss scoring.
    ///
    /// Solid contact is detected via <see cref="OnControllerColliderHit"/> (CharacterController).
    /// Near-misses use a wider trigger "probe" child: an obstacle that enters the probe but is
    /// never actually hit, and then leaves it, scored a near-miss. The probe collider should sit
    /// on a layer that only intersects the Obstacle layer, with radius = bodyRadius + NearMissDistance.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class CollisionHandler : MonoBehaviour
    {
        [SerializeField] private PlayerConfigSO _config;
        [SerializeField] private GameConfigSO _gameConfig;
        [Tooltip("Layer(s) that count as obstacles.")]
        [SerializeField] private LayerMask _obstacleMask;

        private PlayerController _player;
        private int _hitsRemaining;
        private float _invulnTimer;
        private bool _active;

        // Obstacles currently inside the near-miss probe that we have NOT collided with.
        private readonly System.Collections.Generic.HashSet<int> _probedClean = new();
        private readonly System.Collections.Generic.HashSet<int> _collidedThisRun = new();

        /// <summary>Defensive layer (Shield/Hoverboard). Set by the powerup system; null-object by default.</summary>
        public IShield Shield { get; set; } = NullShield.Instance;

        public int HitsRemaining => _hitsRemaining;

        /// <summary>Restore the player after a revive: give back a hit and a grace window so the
        /// obstacle that downed them can't immediately re-kill.</summary>
        public void GrantRevive(float invulnerability)
        {
            _hitsRemaining = Mathf.Max(1, _hitsRemaining);
            _invulnTimer = invulnerability;
            _collidedThisRun.Clear();
            _probedClean.Clear();
        }

        private void Awake() => _player = GetComponent<PlayerController>();

        /// <summary>Composition-root / bootstrap injection for the private serialized config.</summary>
        public void Bind(PlayerConfigSO config, GameConfigSO gameConfig, LayerMask obstacleMask)
        {
            _config = config; _gameConfig = gameConfig; _obstacleMask = obstacleMask;
        }

        private void OnEnable()  => EventBus.Subscribe<GameStateChanged>(OnState);
        private void OnDisable() => EventBus.Unsubscribe<GameStateChanged>(OnState);

        private void OnState(GameStateChanged e)
        {
            _active = e.Current == GameState.Running;
            if (e.Current == GameState.Running && e.Previous == GameState.Countdown)
            {
                _hitsRemaining = _config.MaxHits;
                _invulnTimer = 0f;
                _probedClean.Clear();
                _collidedThisRun.Clear();
            }
        }

        private void Update()
        {
            if (_invulnTimer > 0f) _invulnTimer -= Time.deltaTime;
        }

        // ---- Solid collisions ------------------------------------------------------------------

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!_active || _invulnTimer > 0f) return;
            if ((_obstacleMask.value & (1 << hit.gameObject.layer)) == 0) return;
            if (!hit.gameObject.TryGetComponent<IObstacle>(out var obstacle)) return;

            int id = hit.collider.GetInstanceID();
            if (!_collidedThisRun.Add(id)) return;     // already processed this object
            _probedClean.Remove(id);                   // it was hit, so no near-miss for it

            RegisterHit(obstacle, hit.point);
        }

        private void RegisterHit(IObstacle obstacle, Vector3 point)
        {
            if (Shield.TryAbsorb())
            {
                _invulnTimer = _config.PostHitInvulnerability;
                EventBus.Publish(new PlayerHit(_hitsRemaining, point, shieldAbsorbed: true));
                return;
            }

            _hitsRemaining = Mathf.Max(0, _hitsRemaining - 1);
            _invulnTimer = _config.PostHitInvulnerability;

            if (_hitsRemaining > 0)
            {
                _player.ApplyStumble();
                EventBus.Publish(new PlayerHit(_hitsRemaining, point, shieldAbsorbed: false));
            }
            else
            {
                EventBus.Publish(new PlayerHit(0, point, shieldAbsorbed: false));
                EventBus.Publish(new PlayerKnockdown(point));
            }
        }

        // ---- Near-miss probe -------------------------------------------------------------------

        // Hook these from a child trigger collider (the probe). See NearMissProbe below.
        internal void OnProbeEnter(Collider other)
        {
            if (!_active) return;
            if ((_obstacleMask.value & (1 << other.gameObject.layer)) == 0) return;
            int id = other.GetInstanceID();
            if (!_collidedThisRun.Contains(id)) _probedClean.Add(id);
        }

        internal void OnProbeExit(Collider other)
        {
            if (!_active) return;
            int id = other.GetInstanceID();
            if (_probedClean.Remove(id) && !_collidedThisRun.Contains(id))
            {
                EventBus.Publish(new NearMiss(_gameConfig.NearMissBonus));
            }
        }
    }

    /// <summary>Attach to the player's near-miss probe child (a wider trigger). Forwards trigger
    /// events to the <see cref="CollisionHandler"/> on the parent.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class NearMissProbe : MonoBehaviour
    {
        private CollisionHandler _handler;
        private void Awake() => _handler = GetComponentInParent<CollisionHandler>();
        private void OnTriggerEnter(Collider other) => _handler?.OnProbeEnter(other);
        private void OnTriggerExit(Collider other)  => _handler?.OnProbeExit(other);
    }
}
