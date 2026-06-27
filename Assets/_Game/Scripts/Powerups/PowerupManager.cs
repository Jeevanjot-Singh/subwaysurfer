using System.Collections.Generic;
using Game.Core;
using Game.Data;
using Game.Player;
using UnityEngine;

namespace Game.Powerups
{
    /// <summary>
    /// Central powerup orchestrator. Owns active timers and charges, applies effects through the
    /// player's override hooks, and implements <see cref="IShield"/> for the collision handler.
    /// Reacts to <see cref="PowerupPicked"/> on the bus and re-emits Activated/Tick/Expired so the
    /// HUD can render countdowns without knowing any powerup internals.
    /// </summary>
    public sealed class PowerupManager : MonoBehaviour, IShield
    {
        [SerializeField] private PowerupConfigSO _config;
        [SerializeField] private PlayerController _player;
        [SerializeField] private CollisionHandler _collision;
        [SerializeField] private CoinMagnet _magnet;

        // Timed powerups: type -> seconds remaining.
        private readonly Dictionary<PowerupType, float> _timed = new();
        private readonly Dictionary<PowerupType, float> _timedTotal = new();

        private int _shieldCharges;       // Shield + Hoverboard crash absorption
        private int _superJumpUses;
        private bool _running;

        private void Awake()
        {
            if (_collision != null) _collision.Shield = this;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PowerupPicked>(OnPicked);
            EventBus.Subscribe<GameStateChanged>(OnState);
            EventBus.Subscribe<PlayerJumped>(OnJumped);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PowerupPicked>(OnPicked);
            EventBus.Unsubscribe<GameStateChanged>(OnState);
            EventBus.Unsubscribe<PlayerJumped>(OnJumped);
        }

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Countdown) ClearAll();
            _running = e.Current == GameState.Running;
        }

        // ---- IShield (queried by CollisionHandler before applying a hit) -----------------------

        public bool TryAbsorb()
        {
            if (_shieldCharges <= 0) return false;
            _shieldCharges--;
            if (_shieldCharges == 0)
            {
                if (_timed.ContainsKey(PowerupType.Hoverboard)) Deactivate(PowerupType.Hoverboard);
                EventBus.Publish(new PowerupExpired(PowerupType.Shield));
            }
            return true;
        }

        // ---- Activation ------------------------------------------------------------------------

        private void OnPicked(PowerupPicked e)
        {
            if (!_config.TryGet(e.Type, out var def)) return;
            Activate(e.Type, def);
        }

        private void Activate(PowerupType type, PowerupConfigSO.Entry def)
        {
            switch (type)
            {
                case PowerupType.Jetpack:
                    _player.Flying = true; break;
                case PowerupType.Hoverboard:
                    _player.LaneSpeedMultiplier = def.Magnitude; _shieldCharges++; break;
                case PowerupType.Magnet:
                    if (_magnet != null) _magnet.RadiusMultiplier = def.Magnitude; break;
                case PowerupType.ScoreMultiplier:
                    EventBus.Publish(new ScoreMultiplierChanged(Mathf.RoundToInt(def.Magnitude))); break;
                case PowerupType.Shield:
                    _shieldCharges++; break;
                case PowerupType.SpeedBoost:
                    _player.SpeedMultiplier = def.Magnitude; break;
                case PowerupType.SuperJump:
                    _superJumpUses = def.Charges;
                    _player.JumpHeightMultiplier = def.Magnitude;
                    _player.DoubleJumpOverride = true;
                    break;
            }

            if (def.Duration > 0f)
            {
                _timed[type] = def.Duration;
                _timedTotal[type] = def.Duration;
            }
            EventBus.Publish(new PowerupActivated(type, def.Duration, def.Charges));
        }

        private void Deactivate(PowerupType type)
        {
            _timed.Remove(type);
            _timedTotal.Remove(type);

            switch (type)
            {
                case PowerupType.Jetpack:         _player.Flying = false; break;
                case PowerupType.Hoverboard:      _player.LaneSpeedMultiplier = 1f; break;
                case PowerupType.Magnet:          if (_magnet != null) _magnet.RadiusMultiplier = 1f; break;
                case PowerupType.ScoreMultiplier: EventBus.Publish(new ScoreMultiplierChanged(1)); break;
                case PowerupType.SpeedBoost:      _player.SpeedMultiplier = 1f; break;
            }
            EventBus.Publish(new PowerupExpired(type));
        }

        private void OnJumped(PlayerJumped _)
        {
            if (_superJumpUses <= 0) return;
            _superJumpUses--;
            if (_superJumpUses == 0)
            {
                _player.JumpHeightMultiplier = 1f;
                _player.DoubleJumpOverride = false;
                EventBus.Publish(new PowerupExpired(PowerupType.SuperJump));
            }
        }

        private void Update()
        {
            if (!_running || _timed.Count == 0) return;

            _expireScratch.Clear();
            // Snapshot keys to allow mutation while iterating.
            foreach (var kv in _timed) _keysScratch.Add(kv.Key);

            foreach (var type in _keysScratch)
            {
                float remaining = _timed[type] - Time.deltaTime;
                if (remaining <= 0f) { _expireScratch.Add(type); continue; }
                _timed[type] = remaining;
                EventBus.Publish(new PowerupTick(type, remaining / _timedTotal[type]));
            }
            _keysScratch.Clear();

            foreach (var type in _expireScratch) Deactivate(type);
        }

        private readonly List<PowerupType> _keysScratch = new();
        private readonly List<PowerupType> _expireScratch = new();

        private void ClearAll()
        {
            foreach (var type in new List<PowerupType>(_timed.Keys)) Deactivate(type);
            _timed.Clear(); _timedTotal.Clear();
            _shieldCharges = 0; _superJumpUses = 0;
            if (_player != null)
            {
                _player.Flying = false;
                _player.LaneSpeedMultiplier = 1f;
                _player.SpeedMultiplier = 1f;
                _player.JumpHeightMultiplier = 1f;
                _player.DoubleJumpOverride = false;
            }
            if (_magnet != null) _magnet.RadiusMultiplier = 1f;
        }
    }
}
