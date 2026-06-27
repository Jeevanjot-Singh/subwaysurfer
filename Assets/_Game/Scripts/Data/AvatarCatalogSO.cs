using System.Collections.Generic;
using Game.Avatar;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// The master catalog the avatar creator reads from: every cosmetic, the blendshape naming
    /// contract, and the color swatch presets. This is the contract an artist fulfils — the base
    /// mesh must expose shape keys named exactly as listed here.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Avatar Catalog", fileName = "AvatarCatalog")]
    public sealed class AvatarCatalogSO : ScriptableObject
    {
        [Header("Cosmetics")]
        public List<CosmeticItemSO> Hair = new();         // 30+
        public List<CosmeticItemSO> Clothing = new();     // 50+ pieces across categories
        public List<CosmeticItemSO> Accessories = new();  // 30+

        [Header("Blendshape naming contract (base mesh shape keys)")]
        [Tooltip("One shape key per face-shape preset, indexed by FaceShape enum order.")]
        public string[] FaceShapeKeys = { "Face_Oval", "Face_Round", "Face_Square", "Face_Heart", "Face_Diamond" };
        public string[] EyeShapeKeys = NumberedKeys("Eye", 12);
        public string[] EyebrowShapeKeys = NumberedKeys("Brow", 10);
        public string[] NoseShapeKeys = NumberedKeys("Nose", 8);
        public string[] MouthShapeKeys = NumberedKeys("Mouth", 10);
        public string[] EarShapeKeys = NumberedKeys("Ear", 5);

        [Header("Continuous morph keys")]
        public string PupilDilationKey = "PupilDilation";
        public string EyebrowThicknessKey = "BrowThickness";
        public string EyebrowArchKey = "BrowArch";
        public string NoseSizeKey = "NoseSize";
        public string NoseWidthKey = "NoseWidth";
        public string NoseHeightKey = "NoseHeight";
        public string LipFullnessKey = "LipFullness";
        public string JawWidthKey = "JawWidth";
        public string ChinSharpnessKey = "ChinSharpness";
        public string EarSizeKey = "EarSize";
        public string BuildKey = "Build";          // slim(0)..muscular(100)
        public string ArmLengthKey = "ArmLength";
        public string LegLengthKey = "LegLength";
        public string TorsoLengthKey = "TorsoLength";

        [Header("Height (rig scale, not a blendshape)")]
        public float MinHeightScale = 0.92f;
        public float MaxHeightScale = 1.10f;

        [Header("Color swatch presets")]
        public Color[] SkinTones = new Color[0];   // author 40+ in the inspector
        public Color[] HairColors = new Color[0];
        public Color[] IrisColors = new Color[0];

        private CosmeticItemSO Find(List<CosmeticItemSO> list, string id)
        {
            foreach (var c in list) if (c != null && c.Id == id) return c;
            return null;
        }

        public CosmeticItemSO FindHair(string id) => Find(Hair, id);
        public CosmeticItemSO FindClothing(string id) => Find(Clothing, id);
        public CosmeticItemSO FindAccessory(string id) => Find(Accessories, id);

        public IEnumerable<CosmeticItemSO> ClothingForSlot(ClothingSlot slot)
        {
            foreach (var c in Clothing) if (c != null && c.ClothingSlot == slot) yield return c;
        }

        private static string[] NumberedKeys(string prefix, int count)
        {
            var arr = new string[count];
            for (int i = 0; i < count; i++) arr[i] = $"{prefix}_{i:00}";
            return arr;
        }
    }

    /// <summary>Shader property ids for the avatar's URP shaders (skin/hair/cloth). Cached to
    /// avoid string lookups when applying colors via MaterialPropertyBlock.</summary>
    public static class AvatarShaderProps
    {
        public static readonly int BaseColor      = Shader.PropertyToID("_BaseColor");
        public static readonly int SecondaryColor = Shader.PropertyToID("_SecondaryColor");
        public static readonly int IrisColor      = Shader.PropertyToID("_IrisColor");
        public static readonly int Shine          = Shader.PropertyToID("_Smoothness");
        public static readonly int PatternType    = Shader.PropertyToID("_PatternType"); // 0 solid,1 stripes,2 camo,3 gradient
        public static readonly int BlushColor     = Shader.PropertyToID("_BlushColor");
        public static readonly int BlushIntensity = Shader.PropertyToID("_BlushIntensity");
        public static readonly int FreckleAmount  = Shader.PropertyToID("_FreckleAmount");
    }
}
