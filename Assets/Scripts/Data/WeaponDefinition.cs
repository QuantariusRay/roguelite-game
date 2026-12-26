using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Weapon")]
public class WeaponDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public string description;
    public float damage = 8f;
    public float attackSpeed = 1f;
    public int shopCost = 18;
    public int tier = 1;
    public int[] availableWorlds = { 1 };
    public bool buyable = true;
    public Color bladeColor = Color.gray;
    public WeaponStyle style = WeaponStyle.Melee;
    public float range = 2.2f;
    public GameObject visualPrefab;

    public bool IsAvailableInWorld(int worldNumber)
    {
        if (availableWorlds == null || availableWorlds.Length == 0)
            return true;

        foreach (int world in availableWorlds)
        {
            if (world == worldNumber)
                return true;
        }

        return false;
    }

    public string StatsText()
    {
        string worlds = availableWorlds != null && availableWorlds.Length > 0
            ? string.Join(", ", availableWorlds)
            : "Any";
        string styleLabel = style == WeaponStyle.Ranged ? "Ranged" : "Melee";
        string cost = buyable ? shopCost + " souls" : "Starter";
        return displayName + "\n" + styleLabel + "   Damage: " + damage.ToString("0") + "   Speed: " + attackSpeed.ToString("0.00") + "\n" + description + "\nWorlds: " + worlds + "   " + cost;
    }
}
