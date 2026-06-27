using Game.Avatar;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// A single shop/wardrobe cosmetic: a hairstyle, a clothing piece, or an accessory. The
    /// <see cref="Prefab"/> is the mesh/GameObject the OutfitManager parents to the avatar's rig;
    /// it carries economy + rarity metadata used by the Shop UI.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Cosmetic Item", fileName = "Cosmetic")]
    public sealed class CosmeticItemSO : ScriptableObject
    {
        [Tooltip("Stable unique id stored in AvatarDefinition. Never reuse across items.")]
        public string Id;
        public string DisplayName;
        public CosmeticCategory Category;

        [Header("Slotting")]
        [Tooltip("Used when Category == Outfit.")]
        public ClothingSlot ClothingSlot;
        [Tooltip("Used when Category == Accessory.")]
        public AccessorySlot AccessorySlot;

        [Header("Presentation")]
        [Tooltip("Prefab containing the SkinnedMeshRenderer/mesh, authored to bind to the shared rig.")]
        public GameObject Prefab;
        public Sprite Thumbnail;
        public Rarity Rarity = Rarity.Common;
        [Tooltip("Allows per-piece tinting (solid/stripes/camo/gradient).")]
        public bool SupportsColorCustomization = true;

        [Header("Economy")]
        public bool UnlockedByDefault;
        public int CoinPrice;
        public int GemPrice;
        [Tooltip("Account level required before this can be bought/equipped (0 = none).")]
        public int RequiredLevel;
    }
}
