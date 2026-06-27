using Game.Data;
using UnityEngine;

namespace Game.Avatar
{
    /// <summary>
    /// Applies an <see cref="AvatarDefinition"/> to a live avatar instance — the bridge between
    /// saved data and the rendered character. Drives blendshapes, rig height, shader colors
    /// (skin/iris/blush/freckles via property blocks), hair, clothing, and accessories. Used both
    /// in the creator (live preview) and at gameplay spawn (export with one tap).
    /// </summary>
    public sealed class AvatarBuilder : MonoBehaviour
    {
        [SerializeField] private AvatarCatalogSO _catalog;
        [SerializeField] private BlendshapeController _blendshapes;
        [SerializeField] private OutfitManager _outfit;

        [Header("Renderers for color application")]
        [SerializeField] private Renderer _skinRenderer;   // face/body skin
        [SerializeField] private Renderer _eyeRenderer;    // iris
        [SerializeField] private Renderer _hairRenderer;   // active hairstyle renderer (set on equip)

        [Header("Mounts")]
        [SerializeField] private Transform _rigRoot;       // scaled for height
        [SerializeField] private Transform _hairMount;     // head bone for hair pieces

        private MaterialPropertyBlock _mpb;
        private GameObject _activeHair;

        private void Awake() => _mpb = new MaterialPropertyBlock();

        public void Apply(AvatarDefinition def)
        {
            if (def == null) return;
            ApplyBody(def);
            ApplyFace(def);
            ApplyHair(def);
            ApplyEquipment(def);
        }

        private void ApplyBody(AvatarDefinition d)
        {
            if (_rigRoot != null)
            {
                float s = Mathf.Lerp(_catalog.MinHeightScale, _catalog.MaxHeightScale, d.Height);
                _rigRoot.localScale = Vector3.one * s;
            }
            _blendshapes.SetWeight01(_catalog.BuildKey, d.Build);
            _blendshapes.SetWeight01(_catalog.ArmLengthKey, d.ArmLength);
            _blendshapes.SetWeight01(_catalog.LegLengthKey, d.LegLength);
            _blendshapes.SetWeight01(_catalog.TorsoLengthKey, d.TorsoLength);
        }

        private void ApplyFace(AvatarDefinition d)
        {
            _blendshapes.ApplyFaceShape(_catalog.FaceShapeKeys, d.FaceShape, d.FaceShapeBlend);
            _blendshapes.SelectIndexedShape(_catalog.EyeShapeKeys, d.EyeShape);
            _blendshapes.SelectIndexedShape(_catalog.EyebrowShapeKeys, d.EyebrowShape);
            _blendshapes.SelectIndexedShape(_catalog.NoseShapeKeys, d.NoseShape);
            _blendshapes.SelectIndexedShape(_catalog.MouthShapeKeys, d.MouthShape);
            _blendshapes.SelectIndexedShape(_catalog.EarShapeKeys, d.EarShape);

            _blendshapes.SetWeight01(_catalog.PupilDilationKey, d.PupilDilation);
            _blendshapes.SetWeight01(_catalog.EyebrowThicknessKey, d.EyebrowThickness);
            _blendshapes.SetWeight01(_catalog.EyebrowArchKey, d.EyebrowArch);
            _blendshapes.SetWeight01(_catalog.NoseSizeKey, d.NoseSize);
            _blendshapes.SetWeight01(_catalog.NoseWidthKey, d.NoseWidth);
            _blendshapes.SetWeight01(_catalog.NoseHeightKey, d.NoseHeight);
            _blendshapes.SetWeight01(_catalog.LipFullnessKey, d.LipFullness);
            _blendshapes.SetWeight01(_catalog.JawWidthKey, d.JawWidth);
            _blendshapes.SetWeight01(_catalog.ChinSharpnessKey, d.ChinSharpness);
            _blendshapes.SetWeight01(_catalog.EarSizeKey, d.EarSize);

            foreach (var m in d.ExtraMorphs) _blendshapes.SetWeight(m.ShapeKey, m.Weight);

            // Skin shader: base color + blush + freckles.
            if (_skinRenderer != null)
            {
                _skinRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(AvatarShaderProps.BaseColor, d.SkinTone);
                _mpb.SetColor(AvatarShaderProps.BlushColor, d.BlushColor);
                _mpb.SetFloat(AvatarShaderProps.BlushIntensity, d.BlushIntensity);
                _mpb.SetFloat(AvatarShaderProps.FreckleAmount, d.Freckles ? d.FreckleDensity : 0f);
                _skinRenderer.SetPropertyBlock(_mpb);
            }

            if (_eyeRenderer != null)
            {
                _eyeRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(AvatarShaderProps.IrisColor, d.IrisColor);
                _eyeRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void ApplyHair(AvatarDefinition d)
        {
            if (_activeHair != null) { Destroy(_activeHair); _activeHair = null; _hairRenderer = null; }

            var item = _catalog.FindHair(d.HairStyleId);
            if (item == null || item.Prefab == null) return;   // bald / none

            _activeHair = Instantiate(item.Prefab, _hairMount != null ? _hairMount : transform, false);
            _hairRenderer = _activeHair.GetComponentInChildren<Renderer>();
            if (_hairRenderer == null) return;

            _hairRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(AvatarShaderProps.BaseColor, d.HairPrimary);
            _mpb.SetColor(AvatarShaderProps.SecondaryColor, d.HairSecondary);
            _mpb.SetFloat(AvatarShaderProps.Shine, d.HairShine);
            _hairRenderer.SetPropertyBlock(_mpb);

            // Hair "volume" as an optional blendshape on the hair mesh.
            if (_hairRenderer is SkinnedMeshRenderer hsmr && hsmr.sharedMesh != null)
            {
                int vol = hsmr.sharedMesh.GetBlendShapeIndex("Volume");
                if (vol >= 0) hsmr.SetBlendShapeWeight(vol, d.HairVolume * 100f);
            }
        }

        private void ApplyEquipment(AvatarDefinition d)
        {
            _outfit.ClearAll();
            foreach (var c in d.Clothing)
            {
                var item = _catalog.FindClothing(c.ItemId);
                _outfit.EquipClothing(c.Slot, item, c.Color, c.SecondaryColor, c.Pattern);
            }
            foreach (var a in d.Accessories)
            {
                var item = _catalog.FindAccessory(a.ItemId);
                _outfit.EquipAccessory(a.Slot, item, a.Color);
            }
        }
    }
}
