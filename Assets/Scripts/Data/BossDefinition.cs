using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Boss")]
public class BossDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public string revealText;
    public EnemyDefinition baseEnemy;
    public float healthMultiplier = 6f;
    public float maxHealth = 480f;
    public float damageMultiplier = 1.6f;
    public float scaleMultiplier = 1.7f;
    public float phaseTwoRatio = 0.66f;
    public float phaseThreeRatio = 0.33f;
    public float phaseShieldDuration = 1.25f;
    public Color accentColor = Color.red;

    public float PhaseTwoRatio => phaseTwoRatio > 0f ? phaseTwoRatio : 0.66f;
    public float PhaseThreeRatio => phaseThreeRatio > 0f ? phaseThreeRatio : 0.33f;
    public float PhaseShieldDuration => phaseShieldDuration > 0f ? phaseShieldDuration : 1.25f;

    public float ResolveMaxHealth()
    {
        if (maxHealth > 0f)
            return maxHealth;
        if (baseEnemy != null)
            return baseEnemy.maxHealth * healthMultiplier;
        return 480f;
    }
    public GameObject visualPrefab;
    public GameObject weaponPrefab;
    public GameObject offhandPrefab;
}
