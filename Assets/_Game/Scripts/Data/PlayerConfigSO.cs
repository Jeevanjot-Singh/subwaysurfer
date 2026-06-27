using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// All character-controller tuning. Designers edit this asset; no movement value is hard-coded.
    /// Defaults below mirror the design spec exactly.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfigSO : ScriptableObject
    {
        [Header("Lanes")]
        [Tooltip("World-space distance between adjacent lane centers.")]
        public float LaneWidth = 2.5f;
        [Tooltip("Time to lerp between lanes.")]
        public float LaneChangeTime = 0.15f;
        [Tooltip("Eased lane-change curve (0..1 -> 0..1). Slight ease-out feels tighter than linear.")]
        public AnimationCurve LaneChangeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Tooltip("Max body lean (degrees) at the midpoint of a lane change.")]
        public float LaneTiltDegrees = 12f;

        [Header("Jump")]
        [Tooltip("Peak height of a normal jump, in meters.")]
        public float JumpHeight = 2.2f;
        [Tooltip("Time from launch to apex, in seconds. Drives the derived gravity.")]
        public float TimeToApex = 0.38f;
        [Tooltip("Extra gravity multiplier while falling — gives a snappy, controlled descent.")]
        public float FallGravityMultiplier = 1.7f;
        [Tooltip("Vertical-velocity threshold (abs) under which apex hang-time engages.")]
        public float ApexVelocityThreshold = 1.5f;
        [Tooltip("Gravity multiplier applied near the apex for floaty hang-time. <1 = floatier.")]
        public float ApexHangGravityMultiplier = 0.35f;
        [Tooltip("Duration of reduced gravity at the apex.")]
        public float ApexHangTime = 0.1f;

        [Header("Jump — assists")]
        [Tooltip("Grace window to still jump just after leaving a ledge.")]
        public float CoyoteTime = 0.08f;
        [Tooltip("Window before landing in which a jump input is buffered and auto-fired on land.")]
        public float JumpBufferTime = 0.1f;
        public bool DoubleJumpUnlocked = false;   // enabled by Super-Jump powerup
        [Tooltip("Multiplier on jump height for the second (double) jump.")]
        public float DoubleJumpHeightScale = 0.85f;

        [Header("Slide")]
        public float SlideDuration = 0.6f;
        [Tooltip("Collider height as a fraction of standing height while sliding.")]
        [Range(0.1f, 1f)] public float SlideHeightFraction = 0.4f;
        [Tooltip("Earliest point in a slide the player may jump-cancel out of it.")]
        public float SlideJumpCancelAfter = 0.3f;

        [Header("Collision")]
        [Tooltip("Hits the player can absorb before knockdown (stumble, stumble, knockdown = 3).")]
        public int MaxHits = 3;
        [Tooltip("Forward speed penalty (m/s) applied on a non-fatal stumble.")]
        public float StumbleSpeedPenalty = 4f;
        [Tooltip("Seconds of invulnerability after a stumble so one obstacle can't double-hit.")]
        public float PostHitInvulnerability = 0.6f;

        [Header("Collider")]
        public float StandingHeight = 1.8f;
        public float StandingRadius = 0.35f;

        // ---- Derived physics ------------------------------------------------------------------

        /// <summary>Gravity (negative, m/s²) derived so the jump arc hits <see cref="JumpHeight"/>
        /// at <see cref="TimeToApex"/>. h = ½·g·t²  ->  g = 2h / t².</summary>
        public float RisingGravity => -(2f * JumpHeight) / (TimeToApex * TimeToApex);

        /// <summary>Initial upward velocity to reach the apex: v = g·t (g negative -> v positive).</summary>
        public float JumpVelocity => Mathf.Abs(RisingGravity) * TimeToApex;
    }
}
