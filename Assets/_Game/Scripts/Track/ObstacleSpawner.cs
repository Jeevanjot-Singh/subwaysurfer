using System;
using System.Collections.Generic;
using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Track
{
    /// <summary>
    /// Populates a freshly placed chunk's obstacle slots with a beatable pattern. Difficulty
    /// (0..1) scales how many slots get filled, but the spawner guarantees at least one lane
    /// stays clear across any given Z row so the layout is always survivable.
    /// </summary>
    public sealed class ObstacleSpawner
    {
        private readonly GameConfigSO _config;
        private readonly Dictionary<Obstacle, ObjectPool<Obstacle>> _pools = new();
        private readonly Transform _container;

        public ObstacleSpawner(GameConfigSO config, Transform container)
        {
            _config = config;
            _container = container;
        }

        public void Populate(TrackChunk chunk, BiomeSO biome, float difficulty01, System.Random rng)
        {
            if (biome == null || biome.Obstacles.Count == 0) return;

            // Group slots by Z so we can keep at least one lane open per row.
            var rows = GroupByRow(chunk.ObstacleSlots);
            foreach (var row in rows)
            {
                // Never fill every lane in a row — leave one escape.
                int maxFill = Mathf.Max(0, row.Count - 1);
                int target = Mathf.RoundToInt(maxFill * difficulty01);
                Shuffle(row, rng);

                for (int i = 0; i < target && i < maxFill; i++)
                {
                    var slot = row[i];
                    var prefab = PickCompatible(biome, slot.Allowed, rng);
                    if (prefab == null || slot.Anchor == null) continue;
                    SpawnInto(chunk, slot, prefab);
                }
            }
        }

        private void SpawnInto(TrackChunk chunk, ObstacleSlot slot, Obstacle prefab)
        {
            var pool = _pools.TryGetValue(prefab, out var p)
                ? p
                : _pools[prefab] = new ObjectPool<Obstacle>(prefab, _container, prewarm: 4);

            var inst = pool.Get(slot.Anchor.position, slot.Anchor.rotation, chunk.transform);
            inst.ReturnToPool = o => pool.Release(o);
            chunk.TrackObstacle(inst);
        }

        private static Obstacle PickCompatible(BiomeSO biome, AvoidBy allowed, System.Random rng)
        {
            // Collect obstacles whose required avoidance matches the slot's allowance.
            _scratch.Clear();
            foreach (var o in biome.Obstacles)
                if (o != null && o.Avoidance == allowed) _scratch.Add(o);
            if (_scratch.Count == 0) return null;
            return _scratch[rng.Next(_scratch.Count)];
        }

        private static readonly List<Obstacle> _scratch = new();

        private static List<List<ObstacleSlot>> GroupByRow(List<ObstacleSlot> slots)
        {
            var rows = new Dictionary<int, List<ObstacleSlot>>();
            foreach (var s in slots)
            {
                if (s.Anchor == null) continue;
                int z = Mathf.RoundToInt(s.Anchor.localPosition.z); // bucket by ~1m rows
                if (!rows.TryGetValue(z, out var list)) rows[z] = list = new List<ObstacleSlot>();
                list.Add(s);
            }
            return new List<List<ObstacleSlot>>(rows.Values);
        }

        private static void Shuffle<T>(IList<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
