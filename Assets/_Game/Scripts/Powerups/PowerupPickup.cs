using System;
using Game.Core;
using UnityEngine;

namespace Game.Powerups
{
    /// <summary>A poolable powerup crate on the track. On player contact it publishes
    /// <see cref="PowerupPicked"/> (the <see cref="PowerupManager"/> applies the effect) and
    /// recycles itself. Requires a trigger collider and the player tagged "Player".</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PowerupPickup : MonoBehaviour, IPoolable
    {
        [SerializeField] private PowerupType _type = PowerupType.Magnet;
        public PowerupType Type => _type;

        public Action<PowerupPickup> ReturnToPool;
        private bool _consumed;

        private void OnTriggerEnter(Collider other)
        {
            if (_consumed || !other.CompareTag("Player")) return;
            _consumed = true;
            EventBus.Publish(new PowerupPicked(_type));
            ReturnToPool?.Invoke(this);
        }

        public void Despawn() => ReturnToPool?.Invoke(this);
        public void OnSpawned()  => _consumed = false;
        public void OnDespawned() { }
    }
}
