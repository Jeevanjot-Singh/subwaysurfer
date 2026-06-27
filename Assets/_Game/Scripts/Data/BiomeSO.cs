using System.Collections.Generic;
using Game.Track;
using UnityEngine;

namespace Game.Data
{
    /// <summary>A themed environment (city, subway, neon, forest, ruins, space…). Holds the chunk
    /// prefabs that may chain within it and the obstacle prefabs valid for the theme.</summary>
    [CreateAssetMenu(menuName = "Game/Biome", fileName = "Biome")]
    public sealed class BiomeSO : ScriptableObject
    {
        public string DisplayName = "City Streets";

        [Tooltip("Weighted pool of chunk prefabs that compose this biome.")]
        public List<WeightedChunk> Chunks = new();

        [Tooltip("Obstacle prefabs available in this biome.")]
        public List<Obstacle> Obstacles = new();

        [System.Serializable]
        public struct WeightedChunk
        {
            public TrackChunk Prefab;
            [Min(0.01f)] public float Weight;
        }

        public TrackChunk PickChunk(System.Random rng)
        {
            float total = 0f;
            foreach (var c in Chunks) total += c.Weight;
            float r = (float)rng.NextDouble() * total;
            foreach (var c in Chunks)
            {
                r -= c.Weight;
                if (r <= 0f) return c.Prefab;
            }
            return Chunks.Count > 0 ? Chunks[0].Prefab : null;
        }
    }

    /// <summary>Ordered list of biomes the run cycles through, plus global track settings.</summary>
    [CreateAssetMenu(menuName = "Game/Track Catalog", fileName = "TrackCatalog")]
    public sealed class TrackCatalogSO : ScriptableObject
    {
        public List<BiomeSO> Biomes = new();
        [Tooltip("How many chunks to keep live ahead of the player.")]
        public int ChunksAhead = 6;
        [Tooltip("How far behind the player a chunk persists before recycling, in meters.")]
        public float DespawnBehind = 40f;

        public BiomeSO BiomeForDistance(float meters, float biomeLength)
        {
            if (Biomes.Count == 0) return null;
            int index = Mathf.FloorToInt(meters / Mathf.Max(1f, biomeLength)) % Biomes.Count;
            return Biomes[index];
        }
    }
}
