using Game.Core;
using UnityEngine;

namespace Game.Data
{
    public enum MissionType
    {
        CollectCoins,       // accumulate coins
        TravelDistance,     // reach distance (m)
        UsePowerup,         // use a specific powerup N times
        NearMisses,         // perform N near-misses
        ScoreInRun,         // reach a score in a single run
        CompleteRuns        // finish N runs
    }

    public enum DailyModifier { None, CoinRush, ObstacleOverload, LowGravity }

    [CreateAssetMenu(menuName = "Game/Mission", fileName = "Mission")]
    public sealed class MissionSO : ScriptableObject
    {
        public string Id;
        [TextArea] public string Description = "Collect 500 coins in one run";
        public MissionType Type;
        [Tooltip("For UsePowerup missions, which powerup counts.")]
        public PowerupType PowerupFilter = PowerupType.Jetpack;
        public int Target = 500;
        [Tooltip("If true, progress resets each run (e.g. 'in one run').")]
        public bool PerRun = true;

        [Header("Reward")]
        public int RewardCoins;
        public int RewardGems;
        public int RewardXp = 100;
    }

    /// <summary>The daily challenge: a special run modifier + a headline mission for the day.</summary>
    [CreateAssetMenu(menuName = "Game/Daily Challenge", fileName = "DailyChallenge")]
    public sealed class DailyChallengeSO : ScriptableObject
    {
        public DailyModifier Modifier = DailyModifier.CoinRush;
        public MissionSO Mission;
        [Tooltip("Gravity scale applied when Modifier == LowGravity.")]
        public float LowGravityScale = 0.5f;
        [Tooltip("Coin multiplier when Modifier == CoinRush.")]
        public int CoinRushMultiplier = 3;
        [Tooltip("Obstacle density boost when Modifier == ObstacleOverload.")]
        public float ObstacleOverloadBoost = 1.5f;
    }
}
