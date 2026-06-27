using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Track
{
    public enum ChunkShape { Straight, LeftCurve, RightCurve, Uphill, Downhill, Bridge, Tunnel, Rooftop }

    /// <summary>
    /// Authoring contract for a chunk prefab. A level designer builds the visual mesh, then:
    ///  • sets <see cref="Length"/> to the chunk's Z extent,
    ///  • places an empty at <see cref="ExitAnchor"/> where the next chunk should connect,
    ///  • drops <see cref="ObstacleSlot"/> empties at valid obstacle positions (tagged with lane),
    ///  • drops coin-line markers if desired.
    /// The spawner reads these; it never hard-codes positions.
    /// </summary>
    public sealed class TrackChunk : MonoBehaviour, IPoolable
    {
        [Header("Geometry")]
        public ChunkShape Shape = ChunkShape.Straight;
        [Tooltip("Z length of this chunk in meters.")]
        public float Length = 30f;
        [Tooltip("Local transform marking where the NEXT chunk's origin should snap.")]
        public Transform ExitAnchor;

        [Header("Spawn slots")]
        public List<ObstacleSlot> ObstacleSlots = new();
        public List<Transform> CoinLineMarkers = new();

        [Tooltip("Biome this chunk belongs to. The spawner only chains chunks of the active biome.")]
        public string Biome = "City";

        // Obstacles spawned into this chunk, returned to their pools on despawn.
        private readonly List<Obstacle> _activeObstacles = new();

        /// <summary>World-space connection point for the next chunk (falls back to length along +Z).</summary>
        public Vector3 ExitPosition =>
            ExitAnchor != null ? ExitAnchor.position : transform.position + transform.forward * Length;

        public Quaternion ExitRotation =>
            ExitAnchor != null ? ExitAnchor.rotation : transform.rotation;

        public void TrackObstacle(Obstacle o) => _activeObstacles.Add(o);

        public void OnSpawned() { }

        public void OnDespawned()
        {
            for (int i = 0; i < _activeObstacles.Count; i++)
                if (_activeObstacles[i] != null) _activeObstacles[i].Despawn();
            _activeObstacles.Clear();
        }
    }

    [System.Serializable]
    public struct ObstacleSlot
    {
        [Tooltip("Local position empty where an obstacle may spawn.")]
        public Transform Anchor;
        [Tooltip("Which lane this slot occupies (0=left,1=center,2=right). -1 = spans all lanes.")]
        public int Lane;
        [Tooltip("Restrict what kind of obstacle may go here (e.g. only slide-unders in low tunnels).")]
        public AvoidBy Allowed;
    }
}
