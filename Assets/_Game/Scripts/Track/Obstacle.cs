using System;
using Game.Core;
using UnityEngine;

namespace Game.Track
{
    /// <summary>
    /// Runtime obstacle. Implements <see cref="IObstacle"/> so the player's collision handler can
    /// classify it without knowing concrete types. Pooled: a despawn callback returns it to its
    /// owning pool via the <see cref="ReturnToPool"/> delegate the spawner wires up.
    /// </summary>
    public sealed class Obstacle : MonoBehaviour, IObstacle, IPoolable
    {
        [SerializeField] private ObstacleType _type = ObstacleType.Barrier;
        [SerializeField] private AvoidBy _avoidance = AvoidBy.Jump;
        [Tooltip("Low barriers / scaffolding cause a knockdown-style stumble rather than counting as a clean hit.")]
        [SerializeField] private bool _countsAsHit = true;

        public ObstacleType Type => _type;
        public AvoidBy Avoidance => _avoidance;
        public bool CountsAsHit => _countsAsHit;

        /// <summary>Set by the spawner; returns this instance to the correct pool.</summary>
        public Action<Obstacle> ReturnToPool;

        public void Despawn() => ReturnToPool?.Invoke(this);

        public void OnSpawned() { }
        public void OnDespawned() { }
    }
}
