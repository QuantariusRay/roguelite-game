using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class EnemyVisualBinder
{
    const string Pack = "Assets/LowpolyPack_Undead/Prefabs/";

    static EnemyVisualBinder()
    {
        EditorApplication.delayCall += BindIfNeeded;
    }

    [MenuItem("Roguelite/Bind Enemy Visuals")]
    public static void BindIfNeeded()
    {
        if (!AssetDatabase.IsValidFolder("Assets/LowpolyPack_Undead"))
            return;

        bool changed = false;
        changed |= BindEnemy("Assets/Data/Enemies/skeleton.asset", "pack01/Character_Skeleton_Warrior.prefab", "pack01/Weapon_Broken Knife.prefab", null);
        changed |= BindEnemy("Assets/Data/Enemies/zombie.asset", "pack01/Character_Zombie.prefab", "pack01/Weapon_Broken one-handed ax.prefab", null);
        changed |= BindEnemy("Assets/Data/Enemies/ghost.asset", "pack01/Character_Ghost_Thug.prefab", "pack01/Weapon_Staff.prefab", null);
        changed |= BindEnemy("Assets/Data/Enemies/vampire.asset", "pack02/Vampire.prefab", "pack03/Weapon_knife.prefab", null);
        changed |= BindEnemy("Assets/Data/Enemies/mummy.asset", "pack02/mummy.prefab", "pack02/Weapon_Spear.prefab", null);
        changed |= BindBoss("Assets/Data/Bosses/bone_king.asset", "pack01/Character_Skeleton_Lord.prefab", "pack02/Weapon_Golden Scepter.prefab", null);
        changed |= BindBoss("Assets/Data/Bosses/grave_titan.asset", "pack01/Character_Giant Zombie.prefab", "pack01/Weapon_Broken one-handed ax.prefab", null);
        changed |= BindBoss("Assets/Data/Bosses/wailing_matron.asset", "pack01/Character_Ghost_Wailing Banshee.prefab", "pack01/Weapon_Staff.prefab", null);
        changed |= BindBoss("Assets/Data/Bosses/crimson_count.asset", "pack02/Vampire_2.prefab", "pack03/Weapon_knife.prefab", null);
        changed |= BindBoss("Assets/Data/Bosses/sand_pharaoh.asset", "pack02/Mummy_Pharaoh.prefab", "pack02/Weapon_Pharaoh Sword.prefab", null);
        if (changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Bound LowpolyPack undead visuals to enemies and bosses.");
        }
    }

    static bool BindEnemy(string assetPath, string visualName, string weaponName, string offhandName)
    {
        var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(assetPath);
        if (enemy == null)
            return false;

        var visual = LoadPrefab(visualName);
        var weapon = LoadPrefab(weaponName);
        var offhand = string.IsNullOrEmpty(offhandName) ? null : LoadPrefab(offhandName);
        if (visual == null)
            return false;

        if (enemy.visualPrefab == visual && enemy.weaponPrefab == weapon && enemy.offhandPrefab == offhand)
            return false;

        enemy.visualPrefab = visual;
        enemy.weaponPrefab = weapon;
        enemy.offhandPrefab = offhand;
        EditorUtility.SetDirty(enemy);
        return true;
    }

    static bool BindBoss(string assetPath, string visualName, string weaponName, string offhandName)
    {
        var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(assetPath);
        if (boss == null)
            return false;

        var visual = LoadPrefab(visualName);
        var weapon = LoadPrefab(weaponName);
        var offhand = string.IsNullOrEmpty(offhandName) ? null : LoadPrefab(offhandName);
        if (visual == null)
            return false;

        if (boss.visualPrefab == visual && boss.weaponPrefab == weapon && boss.offhandPrefab == offhand)
            return false;

        boss.visualPrefab = visual;
        boss.weaponPrefab = weapon;
        boss.offhandPrefab = offhand;
        EditorUtility.SetDirty(boss);
        return true;
    }

    static GameObject LoadPrefab(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath))
            return null;
        return AssetDatabase.LoadAssetAtPath<GameObject>(Pack + relativePath);
    }
}
