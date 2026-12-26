using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float MaxHealth { get; private set; }
    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;
    public event Action<Health> Died;
    public event Action<Health> Changed;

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

    public void ApplyDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        Changed?.Invoke(this);
        if (CurrentHealth <= 0f)
            Died?.Invoke(this);
    }
}
