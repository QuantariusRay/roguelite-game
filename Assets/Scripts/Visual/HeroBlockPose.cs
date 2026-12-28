using UnityEngine;

[DefaultExecutionOrder(40)]
public class HeroBlockPose : MonoBehaviour
{
    Animator animator;
    PlayerCombat combat;
    PlayerInventory inventory;
    float weight;

    public static bool WantsTwoHandGuard(PlayerCombat combat, PlayerInventory inventory)
    {
        if (combat == null || !combat.IsBlocking || !combat.CanDefend)
            return false;
        if (combat.Definition != null && combat.Definition.offhandPrefab != null)
            return false;
        if (inventory != null && inventory.CurrentWeapon != null && inventory.CurrentWeapon.style == WeaponStyle.Ranged)
            return false;
        return true;
    }

    void OnAnimatorIK(int layerIndex)
    {
        Cache();
        if (animator == null || !animator.isHuman)
            return;

        bool want = WantsTwoHandGuard(combat, inventory);
        weight = Mathf.MoveTowards(weight, want ? 1f : 0f, Time.deltaTime * 10f);

        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
        animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
        animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);

        if (weight <= 0.001f || combat == null)
            return;

        Transform body = combat.transform;
        Vector3 chest = GuardPoint(body);
        Vector3 rightTarget = chest + body.right * 0.05f + Vector3.up * 0.035f;
        Vector3 leftTarget = chest - body.right * 0.03f - Vector3.up * 0.075f;

        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, rightTarget);
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, leftTarget);
    }

    void LateUpdate()
    {
        Cache();
        if (weight <= 0.001f || animator == null || !animator.isHuman || combat == null)
            return;
        if (!WantsTwoHandGuard(combat, inventory) && weight < 0.99f)
            return;

        Transform upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        Transform hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (upper == null || lower == null || hand == null || rightHand == null)
            return;

        Vector3 target = LeftGripTarget(rightHand);
        Vector3 hint = combat.transform.position + combat.transform.right * -0.28f + Vector3.up * 0.95f + combat.transform.forward * 0.08f;
        SolveTwoBone(upper, lower, hand, Vector3.Lerp(hand.position, target, weight), hint);
    }

    Vector3 LeftGripTarget(Transform rightHand)
    {
        Transform weapon = FindWeapon();
        if (weapon != null)
        {
            var filter = weapon.GetComponentInChildren<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                Bounds bounds = filter.sharedMesh.bounds;
                Vector3 lengthAxis = LongestAxis(bounds.size);
                Vector3 endA = filter.transform.TransformPoint(bounds.center + Vector3.Scale(lengthAxis, bounds.extents));
                Vector3 endB = filter.transform.TransformPoint(bounds.center - Vector3.Scale(lengthAxis, bounds.extents));
                Vector3 pommel = (endA - rightHand.position).sqrMagnitude <= (endB - rightHand.position).sqrMagnitude ? endA : endB;
                Vector3 tip = pommel == endA ? endB : endA;
                Vector3 blade = tip - pommel;
                if (blade.sqrMagnitude > 0.0001f)
                {
                    float length = blade.magnitude;
                    Vector3 grip = pommel + blade.normalized * Mathf.Clamp(length * 0.14f, 0.04f, 0.16f);
                    return grip - blade.normalized * 0.055f;
                }
            }
        }

        return rightHand.position - Vector3.up * 0.07f - combat.transform.right * 0.02f;
    }

    Transform FindWeapon()
    {
        Transform visual = combat != null ? combat.transform.Find("Visual") : null;
        if (visual == null)
            visual = transform;

        foreach (var child in visual.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Weapon")
                return child;
        }

        return null;
    }

    static Vector3 GuardPoint(Transform body)
    {
        return body.position + Vector3.up * 1.22f + body.forward * 0.34f;
    }

    static void SolveTwoBone(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 hint)
    {
        Vector3 rootPos = upper.position;
        Vector3 midPos = lower.position;
        Vector3 endPos = hand.position;
        float upperLen = Vector3.Distance(rootPos, midPos);
        float lowerLen = Vector3.Distance(midPos, endPos);
        if (upperLen < 0.001f || lowerLen < 0.001f)
            return;

        Vector3 toTarget = target - rootPos;
        float dist = Mathf.Clamp(toTarget.magnitude, 0.02f, upperLen + lowerLen - 0.001f);
        Vector3 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : (endPos - rootPos).normalized;
        Vector3 hintDir = hint - rootPos;
        Vector3 axis = Vector3.Cross(dir, hintDir);
        if (axis.sqrMagnitude < 0.0001f)
            axis = Vector3.Cross(dir, Vector3.up);
        if (axis.sqrMagnitude < 0.0001f)
            axis = Vector3.right;
        axis.Normalize();

        float cosUpper = (upperLen * upperLen + dist * dist - lowerLen * lowerLen) / (2f * upperLen * dist);
        float upperAngle = Mathf.Acos(Mathf.Clamp(cosUpper, -1f, 1f));
        Vector3 desiredMid = rootPos + Quaternion.AngleAxis(upperAngle * Mathf.Rad2Deg, axis) * dir * upperLen;
        upper.rotation = Quaternion.FromToRotation(midPos - rootPos, desiredMid - rootPos) * upper.rotation;

        midPos = lower.position;
        endPos = hand.position;
        lower.rotation = Quaternion.FromToRotation(endPos - midPos, target - midPos) * lower.rotation;
    }

    void Cache()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (combat == null)
            combat = GetComponentInParent<PlayerCombat>();
        if (inventory == null)
            inventory = GetComponentInParent<PlayerInventory>();
    }

    static Vector3 LongestAxis(Vector3 size)
    {
        if (size.z >= size.x && size.z >= size.y)
            return Vector3.forward;
        if (size.y >= size.x && size.y >= size.z)
            return Vector3.up;
        return Vector3.right;
    }
}
