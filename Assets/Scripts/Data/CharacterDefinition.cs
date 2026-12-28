using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Character")]
public class CharacterDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    public string description;
    public int unlockCost;
    public float maxHealth = 100f;
    public float moveSpeed = 6.2f;
    public float attackDamage = 12f;
    public float attackSpeed = 1f;
    public float blockReduction = 0.7f;
    public float parryWindow = 0.2f;
    public float maxStamina = 100f;
    public Color bodyColor = new Color(0.25f, 0.45f, 0.85f);
    public AbilityKind abilityQ = AbilityKind.CleavingArc;
    public AbilityKind abilityE = AbilityKind.SecondWind;
    public string abilityQName = "Cleaving Arc";
    public string abilityEName = "Second Wind";
    public float abilityQCooldown = 12f;
    public float abilityECooldown = 10f;
    public GameObject visualPrefab;
    public GameObject meleeWeaponPrefab;
    public GameObject rangedWeaponPrefab;
    public GameObject offhandPrefab;
    public Vector3 weaponLocalPosition = new Vector3(0.02f, 0.01f, 0.05f);
    public Vector3 weaponLocalEuler = new Vector3(343f, 48f, 122f);
    public Vector3 weaponLocalScale = Vector3.one;
    public Vector3 offhandLocalPosition = new Vector3(0f, 0.05f, 0.04f);
    public Vector3 offhandLocalEuler = new Vector3(0f, 90f, 0f);
    public Vector3 offhandLocalScale = Vector3.one;
    public bool authoredHoldPose;
}
