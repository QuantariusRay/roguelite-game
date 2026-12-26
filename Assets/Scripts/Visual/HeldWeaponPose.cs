using UnityEngine;

public class HeldWeaponPose : MonoBehaviour
{
    Transform weapon;
    Transform meshTransform;
    MeshFilter filter;
    PlayerCombat combat;
    PlayerInventory inventory;
    Quaternion restLocal = Quaternion.identity;
    Vector3 bladeLocal = Vector3.back;
    Vector3 widthLocal = Vector3.right;
    Vector3 bowLengthLocal = Vector3.up;
    Vector3 bowCurveLocal = Vector3.forward;
    bool ranged;

    void LateUpdate()
    {
        Cache();
        if (weapon == null || filter == null || filter.sharedMesh == null)
            return;

        if (ranged)
        {
            Orient(bowLengthLocal, bowCurveLocal, Vector3.up, Facing());
            return;
        }

        if (combat != null && combat.IsAttacking)
        {
            weapon.localRotation = restLocal;
            return;
        }

        Orient(bladeLocal, widthLocal, Facing(), Right());
    }

    void Cache()
    {
        if (combat == null)
            combat = GetComponentInParent<PlayerCombat>();
        if (inventory == null)
            inventory = GetComponentInParent<PlayerInventory>();

        Transform found = null;
        foreach (var child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Weapon")
            {
                found = child;
                break;
            }
        }

        if (found == weapon)
            return;

        weapon = found;
        filter = weapon != null ? weapon.GetComponentInChildren<MeshFilter>() : null;
        meshTransform = filter != null ? filter.transform : null;
        restLocal = weapon != null ? weapon.localRotation : Quaternion.identity;
        ranged = inventory != null && inventory.CurrentWeapon != null && inventory.CurrentWeapon.style == WeaponStyle.Ranged;
        MeasureAxes();
    }

    void MeasureAxes()
    {
        if (weapon == null || filter == null || filter.sharedMesh == null || meshTransform == null)
            return;

        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 lengthAxis = LongestAxis(bounds.size);
        Vector3 tip = meshTransform.TransformPoint(bounds.center + Vector3.Scale(lengthAxis, bounds.extents));
        Vector3 pommel = meshTransform.TransformPoint(bounds.center - Vector3.Scale(lengthAxis, bounds.extents));
        Transform hand = weapon.parent;
        if (hand != null && (pommel - hand.position).sqrMagnitude > (tip - hand.position).sqrMagnitude)
        {
            Vector3 swap = tip;
            tip = pommel;
            pommel = swap;
        }

        bladeLocal = weapon.InverseTransformDirection((tip - pommel).normalized);
        bowLengthLocal = weapon.InverseTransformDirection(meshTransform.TransformDirection(lengthAxis)).normalized;

        Vector3 size = bounds.size;
        Vector3 widthAxis = WidthAxis(size, lengthAxis);
        widthLocal = weapon.InverseTransformDirection(meshTransform.TransformDirection(widthAxis)).normalized;

        // The string sits farther from the grip than the belly, so the bounds
        // center is pulled toward the string. The belly faces the other way.
        Vector3 curve = Vector3.Project(bounds.center, lengthAxis) - bounds.center;
        if (curve.sqrMagnitude < 0.0001f)
            curve = Vector3.Cross(lengthAxis, widthAxis);
        bowCurveLocal = weapon.InverseTransformDirection(meshTransform.TransformDirection(curve.normalized)).normalized;
    }

    void Orient(Vector3 localPrimary, Vector3 localSecondary, Vector3 worldPrimary, Vector3 worldSecondary)
    {
        if (localPrimary.sqrMagnitude < 0.001f || localSecondary.sqrMagnitude < 0.001f)
            return;
        if (worldPrimary.sqrMagnitude < 0.001f || worldSecondary.sqrMagnitude < 0.001f)
            return;

        Quaternion localBasis = Quaternion.LookRotation(localSecondary.normalized, localPrimary.normalized);
        Quaternion worldBasis = Quaternion.LookRotation(worldSecondary.normalized, worldPrimary.normalized);
        weapon.rotation = worldBasis * Quaternion.Inverse(localBasis);
    }

    Vector3 Facing()
    {
        Transform player = transform.parent;
        Vector3 forward = player != null ? player.forward : -transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
    }

    Vector3 Right()
    {
        Transform player = transform.parent;
        Vector3 right = player != null ? player.right : -transform.right;
        right.y = 0f;
        return right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
    }

    static Vector3 LongestAxis(Vector3 size)
    {
        if (size.z >= size.x && size.z >= size.y)
            return Vector3.forward;
        if (size.y >= size.x && size.y >= size.z)
            return Vector3.up;
        return Vector3.right;
    }

    static Vector3 WidthAxis(Vector3 size, Vector3 lengthAxis)
    {
        if (Mathf.Abs(lengthAxis.y) > 0.5f)
            return size.x >= size.z ? Vector3.right : Vector3.forward;
        if (Mathf.Abs(lengthAxis.z) > 0.5f)
            return size.x >= size.y ? Vector3.right : Vector3.up;
        return size.y >= size.z ? Vector3.up : Vector3.forward;
    }
}
