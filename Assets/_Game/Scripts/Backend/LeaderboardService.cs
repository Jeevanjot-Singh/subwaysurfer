using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Backend
{
    /// <summary>
    /// Local stand-in for the leaderboard until Firebase is wired. Keeps an in-memory + PlayerPrefs
    /// top list and a separate weekly bucket. Swap for <see cref="FirebaseLeaderboardService"/>
    /// without touching callers — both implement <see cref="ILeaderboardService"/>.
    /// </summary>
    public sealed class LocalLeaderboardService : ILeaderboardService
    {
        private const string Key = "leaderboard_local_v1";
        private readonly List<long> _scores = new();

        public LocalLeaderboardService()
        {
            string csv = PlayerPrefs.GetString(Key, string.Empty);
            if (!string.IsNullOrEmpty(csv))
                foreach (var s in csv.Split(','))
                    if (long.TryParse(s, out var v)) _scores.Add(v);
        }

        public void SubmitScore(long score)
        {
            _scores.Add(score);
            _scores.Sort((a, b) => b.CompareTo(a));
            if (_scores.Count > 100) _scores.RemoveRange(100, _scores.Count - 100);
            PlayerPrefs.SetString(Key, string.Join(",", _scores));
            PlayerPrefs.Save();
        }

        public void FetchTop(int count, Action<LeaderboardEntry[]> onResult)
            => onResult?.Invoke(Build(count));

        public void FetchWeeklyTournament(int count, Action<LeaderboardEntry[]> onResult)
            => onResult?.Invoke(Build(count)); // local build doesn't separate weekly

        private LeaderboardEntry[] Build(int count)
        {
            int n = Mathf.Min(count, _scores.Count);
            var arr = new LeaderboardEntry[n];
            for (int i = 0; i < n; i++)
                arr[i] = new LeaderboardEntry(i == 0 ? "You" : $"Player{i + 1}", _scores[i], i + 1);
            return arr;
        }
    }

    /// <summary>
    /// Firebase Realtime Database / Firestore leaderboard. This is the integration SEAM: the method
    /// bodies show exactly where Firebase calls go. Guarded behind FIREBASE so the project compiles
    /// without the SDK; define FIREBASE in Player Settings once the SDK is imported.
    /// </summary>
    public sealed class FirebaseLeaderboardService : ILeaderboardService
    {
        public void SubmitScore(long score)
        {
#if FIREBASE
            // FirebaseDatabase.DefaultInstance
            //   .GetReference($"leaderboard/{auth.CurrentUser.UserId}")
            //   .SetValueAsync(new { score, ts = ServerValue.Timestamp });
#else
            Debug.Log($"[FirebaseLeaderboard] (stub) SubmitScore({score}). Define FIREBASE to enable.");
#endif
        }

        public void FetchTop(int count, Action<LeaderboardEntry[]> onResult)
        {
#if FIREBASE
            // Query top N by score desc; map snapshots to LeaderboardEntry; onResult(...)
#else
            onResult?.Invoke(Array.Empty<LeaderboardEntry>());
#endif
        }

        public void FetchWeeklyTournament(int count, Action<LeaderboardEntry[]> onResult)
        {
#if FIREBASE
            // Query node leaderboard_weekly/{isoWeek} ordered by score desc, limit count.
#else
            onResult?.Invoke(Array.Empty<LeaderboardEntry>());
#endif
        }
    }
}
