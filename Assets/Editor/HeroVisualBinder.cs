using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class HeroVisualBinder
{
    const string Pack = "Assets/LowpolyPack_Modular Human Hero/Prefabs/";

    static HeroVisualBinder()
    {
        EditorApplication.delayCall += BindIfNeeded;
    }

    [MenuItem("Roguelite/Bind Hero Visuals")]
    public static void BindIfNeeded()
    {
        bool changed = false;
        changed |= Bind("Assets/Data/Characters/wanderer.asset", "Brave Person_Male.prefab", "Weapon_Sword.prefab", "Weapon_Wood Bow.prefab", null);
        changed |= Bind("Assets/Data/Characters/guardian.asset", "knight_Male.prefab", "Weapon_Sword.prefab", "Weapon_Wood Bow.prefab", "Weapon_Knight Shield.prefab");
        changed |= Bind("Assets/Data/Characters/duelist.asset", "Assassin_Male.prefab", "Weapon_Ninja Sword.prefab", "Weapon_Wood Bow.prefab", null);
        if (changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Bound LowpolyPack hero visuals to Wanderer, Guardian, and Duelist.");
        }
    }

    static bool Bind(string characterPath, string visualName, string meleeName, string rangedName, string offhandName)
    {
        var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(characterPath);
        if (character == null)
            return false;

        var visual = LoadPrefab(visualName);
        var melee = LoadPrefab(meleeName);
        var ranged = LoadPrefab(rangedName);
        var offhand = string.IsNullOrEmpty(offhandName) ? null : LoadPrefab(offhandName);
        if (visual == null || melee == null || ranged == null)
            return false;
        if (!string.IsNullOrEmpty(offhandName) && offhand == null)
            return false;

        if (character.visualPrefab == visual && character.meleeWeaponPrefab == melee && character.rangedWeaponPrefab == ranged && character.offhandPrefab == offhand)
            return false;

        character.visualPrefab = visual;
        character.meleeWeaponPrefab = melee;
        character.rangedWeaponPrefab = ranged;
        character.offhandPrefab = offhand;
        EditorUtility.SetDirty(character);
        return true;
    }

    static GameObject LoadPrefab(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Pack + fileName);
    }
}
