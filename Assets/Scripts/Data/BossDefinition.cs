using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Boss")]
public class BossDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public string revealText;
    public EnemyDefinition baseEnemy;
    public float healthMultiplier = 6f;
    public float damageMultiplier = 1.6f;
    public float scaleMultiplier = 1.7f;
    public Color accentColor = Color.red;
    public GameObject visualPrefab;
    public GameObject weaponPrefab;
    public GameObject offhandPrefab;
}
