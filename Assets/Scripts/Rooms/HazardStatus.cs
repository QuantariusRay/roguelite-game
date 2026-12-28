using UnityEngine;

public class HazardStatus : MonoBehaviour
{
    const float LavaTick = 1f;
    const float LavaDamage = 8f;

    Health health;
    PlayerCombat combat;
    PlayerController player;
    int ticksRemaining;
    float nextTickAt;

    public void RefreshLava()
    {
        health = health != null ? health : GetComponent<Health>();
        combat = combat != null ? combat : GetComponent<PlayerCombat>();
        player = player != null ? player : GetComponent<PlayerController>();
        bool starting = ticksRemaining <= 0;
        ticksRemaining = 5;
        if (starting)
        {
            nextTickAt = Time.time;
            RunDirector.Instance?.Hud?.FlashMessage("The lava burns.");
        }
    }

    void Update()
    {
        if (health == null || health.IsDead || ticksRemaining <= 0)
            return;
        if (player != null && player.Health != null && player.Health.IsDead)
            return;
        if (combat != null && combat.IsBlocking)
            return;
        var inventory = GetComponent<PlayerInventory>();
        if (inventory != null && inventory.HasFireResist)
            return;
        if (Time.time < nextTickAt)
            return;

        ticksRemaining--;
        nextTickAt = Time.time + LavaTick;
        health.ApplyDamage(LavaDamage);
    }
}
