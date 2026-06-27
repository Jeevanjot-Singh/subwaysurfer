using System;

namespace Game.Backend
{
    /// <summary>Persisted player profile. Concrete stores: local (PlayerPrefs/JSON) and remote
    /// (Firebase). Gameplay code depends only on this interface.</summary>
    public interface ISaveService
    {
        long BestScore { get; }
        long Coins { get; }
        int Gems { get; }
        int Keys { get; }
        int Level { get; }
        long Xp { get; }

        /// <summary>Records a finished run. Returns true if it beat the stored best.</summary>
        bool SubmitRunScore(long score);

        void AddCurrency(long coins = 0, int gems = 0, int keys = 0);
        void AddXp(long xp);

        /// <summary>UTC time the next key will replenish, if below max.</summary>
        DateTime? NextKeyRefillUtc { get; }

        void Save();
        void Load();
    }

    public interface ILeaderboardService
    {
        void SubmitScore(long score);
        void FetchTop(int count, Action<LeaderboardEntry[]> onResult);
        void FetchWeeklyTournament(int count, Action<LeaderboardEntry[]> onResult);
    }

    public readonly struct LeaderboardEntry
    {
        public readonly string PlayerName;
        public readonly long Score;
        public readonly int Rank;
        public LeaderboardEntry(string playerName, long score, int rank)
        {
            PlayerName = playerName; Score = score; Rank = rank;
        }
    }
}
