using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Avatar
{
    /// <summary>
    /// Complete, serializable description of a customized avatar — the single source of truth that
    /// the <see cref="AvatarBuilder"/> applies to a live mesh and that gets saved as a preset.
    /// All morphs are blendshape weights (no texture swapping); colors drive shader properties.
    /// JsonUtility-friendly (flat fields + lists, no dictionaries).
    /// </summary>
    [Serializable]
    public sealed class AvatarDefinition
    {
        // ---- Face --------------------------------------------------------------------------
        public FaceShape FaceShape = FaceShape.Oval;
        [Range(0, 1)] public float FaceShapeBlend = 0f;   // morph toward the next preset
        public Color SkinTone = new(0.85f, 0.68f, 0.55f);

        public int EyeShape;                              // 0..11
        public Color IrisColor = new(0.3f, 0.5f, 0.7f);
        [Range(0, 1)] public float PupilDilation = 0.5f;

        public int EyebrowShape;                          // 0..9
        [Range(0, 1)] public float EyebrowThickness = 0.5f;
        [Range(0, 1)] public float EyebrowArch = 0.5f;
        public Color EyebrowColor = new(0.2f, 0.15f, 0.1f);

        public int NoseShape;                             // 0..7
        [Range(0, 1)] public float NoseSize = 0.5f;
        [Range(0, 1)] public float NoseWidth = 0.5f;
        [Range(0, 1)] public float NoseHeight = 0.5f;

        public int MouthShape;                            // 0..9
        [Range(0, 1)] public float LipFullness = 0.5f;
        public Color LipColor = new(0.8f, 0.4f, 0.4f);

        [Range(0, 1)] public float JawWidth = 0.5f;
        [Range(0, 1)] public float ChinSharpness = 0.5f;

        public Color BlushColor = new(0.9f, 0.5f, 0.5f);
        [Range(0, 1)] public float BlushIntensity = 0f;
        public bool Freckles;
        [Range(0, 1)] public float FreckleDensity = 0.5f;

        public int EarShape;                              // 0..4
        [Range(0, 1)] public float EarSize = 0.5f;

        // ---- Hair --------------------------------------------------------------------------
        public string HairStyleId = "";
        public Color HairPrimary = new(0.25f, 0.18f, 0.12f);
        public Color HairSecondary = new(0.3f, 0.2f, 0.15f);
        [Range(0, 1)] public float HairShine = 0.5f;
        [Range(0, 1)] public float HairVolume = 0.5f;

        // ---- Body --------------------------------------------------------------------------
        [Range(0, 1)] public float Height = 0.5f;          // affects rig scale
        [Range(0, 1)] public float Build = 0.5f;           // slim..athletic..muscular blendshape
        [Range(0, 1)] public float ArmLength = 0.5f;
        [Range(0, 1)] public float LegLength = 0.5f;
        [Range(0, 1)] public float TorsoLength = 0.5f;

        // ---- Equipment ---------------------------------------------------------------------
        public List<EquippedClothing> Clothing = new();
        public List<EquippedAccessory> Accessories = new();

        /// <summary>Arbitrary extra blendshape overrides keyed by shape-key name (escape hatch).</summary>
        public List<MorphValue> ExtraMorphs = new();

        public AvatarDefinition Clone() => JsonUtility.FromJson<AvatarDefinition>(JsonUtility.ToJson(this));
    }

    [Serializable]
    public struct EquippedClothing
    {
        public ClothingSlot Slot;
        public string ItemId;
        public Color Color;
        public Color SecondaryColor;   // for gradient/stripes
        public PatternType Pattern;
    }

    [Serializable]
    public struct EquippedAccessory
    {
        public AccessorySlot Slot;
        public string ItemId;
        public Color Color;
    }

    [Serializable]
    public struct MorphValue
    {
        public string ShapeKey;
        [Range(0, 100)] public float Weight;
    }
}
