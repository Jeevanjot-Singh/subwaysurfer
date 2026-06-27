using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Implemented by pooled prefabs that want a callback on spawn/despawn.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }

    /// <summary>
    /// A prefab-backed object pool for a single component type. Eliminates runtime
    /// Instantiate/Destroy churn (and the GC spikes that come with it) for everything spawned
    /// mid-run: chunks, obstacles, coins, VFX. Inactive instances are parked under a container.
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _container;
        private readonly Stack<T> _idle = new();

        public ObjectPool(T prefab, Transform container, int prewarm = 0)
        {
            _prefab = prefab;
            _container = container;
            for (int i = 0; i < prewarm; i++)
            {
                var inst = CreateNew();
                inst.gameObject.SetActive(false);
                _idle.Push(inst);
            }
        }

        public int IdleCount => _idle.Count;

        public T Get(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            T inst = _idle.Count > 0 ? _idle.Pop() : CreateNew();
            var tr = inst.transform;
            tr.SetParent(parent, worldPositionStays: false);
            tr.SetPositionAndRotation(position, rotation);
            inst.gameObject.SetActive(true);
            if (inst is IPoolable p) p.OnSpawned();
            return inst;
        }

        public void Release(T inst)
        {
            if (inst == null) return;
            if (inst is IPoolable p) p.OnDespawned();
            inst.gameObject.SetActive(false);
            inst.transform.SetParent(_container, worldPositionStays: false);
            _idle.Push(inst);
        }

        private T CreateNew()
        {
            var inst = Object.Instantiate(_prefab, _container);
            return inst;
        }
    }
}
