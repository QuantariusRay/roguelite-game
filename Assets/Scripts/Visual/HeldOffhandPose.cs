using UnityEngine;

public class HeldOffhandPose : MonoBehaviour
{
    Transform shield;
    Transform meshTransform;
    MeshFilter filter;
    PlayerCombat combat;
    CharacterDefinition definition;
    Vector3 heightLocal = Vector3.up;
    Vector3 faceLocal = Vector3.forward;

    void LateUpdate()
    {
        Cache();
        if (shield == null || filter == null || filter.sharedMesh == null)
            return;

        CharacterDefinition hold = HoldDefinition();
        if (hold != null && hold.authoredHoldPose)
        {
            ApplyAuthoredPose();
            return;
        }

        Orient(heightLocal, faceLocal, Vector3.up, Outward());
        SeatOnArm();
    }

    public void BindDefinition(CharacterDefinition character)
    {
        definition = character;
    }

    CharacterDefinition HoldDefinition()
    {
        if (definition != null)
            return definition;
        return combat != null ? combat.Definition : null;
    }

    void ApplyAuthoredPose()
    {
        CharacterDefinition definition = HoldDefinition();
        if (definition == null)
            return;
        shield.localPosition = definition.offhandLocalPosition;
        shield.localRotation = Quaternion.Euler(definition.offhandLocalEuler);
        shield.localScale = definition.offhandLocalScale.sqrMagnitude > 0.0001f ? definition.offhandLocalScale : Vector3.one;
    }

    void Cache()
    {
        if (combat == null)
            combat = GetComponentInParent<PlayerCombat>();
        if (definition == null && combat != null)
            definition = combat.Definition;

        Transform found = null;
        foreach (var child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Offhand")
            {
                found = child;
                break;
            }
        }

        if (found == shield)
            return;

        shield = found;
        filter = shield != null ? shield.GetComponentInChildren<MeshFilter>() : null;
        meshTransform = filter != null ? filter.transform : null;
        MeasureAxes();
    }

    void MeasureAxes()
    {
        if (shield == null || filter == null || filter.sharedMesh == null || meshTransform == null)
            return;

        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 heightAxis = LongestAxis(bounds.size);
        Vector3 faceAxis = ThinnestAxis(bounds.size);
        heightLocal = shield.InverseTransformDirection(meshTransform.TransformDirection(heightAxis)).normalized;
        faceLocal = shield.InverseTransformDirection(meshTransform.TransformDirection(faceAxis)).normalized;

        Vector3 top = meshTransform.TransformPoint(bounds.center + Vector3.Scale(heightAxis, bounds.extents));
        Vector3 bottom = meshTransform.TransformPoint(bounds.center - Vector3.Scale(heightAxis, bounds.extents));
        if (top.y < bottom.y)
            heightLocal = -heightLocal;
    }

    void SeatOnArm()
    {
        Transform hand = shield.parent;
        if (hand == null || meshTransform == null)
            return;

        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 faceAxis = ThinnestAxis(bounds.size);
        float scale = Mathf.Max(shield.lossyScale.x, Mathf.Max(shield.lossyScale.y, shield.lossyScale.z));
        float halfThickness = 0.5f * Vector3.Scale(faceAxis, bounds.size).magnitude * scale;
        Vector3 worldFace = shield.TransformDirection(faceLocal).normalized;
        if (Vector3.Dot(worldFace, Outward()) < 0f)
            worldFace = -worldFace;

        Transform middle = null;
        float fingerClearance = 0.02f;
        foreach (var child in hand.GetComponentsInChildren<Transform>(true))
        {
            if (child == shield || child.IsChildOf(shield))
                continue;
            if (middle == null && child.name.Contains("MiddleFinger1"))
                middle = child;
        }

        Vector3 palm = middle != null ? Vector3.Lerp(hand.position, middle.position, 0.55f) : hand.position;
        foreach (var child in hand.GetComponentsInChildren<Transform>(true))
        {
            if (child == shield || child.IsChildOf(shield))
                continue;
            float along = Vector3.Dot(child.position - palm, worldFace);
            if (along > fingerClearance)
                fingerClearance = along;
        }

        // Finger bones stop short of the fingertips, so leave a little mesh past the last joint.
        fingerClearance += 0.03f;
        Vector3 shieldCenter = meshTransform.TransformPoint(bounds.center);
        Vector3 targetCenter = palm + worldFace * (fingerClearance + halfThickness) + Vector3.up * 0.03f;
        shield.position += targetCenter - shieldCenter;
    }

    void Orient(Vector3 localPrimary, Vector3 localSecondary, Vector3 worldPrimary, Vector3 worldSecondary)
    {
        if (localPrimary.sqrMagnitude < 0.001f || localSecondary.sqrMagnitude < 0.001f)
            return;
        if (worldPrimary.sqrMagnitude < 0.001f || worldSecondary.sqrMagnitude < 0.001f)
            return;

        Quaternion localBasis = Quaternion.LookRotation(localSecondary.normalized, localPrimary.normalized);
        Quaternion worldBasis = Quaternion.LookRotation(worldSecondary.normalized, worldPrimary.normalized);
        shield.rotation = worldBasis * Quaternion.Inverse(localBasis);
    }

    Vector3 Outward()
    {
        Transform player = transform.parent;
        Vector3 outward = player != null ? -player.right : -transform.right;
        outward.y = 0f;
        return outward.sqrMagnitude > 0.001f ? outward.normalized : Vector3.left;
    }

    static Vector3 LongestAxis(Vector3 size)
    {
        if (size.z >= size.x && size.z >= size.y)
            return Vector3.forward;
        if (size.y >= size.x && size.y >= size.z)
            return Vector3.up;
        return Vector3.right;
    }

    static Vector3 ThinnestAxis(Vector3 size)
    {
        if (size.z <= size.x && size.z <= size.y)
            return Vector3.forward;
        if (size.y <= size.x && size.y <= size.z)
            return Vector3.up;
        return Vector3.right;
    }
}
