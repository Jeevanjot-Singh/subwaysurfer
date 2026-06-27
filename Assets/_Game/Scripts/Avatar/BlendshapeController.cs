using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Avatar
{
    /// <summary>
    /// Applies blendshape weights to the avatar's skinned meshes by shape-key NAME (resolved to
    /// indices once and cached). Face-shape presets are themselves blendshapes, so morphing between
    /// e.g. Oval→Round is a weighted blend of two keys. All face/body morphs flow through here —
    /// nothing swaps textures, per the spec.
    /// </summary>
    public sealed class BlendshapeController : MonoBehaviour
    {
        [Tooltip("All skinned meshes that carry blendshapes (face, body, etc.).")]
        [SerializeField] private SkinnedMeshRenderer[] _renderers;

        // shapeKeyName -> (rendererIndex, blendshapeIndex)
        private readonly Dictionary<string, (int r, int s)> _index = new();

        private void Awake() => BuildIndex();

        public void BuildIndex()
        {
            _index.Clear();
            for (int r = 0; r < _renderers.Length; r++)
            {
                var mesh = _renderers[r] != null ? _renderers[r].sharedMesh : null;
                if (mesh == null) continue;
                for (int s = 0; s < mesh.blendShapeCount; s++)
                    _index[mesh.GetBlendShapeName(s)] = (r, s);
            }
        }

        /// <summary>Set a single shape key. Weight is 0..100 (Unity's blendshape range).</summary>
        public void SetWeight(string shapeKey, float weight)
        {
            if (string.IsNullOrEmpty(shapeKey)) return;
            if (_index.TryGetValue(shapeKey, out var loc))
                _renderers[loc.r].SetBlendShapeWeight(loc.s, Mathf.Clamp(weight, 0f, 100f));
#if UNITY_EDITOR
            else Debug.LogWarning($"[Blendshape] Missing shape key '{shapeKey}' on avatar mesh.");
#endif
        }

        /// <summary>Convenience for normalized 0..1 sliders.</summary>
        public void SetWeight01(string shapeKey, float weight01) => SetWeight(shapeKey, weight01 * 100f);

        /// <summary>Blend between a face-shape preset and the next one in enum order.</summary>
        public void ApplyFaceShape(string[] faceShapeKeys, FaceShape shape, float blendToNext)
        {
            for (int i = 0; i < faceShapeKeys.Length; i++) SetWeight(faceShapeKeys[i], 0f);

            int a = (int)shape;
            int b = Mathf.Min(a + 1, faceShapeKeys.Length - 1);
            SetWeight(faceShapeKeys[a], (1f - blendToNext) * 100f);
            if (b != a) SetWeight(faceShapeKeys[b], blendToNext * 100f);
        }

        /// <summary>Activate one indexed preset key (eyes/nose/mouth/etc.) to full, others to 0.</summary>
        public void SelectIndexedShape(string[] keys, int selected)
        {
            for (int i = 0; i < keys.Length; i++)
                SetWeight(keys[i], i == selected ? 100f : 0f);
        }

        public void ResetAll()
        {
            foreach (var kv in _index)
                _renderers[kv.Value.r].SetBlendShapeWeight(kv.Value.s, 0f);
        }
    }
}
