using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Modifier")]
public class ModifierDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public float healthMultiplier = 1f;
    public float speedMultiplier = 1f;
    public float damageMultiplier = 1f;
    public float attackSpeedMultiplier = 1f;
    public Color tint = Color.white;
    public Vector3 scaleMultiplier = Vector3.one;
}
