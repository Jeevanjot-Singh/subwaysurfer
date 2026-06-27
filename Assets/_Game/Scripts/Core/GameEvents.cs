using UnityEngine;

namespace Game.Core
{
    // ---- Lifecycle ----------------------------------------------------------------------------

    public readonly struct GameStateChanged : IEvent
    {
        public readonly GameState Previous;
        public readonly GameState Current;
        public GameStateChanged(GameState previous, GameState current)
        {
            Previous = previous;
            Current = current;
        }
    }

    public readonly struct RunStarted : IEvent { }

    public readonly struct RunEnded : IEvent
    {
        public readonly long FinalScore;
        public readonly float DistanceMeters;
        public readonly int CoinsCollected;
        public readonly bool IsNewBest;
        public RunEnded(long finalScore, float distanceMeters, int coinsCollected, bool isNewBest)
        {
            FinalScore = finalScore;
            DistanceMeters = distanceMeters;
            CoinsCollected = coinsCollected;
            IsNewBest = isNewBest;
        }
    }

    // ---- Player -------------------------------------------------------------------------------

    public enum LaneMove { Left, Right }

    public readonly struct PlayerLaneChanged : IEvent
    {
        public readonly int Lane;          // 0 = left, 1 = center, 2 = right
        public readonly LaneMove Direction;
        public PlayerLaneChanged(int lane, LaneMove direction) { Lane = lane; Direction = direction; }
    }

    public readonly struct PlayerJumped : IEvent
    {
        public readonly bool IsDoubleJump;
        public PlayerJumped(bool isDoubleJump) { IsDoubleJump = isDoubleJump; }
    }

    public readonly struct PlayerLanded : IEvent { }
    public readonly struct PlayerSlideStarted : IEvent { }
    public readonly struct PlayerSlideEnded : IEvent { }

    /// <summary>One of the 3-hit collision steps. Stumble (non-fatal) or the final knockdown.</summary>
    public readonly struct PlayerHit : IEvent
    {
        public readonly int HitsRemaining;   // 0 => this hit was the knockdown
        public readonly Vector3 ImpactPoint;
        public readonly bool ShieldAbsorbed;
        public PlayerHit(int hitsRemaining, Vector3 impactPoint, bool shieldAbsorbed)
        {
            HitsRemaining = hitsRemaining;
            ImpactPoint = impactPoint;
            ShieldAbsorbed = shieldAbsorbed;
        }
    }

    public readonly struct PlayerKnockdown : IEvent
    {
        public readonly Vector3 ImpactPoint;
        public PlayerKnockdown(Vector3 impactPoint) { ImpactPoint = impactPoint; }
    }

    // ---- Pickups / scoring --------------------------------------------------------------------

    public readonly struct CoinCollected : IEvent
    {
        public readonly int Amount;       // already multiplier-adjusted
        public readonly int StreakCount;
        public CoinCollected(int amount, int streakCount) { Amount = amount; StreakCount = streakCount; }
    }

    public readonly struct NearMiss : IEvent
    {
        public readonly int BonusPoints;
        public NearMiss(int bonusPoints) { BonusPoints = bonusPoints; }
    }

    public readonly struct ScoreChanged : IEvent
    {
        public readonly long Score;
        public readonly int ActiveMultiplier;
        public ScoreChanged(long score, int activeMultiplier) { Score = score; ActiveMultiplier = activeMultiplier; }
    }

    public readonly struct SpeedChanged : IEvent
    {
        public readonly float Speed;
        public SpeedChanged(float speed) { Speed = speed; }
    }

    public readonly struct DistanceChanged : IEvent
    {
        public readonly int Meters;
        public DistanceChanged(int meters) { Meters = meters; }
    }

    public readonly struct ScoreMultiplierChanged : IEvent
    {
        public readonly int Multiplier;     // 1 normal, 2/3/5 with upgrades/powerups
        public ScoreMultiplierChanged(int multiplier) { Multiplier = multiplier; }
    }

    // ---- Progression --------------------------------------------------------------------------

    public readonly struct LeveledUp : IEvent
    {
        public readonly int NewLevel;
        public LeveledUp(int newLevel) { NewLevel = newLevel; }
    }

    public readonly struct CurrencyChanged : IEvent
    {
        public readonly long Coins;
        public readonly int Gems;
        public readonly int Keys;
        public CurrencyChanged(long coins, int gems, int keys) { Coins = coins; Gems = gems; Keys = keys; }
    }
}
