using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Item")]
public class ItemDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public string description;
    public ItemKind kind;
    public ItemCategory category = ItemCategory.Consumable;
    public UtilityRefresh refresh = UtilityRefresh.None;
    public float magnitude = 1f;
    public int shopCost = 10;
    public Color color = Color.green;

    public bool IsUtility => category == ItemCategory.Utility;

    public string CategoryLabel()
    {
        if (!IsUtility)
            return "Consumable";
        return refresh == UtilityRefresh.OncePerWorld ? "Utility  once per world" : "Utility  once per room";
    }

    public string StatsText()
    {
        return StatsText(true);
    }

    public string StatsText(bool showCost)
    {
        string cost = showCost ? shopCost + " souls" : "Free";
        return displayName + "\n" + CategoryLabel() + "\n" + description + "\n" + cost;
    }
}
