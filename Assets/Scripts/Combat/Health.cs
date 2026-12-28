using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float MaxHealth { get; private set; }
    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public event Action<Health> Died;
    public event Action<Health> Changed;

    float invulnerableUntil;

    public void Configure(float maxHealth)
    {
        MaxHealth = Mathf.Max(1f, maxHealth);
        CurrentHealth = MaxHealth;
        Changed?.Invoke(this);
    }

    public void Heal(float amount)
    {
        if (IsDead)
            return;

        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        Changed?.Invoke(this);
    }

    public void IncreaseMaxHealth(float amount)
    {
        if (amount <= 0f)
            return;

        MaxHealth += amount;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        Changed?.Invoke(this);
    }

    public void GrantInvulnerability(float duration)
    {
        if (duration <= 0f || IsDead)
            return;

        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);
    }

    public void ApplyDamage(float amount, bool ignoreInvulnerability = false)
    {
        if (IsDead || amount <= 0f)
            return;
        if (!ignoreInvulnerability && IsInvulnerable)
            return;

        var inventory = GetComponent<PlayerInventory>();
        if (inventory != null)
            amount = inventory.FilterIncomingDamage(amount);
        if (amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        Changed?.Invoke(this);
        if (CurrentHealth <= 0f)
            Died?.Invoke(this);
    }
}
