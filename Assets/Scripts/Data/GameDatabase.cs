using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Database")]
public class GameDatabase : ScriptableObject
{
    public ScoringConfig scoring;
    public CharacterDefinition[] characters;
    public WeaponDefinition[] weapons;
    public ItemDefinition[] items;
    public ModifierDefinition[] modifiers;
    public EnemyDefinition[] enemies;
    public BossDefinition[] bosses;
    public WorldDefinition[] worlds;
    public float modifierChance = 0.05f;
    public string startingWeaponId = "rusty_sword";

    public CharacterDefinition GetCharacter(string id)
    {
        foreach (var character in characters)
        {
            if (character != null && character.id == id)
                return character;
        }

        return characters[0];
    }

    public WeaponDefinition GetWeapon(string id)
    {
        foreach (var weapon in weapons)
        {
            if (weapon != null && weapon.id == id)
                return weapon;
        }

        return weapons[0];
    }

    public WeaponDefinition GetStartingWeapon()
    {
        return GetWeapon(startingWeaponId);
    }

    public WeaponDefinition[] GetWeaponsForWorld(int worldNumber)
    {
        return GetWeaponsForWorld(worldNumber, false);
    }

    public WeaponDefinition[] GetBuyableWeaponsForWorld(int worldNumber)
    {
        return GetWeaponsForWorld(worldNumber, true);
    }

    WeaponDefinition[] GetWeaponsForWorld(int worldNumber, bool buyableOnly)
    {
        var list = new List<WeaponDefinition>();
        if (weapons == null)
            return list.ToArray();

        foreach (var weapon in weapons)
        {
            if (weapon == null || !weapon.IsAvailableInWorld(worldNumber))
                continue;
            if (buyableOnly && !weapon.buyable)
                continue;
            list.Add(weapon);
        }

        return list.ToArray();
    }

    public WeaponDefinition GetRandomWeaponForWorld(int worldNumber)
    {
        var pool = GetBuyableWeaponsForWorld(worldNumber);
        if (pool.Length == 0)
            pool = GetWeaponsForWorld(worldNumber);
        if (pool.Length == 0)
            return weapons != null && weapons.Length > 0 ? weapons[0] : null;
        return pool[Random.Range(0, pool.Length)];
    }

    public WeaponDefinition GetRandomWeaponForWorld(int worldNumber, WeaponStyle style)
    {
        var list = new List<WeaponDefinition>();
        if (weapons != null)
        {
            foreach (var weapon in weapons)
            {
                if (weapon != null && weapon.buyable && weapon.IsAvailableInWorld(worldNumber) && weapon.style == style)
                    list.Add(weapon);
            }
        }

        if (list.Count == 0)
            return GetRandomWeaponForWorld(worldNumber);
        return list[Random.Range(0, list.Count)];
    }

    public int GetShopOfferWorld(int completedWorldNumber)
    {
        int worldCount = worlds != null && worlds.Length > 0 ? worlds.Length : 1;
        return Mathf.Clamp(completedWorldNumber + 1, 1, worldCount);
    }

    public ItemDefinition GetItem(string id)
    {
        if (items == null || string.IsNullOrEmpty(id))
            return null;
        foreach (var item in items)
        {
            if (item != null && item.id == id)
                return item;
        }

        return null;
    }

    public ItemDefinition GetRandomItem()
    {
        if (items == null || items.Length == 0)
            return null;
        return items[Random.Range(0, items.Length)];
    }

    public ItemDefinition GetRandomItem(ItemCategory category)
    {
        var list = new List<ItemDefinition>();
        if (items != null)
        {
            foreach (var item in items)
            {
                if (item != null && item.category == category)
                    list.Add(item);
            }
        }

        if (list.Count == 0)
            return GetRandomItem();
        return list[Random.Range(0, list.Count)];
    }

    public static GameDatabase LoadOrCreate()
    {
        var loaded = Resources.Load<GameDatabase>("GameDatabase");
        if (loaded != null && loaded.characters != null && loaded.characters.Length > 0 && loaded.worlds != null && loaded.worlds.Length > 0)
            return loaded;

        return CreateRuntimeDefaults();
    }

