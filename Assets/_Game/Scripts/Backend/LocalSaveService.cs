using System;
using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Backend
{
    /// <summary>
    /// Device-local persistence (JSON in PlayerPrefs). Implements <see cref="ISaveService"/> so it
    /// is a drop-in for the Firebase-backed version later. Handles currency, XP→level progression,
    /// best score, and time-based key replenishment, publishing currency/level events on change.
    /// </summary>
    public sealed class LocalSaveService : ISaveService
    {
        private const string Key = "player_profile_v1";
        private readonly GameConfigSO _config;
        private PlayerData _data;

        public LocalSaveService(GameConfigSO config)
        {
            _config = config;
            Load();
        }

        public long BestScore => _data.BestScore;
        public long Coins => _data.Coins;
        public int Gems => _data.Gems;
        public int Keys => _data.Keys;
        public int Level => _data.Level;
        public long Xp => _data.Xp;

        public bool SubmitRunScore(long score)
        {
            bool best = score > _data.BestScore;
            if (best) _data.BestScore = score;
            Save();
            return best;
        }

        public void AddCurrency(long coins = 0, int gems = 0, int keys = 0)
        {
            _data.Coins = Math.Max(0, _data.Coins + coins);
            _data.Gems = Math.Max(0, _data.Gems + gems);
            _data.Keys = Mathf.Clamp(_data.Keys + keys, 0, _config.MaxKeys);
            Save();
            EventBus.Publish(new CurrencyChanged(_data.Coins, _data.Gems, _data.Keys));
        }

        public void AddXp(long xp)
        {
            if (xp <= 0) return;
            _data.Xp += xp;
            int newLevel = Mathf.Min(_config.MaxLevel, 1 + (int)(_data.Xp / _config.XpPerLevel));
            if (newLevel > _data.Level)
            {
                _data.Level = newLevel;
                EventBus.Publish(new LeveledUp(newLevel));
            }
            Save();
        }

        // ---- Keys: 1 replenishes per N minutes up to max -------------------------------------

        public DateTime? NextKeyRefillUtc
        {
            get
            {
                if (_data.Keys >= _config.MaxKeys) return null;
                return DateTime.FromBinary(_data.LastKeyRefillUtcBinary)
                       .AddMinutes(_config.KeyRefillMinutes);
            }
        }

        /// <summary>Call on app resume / menu open to grant any keys earned while away.</summary>
        public void ReconcileKeys(DateTime nowUtc)
        {
            if (_data.Keys >= _config.MaxKeys)
            {
                _data.LastKeyRefillUtcBinary = nowUtc.ToBinary();
                return;
            }

            var last = DateTime.FromBinary(_data.LastKeyRefillUtcBinary);
            double minutes = (nowUtc - last).TotalMinutes;
            int earned = (int)(minutes / _config.KeyRefillMinutes);
            if (earned <= 0) return;

            int before = _data.Keys;
            _data.Keys = Mathf.Min(_config.MaxKeys, _data.Keys + earned);
            // Advance the clock by the consumed intervals (keep remainder).
            _data.LastKeyRefillUtcBinary = last.AddMinutes(earned * _config.KeyRefillMinutes).ToBinary();
            if (_data.Keys != before)
            {
                Save();
                EventBus.Publish(new CurrencyChanged(_data.Coins, _data.Gems, _data.Keys));
            }
        }

        public bool TrySpendKey()
        {
            if (_data.Keys <= 0) return false;
            bool wasFull = _data.Keys >= _config.MaxKeys;
            _data.Keys--;
            if (wasFull) _data.LastKeyRefillUtcBinary = DateTime.UtcNow.ToBinary(); // start the timer
            Save();
            EventBus.Publish(new CurrencyChanged(_data.Coins, _data.Gems, _data.Keys));
            return true;
        }

        public bool TrySpendCoins(long amount)
        {
            if (_data.Coins < amount) return false;
            _data.Coins -= amount;
            Save();
            EventBus.Publish(new CurrencyChanged(_data.Coins, _data.Gems, _data.Keys));
            return true;
        }

        public void Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            _data = string.IsNullOrEmpty(json) ? PlayerData.NewProfile() : JsonUtility.FromJson<PlayerData>(json);
            ReconcileKeys(DateTime.UtcNow);
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        [Serializable]
        private struct PlayerData
        {
            public long BestScore;
            public long Coins;
            public int Gems;
            public int Keys;
            public int Level;
            public long Xp;
            public long LastKeyRefillUtcBinary;

            public static PlayerData NewProfile() => new()
            {
                BestScore = 0, Coins = 0, Gems = 0, Keys = 5, Level = 1, Xp = 0,
                LastKeyRefillUtcBinary = DateTime.UtcNow.ToBinary()
            };
        }
    }
}
