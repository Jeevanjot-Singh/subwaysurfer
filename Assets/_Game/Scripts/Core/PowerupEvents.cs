namespace Game.Core
{
    public enum PowerupType
    {
        Jetpack,         // 10s — fly above the track, coins auto-collected
        Hoverboard,      // 30s — absorbs 1 crash, faster lane switch
        Magnet,          // 15s — 3× coin radius
        ScoreMultiplier, // 30s — ×2 score
        Shield,          // 1 hit — blocks 1 collision
        SpeedBoost,      // 5s  — ×1.8 speed
        SuperJump        // 3 uses — 2.5× jump height (double-jump)
    }

    public readonly struct PowerupPicked : IEvent
    {
        public readonly PowerupType Type;
        public PowerupPicked(PowerupType type) { Type = type; }
    }

    public readonly struct PowerupActivated : IEvent
    {
        public readonly PowerupType Type;
        public readonly float Duration;     // seconds; 0 for charge-based (Shield, SuperJump)
        public readonly int Charges;        // >0 for charge-based
        public PowerupActivated(PowerupType type, float duration, int charges)
        {
            Type = type; Duration = duration; Charges = charges;
        }
    }

    public readonly struct PowerupExpired : IEvent
    {
        public readonly PowerupType Type;
        public PowerupExpired(PowerupType type) { Type = type; }
    }

    /// <summary>Fired every frame an active timed powerup is running, for the HUD countdown ring.</summary>
    public readonly struct PowerupTick : IEvent
    {
        public readonly PowerupType Type;
        public readonly float Remaining01;  // 1 -> 0
        public PowerupTick(PowerupType type, float remaining01) { Type = type; Remaining01 = remaining01; }
    }
}