    public static GameDatabase CreateRuntimeDefaults()
    {
        var db = CreateInstance<GameDatabase>();
        db.scoring = CreateInstance<ScoringConfig>();
        db.modifierChance = 0.05f;
        db.startingWeaponId = "rusty_sword";

        db.weapons = new[]
        {
            MakeWeapon("rusty_sword", "Rusty Sword", "A worn starter blade.", 8f, 1f, 0, 1, new[] { 1 }, false, new Color(0.55f, 0.42f, 0.32f), WeaponStyle.Melee, 2.2f),
            MakeWeapon("bone_club", "Bone Club", "Heavy and slow, but hits harder.", 12f, 0.8f, 12, 1, new[] { 1 }, true, new Color(0.9f, 0.86f, 0.7f), WeaponStyle.Melee, 2.3f),
            MakeWeapon("bone_dagger", "Bone Dagger", "Fast cuts with lighter damage.", 9f, 1.35f, 12, 1, new[] { 1 }, true, new Color(0.82f, 0.8f, 0.72f), WeaponStyle.Melee, 1.9f),
            MakeWeapon("bone_bow", "Bone Bow", "A crude bow that fires bone shafts.", 10f, 0.95f, 14, 1, new[] { 1 }, true, new Color(0.82f, 0.74f, 0.55f), WeaponStyle.Ranged, 14f),
            MakeWeapon("iron_sword", "Iron Sword", "A reliable world 2 blade.", 16f, 1f, 18, 2, new[] { 2 }, true, new Color(0.75f, 0.75f, 0.8f), WeaponStyle.Melee, 2.2f),
            MakeWeapon("iron_club", "Iron Club", "Slow world 2 swings with heavy damage.", 20f, 0.75f, 20, 2, new[] { 2 }, true, new Color(0.62f, 0.62f, 0.66f), WeaponStyle.Melee, 2.4f),
            MakeWeapon("iron_dagger", "Iron Dagger", "Fast world 2 cuts with lighter hits.", 12f, 1.4f, 18, 2, new[] { 2 }, true, new Color(0.78f, 0.8f, 0.84f), WeaponStyle.Melee, 1.9f),
            MakeWeapon("iron_bow", "Iron Bow", "A sturdier bow for world 2 halls.", 15f, 0.95f, 20, 2, new[] { 2 }, true, new Color(0.7f, 0.68f, 0.58f), WeaponStyle.Ranged, 15f),
            MakeWeapon("knight_blade", "Knight Blade", "A world 3 sword with strong flat damage.", 24f, 1f, 24, 3, new[] { 3 }, true, new Color(0.7f, 0.72f, 0.78f), WeaponStyle.Melee, 2.2f),
            MakeWeapon("knight_mace", "Knight Mace", "Slow world 3 blows with heavy damage.", 30f, 0.75f, 26, 3, new[] { 3 }, true, new Color(0.58f, 0.56f, 0.52f), WeaponStyle.Melee, 2.4f),
            MakeWeapon("crypt_dagger", "Crypt Dagger", "Fast world 3 cuts with lighter hits.", 18f, 1.4f, 24, 3, new[] { 3 }, true, new Color(0.62f, 0.58f, 0.7f), WeaponStyle.Melee, 1.9f),
            MakeWeapon("crypt_bow", "Crypt Bow", "A compact bow for crypt halls.", 22f, 0.9f, 26, 3, new[] { 3 }, true, new Color(0.55f, 0.5f, 0.62f), WeaponStyle.Ranged, 16f),
            MakeWeapon("castle_blade", "Castle Blade", "A late-run sword with strong flat damage.", 32f, 1.05f, 30, 4, new[] { 4 }, true, new Color(0.78f, 0.74f, 0.62f), WeaponStyle.Melee, 2.3f),
            MakeWeapon("grave_cleaver", "Grave Cleaver", "Slow swings, highest late-run damage.", 40f, 0.75f, 32, 4, new[] { 4 }, true, new Color(0.45f, 0.5f, 0.42f), WeaponStyle.Melee, 2.5f),
            MakeWeapon("castle_dagger", "Castle Dagger", "Fast late-run cuts with lighter hits.", 24f, 1.45f, 30, 4, new[] { 4 }, true, new Color(0.72f, 0.7f, 0.66f), WeaponStyle.Melee, 2f),
            MakeWeapon("castle_bow", "Castle Bow", "A heavy late-run bow. Slow shots, high damage.", 30f, 0.85f, 32, 4, new[] { 4 }, true, new Color(0.62f, 0.28f, 0.22f), WeaponStyle.Ranged, 18f)
        };

        db.items = new[]
        {
            MakeItem("bandages", "Bandages", "Heal 20 HP.", ItemKind.Heal, ItemCategory.Consumable, UtilityRefresh.None, 20f, 6, new Color(0.86f, 0.82f, 0.72f)),
            MakeItem("heart", "Grave Heart", "Heal 35 HP.", ItemKind.Heal, ItemCategory.Consumable, UtilityRefresh.None, 35f, 8, new Color(0.85f, 0.2f, 0.25f)),
            MakeItem("whetstone", "Whetstone", "Gain 15% melee damage for the run.", ItemKind.DamageUp, ItemCategory.Consumable, UtilityRefresh.None, 0.15f, 14, new Color(0.7f, 0.7f, 0.65f)),
            MakeItem("paintball_mask", "Paintball Mask", "Gain 30% ranged damage for the run.", ItemKind.RangedDamageUp, ItemCategory.Consumable, UtilityRefresh.None, 0.3f, 14, new Color(0.35f, 0.55f, 0.85f)),
            MakeItem("coffee", "Coffee", "Gain +1.1 move speed for the run.", ItemKind.SpeedUp, ItemCategory.Consumable, UtilityRefresh.None, 1.1f, 12, new Color(0.42f, 0.26f, 0.14f)),
            MakeItem("heart_container", "Heart Container", "Gain 25 max HP and heal 25 HP.", ItemKind.MaxHealthUp, ItemCategory.Consumable, UtilityRefresh.None, 25f, 16, new Color(0.78f, 0.18f, 0.28f)),
            MakeItem("ankh", "Ankh", "The next lethal hit leaves you at 1 HP with 5s of protection.", ItemKind.LethalSave, ItemCategory.Consumable, UtilityRefresh.None, 5f, 22, new Color(0.86f, 0.72f, 0.28f)),
            MakeItem("chili_pepper", "Chili Pepper", "Ignore lava until you take damage.", ItemKind.FireResist, ItemCategory.Consumable, UtilityRefresh.None, 1f, 8, new Color(0.82f, 0.18f, 0.12f)),
            MakeItem("sundae", "Sundae", "Ignore water until you take damage.", ItemKind.IceResist, ItemCategory.Consumable, UtilityRefresh.None, 1f, 8, new Color(0.72f, 0.86f, 0.95f)),
            MakeItem("throwing_knives", "Throwing Knives", "Throw a knife. 3 uses.", ItemKind.ThrowKnife, ItemCategory.Consumable, UtilityRefresh.None, 36f, 16, new Color(0.7f, 0.72f, 0.76f), 3),
            MakeItem("smoke_bomb", "Smoke Bomb", "Jam every enemy in the current room for 8s.", ItemKind.RoomSmoke, ItemCategory.Consumable, UtilityRefresh.None, 8f, 10, new Color(0.45f, 0.46f, 0.48f)),
            MakeItem("the_bomb", "The Bomb", "After 3s, kill every enemy in the current room.", ItemKind.RoomBomb, ItemCategory.Consumable, UtilityRefresh.None, 3f, 18, new Color(0.22f, 0.22f, 0.24f)),
            MakeItem("grave_bell", "Grave Bell", "Stun nearby enemies for 1.6s.", ItemKind.StunNearby, ItemCategory.Utility, UtilityRefresh.OncePerRoom, 1.6f, 16, new Color(0.75f, 0.7f, 0.35f)),
            MakeItem("iron_charm", "Iron Charm", "Take half damage for 4s.", ItemKind.DamageResist, ItemCategory.Utility, UtilityRefresh.OncePerRoom, 4f, 15, new Color(0.55f, 0.58f, 0.62f)),
            MakeItem("soul_lantern", "Soul Lantern", "Heal 22 HP.", ItemKind.Heal, ItemCategory.Utility, UtilityRefresh.OncePerWorld, 22f, 18, new Color(0.95f, 0.78f, 0.35f))
        };

        db.modifiers = new[]
        {
            MakeModifier("improved", "Improved", 1.5f, 1f, 1f, 1f, new Color(1f, 0.85f, 0.3f), Vector3.one * 1.08f),
            MakeModifier("speedy", "Speedy", 1f, 1.45f, 1f, 1.25f, new Color(0.4f, 0.9f, 1f), Vector3.one),
            MakeModifier("violent", "Violent", 1f, 1.05f, 1.5f, 1.1f, new Color(1f, 0.35f, 0.2f), Vector3.one),
            MakeModifier("tanky", "Tanky", 2f, 0.7f, 1.15f, 0.9f, new Color(0.55f, 0.35f, 0.2f), Vector3.one * 1.2f)
        };

        var skeleton = MakeEnemy("skeleton", "Skeleton", EnemyKind.Skeleton, AttackKind.MeleeSlash, 28f, 3.4f, 4f, 2f, 1.05f, 0.28f, 4, new Color(0.9f, 0.9f, 0.82f), Vector3.one, 21f);
        var zombie = MakeEnemy("zombie", "Zombie", EnemyKind.Zombie, AttackKind.HeavySwing, 46f, 2.2f, 14f, 1.9f, 2.3f, 0.72f, 5, new Color(0.4f, 0.55f, 0.32f), new Vector3(1.1f, 1.05f, 1.1f), 7f);
        var ghost = MakeEnemy("ghost", "Ghost", EnemyKind.Ghost, AttackKind.RangedBolt, 22f, 3.1f, 5f, 9.5f, 1.8f, 0.5f, 5, new Color(0.7f, 0.85f, 1f, 0.85f), Vector3.one, 21f);
        var vampire = MakeEnemy("vampire", "Vampire", EnemyKind.Vampire, AttackKind.Lunge, 34f, 4.1f, 6f, 3.4f, 1.65f, 0.38f, 6, new Color(0.45f, 0.08f, 0.12f), Vector3.one, 21f);
        var mummy = MakeEnemy("mummy", "Mummy", EnemyKind.Mummy, AttackKind.HeavySwing, 58f, 2.4f, 13f, 1.95f, 1.12f, 0.32f, 7, new Color(0.78f, 0.68f, 0.42f), new Vector3(1.05f, 1.02f, 1.05f), 21f);
        db.enemies = new[] { skeleton, zombie, ghost, vampire, mummy };

        db.bosses = new[]
        {
            MakeBoss("bone_king", "The Bone King", "The Bone King rises from the ossuary.", skeleton, 6.2f, 480f, 1.6f, 1.75f, new Color(0.95f, 0.9f, 0.55f)),
            MakeBoss("grave_titan", "Grave Titan", "The Grave Titan tears free of the soil.", zombie, 7f, 620f, 1.6f, 1.9f, new Color(0.35f, 0.5f, 0.2f)),
            MakeBoss("wailing_matron", "Wailing Matron", "The Wailing Matron floods the hall with frost.", ghost, 5.6f, 420f, 1.6f, 1.7f, new Color(0.55f, 0.75f, 1f)),
            MakeBoss("crimson_count", "Crimson Count", "The Crimson Count steps from the dark.", vampire, 6f, 520f, 1.6f, 1.65f, new Color(0.7f, 0.05f, 0.1f)),
            MakeBoss("sand_pharaoh", "The Sand Pharaoh", "The Sand Pharaoh rises from the dunes.", mummy, 6.4f, 700f, 1.6f, 1.7f, new Color(0.95f, 0.78f, 0.28f))
        };

        db.worlds = new[]
        {
            MakeWorld("graveyard", "Forgotten Graveyard", new Color(0.28f, 0.34f, 0.24f), new Color(0.18f, 0.18f, 0.16f), new Color(0.35f, 0.4f, 0.32f), new Color(0.85f, 0.9f, 0.75f), new[] { skeleton, zombie }, 3, 4, HazardKind.Water),
            MakeWorld("crypt", "Haunted Crypt", new Color(0.22f, 0.2f, 0.28f), new Color(0.12f, 0.1f, 0.16f), new Color(0.18f, 0.16f, 0.24f), new Color(0.7f, 0.75f, 1f), new[] { ghost, skeleton, zombie }, 4, 5, HazardKind.Water),
            MakeWorld("castle", "Vampire Castle", new Color(0.24f, 0.12f, 0.12f), new Color(0.12f, 0.06f, 0.07f), new Color(0.16f, 0.06f, 0.07f), new Color(1f, 0.7f, 0.55f), new[] { vampire, ghost, skeleton }, 5, 6, HazardKind.Lava),
            MakeWorld("desert", "Buried Sands", new Color(0.62f, 0.48f, 0.26f), new Color(0.48f, 0.34f, 0.18f), new Color(0.72f, 0.58f, 0.32f), new Color(1f, 0.9f, 0.62f), new[] { mummy, skeleton }, 5, 7, HazardKind.None)
        };

        db.characters = new[]
        {
            MakeCharacter("wanderer", "Wanderer", "A balanced swordfighter. Q Cleaving Arc, E Second Wind.", 0, 100f, 6.2f, 8f, 1f, 0.7f, 0.2f, new Color(0.25f, 0.45f, 0.85f), AbilityKind.CleavingArc, AbilityKind.SecondWind, "Cleaving Arc", "Second Wind", 12f, 10f),
            MakeCharacter("guardian", "Guardian", "A heavier fighter. Q Shield Bash, E Bulwark.", db.scoring.guardianUnlockCost, 130f, 5.6f, 8f, 0.92f, 0.85f, 0.18f, new Color(0.35f, 0.55f, 0.4f), AbilityKind.ShieldBash, AbilityKind.Bulwark, "Shield Bash", "Bulwark", 12f, 18f),
            MakeCharacter("duelist", "Duelist", "A nimble fighter. Q Lunge, E Riposte.", db.scoring.duelistUnlockCost, 90f, 6.8f, 8f, 1.15f, 0.6f, 0.32f, new Color(0.7f, 0.35f, 0.55f), AbilityKind.Lunge, AbilityKind.Riposte, "Lunge", "Riposte", 11f, 14f)
        };

        return db;
    }

