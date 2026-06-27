using UnityEngine;

namespace Game.Data
{
    /// <summary>Global run tuning: speed ramp, scoring weights, near-miss, currency rules.</summary>
    [CreateAssetMenu(menuName = "Game/Game Config", fileName = "GameConfig")]
    public sealed class GameConfigSO : ScriptableObject
    {
        [Header("Speed")]
        public float BaseSpeed = 8f;
        [Tooltip("Speed added per ramp interval.")]
        public float SpeedRampAmount = 0.5f;
        [Tooltip("Distance (m) between each speed increase.")]
        public float SpeedRampInterval = 200f;
        public float MaxSpeed = 28f;
        [Tooltip("Speed-burst powerup multiplier.")]
        public float SpeedBurstMultiplier = 1.8f;

        [Header("Near-miss")]
        [Tooltip("Pass within this many units of an obstacle to score a near-miss.")]
        public float NearMissDistance = 0.3f;
        public int NearMissBonus = 10;

        [Header("Scoring weights")]
        [Tooltip("final = (distance*speedMult + nearMiss*10 + coins*coinScore + missionBonus) * activeMult")]
        public int CoinScoreValue = 2;
        [Tooltip("Score multiplier as a function of normalized speed (0=base,1=max).")]
        public AnimationCurve SpeedScoreMultiplier = AnimationCurve.Linear(0, 1f, 1f, 2f);

        [Header("Coins / streak")]
        public float MagnetBaseRadius = 3f;
        public float MagnetPowerupRadiusMultiplier = 2f;
        [Tooltip("Coins in quick succession before the streak counter shows.")]
        public int CoinStreakThreshold = 10;
        [Tooltip("Seconds without a coin before the streak resets.")]
        public float CoinStreakTimeout = 1.5f;

        [Header("Progression")]
        public int XpPerScore = 100;        // XP = score / this
        public int XpPerLevel = 1000;
        public int MaxLevel = 50;

        [Header("Currency")]
        public int MaxKeys = 5;
        public float KeyRefillMinutes = 30f;

        [Header("Difficulty")]
        [Tooltip("Obstacle density (0..1) as a function of normalized distance into the run.")]
        public AnimationCurve ObstacleDensityByDistance = AnimationCurve.EaseInOut(0, 0.25f, 1f, 0.85f);
        [Tooltip("Distance (m) at which density curve reaches its '1' input.")]
        public float DifficultyRampDistance = 3000f;
        [Tooltip("Meters between biome transitions.")]
        public float BiomeLength = 2000f;

        public float NormalizedSpeed(float speed) =>
            Mathf.InverseLerp(BaseSpeed, MaxSpeed, speed);

        public float SpeedAtDistance(float meters)
        {
            float steps = Mathf.Floor(meters / SpeedRampInterval);
            return Mathf.Min(MaxSpeed, BaseSpeed + steps * SpeedRampAmount);
        }
    }
}
