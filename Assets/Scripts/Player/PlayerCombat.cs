using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    public bool IsBlocking { get; private set; }
    public bool IsParrying { get; private set; }
    public bool IsAttacking { get; private set; }
    public int ComboStep => comboStep;
    public CharacterDefinition Definition { get; private set; }
    public EnemyBrain CurrentTarget { get; private set; }
    public Vector3 AimDirection { get; private set; } = Vector3.forward;
    public float CurrentStamina { get; private set; }
    public float MaxStamina { get; private set; }
    public bool CanDefend => HasMeleeWeapon() && CurrentStamina > 0.5f;

    PlayerInventory inventory;
    Health health;
    float staminaLock;
    float attackTimer;
    float comboReset;
    int comboStep;
    float parryTimer;
    float invulnTimer;
    float guardTimer;
    float guardDamageTaken = 1f;
    Transform weaponVisual;
    Quaternion weaponRestRotation;
    bool botAttack;
    bool botBlock;
    bool botParry;

    public void BotAttack()
    {
        botAttack = true;
        botBlock = false;
    }

    public void BotGuard(bool block, bool parry)
    {
        botBlock = block;
        if (parry)
            botParry = true;
    }

    public void Initialize(CharacterDefinition definition)
    {
        Definition = definition;
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<Health>();
        MaxStamina = definition != null ? Mathf.Max(1f, definition.maxStamina) : 100f;
        CurrentStamina = MaxStamina;
        BindWeaponVisual();
    }

    public void BindWeaponVisual()
    {
        weaponVisual = FindWeaponVisual();
        if (weaponVisual != null)
            weaponRestRotation = weaponVisual.localRotation;
    }

    Transform FindWeaponVisual()
    {
        var visual = transform.Find("Visual");
        if (visual == null)
            return null;

        foreach (var child in visual.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Weapon")
                return child;
        }

        return visual.Find("Weapon");
    }

    void Update()
    {
        if (health != null && health.IsDead)
            return;

        if (invulnTimer > 0f)
            invulnTimer -= Time.deltaTime;
        if (guardTimer > 0f)
        {
            guardTimer -= Time.deltaTime;
            if (guardTimer <= 0f)
                guardDamageTaken = 1f;
        }

        RecoverStamina();

        bool menuOpen = RunDirector.Instance != null && RunDirector.Instance.Hud != null && RunDirector.Instance.Hud.BlocksGameplayInput;
        var mouse = Mouse.current;
        var player = GetComponent<PlayerController>();
        bool bot = WatchRunBot.Active || (player != null && player.BotControlled);
        bool canDefend = CanDefend && !menuOpen;
        bool blockHeld = canDefend && (bot ? botBlock : mouse != null && mouse.rightButton.isPressed);
        if (!bot && canDefend && mouse != null && mouse.rightButton.wasPressedThisFrame)
            parryTimer = Definition != null ? Definition.parryWindow : 0.2f;
        if (bot && botParry && canDefend)
        {
            parryTimer = Definition != null ? Definition.parryWindow : 0.2f;
            botParry = false;
        }
        else if (bot)
        {
            botParry = false;
        }

        if (!canDefend)
            parryTimer = 0f;

        if (parryTimer > 0f)
        {
            parryTimer -= Time.deltaTime;
            IsParrying = true;
        }
        else
        {
            IsParrying = false;
        }

        IsBlocking = blockHeld;
        if (IsBlocking)
            IsAttacking = false;

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;
        if (comboReset > 0f)
            comboReset -= Time.deltaTime;
        else
            comboStep = 0;

        bool attackPressed = !menuOpen && (bot ? botAttack : mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (bot)
            botAttack = false;
        if (!IsBlocking && attackPressed && attackTimer <= 0f)
        {
            if (!TryBeginAttack())
                return;
        }
        else if (IsAttacking)
            RefreshAim();

        AnimateWeapon();
    }

    bool TryBeginAttack()
    {
        var weapon = inventory != null ? inventory.CurrentWeapon : null;
        if (weapon != null && weapon.style == WeaponStyle.Ranged && (inventory == null || !inventory.TrySpendAmmo()))
        {
            RunDirector.Instance?.Hud?.FlashMessage("No ammo");
            return false;
        }

        BeginAttack();
        return true;
    }

    void BeginAttack()
    {
        float speed = (Definition != null ? Definition.attackSpeed : 1f) * (inventory != null ? inventory.AttackSpeed : 1f);
        attackTimer = 0.38f / Mathf.Max(0.4f, speed);
        comboReset = 0.7f;
        comboStep = (comboStep % 3) + 1;
        IsAttacking = true;
        RefreshAim();
        FaceAim(true);
        Invoke(nameof(DealAttackHit), 0.12f / Mathf.Max(0.4f, speed));
        Invoke(nameof(EndAttack), attackTimer);
        GetComponent<HeroAnimator>()?.PlayAttack();
    }

    public void RefreshAim()
    {
        CurrentTarget = FindNearestEnemy(LockRange());
        if (CurrentTarget != null)
        {
            Vector3 toTarget = CurrentTarget.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                AimDirection = toTarget.normalized;
                return;
            }
        }

        var cameraRig = GetComponent<PlayerController>() != null ? GetComponent<PlayerController>().CameraRig : null;
        Vector3 fallback = cameraRig != null ? cameraRig.PlanarForward : transform.forward;
        fallback.y = 0f;
        AimDirection = fallback.sqrMagnitude > 0.001f ? fallback.normalized : Vector3.forward;
    }

    public void FaceAim(bool snap)
    {
        if (AimDirection.sqrMagnitude < 0.001f)
            return;

        Quaternion look = Quaternion.LookRotation(AimDirection, Vector3.up);
        transform.rotation = snap ? look : Quaternion.Slerp(transform.rotation, look, 18f * Time.deltaTime);
    }

    EnemyBrain FindNearestEnemy(float range)
    {
        EnemyBrain nearest = null;
        float best = range;
        var room = RunDirector.Instance != null ? RunDirector.Instance.CurrentRoom : null;
        if (room != null)
        {
            foreach (var enemy in room.AliveEnemies)
            {
                if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                    continue;

                Vector3 delta = enemy.transform.position - transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = enemy;
                }
            }

            return nearest;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, range);
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponentInParent<EnemyBrain>();
            if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                continue;

            Vector3 delta = enemy.transform.position - transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance < best)
            {
                best = distance;
                nearest = enemy;
            }
        }

        return nearest;
    }

    float LockRange()
    {
        var weapon = inventory != null ? inventory.CurrentWeapon : null;
        if (weapon != null && weapon.style == WeaponStyle.Ranged)
            return Mathf.Max(8f, weapon.range);

        float meleeRange = weapon != null ? weapon.range : 2.2f;
        return Mathf.Max(14f, meleeRange + 10f);
    }

    void DealAttackHit()
    {
        if (health != null && health.IsDead)
            return;

        float damage = inventory != null ? inventory.AttackDamage : 8f;
        if (comboStep == 3)
            damage *= 1.35f;

        RefreshAim();
        FaceAim(true);

        var weapon = inventory != null ? inventory.CurrentWeapon : null;
        Vector3 aim = AimDirection.sqrMagnitude > 0.001f ? AimDirection : transform.forward;
        if (weapon != null && weapon.style == WeaponStyle.Ranged)
        {
            Vector3 muzzle = transform.position + Vector3.up * 1.2f + aim * 0.8f;
            Vector3 shot = aim;
            if (CurrentTarget != null)
            {
                Vector3 toTarget = CurrentTarget.transform.position + Vector3.up * 1.2f - muzzle;
                if (toTarget.sqrMagnitude > 0.001f)
                    shot = toTarget.normalized;
            }

            PlayerProjectile.Spawn(muzzle, shot, damage, transform, weapon.bladeColor, weapon.range);
            return;
        }

        Quaternion aimRotation = Quaternion.LookRotation(aim, Vector3.up);
        Vector3 origin = transform.position + Vector3.up * 1.1f + aim * 1.2f;
        Collider[] hits = Physics.OverlapBox(origin, new Vector3(0.7f, 0.8f, 0.9f), aimRotation);
        bool hitLockedTarget = false;
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponentInParent<EnemyBrain>();
            if (enemy == null || enemy.Health.IsDead)
                continue;
            enemy.Health.ApplyDamage(damage);
            if (enemy == CurrentTarget)
                hitLockedTarget = true;
        }

        if (!hitLockedTarget && CurrentTarget != null && CurrentTarget.Health != null && !CurrentTarget.Health.IsDead)
        {
            Vector3 toTarget = CurrentTarget.transform.position - transform.position;
            toTarget.y = 0f;
            float meleeRange = (weapon != null ? weapon.range : 2.2f) + 0.55f;
            if (toTarget.magnitude <= meleeRange)
                CurrentTarget.Health.ApplyDamage(damage);
        }
    }

    void EndAttack()
    {
        IsAttacking = false;
    }

    void AnimateWeapon()
    {
        if (weaponVisual == null)
            return;

        bool authored = Definition != null && Definition.authoredHoldPose;
        var heroAnimator = GetComponent<HeroAnimator>();
        if (heroAnimator != null && heroAnimator.Driving)
        {
            if (!authored)
                weaponVisual.localRotation = Quaternion.Slerp(weaponVisual.localRotation, weaponRestRotation, 14f * Time.deltaTime);
            return;
        }

        if (IsAttacking)
        {
            float swing = Mathf.Sin(Time.time * 28f) * 50f;
            weaponVisual.localRotation = weaponRestRotation * Quaternion.Euler(swing, 25f, 0f);
        }
        else if (IsBlocking)
        {
            weaponVisual.localRotation = Quaternion.Euler(-20f, -70f, 40f);
        }
        else if (!authored)
        {
            weaponVisual.localRotation = Quaternion.Slerp(weaponVisual.localRotation, weaponRestRotation, 12f * Time.deltaTime);
        }
    }

    public float ReceiveAttack(float damage, EnemyBrain attacker)
    {
        if (health == null || health.IsDead || invulnTimer > 0f)
            return 0f;

        if (IsParrying && CanDefend)
        {
            attacker?.Stun(1.25f);
            invulnTimer = 0.2f;
            SpendStamina(8f);
            RunDirector.Instance?.Hud?.FlashMessage("Parry!");
            return 0f;
        }

        float finalDamage = damage;
        bool blocked = false;
        if (IsBlocking && CanDefend)
        {
            Vector3 toAttacker = attacker != null ? attacker.transform.position - transform.position : transform.forward;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude < 0.01f || Vector3.Dot(transform.forward, toAttacker.normalized) > -0.15f)
            {
                float reduction = Definition != null ? Definition.blockReduction : 0.7f;
                finalDamage *= 1f - reduction;
                SpendStamina(Mathf.Max(10f, damage * 0.55f));
                blocked = true;
                RunDirector.Instance?.Hud?.FlashMessage("Blocked");
            }
        }

        if (guardTimer > 0f)
            finalDamage *= guardDamageTaken;

        if (!blocked)
            SpendStamina(6f);

        health.ApplyDamage(finalDamage);
        invulnTimer = 0.45f;
        return finalDamage;
    }

    public bool HasMeleeWeapon()
    {
        var weapon = inventory != null ? inventory.CurrentWeapon : null;
        return weapon == null || weapon.style != WeaponStyle.Ranged;
    }

    void RecoverStamina()
    {
        if (staminaLock > 0f)
        {
            staminaLock -= Time.deltaTime;
            return;
        }

        if (IsBlocking || CurrentStamina >= MaxStamina)
            return;

        float regen = InCombat() ? 12f : 36f;
        CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + regen * Time.deltaTime);
    }

    void SpendStamina(float amount)
    {
        CurrentStamina = Mathf.Max(0f, CurrentStamina - Mathf.Max(0f, amount));
        staminaLock = 0.45f;
        if (CurrentStamina <= 0.5f)
        {
            IsBlocking = false;
            IsParrying = false;
            parryTimer = 0f;
        }
    }

    bool InCombat()
    {
        var room = RunDirector.Instance != null ? RunDirector.Instance.CurrentRoom : null;
        return room != null && room.AliveEnemies.Count > 0;
    }

    public void GrantInvulnerability(float duration)
    {
        invulnTimer = Mathf.Max(invulnTimer, duration);
    }

    public void GrantParryWindow(float duration)
    {
        if (!CanDefend)
            return;

        parryTimer = Mathf.Max(parryTimer, duration);
        IsParrying = true;
    }

    public void GrantDamageReduction(float damageTakenMultiplier, float duration)
    {
        guardDamageTaken = Mathf.Clamp01(damageTakenMultiplier);
        guardTimer = Mathf.Max(guardTimer, duration);
    }

    public void DebugForceParry()
    {
        if (!HasMeleeWeapon())
            return;

        parryTimer = Definition != null ? Definition.parryWindow : 0.2f;
        IsParrying = true;
        IsBlocking = true;
    }

    public void DebugForceBlock()
    {
        if (!HasMeleeWeapon())
            return;

        IsBlocking = true;
        IsParrying = false;
        parryTimer = 0f;
    }
}
