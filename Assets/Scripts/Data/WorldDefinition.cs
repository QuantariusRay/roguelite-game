using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/World")]
public class WorldDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public Color floorColor = Color.gray;
    public Color wallColor = Color.black;
    public Color fogColor = Color.gray;
    public Color lightColor = Color.white;
    public EnemyDefinition[] enemyPool;
    public int minEnemies = 3;
    public int maxEnemies = 4;
    public int layoutCount = 4;
    public HazardKind hazard = HazardKind.None;
}
