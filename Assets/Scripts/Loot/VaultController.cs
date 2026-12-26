using UnityEngine;
using UnityEngine.InputSystem;

public class VaultController : MonoBehaviour
{
    PlayerController player;
    RoomController room;
    ItemDefinition[] offers = new ItemDefinition[3];
    GameHud hud;
    bool chosen;
    bool closed;

    public bool Chosen => chosen;

    public static VaultController Spawn(RoomController room, GameDatabase database, PlayerController player)
    {
        var go = new GameObject("Vault");
        go.transform.SetParent(room.transform, false);
        var vault = go.AddComponent<VaultController>();
        vault.player = player;
        vault.room = room;
        vault.hud = RunDirector.Instance.Hud;
        for (int i = 0; i < vault.offers.Length; i++)
            vault.offers[i] = database.GetRandomItem();
        vault.hud.ShowVault(vault);
        PlaceholderFactory.CreateWorldLabel(room.transform, "Vault", new Color(0.95f, 0.82f, 0.35f), new Vector3(0f, 3f, 0f));
        return vault;
    }

    public string OfferLabel(int index)
    {
        if (index < 0 || index >= offers.Length || offers[index] == null)
            return "Empty";
        return offers[index].StatsText(false);
    }

    public void Choose(int index)
    {
        if (player == null || closed || chosen)
            return;
        if (index < 0 || index >= offers.Length || offers[index] == null)
            return;

        if (!player.Inventory.AddItem(offers[index]))
        {
            hud.FlashMessage("Bag full");
            hud.ShowVault(this);
            return;
        }

        chosen = true;
        hud.FlashMessage("Took " + offers[index].displayName);
        hud.ShowVault(this);
        hud.Refresh();
    }

    public void Leave()
    {
        if (closed)
            return;
        bool inventoryFull = player != null && player.Inventory != null && player.Inventory.OccupiedBagSlots >= PlayerInventory.BagSlots;
        if (!chosen && !inventoryFull)
        {
            hud.FlashMessage("Choose one item");
            return;
        }

        closed = true;
        hud.HideVault();
        RunDirector.Instance.NotifyVaultComplete(room);
    }

    void Update()
    {
        if (closed || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;
        if (RunDirector.Instance != null && RunDirector.Instance.Hud != null && RunDirector.Instance.Hud.MenuOpen)
            return;
        Leave();
    }
}
