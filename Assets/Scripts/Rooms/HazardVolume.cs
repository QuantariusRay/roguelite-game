using UnityEngine;

public class HazardVolume : MonoBehaviour
{
    public HazardKind Kind { get; private set; }

    RoomController room;
    Vector3 halfExtents;
    float waterReadyAt;
    bool playerInside;

    public void Configure(HazardKind kind, RoomController owner, Vector3 size)
    {
        Kind = kind;
        room = owner;
        halfExtents = size * 0.5f;
    }

    void Update()
    {
        var director = RunDirector.Instance;
        if (director == null || director.Player == null || director.RunEnded)
            return;
        if (room != null && director.CurrentRoom != room)
        {
            playerInside = false;
            return;
        }

        var player = director.Player;
        if (player.BotControlled || player.Health == null || player.Health.IsDead)
            return;

        bool inside = Contains(player);
        if (!inside)
        {
            playerInside = false;
            return;
        }

        if (player.Combat != null && player.Combat.IsBlocking)
            return;

        if (Kind == HazardKind.Lava)
        {
            var status = player.GetComponent<HazardStatus>() ?? player.gameObject.AddComponent<HazardStatus>();
            status.RefreshLava();
            playerInside = true;
            return;
        }

        if (Kind != HazardKind.Water || Time.time < waterReadyAt)
            return;
        if (playerInside)
            return;

        playerInside = true;
        waterReadyAt = Time.time + 1.2f;
        player.Health.ApplyDamage(30f);
        director.Hud?.FlashMessage("The water pulls you under.");
        TeleportToSafety(player);
    }

    bool Contains(PlayerController player)
    {
        Vector3 position = player.transform.position;
        float feetY = position.y;
        if (player.Controller != null)
            feetY = position.y + player.Controller.center.y - player.Controller.height * 0.5f;

        Vector3 local = position - transform.position;
        return Mathf.Abs(local.x) <= halfExtents.x + 0.35f
            && Mathf.Abs(local.z) <= halfExtents.z + 0.35f
            && feetY <= transform.position.y + 0.7f;
    }

    void TeleportToSafety(PlayerController player)
    {
        Vector3 destination = room != null ? room.PlayerSpawn.position : player.transform.position;
        if (room != null && room.PuzzleStyle != PuzzleStyle.Obby)
            destination = room.Origin + new Vector3(0f, 0.1f, 0f);

        if (player.Controller != null)
            player.Controller.enabled = false;
        player.transform.position = destination;
        if (player.Controller != null)
            player.Controller.enabled = true;
    }
}
