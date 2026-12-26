using UnityEngine;

public static class CombatQuery
{
    public static bool HasLineOfSight(Vector3 from, Vector3 to, Transform ignoreA, Transform ignoreB)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance <= 0.01f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(from, delta.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (ShouldIgnore(hit.transform, ignoreA, ignoreB) || IsEnemy(hit.transform))
                continue;
            return false;
        }

        return true;
    }

    public static bool ShouldIgnore(Transform hit, Transform ignoreA, Transform ignoreB)
    {
        if (hit == null)
            return true;
        if (ignoreA != null && (hit == ignoreA || hit.IsChildOf(ignoreA)))
            return true;
        if (ignoreB != null && (hit == ignoreB || hit.IsChildOf(ignoreB)))
            return true;
        return false;
    }

    public static bool IsEnemy(Transform hit)
    {
        return hit != null && hit.GetComponentInParent<EnemyBrain>() != null;
    }
}
