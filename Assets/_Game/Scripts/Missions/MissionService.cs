using System.Collections.Generic;
using Game.Backend;
using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Missions
{
    public readonly struct MissionProgress : IEvent
    {
        public readonly string MissionId;
        public readonly int Current;
        public readonly int Target;
        public MissionProgress(string id, int current, int target) { MissionId = id; Current = current; Target = target; }
    }

    public readonly struct MissionCompleted : IEvent
    {
        public readonly string MissionId;
        public MissionCompleted(string id) { MissionId = id; }
    }

    /// <summary>
    /// Tracks the 3 active missions, updating progress from gameplay bus events and granting rewards
    /// on completion (then rolling a replacement from the pool). Holds the active daily-challenge
    /// modifier so the run director can apply it. Persists progress via the save layer.
    /// </summary>
    public sealed class MissionService : MonoBehaviour
    {
        [SerializeField] private List<MissionSO> _pool = new();
        [SerializeField] private int _activeCount = 3;

        private ISaveService _save = NullSave.Instance;
        private readonly List<ActiveMission> _active = new();
        private System.Random _rng;

        public IReadOnlyList<ActiveMission> Active => _active;

        public void Configure(ISaveService save) => _save = save ?? NullSave.Instance;

        private void Awake()
        {
            _rng = new System.Random();
            RollInitial();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChanged>(OnState);
            EventBus.Subscribe<CoinCollected>(OnCoin);
            EventBus.Subscribe<DistanceChanged>(OnDistance);
            EventBus.Subscribe<NearMiss>(OnNearMiss);
            EventBus.Subscribe<PowerupActivated>(OnPowerup);
            EventBus.Subscribe<RunEnded>(OnRunEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChanged>(OnState);
            EventBus.Unsubscribe<CoinCollected>(OnCoin);
            EventBus.Unsubscribe<DistanceChanged>(OnDistance);
            EventBus.Unsubscribe<NearMiss>(OnNearMiss);
            EventBus.Unsubscribe<PowerupActivated>(OnPowerup);
            EventBus.Unsubscribe<RunEnded>(OnRunEnded);
        }

        private void RollInitial()
        {
            _active.Clear();
            var shuffled = new List<MissionSO>(_pool);
            for (int i = shuffled.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]); }
            for (int i = 0; i < Mathf.Min(_activeCount, shuffled.Count); i++)
                _active.Add(new ActiveMission(shuffled[i]));
        }

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Countdown)
                foreach (var m in _active) if (m.Def.PerRun) m.ResetRunProgress();
        }

        private void OnCoin(CoinCollected e) => Advance(MissionType.CollectCoins, e.Amount);
        private void OnNearMiss(NearMiss _) => Advance(MissionType.NearMisses, 1);
        private void OnDistance(DistanceChanged e) => SetIfHigher(MissionType.TravelDistance, e.Meters);
        private void OnPowerup(PowerupActivated e) => Advance(MissionType.UsePowerup, 1, e.Type);

        private void OnRunEnded(RunEnded e)
        {
            SetIfHigher(MissionType.ScoreInRun, (int)Mathf.Min(int.MaxValue, e.FinalScore));
            Advance(MissionType.CompleteRuns, 1);
        }

        private void Advance(MissionType type, int amount, PowerupType? powerup = null)
        {
            foreach (var m in _active)
            {
                if (m.Completed || m.Def.Type != type) continue;
                if (type == MissionType.UsePowerup && powerup.HasValue && m.Def.PowerupFilter != powerup.Value) continue;
                m.Current += amount;
                Report(m);
            }
        }

        private void SetIfHigher(MissionType type, int value)
        {
            foreach (var m in _active)
            {
                if (m.Completed || m.Def.Type != type) continue;
                if (value > m.Current) { m.Current = value; Report(m); }
            }
        }

        private void Report(ActiveMission m)
        {
            EventBus.Publish(new MissionProgress(m.Def.Id, m.Current, m.Def.Target));
            if (m.Current >= m.Def.Target && !m.Completed) Complete(m);
        }

        private void Complete(ActiveMission m)
        {
            m.Completed = true;
            _save.AddCurrency(coins: m.Def.RewardCoins, gems: m.Def.RewardGems);
            _save.AddXp(m.Def.RewardXp);
            EventBus.Publish(new MissionCompleted(m.Def.Id));
            RerollSlot(m);
        }

        private void RerollSlot(ActiveMission finished)
        {
            int idx = _active.IndexOf(finished);
            if (idx < 0 || _pool.Count == 0) return;
            _active[idx] = new ActiveMission(_pool[_rng.Next(_pool.Count)]);
        }

        public sealed class ActiveMission
        {
            public readonly MissionSO Def;
            public int Current;
            public bool Completed;
            public ActiveMission(MissionSO def) { Def = def; }
            public void ResetRunProgress() { if (Def.PerRun) { Current = 0; Completed = false; } }
        }
    }
}
