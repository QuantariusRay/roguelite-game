using UnityEngine;
using UnityEngine.InputSystem;

public class ShopController : MonoBehaviour
{
    public const int OfferCount = 4;
    public const int RefreshSlot = 3;
    public const int StartingRefreshCost = 10;
    public const float EnterHeal = 50f;

    enum OfferKind
    {
        Weapon,
        Item,
        Refresh
    }

    class Offer
    {
        public OfferKind Kind;
        public WeaponDefinition Weapon;
        public ItemDefinition Item;
        public bool Sold;
    }

    PlayerController player;
    RoomController room;
    GameDatabase database;
    GameHud hud;
    readonly Offer[] offers = new Offer[OfferCount];
    int worldNumber;
    int refreshCost = StartingRefreshCost;
    bool closed;

    public static ShopController Spawn(RoomController room, GameDatabase database, PlayerController player)
    {
        var go = new GameObject("Shop");
        go.transform.SetParent(room.transform, false);
        var shop = go.AddComponent<ShopController>();
        shop.player = player;
        shop.room = room;
        shop.database = database;
        shop.worldNumber = database.GetShopOfferWorld(room.WorldIndex + 1);
        shop.refreshCost = StartingRefreshCost;
        shop.hud = RunDirector.Instance.Hud;
        shop.RollOffers();
        shop.hud.ShowShop(shop);
        shop.ApplyEnterHeal();
        PlaceholderFactory.CreateWorldLabel(room.transform, "World Shop", Color.yellow, new Vector3(0f, 3f, 0f));
        return shop;
    }

    void ApplyEnterHeal()
    {
        if (player == null || player.Health == null || player.Health.IsDead)
            return;

        float before = player.Health.CurrentHealth;
        player.Health.Heal(EnterHeal);
        float gained = player.Health.CurrentHealth - before;
        if (gained > 0.01f)
            hud?.FlashMessage("The shop restores " + Mathf.RoundToInt(gained) + " HP.");
    }

    public string OfferLabel(int index)
    {
        if (index < 0 || index >= offers.Length || offers[index] == null)
            return "Empty";

        var offer = offers[index];
        if (offer.Kind == OfferKind.Refresh)
            return "Refresh Shop\nReroll the other offers\n" + refreshCost + " souls";
        if (offer.Sold)
            return "Sold";
        if (offer.Kind == OfferKind.Weapon && offer.Weapon != null)
            return offer.Weapon.StatsText();
        if (offer.Kind == OfferKind.Item && offer.Item != null)
            return offer.Item.StatsText();
        return "Empty";
    }

    public WeaponDefinition OfferedWeapon(int index)
    {
        if (index < 0 || index >= offers.Length || offers[index] == null)
            return null;
        return offers[index].Weapon;
    }

    public ItemDefinition OfferedItem(int index)
    {
        if (index < 0 || index >= offers.Length || offers[index] == null)
            return null;
        return offers[index].Item;
    }

    public bool IsRefreshSlot(int index)
    {
        return index >= 0 && index < offers.Length && offers[index] != null && offers[index].Kind == OfferKind.Refresh;
    }

    public int RefreshCost => refreshCost;

    public void Buy(int index)
    {
        if (player == null || closed || index < 0 || index >= offers.Length || offers[index] == null)
            return;

        var offer = offers[index];
        if (offer.Kind == OfferKind.Refresh)
        {
            TryRefresh();
            return;
        }

        if (offer.Sold)
        {
            hud.FlashMessage("Already sold");
            hud.ShowShop(this);
            return;
        }

        if (offer.Kind == OfferKind.Weapon)
            BuyWeapon(offer);
        else if (offer.Kind == OfferKind.Item)
            BuyItem(offer);

        hud.Refresh();
        hud.ShowShop(this);
    }

    public void Leave()
    {
        if (closed)
            return;

        closed = true;
        hud.HideShop();
        RunDirector.Instance.NotifyShopComplete(room);
    }

    void TryRefresh()
    {
        if (!player.Inventory.SpendSouls(refreshCost))
        {
            hud.FlashMessage("Not enough souls");
            hud.ShowShop(this);
            return;
        }

        refreshCost *= 2;
        RollOffers();
        hud.FlashMessage("Shop refreshed");
        hud.Refresh();
        hud.ShowShop(this);
    }

    void BuyWeapon(Offer offer)
    {
        if (offer.Weapon == null)
            return;
        if (!player.Inventory.SpendSouls(offer.Weapon.shopCost))
        {
            hud.FlashMessage("Not enough souls");
            return;
        }

        if (!player.Inventory.AddWeapon(offer.Weapon))
        {
            player.Inventory.AddSouls(offer.Weapon.shopCost);
            hud.FlashMessage("Bag full");
            return;
        }

        offer.Sold = true;
    }

    void BuyItem(Offer offer)
    {
        if (offer.Item == null)
            return;
        if (!player.Inventory.SpendSouls(offer.Item.shopCost))
        {
            hud.FlashMessage("Not enough souls");
            return;
        }

        if (!player.Inventory.AddItem(offer.Item))
        {
            player.Inventory.AddSouls(offer.Item.shopCost);
            hud.FlashMessage("Bag full");
            return;
        }

        offer.Sold = true;
    }

    void RollOffers()
    {
        offers[0] = new Offer
        {
            Kind = OfferKind.Weapon,
            Weapon = database.GetRandomWeaponForWorld(worldNumber, WeaponStyle.Melee)
        };

        WeaponStyle secondStyle = Random.value < 0.6f ? WeaponStyle.Ranged : WeaponStyle.Melee;
        offers[1] = new Offer
        {
            Kind = OfferKind.Weapon,
            Weapon = database.GetRandomWeaponForWorld(worldNumber, secondStyle)
        };

        ItemCategory category = Random.value < 0.5f ? ItemCategory.Consumable : ItemCategory.Utility;
        offers[2] = new Offer
        {
            Kind = OfferKind.Item,
            Item = database.GetRandomItem(category)
        };

        offers[3] = new Offer { Kind = OfferKind.Refresh };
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
