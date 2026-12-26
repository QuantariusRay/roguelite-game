using UnityEngine;

public class EnemyHeldWeaponPose : MonoBehaviour
{
    Transform weapon;
    Transform meshTransform;
    MeshFilter filter;
    Animator animator;
    EnemyBrain brain;
    Quaternion restLocal = Quaternion.identity;
    Vector3 bladeLocal = Vector3.back;
    Vector3 widthLocal = Vector3.right;
    bool posed;

    void LateUpdate()
    {
        Cache();
        if (weapon == null || filter == null || filter.sharedMesh == null)
            return;

        if (IsSwinging())
        {
            weapon.localRotation = restLocal;
            return;
        }

        Orient(bladeLocal, widthLocal, Facing(), Right());
        restLocal = weapon.localRotation;
        posed = true;
    }

    void Cache()
    {
        if (brain == null)
            brain = GetComponentInParent<EnemyBrain>();
        if (animator == null)
            animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();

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
        posed = false;
        MeasureAxes();
    }

    void MeasureAxes()
    {
        if (weapon == null || filter == null || filter.sharedMesh == null || meshTransform == null)
            return;

        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 lengthAxis = LongestAxis(bounds.size);
        Vector3 plus = bounds.center + Vector3.Scale(lengthAxis, bounds.extents);
        Vector3 minus = bounds.center - Vector3.Scale(lengthAxis, bounds.extents);
        Vector3 tip = plus.sqrMagnitude >= minus.sqrMagnitude ? plus : minus;
        Vector3 pommel = tip == plus ? minus : plus;

        bladeLocal = weapon.InverseTransformDirection(meshTransform.TransformDirection((tip - pommel).normalized)).normalized;
        Vector3 widthAxis = WidthAxis(bounds.size, lengthAxis);
        widthLocal = weapon.InverseTransformDirection(meshTransform.TransformDirection(widthAxis)).normalized;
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

    bool IsSwinging()
    {
        if (!posed)
            return false;
        if (brain != null && brain.IsTelegraphing)
            return true;
        if (animator == null || animator.runtimeAnimatorController == null)
            return false;

        var info = animator.GetCurrentAnimatorStateInfo(0);
        return info.IsName("Slash1") || info.IsName("Slash2") || info.IsName("Slash3") || info.IsName("BowShot");
    }

    Vector3 Facing()
    {
        Transform root = transform.parent;
        Vector3 forward = root != null ? root.forward : transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
    }

    Vector3 Right()
    {
        Transform root = transform.parent;
        Vector3 right = root != null ? root.right : transform.right;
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
