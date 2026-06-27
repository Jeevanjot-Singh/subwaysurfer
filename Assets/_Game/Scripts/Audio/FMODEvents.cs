namespace Game.Audio
{
    /// <summary>Central registry of FMOD event paths so string literals aren't scattered around.
    /// These must match the event paths authored in the FMOD Studio project.</summary>
    public static class FMODEvents
    {
        public const string CoinCollect   = "event:/SFX/CoinCollect";
        public const string Jump          = "event:/SFX/Jump";
        public const string DoubleJump    = "event:/SFX/DoubleJump";
        public const string Land          = "event:/SFX/Land";
        public const string Slide         = "event:/SFX/Slide";
        public const string Stumble       = "event:/SFX/Stumble";
        public const string Knockdown     = "event:/SFX/Knockdown";
        public const string NearMiss      = "event:/SFX/NearMissWhoosh";
        public const string PowerupPickup = "event:/SFX/PowerupPickup";
        public const string ButtonClick   = "event:/UI/Click";
        public const string LevelUp       = "event:/UI/LevelUp";
    }
}
