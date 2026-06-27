using System;
using UnityEngine;

namespace Game.Avatar
{
    /// <summary>Persists up to N (default 5) avatar presets plus the "active" avatar used in
    /// gameplay. JSON in PlayerPrefs now; swap the read/write pair for Firebase later.</summary>
    public sealed class AvatarPresetStore
    {
        public const int MaxPresets = 5;
        private const string SlotKey = "avatar_preset_{0}";
        private const string ActiveKey = "avatar_active";

        public bool HasPreset(int slot) =>
            slot is >= 0 and < MaxPresets && PlayerPrefs.HasKey(string.Format(SlotKey, slot));

        public void Save(int slot, AvatarDefinition def)
        {
            if (slot < 0 || slot >= MaxPresets) throw new ArgumentOutOfRangeException(nameof(slot));
            PlayerPrefs.SetString(string.Format(SlotKey, slot), JsonUtility.ToJson(def));
            PlayerPrefs.Save();
        }

        public AvatarDefinition Load(int slot)
        {
            string json = PlayerPrefs.GetString(string.Format(SlotKey, slot), string.Empty);
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<AvatarDefinition>(json);
        }

        public void Delete(int slot)
        {
            PlayerPrefs.DeleteKey(string.Format(SlotKey, slot));
            PlayerPrefs.Save();
        }

        public void SetActive(AvatarDefinition def)
        {
            PlayerPrefs.SetString(ActiveKey, JsonUtility.ToJson(def));
            PlayerPrefs.Save();
        }

        public AvatarDefinition LoadActive()
        {
            string json = PlayerPrefs.GetString(ActiveKey, string.Empty);
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<AvatarDefinition>(json);
        }
    }
}
