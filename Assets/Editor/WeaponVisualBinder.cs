using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class WeaponVisualBinder
{
    static WeaponVisualBinder()
    {
        EditorApplication.delayCall += BindIfNeeded;
    }

    [MenuItem("Roguelite/Bind Weapon Visuals")]
    public static void BindIfNeeded()
    {
        bool changed = false;
        changed |= Bind("rusty_sword", "Assets/LowpolyPack_Modular Human Hero/Prefabs/Weapon_Sword.prefab");
        changed |= Bind("bone_club", "Assets/LowpolyPack_Undead/Prefabs/pack01/Weapon_Wooden Stick.prefab");
        changed |= Bind("bone_dagger", "Assets/LowpolyPack_Undead/Prefabs/pack03/Weapon_knife.prefab");
        changed |= Bind("bone_bow", "Assets/LowpolyPack_Undead/Prefabs/pack01/Weapon_Wood Bow.prefab");
        changed |= Bind("iron_sword", "Assets/LowpolyPack_Undead/Prefabs/pack02/Weapon_Samurai Sword.prefab");
        changed |= Bind("iron_club", "Assets/LowpolyPack_Undead/Prefabs/pack03/Weapon_Mace.prefab");
        changed |= Bind("iron_dagger", "Assets/LowpolyPack_Undead/Prefabs/pack03/Weapon_knife02.prefab");
        changed |= Bind("iron_bow", "Assets/LowpolyPack_Modular Human Hero/Prefabs/Weapon_Wood Bow.prefab");
        changed |= Bind("knight_blade", "Assets/LowpolyPack_Undead/Prefabs/pack03/Weapon_Great Sword.prefab");
        changed |= Bind("knight_mace", "Assets/LowpolyPack_Undead/Prefabs/pack03/Weapon_Mace.prefab");
        changed |= Bind("crypt_dagger", "Assets/LowpolyPack_Undead/Prefabs/pack02/Weapon_Kunai.prefab");
        changed |= Bind("crypt_bow", "Assets/LowpolyPack_Undead/Prefabs/pack01/Weapon_Wood Bow.prefab");
        changed |= Bind("castle_blade", "Assets/LowpolyPack_Undead/Prefabs/pack02/Weapon_Pharaoh Sword.prefab");
        changed |= Bind("grave_cleaver", "Assets/LowpolyPack_Undead/Prefabs/pack03/Weapon_Ax.prefab");
        changed |= Bind("castle_dagger", "Assets/LowpolyPack_Modular Human Hero/Prefabs/Weapon_Ninja Sword.prefab");
        changed |= Bind("castle_bow", "Assets/LowpolyPack_Modular Human Hero/Prefabs/Weapon_Wood Bow.prefab");
        if (changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Bound low-poly weapon visuals to the weapon catalog.");
        }
    }

    static bool Bind(string weaponId, string prefabPath)
    {
        var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/Data/Weapons/" + weaponId + ".asset");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (weapon == null || prefab == null)
            return false;
        if (weapon.visualPrefab == prefab)
            return false;

        weapon.visualPrefab = prefab;
        EditorUtility.SetDirty(weapon);
        return true;
    }
}
