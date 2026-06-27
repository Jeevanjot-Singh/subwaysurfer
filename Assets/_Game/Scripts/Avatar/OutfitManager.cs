using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Avatar
{
    /// <summary>
    /// Equips/unequips clothing and accessory pieces on the avatar's shared skeleton and applies
    /// per-piece color + pattern through a <see cref="MaterialPropertyBlock"/> (no per-piece
    /// material instances, so draw calls stay batchable). Skinned pieces are rebound to the avatar
    /// rig by bone name so a single skeleton drives all garments.
    /// </summary>
    public sealed class OutfitManager : MonoBehaviour
    {
        [Tooltip("Root of the shared humanoid skeleton all skinned garments bind to.")]
        [SerializeField] private Transform _rigRoot;
        [Tooltip("Parent for instantiated cosmetic pieces.")]
        [SerializeField] private Transform _attachRoot;

        private readonly Dictionary<ClothingSlot, GameObject> _clothing = new();
        private readonly Dictionary<AccessorySlot, GameObject> _accessories = new();
        private readonly Dictionary<string, Transform> _boneCache = new();
        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            CacheBones();
        }

        // ---- Clothing --------------------------------------------------------------------------

        public void EquipClothing(ClothingSlot slot, CosmeticItemSO item, Color color, Color secondary, PatternType pattern)
        {
            UnequipClothing(slot);
            if (item == null || item.Prefab == null) return;

            var go = InstantiatePiece(item.Prefab);
            _clothing[slot] = go;
            if (item.SupportsColorCustomization) ApplyColor(go, color, secondary, pattern);
        }

        public void UnequipClothing(ClothingSlot slot)
        {
            if (_clothing.TryGetValue(slot, out var go) && go != null) Destroy(go);
            _clothing.Remove(slot);
        }

        // ---- Accessories -----------------------------------------------------------------------

        public void EquipAccessory(AccessorySlot slot, CosmeticItemSO item, Color color)
        {
            UnequipAccessory(slot);
            if (item == null || item.Prefab == null) return;

            var go = InstantiatePiece(item.Prefab);
            _accessories[slot] = go;
            ApplyColor(go, color, color, PatternType.Solid);
        }

        public void UnequipAccessory(AccessorySlot slot)
        {
            if (_accessories.TryGetValue(slot, out var go) && go != null) Destroy(go);
            _accessories.Remove(slot);
        }

        public void ClearAll()
        {
            foreach (var go in _clothing.Values) if (go != null) Destroy(go);
            foreach (var go in _accessories.Values) if (go != null) Destroy(go);
            _clothing.Clear();
            _accessories.Clear();
        }

        // ---- Internals -------------------------------------------------------------------------

        private GameObject InstantiatePiece(GameObject prefab)
        {
            var go = Instantiate(prefab, _attachRoot, false);
            // Rebind any skinned meshes onto the shared rig so one skeleton animates everything.
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                RebindToRig(smr);
            return go;
        }

        private void RebindToRig(SkinnedMeshRenderer smr)
        {
            var src = smr.bones;
            if (src == null || src.Length == 0) return;

            var rebound = new Transform[src.Length];
            for (int i = 0; i < src.Length; i++)
                rebound[i] = src[i] != null && _boneCache.TryGetValue(src[i].name, out var bone) ? bone : src[i];

            smr.bones = rebound;
            if (_rigRoot != null) smr.rootBone = _rigRoot;
        }

        private void CacheBones()
        {
            _boneCache.Clear();
            if (_rigRoot == null) return;
            foreach (var t in _rigRoot.GetComponentsInChildren<Transform>(true))
                _boneCache[t.name] = t;   // assumes unique bone names (standard for a humanoid rig)
        }

        private void ApplyColor(GameObject go, Color color, Color secondary, PatternType pattern)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(AvatarShaderProps.BaseColor, color);
                _mpb.SetColor(AvatarShaderProps.SecondaryColor, secondary);
                _mpb.SetFloat(AvatarShaderProps.PatternType, (int)pattern);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
