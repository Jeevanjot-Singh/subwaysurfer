namespace Game.Core
{
    public enum ObstacleType
    {
        Train,            // full-height, lane-blocking — must switch lanes
        Barrier,          // jump over
        ConstructionBarrier,
        Scaffolding,      // slide under
        LowBarrier,       // slide under; running into it knocks you down (not instant death)
        Gap,              // jump across
        MovingVehicle
    }

    /// <summary>How the player is expected to clear an obstacle. Used by the spawner to place
    /// valid, beatable patterns and by the collision handler to classify near-misses.</summary>
    public enum AvoidBy { ChangeLane, Jump, Slide }

    public interface IObstacle
    {
        ObstacleType Type { get; }
        AvoidBy Avoidance { get; }
        /// <summary>If false, contact is a non-fatal stumble/knockdown rather than counting toward hits the normal way.</summary>
        bool CountsAsHit { get; }
    }

    /// <summary>A consumable defensive layer (Shield / Hoverboard). Queried by the collision
    /// handler before applying a hit so powerups stay decoupled from collision code.</summary>
    public interface IShield
    {
        /// <summary>Consume one charge if available. Returns true if the hit was absorbed.</summary>
        bool TryAbsorb();
    }

    public sealed class NullShield : IShield
    {
        public static readonly NullShield Instance = new();
        public bool TryAbsorb() => false;
    }
}