    static CharacterDefinition MakeCharacter(string id, string name, string description, int cost, float hp, float speed, float damage, float attackSpeed, float block, float parry, Color color, AbilityKind abilityQ, AbilityKind abilityE, string abilityQName, string abilityEName, float abilityQCooldown, float abilityECooldown)
    {
        var asset = CreateInstance<CharacterDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.description = description;
        asset.unlockCost = cost;
        asset.maxHealth = hp;
        asset.moveSpeed = speed;
        asset.attackDamage = damage;
        asset.attackSpeed = attackSpeed;
        asset.blockReduction = block;
        asset.parryWindow = parry;
        asset.maxStamina = id == "guardian" ? 140f : id == "duelist" ? 75f : 100f;
        if (id == "wanderer")
        {
            asset.weaponLocalPosition = new Vector3(-0.09170288f, 0.02988376f, -0.03581088f);
            asset.weaponLocalEuler = new Vector3(24.669f, -63.271f, 160.385f);
            asset.weaponLocalScale = Vector3.one;
            asset.authoredHoldPose = true;
        }
        if (id == "guardian")
        {
            asset.weaponLocalPosition = new Vector3(-0.102f, 0.053f, 0.014f);
            asset.weaponLocalEuler = new Vector3(-24.025f, -110.758f, 121.697f);
            asset.weaponLocalScale = Vector3.one;
            asset.offhandLocalPosition = new Vector3(-0.088f, 0.091f, -0.048f);
            asset.offhandLocalEuler = new Vector3(-144.249f, -10.534f, -23.142f);
            asset.offhandLocalScale = new Vector3(0.932114f, 0.9022f, 0.9075772f);
            asset.authoredHoldPose = true;
        }
        if (id == "duelist")
        {
            asset.weaponLocalPosition = new Vector3(-0.092f, 0.03f, -0.036f);
            asset.weaponLocalEuler = new Vector3(24.669f, -63.271f, 160.385f);
            asset.weaponLocalScale = Vector3.one;
            asset.authoredHoldPose = true;
        }
        asset.bodyColor = color;
        asset.abilityQ = abilityQ;
        asset.abilityE = abilityE;
        asset.abilityQName = abilityQName;
        asset.abilityEName = abilityEName;
        asset.abilityQCooldown = abilityQCooldown;
        asset.abilityECooldown = abilityECooldown;
        return asset;
    }

