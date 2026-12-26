using UnityEngine;

public class Projectile : MonoBehaviour
{
    float damage;
    EnemyBrain owner;
    Vector3 velocity;
    float life = 3f;

    public static void Spawn(Vector3 position, Vector3 direction, float damage, EnemyBrain owner)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "GhostBolt";
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.28f;
        Object.Destroy(go.GetComponent<Collider>());
        PlaceholderFactory.ApplyColor(go, new Color(0.55f, 0.8f, 1f));
        var projectile = go.AddComponent<Projectile>();
        projectile.damage = damage;
        projectile.owner = owner;
        projectile.velocity = direction.normalized * 11f;
    }

    void Update()
    {
        float step = velocity.magnitude * Time.deltaTime;
        Vector3 direction = velocity.normalized;
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.14f, direction, step + 0.05f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (CombatQuery.ShouldIgnore(hit.transform, owner != null ? owner.transform : null, null) || CombatQuery.IsEnemy(hit.transform))
                continue;

            var player = hit.collider.GetComponentInParent<PlayerController>();
            if (player != null)
                player.Combat.ReceiveAttack(damage, owner);

            Destroy(gameObject);
            return;
        }

        transform.position += velocity * Time.deltaTime;
        life -= Time.deltaTime;
        if (life <= 0f)
            Destroy(gameObject);
    }
}
