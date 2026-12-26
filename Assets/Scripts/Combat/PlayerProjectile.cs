using UnityEngine;

public class PlayerProjectile : MonoBehaviour
{
    float damage;
    Transform owner;
    Vector3 velocity;
    float life = 2.4f;

    public static void Spawn(Vector3 position, Vector3 direction, float damage, Transform owner, Color color, float range = 14f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "PlayerShot";
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.22f;
        Object.Destroy(go.GetComponent<Collider>());
        PlaceholderFactory.ApplyColor(go, color);
        var projectile = go.AddComponent<PlayerProjectile>();
        projectile.damage = damage;
        projectile.owner = owner;
        projectile.velocity = direction.normalized * 16f;
        projectile.life = Mathf.Max(0.35f, range / 16f);
    }

    void Update()
    {
        float step = velocity.magnitude * Time.deltaTime;
        Vector3 direction = velocity.normalized;
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.12f, direction, step + 0.05f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (CombatQuery.ShouldIgnore(hit.transform, owner, null))
                continue;
            if (hit.collider.GetComponentInParent<PlayerController>() != null)
                continue;
            if (hit.collider.GetComponentInParent<Pickup>() != null)
                continue;

            var enemy = hit.collider.GetComponentInParent<EnemyBrain>();
            if (enemy != null && enemy.Health != null && !enemy.Health.IsDead)
                enemy.Health.ApplyDamage(damage);

            Destroy(gameObject);
            return;
        }

        transform.position += velocity * Time.deltaTime;
        life -= Time.deltaTime;
        if (life <= 0f)
            Destroy(gameObject);
    }
}
