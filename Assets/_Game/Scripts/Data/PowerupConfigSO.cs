using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Data
{
    /// <summary>Tuning for all powerups, keyed by type. Durations/charges mirror the design table.</summary>
    [CreateAssetMenu(menuName = "Game/Powerup Config", fileName = "PowerupConfig")]
    public sealed class PowerupConfigSO : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public PowerupType Type;
            [Tooltip("Seconds for timed powerups; ignored for charge-based.")]
            public float Duration;
            [Tooltip("Charges for hit/use-based powerups (Shield=1, SuperJump=3); 0 if timed.")]
            public int Charges;
            [Tooltip("Magnitude — speed×, jump×, magnet×, score× — meaning depends on Type.")]
            public float Magnitude;
        }

        public List<Entry> Entries = new()
        {
            new Entry { Type = PowerupType.Jetpack,         Duration = 10f, Charges = 0, Magnitude = 1f },
            new Entry { Type = PowerupType.Hoverboard,      Duration = 30f, Charges = 1, Magnitude = 1.5f },
            new Entry { Type = PowerupType.Magnet,          Duration = 15f, Charges = 0, Magnitude = 3f },
            new Entry { Type = PowerupType.ScoreMultiplier, Duration = 30f, Charges = 0, Magnitude = 2f },
            new Entry { Type = PowerupType.Shield,          Duration = 0f,  Charges = 1, Magnitude = 1f },
            new Entry { Type = PowerupType.SpeedBoost,      Duration = 5f,  Charges = 0, Magnitude = 1.8f },
            new Entry { Type = PowerupType.SuperJump,       Duration = 0f,  Charges = 3, Magnitude = 2.5f },
        };

        public bool TryGet(PowerupType type, out Entry entry)
        {
            foreach (var e in Entries)
                if (e.Type == type) { entry = e; return true; }
            entry = default;
            return false;
        }
    }
}
