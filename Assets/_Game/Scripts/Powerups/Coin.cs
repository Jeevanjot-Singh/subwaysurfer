using System;
using Game.Core;
using UnityEngine;

namespace Game.Powerups
{
    /// <summary>A poolable coin. Attraction + collection are driven by <see cref="CoinMagnet"/>;
    /// the coin itself only knows its value and how to return to its pool.</summary>
    public sealed class Coin : MonoBehaviour, IPoolable
    {
        [SerializeField] private int _value = 1;
        public int Value => _value;

        /// <summary>Set by the spawner so the magnet can recycle the coin on pickup.</summary>
        public Action<Coin> ReturnToPool;

        private bool _collected;

        public bool TryConsume()
        {
            if (_collected) return false;
            _collected = true;
            return true;
        }

        public void Despawn() => ReturnToPool?.Invoke(this);

        public void OnSpawned()  => _collected = false;
        public void OnDespawned() { }
    }
}
