namespace Game.Avatar
{
    public enum FaceShape { Oval, Round, Square, Heart, Diamond }

    /// <summary>Independently equippable clothing slots (spec: top, bottom, shoes, socks, hat,
    /// glasses, bag, gloves, watch).</summary>
    public enum ClothingSlot { Top, Bottom, Shoes, Socks, Hat, Glasses, Bag, Gloves, Watch }

    public enum AccessorySlot { Earrings, Chain, Headphones, Wings, Jetpack, Halo, Tail, Mask }

    public enum PatternType { Solid, Stripes, Camo, Gradient }

    public enum Rarity { Common, Rare, Epic, Legendary }

    public enum CosmeticCategory { Hair, Outfit, Accessory, FaceFeature }

    /// <summary>3 LOD tiers for the avatar mesh (close/mid/far) per the spec.</summary>
    public enum AvatarLOD { Close, Mid, Far }
}
