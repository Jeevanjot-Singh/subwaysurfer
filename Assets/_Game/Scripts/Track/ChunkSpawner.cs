using System.Collections.Generic;
using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Track
{
    /// <summary>
    /// Procedural, chunk-based infinite track. Keeps a window of chunks live ahead of the player,
    /// chains each new chunk onto the previous one's exit anchor, recycles chunks that fall behind,
    /// and rotates biomes by distance. All chunks and obstacles come from pools — no runtime
    /// Instantiate/Destroy once warmed.
    /// </summary>
    public sealed class ChunkSpawner : MonoBehaviour
    {
        [SerializeField] private TrackCatalogSO _catalog;
        [SerializeField] private GameConfigSO _gameConfig;
        [SerializeField] private Transform _player;
        [Tooltip("Optional fixed seed for reproducible runs (0 = derive from run).")]
        [SerializeField] private int _seed = 0;

        private readonly Dictionary<TrackChunk, ObjectPool<TrackChunk>> _chunkPools = new();
        private readonly LinkedList<TrackChunk> _active = new();
        private ObstacleSpawner _obstacleSpawner;
        private Transform _poolRoot;

        private System.Random _rng;
        private Vector3 _nextPos;
        private Quaternion _nextRot;
        private bool _running;

        /// <summary>Composition-root / bootstrap injection for the private serialized config.</summary>
        public void Bind(TrackCatalogSO catalog, GameConfigSO gameConfig, Transform player)
        {
            _catalog = catalog; _gameConfig = gameConfig; _player = player;
        }

        private void Awake()
        {
            _poolRoot = new GameObject("~ChunkPool").transform;
            _poolRoot.SetParent(transform, false);
            _obstacleSpawner = new ObstacleSpawner(_gameConfig, _poolRoot);
        }

        private void OnEnable()  => EventBus.Subscribe<GameStateChanged>(OnState);
        private void OnDisable() => EventBus.Unsubscribe<GameStateChanged>(OnState);

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Countdown) ResetTrack();
            _running = e.Current is GameState.Running or GameState.Countdown;
        }

        private void ResetTrack()
        {
            foreach (var c in _active) ReleaseChunk(c);
            _active.Clear();

            _rng = new System.Random(_seed != 0 ? _seed : System.Environment.TickCount);
            _nextPos = Vector3.zero;
            _nextRot = Quaternion.identity;

            for (int i = 0; i < _catalog.ChunksAhead; i++) SpawnNext();
        }

        private void Update()
        {
            if (!_running || _player == null) return;

            // Spawn ahead: keep the configured number of chunks in front of the player.
            while (_active.Count < _catalog.ChunksAhead) SpawnNext();

            // Recycle behind.
            while (_active.First != null &&
                   _active.First.Value.ExitPosition.z < _player.position.z - _catalog.DespawnBehind)
            {
                ReleaseChunk(_active.First.Value);
                _active.RemoveFirst();
            }
        }

        private void SpawnNext()
        {
            float distance = _nextPos.z;
            var biome = _catalog.BiomeForDistance(distance, _gameConfig.BiomeLength);
            var prefab = biome != null ? biome.PickChunk(_rng) : null;
            if (prefab == null) return;

            var pool = _chunkPools.TryGetValue(prefab, out var p)
                ? p
                : _chunkPools[prefab] = new ObjectPool<TrackChunk>(prefab, _poolRoot, prewarm: 2);

            var chunk = pool.Get(_nextPos, _nextRot);
            if (!chunk.TryGetComponent<PooledChunkTag>(out var tag))
                tag = chunk.gameObject.AddComponent<PooledChunkTag>();
            tag.Pool = pool;

            float difficulty = _gameConfig.ObstacleDensityByDistance.Evaluate(
                Mathf.Clamp01(distance / _gameConfig.DifficultyRampDistance));
            _obstacleSpawner.Populate(chunk, biome, difficulty, _rng);

            _active.AddLast(chunk);
            _nextPos = chunk.ExitPosition;
            _nextRot = chunk.ExitRotation;
        }

        private void ReleaseChunk(TrackChunk chunk)
        {
            // Find its pool by matching prefab is costly; instead store back-reference.
            if (chunk.TryGetComponent<PooledChunkTag>(out var tag) && tag.Pool != null)
                tag.Pool.Release(chunk);
            else
                chunk.gameObject.SetActive(false);
        }
    }

    /// <summary>Back-reference so a chunk knows which pool to return to. Added on first spawn.</summary>
    public sealed class PooledChunkTag : MonoBehaviour
    {
        public ObjectPool<TrackChunk> Pool;
    }
}
