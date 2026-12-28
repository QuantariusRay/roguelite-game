using UnityEngine;

public class HeldWeaponPose : MonoBehaviour
{
    Transform weapon;
    Transform meshTransform;
    MeshFilter filter;
    PlayerCombat combat;
    PlayerInventory inventory;
    CharacterDefinition definition;
    Quaternion restLocal = Quaternion.identity;
    Vector3 restPosition = Vector3.zero;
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

        if (HeroBlockPose.WantsTwoHandGuard(combat, inventory))
        {
            Orient(bladeLocal, widthLocal, Vector3.up, Facing());
            SeatGrip();
            return;
        }

        CharacterDefinition hold = HoldDefinition();
        if (hold != null && hold.authoredHoldPose)
        {
            ApplyAuthoredPose();
            return;
        }

        if (combat != null && combat.IsAttacking)
        {
            weapon.localRotation = restLocal;
            weapon.localPosition = restPosition;
            return;
        }

        Orient(bladeLocal, widthLocal, Vector3.up, Facing());
        SeatGrip();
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
        Vector3 scale = definition.weaponLocalScale.sqrMagnitude > 0.0001f ? definition.weaponLocalScale : Vector3.one;
        weapon.localScale = scale;

        MeshFilter referenceFilter = ReferenceMeleeFilter(definition);
        if (referenceFilter == null || referenceFilter.sharedMesh == null || filter.sharedMesh == referenceFilter.sharedMesh
            || !TryAlignToReferenceHold(definition, referenceFilter, scale))
        {
            weapon.localPosition = definition.weaponLocalPosition;
            weapon.localRotation = Quaternion.Euler(definition.weaponLocalEuler);
        }
    }

    bool TryAlignToReferenceHold(CharacterDefinition definition, MeshFilter referenceFilter, Vector3 scale)
    {
        Transform referenceRoot = referenceFilter.transform;
        while (referenceRoot.parent != null)
            referenceRoot = referenceRoot.parent;

        if (!TryMeasureHold(referenceFilter, referenceRoot, out Vector3 referenceGrip, out Vector3 referenceBlade, out Vector3 referenceWidth))
            return false;
        if (!TryMeasureHold(filter, weapon, out Vector3 grip, out Vector3 blade, out Vector3 width))
            return false;

        Quaternion authoredRotation = Quaternion.Euler(definition.weaponLocalEuler);
        Vector3 authoredPosition = definition.weaponLocalPosition;
        Vector3 referenceScale = definition.weaponLocalScale.sqrMagnitude > 0.0001f ? definition.weaponLocalScale : Vector3.one;
        Vector3 gripHand = authoredPosition + authoredRotation * Vector3.Scale(referenceGrip, referenceScale);
        Vector3 bladeHand = authoredRotation * referenceBlade;
        Vector3 widthHand = authoredRotation * referenceWidth;
        if (bladeHand.sqrMagnitude < 0.0001f || widthHand.sqrMagnitude < 0.0001f)
            return false;

        Quaternion localBasis = Quaternion.LookRotation(width, blade);
        Quaternion handBasis = Quaternion.LookRotation(widthHand.normalized, bladeHand.normalized);
        weapon.localRotation = handBasis * Quaternion.Inverse(localBasis);
        weapon.localPosition = gripHand - weapon.localRotation * Vector3.Scale(grip, scale);
        return true;
    }

    static MeshFilter ReferenceMeleeFilter(CharacterDefinition definition)
    {
        // Authored holds are measured on the starter sword. The class melee prefab
        // can be a different mesh, and remapping the starter onto that mesh would
        // pull the grip out of the authored hand pose.
        GameDatabase database = Resources.Load<GameDatabase>("GameDatabase");
        WeaponDefinition starter = database != null ? database.GetStartingWeapon() : null;
        GameObject referencePrefab = starter != null && starter.visualPrefab != null
            ? starter.visualPrefab
            : definition != null ? definition.meleeWeaponPrefab : null;
        if (referencePrefab == null)
            return null;
        return referencePrefab.GetComponentInChildren<MeshFilter>();
    }

    static bool TryMeasureHold(MeshFilter source, Transform root, out Vector3 gripLocal, out Vector3 bladeLocal, out Vector3 widthLocal)
    {
        gripLocal = Vector3.zero;
        bladeLocal = Vector3.back;
        widthLocal = Vector3.right;
        if (source == null || source.sharedMesh == null || root == null)
            return false;

        Transform mesh = source.transform;
        Bounds bounds = source.sharedMesh.bounds;
        Vector3 lengthAxis = LongestAxis(bounds.size);
        Vector3 endA = MeshPointToRoot(root, mesh, bounds.center + Vector3.Scale(lengthAxis, bounds.extents));
        Vector3 endB = MeshPointToRoot(root, mesh, bounds.center - Vector3.Scale(lengthAxis, bounds.extents));

        // These weapon meshes keep the pivot near the handle, so the nearer end is the pommel.
        Vector3 pommel = endA.sqrMagnitude <= endB.sqrMagnitude ? endA : endB;
        Vector3 tip = pommel == endA ? endB : endA;
        Vector3 blade = tip - pommel;
        if (blade.sqrMagnitude < 0.0001f)
            return false;

        float length = blade.magnitude;
        bladeLocal = blade / length;
        gripLocal = pommel + bladeLocal * (length * 0.14f);

        Vector3 widthAxis = WidthAxis(bounds.size, lengthAxis);
        widthLocal = MeshDirectionToRoot(root, mesh, widthAxis);
        widthLocal = Vector3.ProjectOnPlane(widthLocal, bladeLocal);
        if (widthLocal.sqrMagnitude < 0.0001f)
            widthLocal = Vector3.Cross(bladeLocal, Vector3.up);
        if (widthLocal.sqrMagnitude < 0.0001f)
            widthLocal = Vector3.Cross(bladeLocal, Vector3.right);
        widthLocal.Normalize();
        return true;
    }

    static Vector3 MeshPointToRoot(Transform root, Transform mesh, Vector3 meshLocal)
    {
        if (mesh == root)
            return meshLocal;
        return root.InverseTransformPoint(mesh.TransformPoint(meshLocal));
    }

    static Vector3 MeshDirectionToRoot(Transform root, Transform mesh, Vector3 meshLocal)
    {
        if (mesh == root)
            return meshLocal.normalized;
        return root.InverseTransformDirection(mesh.TransformDirection(meshLocal)).normalized;
    }

    void Cache()
    {
        if (combat == null)
            combat = GetComponentInParent<PlayerCombat>();
        if (inventory == null)
            inventory = GetComponentInParent<PlayerInventory>();
        if (definition == null && combat != null)
            definition = combat.Definition;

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
        restPosition = weapon != null ? weapon.localPosition : Vector3.zero;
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

    void SeatGrip()
    {
        Transform hand = weapon.parent;
        if (hand == null || meshTransform == null || filter.sharedMesh == null)
            return;

        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 lengthAxis = LongestAxis(bounds.size);
        Vector3 endA = meshTransform.TransformPoint(bounds.center + Vector3.Scale(lengthAxis, bounds.extents));
        Vector3 endB = meshTransform.TransformPoint(bounds.center - Vector3.Scale(lengthAxis, bounds.extents));
        Vector3 pommel = (endA - hand.position).sqrMagnitude <= (endB - hand.position).sqrMagnitude ? endA : endB;
        Vector3 tip = pommel == endA ? endB : endA;
        Vector3 blade = tip - pommel;
        if (blade.sqrMagnitude < 0.0001f)
            return;

        float length = blade.magnitude;
        Vector3 grip = pommel + blade.normalized * Mathf.Clamp(length * 0.14f, 0.04f, 0.16f);
        Vector3 palm = PalmPoint(hand);
        weapon.position += palm - grip;
    }

    Vector3 PalmPoint(Transform hand)
    {
        Transform middle = FindChild(hand, "MiddleFinger1");
        Transform thumb = FindChild(hand, "ThumbFinger1");
        Vector3 alongFingers = middle != null ? middle.position - hand.position : hand.forward;
        if (alongFingers.sqrMagnitude < 0.0001f)
            alongFingers = hand.up;

        float reach = alongFingers.magnitude;
        Vector3 palm = hand.position + alongFingers.normalized * Mathf.Clamp(reach * 0.62f, 0.035f, 0.08f);
        if (thumb == null)
            return palm;

        Vector3 palmNormal = Vector3.Cross(alongFingers.normalized, (thumb.position - hand.position).normalized);
        if (palmNormal.sqrMagnitude < 0.0001f)
            return palm;

        palmNormal.Normalize();
        Transform player = transform.parent;
        Vector3 inward = player != null ? player.position - hand.position : -palmNormal;
        inward.y = 0f;
        if (Vector3.Dot(palmNormal, inward) < 0f)
            palmNormal = -palmNormal;
        return palm + palmNormal * 0.038f;
    }

    static Transform FindChild(Transform root, string namePart)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name.Contains(namePart))
                return child;
        }

        return null;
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
