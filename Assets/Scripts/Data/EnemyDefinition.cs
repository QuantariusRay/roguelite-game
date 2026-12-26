using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Enemy")]
public class EnemyDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public EnemyKind kind;
    public AttackKind attackKind;
    public float maxHealth = 30f;
    public float moveSpeed = 3.2f;
    public float attackDamage = 10f;
    public float attackRange = 2.1f;
    public float attackCooldown = 1.6f;
    public float telegraphDuration = 0.45f;
    public float aggroRange = 18f;
    public int soulDrop = 4;
    public Color bodyColor = Color.white;
    public Vector3 scale = Vector3.one;
    public GameObject visualPrefab;
    public GameObject weaponPrefab;
    public GameObject offhandPrefab;
    public Vector3 weaponLocalPosition = new Vector3(0f, 0.08f, 0.02f);
    public Vector3 weaponLocalEuler = new Vector3(0f, 90f, 90f);
    public Vector3 offhandLocalPosition = new Vector3(0f, 0.05f, 0.04f);
    public Vector3 offhandLocalEuler = new Vector3(0f, 90f, 0f);
}
