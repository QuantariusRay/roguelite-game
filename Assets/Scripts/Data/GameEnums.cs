public enum EnemyKind
{
    Skeleton,
    Zombie,
    Ghost,
    Vampire,
    Mummy
}

public enum AttackKind
{
    MeleeSlash,
    HeavySwing,
    RangedBolt,
    Lunge
}

public enum ItemKind
{
    Heal,
    DamageUp,
    SpeedUp,
    StunNearby,
    DamageResist,
    RangedDamageUp,
    MaxHealthUp,
    LethalSave,
    FireResist,
    IceResist,
    ThrowKnife,
    RoomBomb,
    RoomSmoke
}

public enum ItemCategory
{
    Consumable,
    Utility
}

public enum UtilityRefresh
{
    None,
    OncePerRoom,
    OncePerWorld
}

public enum WeaponStyle
{
    Melee,
    Ranged
}

public enum RoomKind
{
    Combat,
    Shop,
    Boss,
    Start,
    Vault,
    Puzzle,
    Empty,
    Treasure
}

public enum PuzzleStyle
{
    Buttons,
    Obby,
    Sequence,
    Push
}

public enum HazardKind
{
    None,
    Water,
    Lava
}

public enum AbilityKind
{
    CleavingArc,
    SecondWind,
    ShieldBash,
    Bulwark,
    Lunge,
    Riposte
}
