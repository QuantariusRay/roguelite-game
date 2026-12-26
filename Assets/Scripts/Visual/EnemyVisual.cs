using UnityEngine;

public static class EnemyVisual
{
    const float TargetHeight = 1.85f;
    public static readonly Quaternion FacingRotation = Quaternion.Euler(0f, 180f, 0f);

    public static GameObject Create(EnemyDefinition definition, ModifierDefinition modifier, bool isBoss, string displayName, Vector3 extraScale, Color tint)
    {
        Resolve(definition, isBoss, displayName, out GameObject prefab, out GameObject weaponPrefab, out GameObject offhandPrefab, out Vector3 weaponPos, out Vector3 weaponEuler, out Vector3 offhandPos, out Vector3 offhandEuler);
        if (prefab == null)
            return null;

        var visual = Object.Instantiate(prefab);
        visual.name = "Visual";
        visual.transform.SetPositionAndRotation(Vector3.zero, FacingRotation);
        StripGameplayComponents(visual);
        FitToHeight(visual, TargetHeight);
        visual.transform.localScale = Vector3.Scale(visual.transform.localScale, extraScale);
        EnsureAnimator(visual);
        Equip(visual.transform, weaponPrefab, offhandPrefab, weaponPos, weaponEuler, offhandPos, offhandEuler);
        ApplyTint(visual, modifier);
        if (visual.GetComponent<EnemyAnimator>() == null)
            visual.AddComponent<EnemyAnimator>();
        if (visual.GetComponent<EnemyHeldWeaponPose>() == null)
            visual.AddComponent<EnemyHeldWeaponPose>();
        return visual;
    }

    public static float Height(GameObject visual, float fallback)
    {
        if (visual == null)
            return fallback;

        var renderers = visual.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return fallback;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].enabled)
                bounds.Encapsulate(renderers[i].bounds);
        }

        return Mathf.Max(fallback * 0.5f, bounds.size.y);
    }

    static void Resolve(EnemyDefinition definition, bool isBoss, string displayName, out GameObject prefab, out GameObject weaponPrefab, out GameObject offhandPrefab, out Vector3 weaponPos, out Vector3 weaponEuler, out Vector3 offhandPos, out Vector3 offhandEuler)
    {
        prefab = definition != null ? definition.visualPrefab : null;
        weaponPrefab = definition != null ? definition.weaponPrefab : null;
        offhandPrefab = definition != null ? definition.offhandPrefab : null;
        weaponPos = definition != null ? definition.weaponLocalPosition : new Vector3(0f, 0.08f, 0.02f);
        weaponEuler = definition != null ? definition.weaponLocalEuler : new Vector3(0f, 90f, 90f);
        offhandPos = definition != null ? definition.offhandLocalPosition : new Vector3(0f, 0.05f, 0.04f);
        offhandEuler = definition != null ? definition.offhandLocalEuler : new Vector3(0f, 90f, 0f);

        if (!isBoss)
            return;

        var database = Resources.Load<GameDatabase>("GameDatabase");
        if (database == null || database.bosses == null)
            return;

        foreach (var boss in database.bosses)
        {
            if (boss == null || boss.displayName != displayName)
                continue;
            if (boss.visualPrefab != null)
                prefab = boss.visualPrefab;
            if (boss.weaponPrefab != null)
                weaponPrefab = boss.weaponPrefab;
            if (boss.offhandPrefab != null)
                offhandPrefab = boss.offhandPrefab;
            return;
        }
    }

    static void Equip(Transform visual, GameObject weaponPrefab, GameObject offhandPrefab, Vector3 weaponPos, Vector3 weaponEuler, Vector3 offhandPos, Vector3 offhandEuler)
    {
        Transform rightHand = FindBone(visual, HumanBodyBones.RightHand, "Bip001 R Hand");
        Transform leftHand = FindBone(visual, HumanBodyBones.LeftHand, "Bip001 L Hand");
        if (weaponPrefab != null && rightHand != null)
            Attach(weaponPrefab, rightHand, "Weapon", weaponPos, weaponEuler);
        if (offhandPrefab != null && leftHand != null)
            Attach(offhandPrefab, leftHand, "Offhand", offhandPos, offhandEuler);
    }

    static void Attach(GameObject prefab, Transform hand, string name, Vector3 localPosition, Vector3 localEuler)
    {
        var held = Object.Instantiate(prefab, hand, false);
        held.name = name;
        held.transform.localPosition = localPosition;
        held.transform.localRotation = Quaternion.Euler(localEuler);
        held.transform.localScale = Vector3.one;
        StripGameplayComponents(held);
    }

    static Transform FindBone(Transform visual, HumanBodyBones bone, string fallbackName)
    {
        var animator = visual.GetComponentInChildren<Animator>();
        if (animator != null && animator.avatar != null && animator.avatar.isHuman)
        {
            var mapped = animator.GetBoneTransform(bone);
            if (mapped != null)
                return mapped;
        }

        foreach (var child in visual.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == fallbackName)
                return child;
        }

        return null;
    }

    static void EnsureAnimator(GameObject visual)
    {
        var animator = visual.GetComponent<Animator>() ?? visual.GetComponentInChildren<Animator>();
        if (animator == null)
            animator = visual.AddComponent<Animator>();

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var controller = Resources.Load<RuntimeAnimatorController>("HeroAnimator");
        if (controller != null)
            animator.runtimeAnimatorController = controller;
    }

    static void FitToHeight(GameObject visual, float targetHeight)
    {
        var renderers = visual.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        if (bounds.size.y < 0.05f)
            return;

        float scale = targetHeight / bounds.size.y;
        visual.transform.localScale *= scale;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        visual.transform.position += Vector3.up * -bounds.min.y;
    }

    static void ApplyTint(GameObject visual, ModifierDefinition modifier)
    {
        if (modifier == null)
            return;

        Color applied = modifier.tint;
        if (ApproximatelyWhite(applied))
            return;

        foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
        {
            if (renderer == null || IsHeldItem(renderer.transform))
                continue;

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Color current = Color.white;
            if (renderer.sharedMaterial != null)
            {
                if (renderer.sharedMaterial.HasProperty("_BaseColor"))
                    current = renderer.sharedMaterial.GetColor("_BaseColor");
                else if (renderer.sharedMaterial.HasProperty("_Color"))
                    current = renderer.sharedMaterial.GetColor("_Color");
            }

            Color tinted = Color.Lerp(current, applied, 0.28f);
            block.SetColor("_BaseColor", tinted);
            block.SetColor("_Color", tinted);
            renderer.SetPropertyBlock(block);
        }
    }

    static bool IsHeldItem(Transform node)
    {
        while (node != null)
        {
            if (node.name == "Weapon" || node.name == "Offhand")
                return true;
            node = node.parent;
        }

        return false;
    }

    static bool ApproximatelyWhite(Color color)
    {
        return color.r > 0.97f && color.g > 0.97f && color.b > 0.97f;
    }

    static void StripGameplayComponents(GameObject root)
    {
        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            Object.Destroy(collider);
        foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
            Object.Destroy(body);
    }
}