    static WeaponDefinition MakeWeapon(string id, string name, string description, float damage, float speed, int cost, int tier, int[] worlds, bool buyable, Color color, WeaponStyle style, float range)
    {
        var asset = CreateInstance<WeaponDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.description = description;
        asset.damage = damage;
        asset.attackSpeed = speed;
        asset.shopCost = cost;
        asset.tier = tier;
        asset.availableWorlds = worlds;
        asset.buyable = buyable;
        asset.bladeColor = color;
        asset.style = style;
        asset.range = range;
        return asset;
    }

    static ItemDefinition MakeItem(string id, string name, string description, ItemKind kind, ItemCategory category, UtilityRefresh refresh, float magnitude, int cost, Color color, int uses = 1)
    {
        var asset = CreateInstance<ItemDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.description = description;
        asset.kind = kind;
        asset.category = category;
        asset.refresh = refresh;
        asset.magnitude = magnitude;
        asset.shopCost = cost;
        asset.uses = uses;
        asset.color = color;
        return asset;
    }

    static ModifierDefinition MakeModifier(string id, string name, float hp, float speed, float damage, float attackSpeed, Color tint, Vector3 scale)
    {
        var asset = CreateInstance<ModifierDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.healthMultiplier = hp;
        asset.speedMultiplier = speed;
        asset.damageMultiplier = damage;
        asset.attackSpeedMultiplier = attackSpeed;
        asset.tint = tint;
        asset.scaleMultiplier = scale;
        return asset;
    }

