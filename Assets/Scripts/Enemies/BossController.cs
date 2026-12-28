using System;
using UnityEngine;

public class BossController : MonoBehaviour
{
    public BossDefinition Definition { get; private set; }
    public EnemyBrain Brain { get; private set; }
    public RoomController Room { get; private set; }
    public int Phase { get; private set; } = 1;
    public bool IsShielded => Brain != null && Brain.Health != null && Brain.Health.IsInvulnerable;
    public event Action<BossController, int> PhaseChanged;

    GameObject shieldVisual;

    public void Initialize(BossDefinition definition, EnemyBrain brain, RoomController room)
    {
        Definition = definition;
        Brain = brain;
        Room = room;
        Phase = 1;

        if (Brain != null && Brain.Health != null)
        {
            Brain.Health.Changed += OnHealthChanged;
            Brain.Health.Died += OnDied;
        }
    }

    void OnHealthChanged(Health health)
    {
        if (health == null || health.IsDead || Definition == null)
            return;

        float ratio = health.MaxHealth <= 0f ? 0f : health.CurrentHealth / health.MaxHealth;
        int nextPhase = 1;
        if (ratio <= Definition.PhaseThreeRatio)
            nextPhase = 3;
        else if (ratio <= Definition.PhaseTwoRatio)
            nextPhase = 2;

        if (nextPhase > Phase)
            EnterPhase(nextPhase);
    }

    void EnterPhase(int phase)
    {
        Phase = phase;
        float shield = Definition != null ? Definition.PhaseShieldDuration : 1.25f;
        Brain?.Health?.GrantInvulnerability(shield);
        ShowShield(shield);
        string bossName = Definition != null ? Definition.displayName : "The boss";
        RunDirector.Instance?.Hud?.FlashMessage(bossName + " enters phase " + phase + ".");
        PhaseChanged?.Invoke(this, phase);
    }

    void ShowShield(float duration)
    {
        if (shieldVisual != null)
            Destroy(shieldVisual);

        shieldVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shieldVisual.name = "PhaseShield";
        shieldVisual.transform.SetParent(transform, false);
        shieldVisual.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        shieldVisual.transform.localScale = Vector3.one * 3.2f;
        var collider = shieldVisual.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);
        Color accent = Definition != null ? Definition.accentColor : Color.white;
        PlaceholderFactory.ApplyColor(shieldVisual, new Color(accent.r, accent.g, accent.b, 0.28f));
        Destroy(shieldVisual, Mathf.Max(0.2f, duration));
    }

    void OnDied(Health health)
    {
        if (Brain != null && Brain.Health != null)
        {
            Brain.Health.Changed -= OnHealthChanged;
            Brain.Health.Died -= OnDied;
        }

        if (shieldVisual != null)
            Destroy(shieldVisual);
    }

    void OnDestroy()
    {
        if (Brain != null && Brain.Health != null)
        {
            Brain.Health.Changed -= OnHealthChanged;
            Brain.Health.Died -= OnDied;
        }
    }
}
