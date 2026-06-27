using System;
using System.Collections.Generic;
using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Avatar
{
    public readonly struct AvatarChanged : IEvent
    {
        public readonly AvatarDefinition Definition;
        public AvatarChanged(AvatarDefinition def) { Definition = def; }
    }

    /// <summary>Raised when the player taps "Play" / exports — gameplay spawns this avatar.</summary>
    public readonly struct AvatarExported : IEvent
    {
        public readonly AvatarDefinition Definition;
        public AvatarExported(AvatarDefinition def) { Definition = def; }
    }

    /// <summary>Fired to make the live preview do a "try-on" spin when a new item is applied.</summary>
    public readonly struct AvatarTryOnSpin : IEvent { }

    /// <summary>
    /// Editing session for the avatar creator. Owns the working <see cref="AvatarDefinition"/>,
    /// pushes live changes to the <see cref="AvatarBuilder"/>, manages the 5 preset slots, and
    /// produces a random-but-valid avatar. The UI layer mutates <see cref="Current"/> and calls
    /// <see cref="Refresh"/> (or the typed helpers, which refresh for you).
    /// </summary>
    public sealed class AvatarCreator : MonoBehaviour
    {
        [SerializeField] private AvatarCatalogSO _catalog;
        [SerializeField] private AvatarBuilder _builder;

        private readonly AvatarPresetStore _store = new();
        public AvatarDefinition Current { get; private set; }
        public AvatarCatalogSO Catalog => _catalog;

        private void Start()
        {
            Current = _store.LoadActive() ?? Default();
            Refresh();
        }

        /// <summary>Re-apply the working copy to the live mesh and notify the UI.</summary>
        public void Refresh()
        {
            _builder.Apply(Current);
            EventBus.Publish(new AvatarChanged(Current));
        }

        // ---- Typed edit helpers (each applies + refreshes; "try-on" spin for equip changes) ----

        public void SetFaceShape(FaceShape shape, float blend)
        {
            Current.FaceShape = shape; Current.FaceShapeBlend = Mathf.Clamp01(blend); Refresh();
        }

        public void SetSkinTone(Color c)   { Current.SkinTone = c; Refresh(); }
        public void SetHair(string hairId)
        {
            Current.HairStyleId = hairId; Refresh();
            EventBus.Publish(new AvatarTryOnSpin());
        }

        public void EquipClothing(ClothingSlot slot, string itemId, Color color, Color secondary, PatternType pattern)
        {
            Current.Clothing.RemoveAll(c => c.Slot == slot);
            if (!string.IsNullOrEmpty(itemId))
                Current.Clothing.Add(new EquippedClothing { Slot = slot, ItemId = itemId, Color = color, SecondaryColor = secondary, Pattern = pattern });
            Refresh();
            EventBus.Publish(new AvatarTryOnSpin());
        }

        public void EquipAccessory(AccessorySlot slot, string itemId, Color color)
        {
            Current.Accessories.RemoveAll(a => a.Slot == slot);
            if (!string.IsNullOrEmpty(itemId))
                Current.Accessories.Add(new EquippedAccessory { Slot = slot, ItemId = itemId, Color = color });
            Refresh();
            EventBus.Publish(new AvatarTryOnSpin());
        }

        // ---- Presets ---------------------------------------------------------------------------

        public bool HasPreset(int slot) => _store.HasPreset(slot);
        public void SavePreset(int slot) => _store.Save(slot, Current);
        public void LoadPreset(int slot)
        {
            var def = _store.Load(slot);
            if (def == null) return;
            Current = def;
            Refresh();
        }
        public void DeletePreset(int slot) => _store.Delete(slot);

        // ---- Export to gameplay ----------------------------------------------------------------

        /// <summary>One-tap export: persist as the active avatar and broadcast for the runner.</summary>
        public AvatarDefinition Export()
        {
            var exported = Current.Clone();
            _store.SetActive(exported);
            EventBus.Publish(new AvatarExported(exported));
            return exported;
        }

        // ---- Randomizer ------------------------------------------------------------------------

        public void Randomize(int? seed = null)
        {
            var rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            var d = new AvatarDefinition
            {
                FaceShape = (FaceShape)rng.Next(0, 5),
                FaceShapeBlend = (float)rng.NextDouble(),
                SkinTone = Pick(_catalog.SkinTones, rng, new Color(0.85f, 0.68f, 0.55f)),
                EyeShape = rng.Next(0, Mathf.Max(1, _catalog.EyeShapeKeys.Length)),
                IrisColor = Pick(_catalog.IrisColors, rng, Color.blue),
                PupilDilation = (float)rng.NextDouble(),
                EyebrowShape = rng.Next(0, Mathf.Max(1, _catalog.EyebrowShapeKeys.Length)),
                EyebrowThickness = (float)rng.NextDouble(),
                EyebrowArch = (float)rng.NextDouble(),
                EyebrowColor = Pick(_catalog.HairColors, rng, Color.black),
                NoseShape = rng.Next(0, Mathf.Max(1, _catalog.NoseShapeKeys.Length)),
                NoseSize = (float)rng.NextDouble(),
                MouthShape = rng.Next(0, Mathf.Max(1, _catalog.MouthShapeKeys.Length)),
                LipFullness = (float)rng.NextDouble(),
                LipColor = new Color(0.8f, 0.4f + 0.2f * (float)rng.NextDouble(), 0.4f),
                JawWidth = (float)rng.NextDouble(),
                ChinSharpness = (float)rng.NextDouble(),
                EarShape = rng.Next(0, Mathf.Max(1, _catalog.EarShapeKeys.Length)),
                Freckles = rng.NextDouble() > 0.6,
                FreckleDensity = (float)rng.NextDouble(),
                HairPrimary = Pick(_catalog.HairColors, rng, new Color(0.25f, 0.18f, 0.12f)),
                HairSecondary = Pick(_catalog.HairColors, rng, new Color(0.3f, 0.2f, 0.15f)),
                HairShine = (float)rng.NextDouble(),
                HairVolume = (float)rng.NextDouble(),
                Height = (float)rng.NextDouble(),
                Build = (float)rng.NextDouble(),
            };

            if (_catalog.Hair.Count > 0)
                d.HairStyleId = _catalog.Hair[rng.Next(_catalog.Hair.Count)].Id;

            RandomizeClothing(d, rng);
            Current = d;
            Refresh();
            EventBus.Publish(new AvatarTryOnSpin());
        }

        private void RandomizeClothing(AvatarDefinition d, System.Random rng)
        {
            foreach (ClothingSlot slot in Enum.GetValues(typeof(ClothingSlot)))
            {
                var options = new List<CosmeticItemSO>(_catalog.ClothingForSlot(slot));
                if (options.Count == 0) continue;
                // Leave some optional slots empty for variety.
                bool optional = slot is ClothingSlot.Hat or ClothingSlot.Glasses or ClothingSlot.Bag or ClothingSlot.Gloves or ClothingSlot.Watch;
                if (optional && rng.NextDouble() < 0.5) continue;

                var item = options[rng.Next(options.Count)];
                d.Clothing.Add(new EquippedClothing
                {
                    Slot = slot, ItemId = item.Id,
                    Color = RandomColor(rng), SecondaryColor = RandomColor(rng),
                    Pattern = (PatternType)rng.Next(0, 4)
                });
            }
        }

        private static Color RandomColor(System.Random rng) =>
            Color.HSVToRGB((float)rng.NextDouble(), 0.5f + 0.4f * (float)rng.NextDouble(), 0.7f + 0.3f * (float)rng.NextDouble());

        private static Color Pick(Color[] arr, System.Random rng, Color fallback) =>
            arr != null && arr.Length > 0 ? arr[rng.Next(arr.Length)] : fallback;

        private static AvatarDefinition Default() => new();
    }
}
