using UnityEngine;

public class HeroAnimator : MonoBehaviour
{
    public bool Driving { get; private set; }

    Animator animator;
    PlayerCombat combat;
    PlayerInventory inventory;
    Health health;
    CharacterController controller;
    CharacterDefinition character;
    float lastHealth = -1f;
    bool bound;

    public void Bind()
    {
        var player = GetComponent<PlayerController>();
        combat = GetComponent<PlayerCombat>();
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<Health>();
        controller = GetComponent<CharacterController>();
        character = combat != null ? combat.Definition : player != null ? player.Definition : null;
        animator = FindAnimator();
        ApplyController();
        Driving = animator != null && animator.runtimeAnimatorController != null && animator.avatar != null && animator.avatar.isHuman;
        bound = true;
        lastHealth = health != null ? health.CurrentHealth : -1f;

        if (health != null)
        {
            health.Changed -= OnHealthChanged;
            health.Died -= OnDied;
            health.Changed += OnHealthChanged;
            health.Died += OnDied;
        }
    }

    void OnDestroy()
    {
        if (health == null)
            return;

        health.Changed -= OnHealthChanged;
        health.Died -= OnDied;
    }

    void Update()
    {
        if (!bound)
            Bind();
        if (!Driving)
        {
            animator = FindAnimator();
            ApplyController();
            Driving = animator != null && animator.runtimeAnimatorController != null && animator.avatar != null && animator.avatar.isHuman;
        }

        if (!Driving || animator == null)
            return;

        bool menuOpen = RunDirector.Instance != null && RunDirector.Instance.Hud != null && RunDirector.Instance.Hud.MenuOpen;
        bool dead = health != null && health.IsDead;
        bool ranged = inventory != null && inventory.CurrentWeapon != null && inventory.CurrentWeapon.style == WeaponStyle.Ranged;
        bool shield = !ranged && character != null && character.offhandPrefab != null;
        bool blocking = combat != null && combat.IsBlocking && !dead;

        float speed = 0f;
        if (!dead && !menuOpen && controller != null)
        {
            Vector3 planar = controller.velocity;
            planar.y = 0f;
            float maxSpeed = inventory != null ? inventory.MoveSpeed : 6f;
            speed = maxSpeed > 0.05f ? Mathf.Clamp01(planar.magnitude / maxSpeed) : 0f;
        }

        animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
        animator.SetBool("Ranged", ranged);
        animator.SetBool("Shield", shield);
        animator.SetBool("Block", blocking);
        animator.SetBool("Dead", dead);
        animator.SetInteger("Combo", combat != null ? combat.ComboStep : 0);
    }

    public void PlayAttack()
    {
        if (!Driving || animator == null)
            return;

        FireAttack();
    }

    void FireAttack()
    {
        animator.ResetTrigger("Attack");
        animator.SetInteger("Combo", combat != null ? Mathf.Max(1, combat.ComboStep) : 1);
        animator.SetBool("Ranged", inventory != null && inventory.CurrentWeapon != null && inventory.CurrentWeapon.style == WeaponStyle.Ranged);
        animator.SetTrigger("Attack");
    }

    void OnHealthChanged(Health changed)
    {
        if (!Driving || animator == null || changed == null)
            return;

        if (lastHealth >= 0f && changed.CurrentHealth < lastHealth - 0.01f && !changed.IsDead)
            animator.SetTrigger("Hit");

        lastHealth = changed.CurrentHealth;
    }

    void OnDied(Health changed)
    {
        if (!Driving || animator == null)
            return;

        animator.SetBool("Dead", true);
        animator.SetBool("Block", false);
    }

    Animator FindAnimator()
    {
        var visual = transform.Find("Visual");
        if (visual != null)
        {
            var nested = visual.GetComponentInChildren<Animator>();
            if (nested != null)
                return nested;
        }

        return GetComponentInChildren<Animator>();
    }

    void ApplyController()
    {
        if (animator == null)
            return;

        var controllerAsset = Resources.Load<RuntimeAnimatorController>("HeroAnimator");
        if (controllerAsset != null)
            animator.runtimeAnimatorController = controllerAsset;

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (animator.GetComponent<HeroBlockPose>() == null)
            animator.gameObject.AddComponent<HeroBlockPose>();
    }
}
