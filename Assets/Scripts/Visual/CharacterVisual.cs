using UnityEngine;

public static class CharacterVisual
{
    const float TargetHeight = 1.85f;
    public static readonly Quaternion FacingRotation = Quaternion.Euler(0f, 180f, 0f);

    public static GameObject Create(CharacterDefinition character, WeaponDefinition weapon, Color fallbackWeaponColor)
    {
        if (character == null || character.visualPrefab == null)
        {
            Color body = character != null ? character.bodyColor : Color.gray;
            return PlaceholderFactory.CreateHumanoid("Visual", body, Vector3.one, true, fallbackWeaponColor);
        }

        var visual = Object.Instantiate(character.visualPrefab);
        visual.name = "Visual";
        visual.transform.SetPositionAndRotation(Vector3.zero, FacingRotation);
        StripGameplayComponents(visual);
        FitToHeight(visual, TargetHeight);
        EnsureAnimator(visual);
        Equip(visual.transform, character, weapon);
        if (visual.GetComponent<HeldWeaponPose>() == null)
            visual.AddComponent<HeldWeaponPose>();
        if (visual.GetComponent<HeldOffhandPose>() == null)
            visual.AddComponent<HeldOffhandPose>();
        EnsureBlockPose(visual);
        return visual;
    }

    public static void Equip(Transform visual, CharacterDefinition character, WeaponDefinition weapon)
    {
        if (visual == null || character == null || character.visualPrefab == null)
            return;

        ClearHeld(visual, "Weapon");
        ClearHeld(visual, "Offhand");

        bool ranged = weapon != null && weapon.style == WeaponStyle.Ranged;
        GameObject heldPrefab = weapon != null ? weapon.visualPrefab : null;
        if (heldPrefab == null)
        {
            heldPrefab = ranged && character.rangedWeaponPrefab != null
                ? character.rangedWeaponPrefab
                : character.meleeWeaponPrefab;
        }

        Transform rightHand = FindBone(visual, HumanBodyBones.RightHand, "Wrist_R");
        Transform leftHand = FindBone(visual, HumanBodyBones.LeftHand, "Wrist_L");
        Transform weaponHand = ranged ? leftHand ?? rightHand : rightHand;
        Vector3 weaponEuler = ranged ? new Vector3(0f, -90f, -90f) : character.weaponLocalEuler;

        if (heldPrefab != null && weaponHand != null)
            Attach(heldPrefab, weaponHand, "Weapon", character.weaponLocalPosition, weaponEuler, character.weaponLocalScale);

        if (!ranged && character.offhandPrefab != null && leftHand != null)
            Attach(character.offhandPrefab, leftHand, "Offhand", character.offhandLocalPosition, character.offhandLocalEuler, character.offhandLocalScale);
    }

    static void Attach(GameObject prefab, Transform hand, string name, Vector3 localPosition, Vector3 localEuler, Vector3 localScale)
    {
        var held = Object.Instantiate(prefab, hand, false);
        held.name = name;
        held.transform.localPosition = localPosition;
        held.transform.localRotation = Quaternion.Euler(localEuler);
        held.transform.localScale = localScale.sqrMagnitude > 0.0001f ? localScale : Vector3.one;
        StripGameplayComponents(held);
    }

    static void ClearHeld(Transform visual, string name)
    {
        var existing = visual.GetComponentsInChildren<Transform>(true);
        foreach (var child in existing)
        {
            if (child != null && child.name == name && child != visual)
            {
                child.name = name + "_old";
                child.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Object.Destroy(child.gameObject);
                else
                    Object.DestroyImmediate(child.gameObject);
            }
        }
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

    static void EnsureBlockPose(GameObject visual)
    {
        var animator = visual.GetComponent<Animator>() ?? visual.GetComponentInChildren<Animator>();
        if (animator == null)
            return;
        if (animator.GetComponent<HeroBlockPose>() == null)
            animator.gameObject.AddComponent<HeroBlockPose>();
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

    static void StripGameplayComponents(GameObject root)
    {
        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            Object.Destroy(collider);
        foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
            Object.Destroy(body);
    }
}
