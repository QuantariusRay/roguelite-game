using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameHud : MonoBehaviour
{
    RunDirector director;
    Text healthText;
    Text staminaText;
    Image healthFill;
    Image staminaFill;
    Text soulsText;
    Text progressText;
    Text weaponText;
    Text ammoText;
    Text selectedHotbarText;
    Text abilityBarText;
    Text bossText;
    Image bossHealthFill;
    Text bossHealthText;
    GameObject bossHealthBar;
    Text messageText;
    Text hintsText;
    GameObject shopPanel;
    GameObject vaultPanel;
    GameObject runMenu;
    GameObject deathScreen;
    GameObject bagPanel;
    Text deathSummaryText;
    Text shopSouls;
    Text bagDetailText;
    public bool DeathScreenOpen { get; private set; }
    Button[] shopButtons = new Button[ShopController.OfferCount];
    Button[] vaultButtons = new Button[3];
    SlotView[] hotbarSlots = new SlotView[PlayerInventory.HotbarSlots];
    SlotView[] bagHotbarSlots = new SlotView[PlayerInventory.HotbarSlots];
    SlotView[] bagSlots = new SlotView[PlayerInventory.BagSlots];
    Image dragGhost;
    bool slotDragActive;
    int ignoreClickUntilFrame = -1;
    bool dragFromHotbar;
    int dragFromIndex = -1;
    float messageTimer;
    public bool MenuOpen { get; private set; }
    public bool BagOpen { get; private set; }
    public bool BlocksGameplayInput => MenuOpen || DeathScreenOpen || BagOpen;

    class SlotView
    {
        public Image Back;
        public Image Icon;
        public Text Key;
        public Text Name;
        public Button Button;
    }

    public static GameHud Create()
    {
        var canvas = UiFactory.CreateCanvas("GameHud");
        var hud = canvas.gameObject.AddComponent<GameHud>();
        hud.Build();
        return hud;
    }

    void Build()
    {
        healthFill = CreateStatBar("HealthBar", new Vector2(-760f, 486f), new Vector2(360f, 32f), new Color(0.72f, 0.12f, 0.12f, 0.95f), new Color(0.22f, 0.72f, 0.28f, 1f));
        healthText = UiFactory.CreateText(transform, "Health", "HP", 20, TextAnchor.MiddleCenter, new Vector2(-760f, 486f), new Vector2(360f, 32f));
        staminaFill = CreateStatBar("StaminaBar", new Vector2(-760f, 448f), new Vector2(360f, 24f), new Color(0.28f, 0.28f, 0.3f, 0.95f), new Color(0.92f, 0.8f, 0.22f, 1f));
        staminaText = UiFactory.CreateText(transform, "Stamina", "Stamina", 16, TextAnchor.MiddleCenter, new Vector2(-760f, 448f), new Vector2(360f, 24f));
        soulsText = UiFactory.CreateText(transform, "Souls", "Souls", 28, TextAnchor.UpperLeft, new Vector2(-760f, 412f), new Vector2(360f, 40f));
        weaponText = UiFactory.CreateText(transform, "Weapon", "Weapon", 24, TextAnchor.UpperLeft, new Vector2(-760f, 372f), new Vector2(520f, 40f));
        ammoText = UiFactory.CreateText(transform, "Ammo", "Ammo", 24, TextAnchor.UpperLeft, new Vector2(-760f, 336f), new Vector2(360f, 36f));
        progressText = UiFactory.CreateText(transform, "Progress", "World", 26, TextAnchor.UpperCenter, new Vector2(0f, 490f), new Vector2(700f, 40f));
        bossText = UiFactory.CreateText(transform, "Boss", "", 24, TextAnchor.UpperCenter, new Vector2(0f, 450f), new Vector2(700f, 40f));
        bossHealthFill = CreateStatBar("BossHealthBar", new Vector2(0f, 412f), new Vector2(520f, 22f), new Color(0.18f, 0.08f, 0.08f, 0.92f), new Color(0.82f, 0.18f, 0.16f, 1f));
        bossHealthBar = bossHealthFill.transform.parent.gameObject;
        bossHealthText = UiFactory.CreateText(transform, "BossHealth", "", 16, TextAnchor.MiddleCenter, new Vector2(0f, 412f), new Vector2(520f, 22f));
        bossHealthBar.SetActive(false);
        bossHealthText.gameObject.SetActive(false);
        messageText = UiFactory.CreateText(transform, "Message", "", 30, TextAnchor.MiddleCenter, new Vector2(0f, 180f), new Vector2(900f, 50f));
        abilityBarText = UiFactory.CreateText(transform, "AbilityBar", "Abilities", 20, TextAnchor.LowerCenter, new Vector2(0f, -328f), new Vector2(1200f, 32f));
        selectedHotbarText = UiFactory.CreateText(transform, "SelectedHotbar", "", 24, TextAnchor.LowerCenter, new Vector2(0f, -360f), new Vector2(700f, 30f));
        BuildHotbar(transform, hotbarSlots, -418f, false);
        hintsText = UiFactory.CreateText(transform, "Hints", "LMB attack   RMB block/parry   Space jump   Q/E abilities   1-8 hotbar   Arrows cycle   B bag   Backspace drop   Esc menu", 18, TextAnchor.LowerCenter, new Vector2(0f, -478f), new Vector2(1500f, 28f));

        shopPanel = UiFactory.CreatePanel(transform, "ShopPanel", Vector2.zero, new Vector2(760f, 820f), new Color(0.05f, 0.05f, 0.07f, 0.94f)).gameObject;
        UiFactory.CreateText(shopPanel.transform, "ShopTitle", "World Shop", 34, TextAnchor.MiddleCenter, new Vector2(0f, 360f), new Vector2(680f, 50f));
        shopSouls = UiFactory.CreateText(shopPanel.transform, "ShopSouls", "Souls: 0", 24, TextAnchor.MiddleCenter, new Vector2(0f, 318f), new Vector2(680f, 36f));
        shopButtons[0] = UiFactory.CreateButton(shopPanel.transform, "Offer0", "Offer", new Vector2(0f, 220f), new Vector2(680f, 96f), () => { });
        shopButtons[1] = UiFactory.CreateButton(shopPanel.transform, "Offer1", "Offer", new Vector2(0f, 116f), new Vector2(680f, 96f), () => { });
        shopButtons[2] = UiFactory.CreateButton(shopPanel.transform, "Offer2", "Offer", new Vector2(0f, 12f), new Vector2(680f, 96f), () => { });
        shopButtons[3] = UiFactory.CreateButton(shopPanel.transform, "Offer3", "Offer", new Vector2(0f, -92f), new Vector2(680f, 96f), () => { });
        UiFactory.CreateButton(shopPanel.transform, "Leave", "Open next room  (E)", new Vector2(0f, -210f), new Vector2(320f, 50f), () => { });
        shopPanel.SetActive(false);

        vaultPanel = UiFactory.CreatePanel(transform, "VaultPanel", Vector2.zero, new Vector2(760f, 680f), new Color(0.06f, 0.05f, 0.03f, 0.94f)).gameObject;
        UiFactory.CreateText(vaultPanel.transform, "VaultTitle", "Vault", 34, TextAnchor.MiddleCenter, new Vector2(0f, 290f), new Vector2(680f, 50f));
        UiFactory.CreateText(vaultPanel.transform, "VaultHint", "Choose one free item", 24, TextAnchor.MiddleCenter, new Vector2(0f, 245f), new Vector2(680f, 40f));
        vaultButtons[0] = UiFactory.CreateButton(vaultPanel.transform, "VaultOffer0", "Offer", new Vector2(0f, 140f), new Vector2(680f, 120f), () => { });
        vaultButtons[1] = UiFactory.CreateButton(vaultPanel.transform, "VaultOffer1", "Offer", new Vector2(0f, 10f), new Vector2(680f, 120f), () => { });
        vaultButtons[2] = UiFactory.CreateButton(vaultPanel.transform, "VaultOffer2", "Offer", new Vector2(0f, -120f), new Vector2(680f, 120f), () => { });
        UiFactory.CreateButton(vaultPanel.transform, "LeaveVault", "Open next room  (E)", new Vector2(0f, -270f), new Vector2(320f, 50f), () => { });
        vaultPanel.SetActive(false);

        runMenu = UiFactory.CreatePanel(transform, "RunMenu", Vector2.zero, new Vector2(560f, 340f), new Color(0.05f, 0.05f, 0.07f, 0.94f)).gameObject;
        UiFactory.CreateText(runMenu.transform, "RunMenuTitle", "Run Menu", 34, TextAnchor.MiddleCenter, new Vector2(0f, 110f), new Vector2(500f, 46f));
        UiFactory.CreateText(runMenu.transform, "RunMenuHint", "The fight keeps going.", 20, TextAnchor.MiddleCenter, new Vector2(0f, 64f), new Vector2(500f, 32f));
        UiFactory.CreateButton(runMenu.transform, "Resume", "Resume", new Vector2(0f, 0f), new Vector2(280f, 54f), HideRunMenu);
        UiFactory.CreateButton(runMenu.transform, "LeaveRun", "Leave Run", new Vector2(0f, -70f), new Vector2(280f, 54f), LeaveRun);
        runMenu.SetActive(false);

        deathScreen = UiFactory.CreatePanel(transform, "DeathScreen", Vector2.zero, new Vector2(620f, 360f), new Color(0.06f, 0.03f, 0.04f, 0.95f)).gameObject;
        UiFactory.CreateText(deathScreen.transform, "DeathTitle", "You Fell", 40, TextAnchor.MiddleCenter, new Vector2(0f, 110f), new Vector2(540f, 50f));
        deathSummaryText = UiFactory.CreateText(deathScreen.transform, "DeathSummary", "Banked 0 points.", 22, TextAnchor.MiddleCenter, new Vector2(0f, 50f), new Vector2(540f, 40f));
        UiFactory.CreateButton(deathScreen.transform, "DeathMenu", "Main Menu", new Vector2(0f, -50f), new Vector2(280f, 58f), ReturnFromDeath);
        deathScreen.SetActive(false);

        BuildBagPanel();
    }

    void BuildHotbar(Transform parent, SlotView[] slots, float y, bool clickable)
    {
        float startX = -((slots.Length - 1) * 92f) * 0.5f;
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i] = CreateSlot(parent, (clickable ? "BagHotbar" : "Hotbar") + i, new Vector2(startX + i * 92f, y), new Vector2(84f, 84f), (i + 1).ToString(), clickable ? () => OnBagHotbarClicked(index) : null);
            BindSlotDrag(slots[i], true, index);
        }
    }

    void BuildBagPanel()
    {
        var panel = UiFactory.CreatePanel(transform, "BagPanel", new Vector2(0f, 20f), new Vector2(980f, 860f), new Color(0.05f, 0.05f, 0.07f, 0.2f));
        bagPanel = panel.gameObject;
        Sprite backpack = ItemIcons.LoadUi("backpack");
        if (backpack != null)
        {
            panel.sprite = backpack;
            panel.color = Color.white;
            panel.preserveAspect = true;
        }

        UiFactory.CreateText(bagPanel.transform, "BagTitle", "Backpack", 32, TextAnchor.MiddleCenter, new Vector2(0f, 318f), new Vector2(520f, 36f));
        UiFactory.CreateText(bagPanel.transform, "BagHint", "Drag items between bag and hotbar slots. Click still selects, swaps, and maps.", 15, TextAnchor.MiddleCenter, new Vector2(0f, 286f), new Vector2(620f, 24f));
        bagDetailText = UiFactory.CreateText(bagPanel.transform, "BagDetail", "Select an item.", 18, TextAnchor.MiddleCenter, new Vector2(0f, 260f), new Vector2(520f, 24f));

        for (int i = 0; i < PlayerInventory.BagSlots; i++)
        {
            int index = i;
            int col = i % 4;
            int row = i / 4;
            float x = -99f + col * 66f;
            float y = 196f - row * 58f;
            bagSlots[i] = CreateSlot(bagPanel.transform, "BagSlot" + i, new Vector2(x, y), new Vector2(60f, 60f), string.Empty, () => OnBagSlotClicked(index));
            BindSlotDrag(bagSlots[i], false, index);
        }

        EnsureDragGhost();

        UiFactory.CreateText(bagPanel.transform, "BagHotbarLabel", "Hotbar", 20, TextAnchor.MiddleCenter, new Vector2(0f, -78f), new Vector2(300f, 28f));
        BuildHotbar(bagPanel.transform, bagHotbarSlots, -138f, true);
        UiFactory.CreateButton(bagPanel.transform, "UnmapHotbar", "Unmap selected hotbar slot", new Vector2(-190f, -248f), new Vector2(320f, 46f), UnmapSelectedHotbar);
        UiFactory.CreateButton(bagPanel.transform, "DropBag", "Drop selected", new Vector2(180f, -248f), new Vector2(220f, 46f), DropSelectedBag);
        UiFactory.CreateButton(bagPanel.transform, "CloseBag", "Close  (B)", new Vector2(0f, -308f), new Vector2(220f, 48f), CloseBag);
        bagPanel.SetActive(false);
    }

    SlotView CreateSlot(Transform parent, string name, Vector2 anchoredPos, Vector2 sizeDelta, string keyLabel, UnityEngine.Events.UnityAction onClick)
    {
        var back = UiFactory.CreatePanel(parent, name, anchoredPos, sizeDelta, new Color(0.1f, 0.08f, 0.06f, 0.78f));
        float iconPad = sizeDelta.y >= 76f ? 28f : 18f;
        float iconLift = sizeDelta.y >= 76f ? 8f : 6f;
        var icon = UiFactory.CreatePanel(back.transform, "Icon", new Vector2(0f, iconLift), new Vector2(sizeDelta.x - 10f, sizeDelta.y - iconPad), new Color(0.16f, 0.12f, 0.1f, 0.35f));
        icon.preserveAspect = true;
        var key = UiFactory.CreateText(back.transform, "Key", keyLabel, 16, TextAnchor.UpperLeft, new Vector2(-sizeDelta.x * 0.33f, sizeDelta.y * 0.33f), new Vector2(24f, 20f));
        var label = UiFactory.CreateText(back.transform, "Name", "", sizeDelta.y >= 76f ? 13 : 11, TextAnchor.LowerCenter, new Vector2(0f, -sizeDelta.y * 0.36f), new Vector2(sizeDelta.x - 4f, 18f));
        key.raycastTarget = false;
        label.raycastTarget = false;
        icon.raycastTarget = false;
        Button button = null;
        if (onClick != null)
        {
            button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(onClick);
        }

        return new SlotView { Back = back, Icon = icon, Key = key, Name = label, Button = button };
    }

    void BindSlotDrag(SlotView slot, bool hotbar, int index)
    {
        if (slot == null || slot.Back == null)
            return;

        var drag = slot.Back.gameObject.GetComponent<InventorySlotDrag>();
        if (drag == null)
            drag = slot.Back.gameObject.AddComponent<InventorySlotDrag>();
        drag.Hud = this;
        drag.Hotbar = hotbar;
        drag.Index = index;
    }

    void EnsureDragGhost()
    {
        if (dragGhost != null)
            return;

        dragGhost = UiFactory.CreatePanel(transform, "DragGhost", Vector2.zero, new Vector2(64f, 64f), Color.white);
        dragGhost.raycastTarget = false;
        dragGhost.preserveAspect = true;
        dragGhost.gameObject.SetActive(false);
    }

    public bool TryBeginSlotDrag(bool hotbar, int index, PointerEventData eventData)
    {
        if (!BagOpen || director == null || director.Player == null || director.Player.Inventory == null)
            return false;

        var inventory = director.Player.Inventory;
        var entry = hotbar ? inventory.GetHotbarEntry(index) : inventory.GetBagEntry(index);
        if (entry == null || entry.IsEmpty)
            return false;

        Sprite icon = ItemIcons.Get(entry);
        EnsureDragGhost();
        slotDragActive = true;
        ignoreClickUntilFrame = Time.frameCount + 1;
        dragFromHotbar = hotbar;
        dragFromIndex = index;
        dragGhost.sprite = icon;
        dragGhost.color = icon != null ? Color.white : entry.Tint;
        dragGhost.gameObject.SetActive(true);
        dragGhost.transform.SetAsLastSibling();
        DragSlot(eventData);
        return true;
    }

    public void DragSlot(PointerEventData eventData)
    {
        if (!slotDragActive || dragGhost == null || eventData == null)
            return;

        var canvasRect = transform as RectTransform;
        if (canvasRect == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            dragGhost.rectTransform.anchoredPosition = local;
    }

    public void DropOnSlot(bool hotbar, int index)
    {
        if (!slotDragActive || director == null || director.Player == null || director.Player.Inventory == null)
            return;

        director.Player.Inventory.DropSlot(dragFromHotbar, dragFromIndex, hotbar, index);
        Refresh();
    }

    public void EndSlotDrag()
    {
        slotDragActive = false;
        dragFromIndex = -1;
        if (dragGhost != null)
        {
            dragGhost.sprite = null;
            dragGhost.gameObject.SetActive(false);
        }
    }

    Image CreateStatBar(string name, Vector2 anchoredPos, Vector2 sizeDelta, Color backColor, Color fillColor)
    {
        var back = UiFactory.CreatePanel(transform, name, anchoredPos, sizeDelta, backColor);
        var fill = UiFactory.CreatePanel(back.transform, "Fill", Vector2.zero, sizeDelta, fillColor);
        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(1f, 1f);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        return fill;
    }

    static void SetBarFill(Image fill, float ratio)
    {
        if (fill == null)
            return;

        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
    }

    public void Bind(RunDirector runDirector)
    {
        director = runDirector;
        Refresh();
    }

    public void Refresh()
    {
        if (director == null || director.Player == null)
            return;

        var player = director.Player;
        if (player.Health == null || healthText == null || staminaText == null)
            return;

        float healthRatio = player.Health.MaxHealth <= 0f ? 0f : Mathf.Clamp01(player.Health.CurrentHealth / player.Health.MaxHealth);
        SetBarFill(healthFill, healthRatio);
        healthText.text = Mathf.CeilToInt(player.Health.CurrentHealth) + " / " + Mathf.CeilToInt(player.Health.MaxHealth);
        float staminaRatio = player.Combat != null && player.Combat.MaxStamina > 0f
            ? Mathf.Clamp01(player.Combat.CurrentStamina / player.Combat.MaxStamina)
            : 0f;
        SetBarFill(staminaFill, staminaRatio);
        staminaText.text = player.Combat != null
            ? Mathf.CeilToInt(player.Combat.CurrentStamina) + " / " + Mathf.CeilToInt(player.Combat.MaxStamina)
            : string.Empty;
        soulsText.text = "Souls  " + player.Inventory.Souls + "     Points  " + director.RunPoints;
        if (player.Inventory.CurrentWeapon != null)
        {
            var weapon = player.Inventory.CurrentWeapon;
            string style = weapon.style == WeaponStyle.Ranged ? "Ranged" : "Melee";
            weaponText.text = weapon.displayName + "   " + style + "   DMG " + player.Inventory.AttackDamage.ToString("0") + "   SPD " + weapon.attackSpeed.ToString("0.00");
        }
        else
        {
            weaponText.text = "Unarmed";
        }

        if (player.Inventory.CurrentWeapon != null && player.Inventory.CurrentWeapon.style == WeaponStyle.Ranged)
            ammoText.text = "Ammo  " + player.Inventory.Ammo + " / " + PlayerInventory.MaxAmmo;
        else
            ammoText.text = string.Empty;

        abilityBarText.text = player.Abilities != null ? player.Abilities.HudText() : "Abilities";
        selectedHotbarText.text = player.Inventory.SelectedHotbarLabel();
        RefreshHotbar(player.Inventory, hotbarSlots, false);
        if (BagOpen)
            RefreshBag(player.Inventory);
        progressText.text = director.GetProgressLabel();
        bossText.text = director.GetBossLabel();
        RefreshBossFight();
    }

    void RefreshBossFight()
    {
        var fight = director != null && director.CurrentRoom != null ? director.CurrentRoom.BossFight : null;
        bool show = fight != null && fight.Brain != null && fight.Brain.Health != null && !fight.Brain.Health.IsDead
            && director.CurrentRoom.Kind == RoomKind.Boss;
        if (bossHealthBar != null)
            bossHealthBar.SetActive(show);
        if (bossHealthText != null)
            bossHealthText.gameObject.SetActive(show);
        if (!show)
            return;

        float ratio = fight.Brain.Health.MaxHealth <= 0f ? 0f : Mathf.Clamp01(fight.Brain.Health.CurrentHealth / fight.Brain.Health.MaxHealth);
        SetBarFill(bossHealthFill, ratio);
        string phase = fight.IsShielded ? "Shielded" : "Phase " + fight.Phase;
        bossHealthText.text = Mathf.CeilToInt(fight.Brain.Health.CurrentHealth) + " / " + Mathf.CeilToInt(fight.Brain.Health.MaxHealth) + "   " + phase;
    }

    void RefreshHotbar(PlayerInventory inventory, SlotView[] slots, bool bagMode)
    {
        if (inventory == null || slots == null)
            return;

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null || slot.Back == null)
                continue;

            var entry = inventory.GetHotbarEntry(i);
            bool selected = inventory.SelectedHotbarIndex == i;
            bool mappedSelected = bagMode && inventory.SelectedBagIndex >= 0 && inventory.GetHotbarBagIndex(i) == inventory.SelectedBagIndex;
            slot.Back.color = selected || mappedSelected
                ? new Color(0.86f, 0.72f, 0.28f, 0.96f)
                : new Color(0.1f, 0.08f, 0.06f, 0.78f);
            ApplySlotIcon(slot, entry, entry == null || entry.IsEmpty ? string.Empty : ShortName(inventory.HotbarLabel(i)));
        }
    }

    void RefreshBag(PlayerInventory inventory)
    {
        if (inventory == null)
            return;

        for (int i = 0; i < bagSlots.Length; i++)
        {
            var slot = bagSlots[i];
            if (slot == null || slot.Back == null)
                continue;

            var entry = inventory.GetBagEntry(i);
            bool selected = inventory.SelectedBagIndex == i;
            slot.Back.color = selected
                ? new Color(0.86f, 0.72f, 0.28f, 0.96f)
                : new Color(0.1f, 0.08f, 0.06f, 0.78f);
            ApplySlotIcon(slot, entry, entry == null || entry.IsEmpty ? string.Empty : ShortName(entry.DisplayName));
        }

        RefreshHotbar(inventory, bagHotbarSlots, true);
        var selectedEntry = inventory.GetBagEntry(inventory.SelectedBagIndex);
        if (selectedEntry == null || selectedEntry.IsEmpty)
            bagDetailText.text = "Select a bag slot, then click a hotbar slot or press 1-8.";
        else if (selectedEntry.Weapon != null)
            bagDetailText.text = selectedEntry.Weapon.displayName + "   " + (selectedEntry.Weapon.style == WeaponStyle.Ranged ? "Ranged" : "Melee");
        else
            bagDetailText.text = selectedEntry.DisplayName + "   " + selectedEntry.Item.CategoryLabel();
    }

    static void ApplySlotIcon(SlotView slot, PlayerInventory.BagEntry entry, string label)
    {
        if (slot == null || slot.Icon == null)
            return;

        slot.Name.text = label ?? string.Empty;
        if (entry == null || entry.IsEmpty)
        {
            slot.Icon.sprite = null;
            slot.Icon.color = new Color(0.18f, 0.18f, 0.2f, 0.55f);
            return;
        }

        Sprite icon = ItemIcons.Get(entry);
        if (icon != null)
        {
            slot.Icon.sprite = icon;
            slot.Icon.color = Color.white;
            return;
        }

        slot.Icon.sprite = null;
        slot.Icon.color = entry.Tint;
    }

    static string ShortName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return string.Empty;
        return name.Length <= 13 ? name : name.Substring(0, 12) + "...";
    }

    public void FlashMessage(string message)
    {
        messageText.text = message;
        messageTimer = 2.4f;
    }

    public void RevealBoss(BossDefinition boss)
    {
        bossText.text = "Final Boss: " + boss.displayName;
        FlashMessage(boss.revealText);
    }

    public void ShowBossFight(BossController fight)
    {
        RefreshBossFight();
    }

    public void HideBossFight()
    {
        if (bossHealthBar != null)
            bossHealthBar.SetActive(false);
        if (bossHealthText != null)
            bossHealthText.gameObject.SetActive(false);
    }

    public void ShowShop(ShopController shop)
    {
        shopPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        shopSouls.text = "Souls: " + director.Player.Inventory.Souls;
        for (int i = 0; i < shopButtons.Length; i++)
        {
            int index = i;
            shopButtons[i].onClick.RemoveAllListeners();
            shopButtons[i].onClick.AddListener(() => shop.Buy(index));
            var label = shopButtons[i].GetComponentInChildren<Text>();
            label.fontSize = 18;
            label.text = shop.OfferLabel(i);
        }

        var leave = shopPanel.transform.Find("Leave").GetComponent<Button>();
        leave.onClick.RemoveAllListeners();
        leave.onClick.AddListener(shop.Leave);
    }

    public void HideShop()
    {
        shopPanel.SetActive(false);
        RelockCursorIfIdle();
    }

    public void ShowVault(VaultController vault)
    {
        vaultPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            vaultButtons[i].onClick.RemoveAllListeners();
            vaultButtons[i].onClick.AddListener(() => vault.Choose(index));
            vaultButtons[i].interactable = !vault.Chosen;
            var label = vaultButtons[i].GetComponentInChildren<Text>();
            label.fontSize = 20;
            label.text = vault.OfferLabel(i);
        }

        var leave = vaultPanel.transform.Find("LeaveVault").GetComponent<Button>();
        leave.onClick.RemoveAllListeners();
        leave.onClick.AddListener(vault.Leave);
    }

    public void HideVault()
    {
        vaultPanel.SetActive(false);
        RelockCursorIfIdle();
    }

    public void ToggleBag()
    {
        if (DeathScreenOpen || MenuOpen)
            return;

        if (BagOpen)
            CloseBag();
        else
            OpenBag();
    }

    public void OpenBag()
    {
        if (DeathScreenOpen || MenuOpen)
            return;

        BagOpen = true;
        bagPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Refresh();
    }

    public void CloseBag()
    {
        BagOpen = false;
        EndSlotDrag();
        ignoreClickUntilFrame = -1;
        if (bagPanel != null)
            bagPanel.SetActive(false);
        RelockCursorIfIdle();
    }

    void OnBagSlotClicked(int index)
    {
        if (Time.frameCount <= ignoreClickUntilFrame)
            return;

        director?.Player?.Inventory?.ClickBagSlot(index);
        Refresh();
    }

    void OnBagHotbarClicked(int index)
    {
        if (Time.frameCount <= ignoreClickUntilFrame)
            return;

        director?.Player?.Inventory?.ClickHotbarSlot(index);
        Refresh();
    }

    void UnmapSelectedHotbar()
    {
        director?.Player?.Inventory?.ClearHotbar(director.Player.Inventory.SelectedHotbarIndex);
        Refresh();
    }

    void DropSelectedBag()
    {
        var inventory = director?.Player?.Inventory;
        if (inventory == null)
            return;
        if (inventory.SelectedBagIndex >= 0)
            inventory.DropBagIndex(inventory.SelectedBagIndex);
        else
            inventory.DropSelected();
        Refresh();
    }

    public void ToggleRunMenu()
    {
        if (DeathScreenOpen)
            return;

        if (BagOpen)
        {
            CloseBag();
            return;
        }

        if (MenuOpen)
            HideRunMenu();
        else
            ShowRunMenu();
    }

    public void ShowRunMenu()
    {
        if (DeathScreenOpen)
            return;

        if (BagOpen)
            CloseBag();

        MenuOpen = true;
        runMenu.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void HideRunMenu()
    {
        MenuOpen = false;
        runMenu.SetActive(false);
        RelockCursorIfIdle();
    }

    void RelockCursorIfIdle()
    {
        if (MenuOpen || BagOpen || DeathScreenOpen)
            return;

        bool shopOpen = director != null && director.CurrentRoom != null && director.CurrentRoom.Kind == RoomKind.Shop && !director.CurrentRoom.Cleared;
        bool vaultOpen = director != null && director.CurrentRoom != null && director.CurrentRoom.Kind == RoomKind.Vault && !director.CurrentRoom.Cleared;
        if (!shopOpen && !vaultOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void LeaveRun()
    {
        HideRunMenu();
        director?.AbandonRun();
    }

    public void ShowDeathScreen(int bankedPoints)
    {
        if (BagOpen)
            CloseBag();
        if (MenuOpen)
            HideRunMenu();

        DeathScreenOpen = true;
        deathSummaryText.text = "Banked " + bankedPoints + " points.";
        deathScreen.SetActive(true);
        shopPanel.SetActive(false);
        vaultPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ReturnFromDeath()
    {
        director?.ReturnFromDeath();
    }

    void Update()
    {
        if (director != null)
            Refresh();

        if (!DeathScreenOpen && !MenuOpen && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            ToggleBag();

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f)
                messageText.text = string.Empty;
        }
    }
}
