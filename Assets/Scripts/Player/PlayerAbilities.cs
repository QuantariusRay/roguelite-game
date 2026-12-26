using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAbilities : MonoBehaviour
{
    public const int SecondWindRoomCooldown = 10;

    public CharacterDefinition Definition { get; private set; }
    public float QRemaining { get; private set; }
    public float ERemaining { get; private set; }
    public int SecondWindRoomsRemaining { get; private set; }
    public bool IsBusy { get; private set; }

    PlayerController player;
    PlayerCombat combat;
    PlayerInventory inventory;
    Health health;
    CharacterController controller;
    readonly HashSet<int> visitedRooms = new HashSet<int>();

    public void Initialize(CharacterDefinition definition)
    {
        Definition = definition;
        player = GetComponent<PlayerController>();
        combat = GetComponent<PlayerCombat>();
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<Health>();
        controller = GetComponent<CharacterController>();
        QRemaining = 0f;
        ERemaining = 0f;
        SecondWindRoomsRemaining = 0;
        visitedRooms.Clear();
    }

    public void NotifyRoomEntered(int worldIndex, int roomIndex)
    {
        int key = worldIndex * 100 + Mathf.Max(0, roomIndex);
        if (!visitedRooms.Add(key))
            return;

        if (SecondWindRoomsRemaining > 0)
            SecondWindRoomsRemaining--;
    }

    void Update()
    {
        if (health != null && health.IsDead)
            return;

        if (QRemaining > 0f)
            QRemaining = Mathf.Max(0f, QRemaining - Time.deltaTime);
        if (!UsesSecondWind() && ERemaining > 0f)
            ERemaining = Mathf.Max(0f, ERemaining - Time.deltaTime);

        if (WatchRunBot.Active || IsBusy)
            return;
        if (RunDirector.Instance != null && RunDirector.Instance.Hud != null && RunDirector.Instance.Hud.BlocksGameplayInput)
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.qKey.wasPressedThisFrame)
            TryUse(true);
        if (keyboard.eKey.wasPressedThisFrame && !ShopHoldsE())
            TryUse(false);
    }

    public bool TryUse(bool qAbility)
    {
        if (Definition == null || health == null || health.IsDead || IsBusy)
            return false;
        if (qAbility && QRemaining > 0f)
            return false;
        if (!qAbility && !CanUseE())
            return false;

        AbilityKind kind = qAbility ? Definition.abilityQ : Definition.abilityE;
        if (!Activate(kind))
            return false;

        if (qAbility)
            QRemaining = Definition.abilityQCooldown;
        else if (kind == AbilityKind.SecondWind)
            SecondWindRoomsRemaining = SecondWindRoomCooldown;
        else
            ERemaining = Definition.abilityECooldown;

        string name = qAbility ? Definition.abilityQName : Definition.abilityEName;
        RunDirector.Instance?.Hud?.FlashMessage(name);
        return true;
    }

    public string HudText()
    {
        if (Definition == null)
            return "Abilities";

        return "[Q] " + Definition.abilityQName + "  " + CooldownLabel(QRemaining)
            + "      [E] " + Definition.abilityEName + "  " + ECooldownLabel();
    }

    bool UsesSecondWind()
    {
        return Definition != null && Definition.abilityE == AbilityKind.SecondWind;
    }

    bool CanUseE()
    {
        if (UsesSecondWind())
            return SecondWindRoomsRemaining <= 0;
        return ERemaining <= 0f;
    }

    string ECooldownLabel()
    {
        if (UsesSecondWind())
            return SecondWindRoomsRemaining > 0 ? SecondWindRoomsRemaining + " rooms" : "Ready";
        return CooldownLabel(ERemaining);
    }

    static string CooldownLabel(float remaining)
    {
        return remaining > 0.05f ? remaining.ToString("0.0") + "s" : "Ready";
    }

    static bool ShopHoldsE()
    {
        var director = RunDirector.Instance;
        return director != null
            && director.CurrentRoom != null
            && director.CurrentRoom.Kind == RoomKind.Shop
            && !director.CurrentRoom.Cleared;
    }

    bool Activate(AbilityKind kind)
    {
        switch (kind)
        {
            case AbilityKind.CleavingArc:
                GetComponent<HeroAnimator>()?.PlayAttack();
                DealAreaDamage(3.3f, 1.55f, 0f, false);
                return true;
            case AbilityKind.SecondWind:
                health.Heal(health.MaxHealth * 0.5f);
                return true;
            case AbilityKind.ShieldBash:
                GetComponent<HeroAnimator>()?.PlayAttack();
                DealAreaDamage(2.8f, 1.15f, 1.5f, true);
                return true;
            case AbilityKind.Bulwark:
                combat?.GrantDamageReduction(0.25f, 4f);
                return true;
            case AbilityKind.Lunge:
                GetComponent<HeroAnimator>()?.PlayAttack();
                StartCoroutine(Lunge());
                return true;
            case AbilityKind.Riposte:
                combat?.GrantParryWindow(1.15f);
                return true;
            default:
                return false;
        }
    }

    IEnumerator Lunge()
    {
        IsBusy = true;
        combat?.GrantInvulnerability(0.28f);
        combat?.RefreshAim();
        combat?.FaceAim(true);
        Vector3 lungeDir = combat != null && combat.AimDirection.sqrMagnitude > 0.01f ? combat.AimDirection : transform.forward;
        float remaining = 5.4f;
        while (remaining > 0f && health != null && !health.IsDead)
        {
            float step = Mathf.Min(remaining, 20f * Time.deltaTime);
            if (controller != null)
                controller.Move(lungeDir * step);
            remaining -= step;
            yield return null;
        }

        DealAreaDamage(2.4f, 1.4f, 0f, true);
        IsBusy = false;
    }

    void DealAreaDamage(float radius, float damageScale, float stunDuration, bool frontalOnly)
    {
        float damage = (inventory != null ? inventory.AttackDamage : 8f) * damageScale;
        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1f, radius);
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponentInParent<EnemyBrain>();
            if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                continue;

            Vector3 toEnemy = enemy.transform.position - transform.position;
            toEnemy.y = 0f;
            if (frontalOnly && toEnemy.sqrMagnitude > 0.01f && Vector3.Dot(transform.forward, toEnemy.normalized) < 0.15f)
                continue;
            if (!CombatQuery.HasLineOfSight(transform.position + Vector3.up * 1.1f, enemy.transform.position + Vector3.up * 1.1f, transform, enemy.transform))
                continue;

            enemy.Health.ApplyDamage(damage);
            if (stunDuration > 0f)
                enemy.Stun(stunDuration);
        }
    }
}