    static EnemyDefinition MakeEnemy(string id, string name, EnemyKind kind, AttackKind attack, float hp, float speed, float damage, float range, float cooldown, float telegraph, int souls, Color color, Vector3 scale, float aggro)
    {
        var asset = CreateInstance<EnemyDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.kind = kind;
        asset.attackKind = attack;
        asset.maxHealth = hp;
        asset.moveSpeed = speed;
        asset.attackDamage = damage;
        asset.attackRange = range;
        asset.attackCooldown = cooldown;
        asset.telegraphDuration = telegraph;
        asset.aggroRange = aggro;
        asset.soulDrop = souls;
        asset.bodyColor = color;
        asset.scale = scale;
        return asset;
    }

    static BossDefinition MakeBoss(string id, string name, string reveal, EnemyDefinition baseEnemy, float hp, float maxHealth, float damage, float scale, Color accent)
    {
        var asset = CreateInstance<BossDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.revealText = reveal;
        asset.baseEnemy = baseEnemy;
        asset.healthMultiplier = hp;
        asset.maxHealth = maxHealth;
        asset.damageMultiplier = damage;
        asset.scaleMultiplier = scale;
        asset.phaseTwoRatio = 0.66f;
        asset.phaseThreeRatio = 0.33f;
        asset.phaseShieldDuration = 1.25f;
        asset.accentColor = accent;
        return asset;
    }

    static WorldDefinition MakeWorld(string id, string name, Color floor, Color wall, Color fog, Color light, EnemyDefinition[] pool, int min, int max, HazardKind hazard)
    {
        var asset = CreateInstance<WorldDefinition>();
        asset.id = id;
        asset.displayName = name;
        asset.floorColor = floor;
        asset.wallColor = wall;
        asset.fogColor = fog;
        asset.lightColor = light;
        asset.enemyPool = pool;
        asset.minEnemies = min;
        asset.maxEnemies = max;
        asset.layoutCount = 4;
        asset.hazard = hazard;
        return asset;
    }
}
