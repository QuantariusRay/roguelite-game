using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInventory : MonoBehaviour
{
    public const int BagSlots = 16;
    public const int HotbarSlots = 8;
    public const int ItemSlots = BagSlots;
    public const int WeaponSlots = BagSlots;
    public const int StartingAmmo = 25;
    public const int AmmoPerRoom = 2;
    public const int MaxAmmo = 100;

    public WeaponDefinition CurrentWeapon { get; private set; }
    public int Souls { get; private set; }
    public int Ammo => AmmoFor(CurrentWeapon);
    public bool HasRangedWeapon => OwnsRangedWeapon();
    public float BonusDamage { get; private set; }
    public float MeleeDamageBonus { get; private set; }
    public float RangedDamageBonus { get; private set; }
    public float MoveSpeed { get; private set; }
    public bool HasFireResist { get; private set; }
    public bool HasIceResist { get; private set; }
    public bool HasLethalSave { get; private set; }
    public float AttackDamage
    {
        get
        {
            float damage = CurrentWeapon != null ? CurrentWeapon.damage : 8f;
            if (CurrentWeapon != null && CurrentWeapon.style == WeaponStyle.Ranged)
                return damage * (1f + RangedDamageBonus);
            return damage * (1f + MeleeDamageBonus) + BonusDamage;
        }
    }
    public float AttackSpeed => CurrentWeapon != null ? CurrentWeapon.attackSpeed : 1f;
    public IReadOnlyList<ItemDefinition> Items => ItemDefs();
    public IReadOnlyList<WeaponDefinition> Weapons => WeaponDefs();
    public int SelectedHotbarIndex { get; private set; }
    public int SelectedBagIndex { get; private set; } = -1;
    public int SelectedItemIndex { get; private set; } = -1;
    public int SelectedWeaponIndex { get; private set; } = -1;
    public int OccupiedBagSlots => CountOccupied();

    readonly BagEntry[] bag = new BagEntry[BagSlots];
    readonly int[] hotbar = new int[HotbarSlots];
    readonly Dictionary<WeaponDefinition, int> weaponAmmo = new Dictionary<WeaponDefinition, int>();
    readonly HashSet<int> visitedAmmoRooms = new HashSet<int>();
    Health health;
    PlayerCombat combat;
    CharacterDefinition character;
    int currentWorld;
    int currentRoomKey = -1;

    public event System.Action Changed;

    public class BagEntry
    {
        public ItemDefinition Item;
        public WeaponDefinition Weapon;
        public int LastUsedWorld = -1;
        public int LastUsedRoomKey = -1;
        public int RemainingUses;
        public bool IsEmpty => Item == null && Weapon == null;
        public bool IsWeapon => Weapon != null;
        public bool IsItem => Item != null;
        public string DisplayName
        {
            get
            {
                if (Weapon != null)
                    return Weapon.displayName;
                if (Item == null)
                    return string.Empty;
                if (Item.Uses > 1)
                    return Item.displayName + " x" + Mathf.Max(0, RemainingUses);
                return Item.displayName;
            }
        }
        public Color Tint => Weapon != null ? Weapon.bladeColor : Item != null ? Item.color : new Color(0.2f, 0.2f, 0.22f, 1f);
    }

    public void Initialize(CharacterDefinition character, WeaponDefinition startingWeapon)
    {
        this.character = character;
        BindCombatRefs();
        ClearBag();
        weaponAmmo.Clear();
        visitedAmmoRooms.Clear();
        bag[0] = new BagEntry { Weapon = startingWeapon };
        hotbar[0] = 0;
        CurrentWeapon = startingWeapon;
        SelectedHotbarIndex = 0;
        SelectedBagIndex = 0;
        SelectedWeaponIndex = 0;
        SelectedItemIndex = -1;
        MoveSpeed = character.moveSpeed;
        BonusDamage = 0f;
        MeleeDamageBonus = 0f;
        RangedDamageBonus = 0f;
        HasFireResist = false;
        HasIceResist = false;
        HasLethalSave = false;
        Souls = 0;
        GrantStartingAmmo(startingWeapon);
        currentWorld = 0;
        currentRoomKey = 0;
        RefreshWeaponVisual();
        Changed?.Invoke();
    }

    public void NotifyRoomEntered(int worldIndex, int roomIndex, bool grantAmmo)
    {
        currentWorld = worldIndex;
        currentRoomKey = worldIndex * 100 + Mathf.Max(0, roomIndex);
        if (grantAmmo && visitedAmmoRooms.Add(currentRoomKey) && OwnsRangedWeapon())
            AddAmmoToRangedWeapons(AmmoPerRoom);
        else
            Changed?.Invoke();
    }

    public int AmmoFor(WeaponDefinition weapon)
    {
        if (weapon == null || weapon.style != WeaponStyle.Ranged)
            return 0;
        return weaponAmmo.TryGetValue(weapon, out int ammo) ? ammo : 0;
    }

    public bool TrySpendAmmo()
    {
        if (CurrentWeapon == null || CurrentWeapon.style != WeaponStyle.Ranged)
            return false;
        int ammo = AmmoFor(CurrentWeapon);
        if (ammo <= 0)
            return false;

        weaponAmmo[CurrentWeapon] = ammo - 1;
        Changed?.Invoke();
        return true;
    }

    public void AddAmmo(int amount)
    {
        AddAmmoToRangedWeapons(amount);
    }

    void GrantStartingAmmo(WeaponDefinition weapon)
    {
        if (weapon != null && weapon.style == WeaponStyle.Ranged && !weaponAmmo.ContainsKey(weapon))
            weaponAmmo[weapon] = StartingAmmo;
    }

    void AddAmmoToRangedWeapons(int amount)
    {
        int gained = Mathf.Max(0, amount);
        foreach (var weapon in WeaponDefs())
        {
            if (weapon == null || weapon.style != WeaponStyle.Ranged)
                continue;
            int current = AmmoFor(weapon);
            weaponAmmo[weapon] = Mathf.Clamp(current + gained, 0, MaxAmmo);
        }

        Changed?.Invoke();
    }

    bool OwnsRangedWeapon()
    {
        for (int i = 0; i < BagSlots; i++)
        {
            var weapon = bag[i] != null ? bag[i].Weapon : null;
            if (weapon != null && weapon.style == WeaponStyle.Ranged)
                return true;
        }

        return false;
    }

    void Update()
    {
        if (WatchRunBot.Active)
            return;

        var hud = RunDirector.Instance != null ? RunDirector.Instance.Hud : null;
        if (hud != null && (hud.MenuOpen || hud.DeathScreenOpen))
            return;

        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (hud != null && hud.BagOpen)
        {
            HandleBagKeys(keyboard);
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame) SelectOrUseHotbar(0);
        if (keyboard.digit2Key.wasPressedThisFrame) SelectOrUseHotbar(1);
        if (keyboard.digit3Key.wasPressedThisFrame) SelectOrUseHotbar(2);
        if (keyboard.digit4Key.wasPressedThisFrame) SelectOrUseHotbar(3);
        if (keyboard.digit5Key.wasPressedThisFrame) SelectOrUseHotbar(4);
        if (keyboard.digit6Key.wasPressedThisFrame) SelectOrUseHotbar(5);
        if (keyboard.digit7Key.wasPressedThisFrame) SelectOrUseHotbar(6);
        if (keyboard.digit8Key.wasPressedThisFrame) SelectOrUseHotbar(7);
        if (keyboard.leftArrowKey.wasPressedThisFrame) CycleHotbar(-1);
        if (keyboard.rightArrowKey.wasPressedThisFrame) CycleHotbar(1);
        if (keyboard.backspaceKey.wasPressedThisFrame)
            DropSelected();
    }

    void HandleBagKeys(Keyboard keyboard)
    {
        if (SelectedBagIndex < 0)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame) AssignHotbar(0, SelectedBagIndex);
        if (keyboard.digit2Key.wasPressedThisFrame) AssignHotbar(1, SelectedBagIndex);
        if (keyboard.digit3Key.wasPressedThisFrame) AssignHotbar(2, SelectedBagIndex);
        if (keyboard.digit4Key.wasPressedThisFrame) AssignHotbar(3, SelectedBagIndex);
        if (keyboard.digit5Key.wasPressedThisFrame) AssignHotbar(4, SelectedBagIndex);
        if (keyboard.digit6Key.wasPressedThisFrame) AssignHotbar(5, SelectedBagIndex);
        if (keyboard.digit7Key.wasPressedThisFrame) AssignHotbar(6, SelectedBagIndex);
        if (keyboard.digit8Key.wasPressedThisFrame) AssignHotbar(7, SelectedBagIndex);
        if (keyboard.backspaceKey.wasPressedThisFrame)
            DropBagIndex(SelectedBagIndex);
    }

    public void AddSouls(int amount)
    {
        Souls += Mathf.Max(0, amount);
        Changed?.Invoke();
    }

    public bool SpendSouls(int amount)
    {
        if (Souls < amount)
            return false;
        Souls -= amount;
        Changed?.Invoke();
        return true;
    }

    public bool AddWeapon(WeaponDefinition weapon)
    {
        if (weapon == null)
            return false;

        int existing = FindWeaponBagIndex(weapon);
        if (existing >= 0)
        {
            EquipWeapon(weapon);
            SelectBagIndex(existing);
            SelectHotbarForBag(existing);
            return true;
        }

        int slot = FirstEmptyBagSlot();
        if (slot < 0)
            return false;

        bag[slot] = new BagEntry { Weapon = weapon };
        GrantStartingAmmo(weapon);
        AutoMapHotbar(slot);
        EquipWeapon(weapon);
        SelectBagIndex(slot);
        SelectHotbarForBag(slot);
        return true;
    }

    public bool AddItem(ItemDefinition item)
    {
        if (item == null)
            return false;

        int slot = FirstEmptyBagSlot();
        if (slot < 0)
            return false;

        bag[slot] = new BagEntry { Item = item, RemainingUses = item.Uses };
        AutoMapHotbar(slot);
        if (SelectedItemIndex < 0)
            SelectedItemIndex = ItemIndexOfBag(slot);
        Changed?.Invoke();
        return true;
    }

    public BagEntry GetBagEntry(int index)
    {
        if (index < 0 || index >= BagSlots)
            return null;
        return bag[index];
    }

    public int GetHotbarBagIndex(int hotbarIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= HotbarSlots)
            return -1;
        return hotbar[hotbarIndex];
    }

    public BagEntry GetHotbarEntry(int hotbarIndex)
    {
        return GetBagEntry(GetHotbarBagIndex(hotbarIndex));
    }

    public void SelectBagIndex(int index)
    {
        if (index < 0 || index >= BagSlots || bag[index] == null || bag[index].IsEmpty)
        {
            SelectedBagIndex = -1;
            Changed?.Invoke();
            return;
        }

        SelectedBagIndex = index;
        Changed?.Invoke();
    }

    public void ClickBagSlot(int index)
    {
        if (index < 0 || index >= BagSlots)
            return;

        if (SelectedBagIndex >= 0 && SelectedBagIndex != index)
        {
            SwapBag(SelectedBagIndex, index);
            SelectedBagIndex = bag[index] != null && !bag[index].IsEmpty ? index : -1;
            Changed?.Invoke();
            return;
        }

        if (bag[index] == null || bag[index].IsEmpty)
        {
            SelectedBagIndex = -1;
            Changed?.Invoke();
            return;
        }

        SelectedBagIndex = SelectedBagIndex == index ? -1 : index;
        Changed?.Invoke();
    }

    public void ClickHotbarSlot(int hotbarIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= HotbarSlots)
            return;

        if (SelectedBagIndex >= 0)
        {
            AssignHotbar(hotbarIndex, SelectedBagIndex);
            return;
        }

        int mapped = hotbar[hotbarIndex];
        if (mapped >= 0)
            SelectedBagIndex = mapped;
        SelectedHotbarIndex = hotbarIndex;
        Changed?.Invoke();
    }

    public void AssignHotbar(int hotbarIndex, int bagIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= HotbarSlots)
            return;
        if (bagIndex < 0 || bagIndex >= BagSlots || bag[bagIndex] == null || bag[bagIndex].IsEmpty)
            return;

        for (int i = 0; i < HotbarSlots; i++)
        {
            if (hotbar[i] == bagIndex)
                hotbar[i] = -1;
        }

        hotbar[hotbarIndex] = bagIndex;
        SelectedHotbarIndex = hotbarIndex;
        ApplyHotbarSelection(false);
        Changed?.Invoke();
    }

    public void ClearHotbar(int hotbarIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= HotbarSlots)
            return;

        hotbar[hotbarIndex] = -1;
        Changed?.Invoke();
    }

    public void SwapHotbar(int a, int b)
    {
        if (a < 0 || b < 0 || a >= HotbarSlots || b >= HotbarSlots || a == b)
            return;

        int temp = hotbar[a];
        hotbar[a] = hotbar[b];
        hotbar[b] = temp;
        SelectedHotbarIndex = b;
        ApplyHotbarSelection(false);
        Changed?.Invoke();
    }

    public bool DropSlot(bool fromHotbar, int fromIndex, bool toHotbar, int toIndex)
    {
        int bagIndex = fromHotbar ? GetHotbarBagIndex(fromIndex) : fromIndex;
        var entry = GetBagEntry(bagIndex);
        if (entry == null || entry.IsEmpty)
            return false;

        if (fromHotbar == toHotbar && fromIndex == toIndex)
            return false;

        if (!fromHotbar && !toHotbar)
        {
            SwapBag(fromIndex, toIndex);
            SelectBagIndex(toIndex);
            return true;
        }

        if (!fromHotbar && toHotbar)
        {
            AssignHotbar(toIndex, fromIndex);
            SelectBagIndex(fromIndex);
            return true;
        }

        if (fromHotbar && toHotbar)
        {
            SwapHotbar(fromIndex, toIndex);
            return true;
        }

        if (toIndex < 0 || toIndex >= BagSlots)
            return false;

        if (bagIndex != toIndex)
            SwapBag(bagIndex, toIndex);
        SelectBagIndex(toIndex);
        return true;
    }

    public void SwapBag(int a, int b)
    {
        if (a < 0 || b < 0 || a >= BagSlots || b >= BagSlots || a == b)
            return;

        var temp = bag[a];
        bag[a] = bag[b];
        bag[b] = temp;
        for (int i = 0; i < HotbarSlots; i++)
        {
            if (hotbar[i] == a)
                hotbar[i] = b;
            else if (hotbar[i] == b)
                hotbar[i] = a;
        }

        RefreshSelectionIndices();
        Changed?.Invoke();
    }

    public void EquipWeaponAt(int index)
    {
        var weapons = WeaponDefs();
        if (index < 0 || index >= weapons.Count)
            return;
        EquipWeapon(weapons[index]);
    }

    public void EquipWeapon(WeaponDefinition weapon)
    {
        if (weapon == null)
            return;
        CurrentWeapon = weapon;
        SelectedWeaponIndex = WeaponIndexOf(weapon);
        SelectedItemIndex = -1;
        RefreshWeaponVisual();
        Changed?.Invoke();
    }

    public void UseItem(int index)
    {
        int bagIndex = BagIndexOfItem(index);
        if (bagIndex >= 0)
            UseBagItem(bagIndex, true);
    }

    public bool CanUseItem(int index)
    {
        return CanUseBagItem(BagIndexOfItem(index));
    }

    public bool CanUseBagItem(int bagIndex)
    {
        var entry = GetBagEntry(bagIndex);
        if (entry == null || entry.Item == null)
            return false;
        if (!entry.Item.IsUtility)
            return true;
        if (entry.Item.refresh == UtilityRefresh.OncePerWorld)
            return entry.LastUsedWorld != currentWorld;
        return entry.LastUsedRoomKey != currentRoomKey;
    }

    public void DropSelected()
    {
        int bagIndex = GetHotbarBagIndex(SelectedHotbarIndex);
        if (bagIndex < 0)
            bagIndex = SelectedBagIndex;
        DropBagIndex(bagIndex);
    }

    public void DropBagIndex(int bagIndex)
    {
        var entry = GetBagEntry(bagIndex);
        if (entry == null || entry.IsEmpty)
            return;

        if (entry.Weapon != null)
        {
            if (WeaponDefs().Count <= 1)
            {
                RunDirector.Instance?.Hud?.FlashMessage("Keep at least one weapon");
                return;
            }

            var weapon = entry.Weapon;
            ClearBagSlot(bagIndex);
            if (CurrentWeapon == weapon)
            {
                var remaining = WeaponDefs();
                if (remaining.Count > 0)
                    EquipWeapon(remaining[0]);
            }

            var droppedWeapon = Pickup.SpawnWeapon(DropPosition(), weapon);
            droppedWeapon.DelayPickup(0.7f);
            Changed?.Invoke();
            RunDirector.Instance?.Hud?.FlashMessage("Dropped " + weapon.displayName);
            return;
        }

        var item = entry.Item;
        ClearBagSlot(bagIndex);
        var droppedItem = Pickup.SpawnItem(DropPosition(), item);
        droppedItem.DelayPickup(0.7f);
        Changed?.Invoke();
        RunDirector.Instance?.Hud?.FlashMessage("Dropped " + item.displayName);
    }

    public void CycleHotbar(int direction)
    {
        if (direction == 0)
            return;

        SelectedHotbarIndex = (SelectedHotbarIndex + direction) % HotbarSlots;
        if (SelectedHotbarIndex < 0)
            SelectedHotbarIndex += HotbarSlots;
        ApplyHotbarSelection(false);
        Changed?.Invoke();
    }

    public void SelectOrUseHotbar(int hotbarIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= HotbarSlots)
            return;

        bool alreadySelected = SelectedHotbarIndex == hotbarIndex;
        SelectedHotbarIndex = hotbarIndex;
        var entry = GetHotbarEntry(hotbarIndex);
        if (entry == null || entry.IsEmpty)
        {
            Changed?.Invoke();
            return;
        }

        if (entry.Weapon != null)
        {
            EquipWeapon(entry.Weapon);
            SelectedBagIndex = hotbar[hotbarIndex];
            return;
        }

        SelectedItemIndex = ItemIndexOfBag(hotbar[hotbarIndex]);
        SelectedWeaponIndex = -1;
        SelectedBagIndex = hotbar[hotbarIndex];
        if (alreadySelected)
            UseBagItem(hotbar[hotbarIndex], true);
        else
        {
            Changed?.Invoke();
            RunDirector.Instance?.Hud?.FlashMessage("Selected " + entry.DisplayName);
        }
    }

    void ApplyHotbarSelection(bool useIfItem)
    {
        var entry = GetHotbarEntry(SelectedHotbarIndex);
        if (entry == null || entry.IsEmpty)
            return;

        SelectedBagIndex = hotbar[SelectedHotbarIndex];
        if (entry.Weapon != null)
        {
            EquipWeapon(entry.Weapon);
            return;
        }

        SelectedItemIndex = ItemIndexOfBag(hotbar[SelectedHotbarIndex]);
        SelectedWeaponIndex = -1;
        if (useIfItem)
            UseBagItem(hotbar[SelectedHotbarIndex], true);
    }

    void UseBagItem(int bagIndex, bool forceUse)
    {
        var entry = GetBagEntry(bagIndex);
        if (entry == null || entry.Item == null)
            return;

        if (!forceUse && SelectedBagIndex != bagIndex)
        {
            SelectedBagIndex = bagIndex;
            SelectedItemIndex = ItemIndexOfBag(bagIndex);
            SelectedWeaponIndex = -1;
            Changed?.Invoke();
            RunDirector.Instance?.Hud?.FlashMessage("Selected " + entry.Item.displayName);
            return;
        }

        if (!CanUseBagItem(bagIndex))
        {
            RunDirector.Instance?.Hud?.FlashMessage(entry.Item.displayName + " is spent");
            return;
        }

        ApplyItem(entry.Item);
        if (entry.Item.IsUtility)
        {
            entry.LastUsedWorld = currentWorld;
            entry.LastUsedRoomKey = currentRoomKey;
        }
        else if (entry.RemainingUses > 1)
        {
            entry.RemainingUses--;
        }
        else
        {
            ClearBagSlot(bagIndex);
        }

        Changed?.Invoke();
    }

    public float FilterIncomingDamage(float amount)
    {
        BindCombatRefs();
        HasFireResist = false;
        HasIceResist = false;
        if (HasLethalSave && health != null && health.CurrentHealth - amount <= 0f)
        {
            HasLethalSave = false;
            combat?.GrantInvulnerability(5f);
            RunDirector.Instance?.Hud?.FlashMessage("The ankh holds.");
            Changed?.Invoke();
            return Mathf.Max(0f, health.CurrentHealth - 1f);
        }

        return amount;
    }

    void BindCombatRefs()
    {
        if (health == null)
            health = GetComponent<Health>();
        if (combat == null)
            combat = GetComponent<PlayerCombat>();
    }

    void ApplyItem(ItemDefinition item)
    {
        BindCombatRefs();
        switch (item.kind)
        {
            case ItemKind.Heal:
                health.Heal(item.magnitude);
                break;
            case ItemKind.DamageUp:
                MeleeDamageBonus += item.magnitude;
                break;
            case ItemKind.RangedDamageUp:
                RangedDamageBonus += item.magnitude;
                break;
            case ItemKind.SpeedUp:
                MoveSpeed += item.magnitude;
                break;
            case ItemKind.MaxHealthUp:
                health.IncreaseMaxHealth(item.magnitude);
                break;
            case ItemKind.LethalSave:
                HasLethalSave = true;
                break;
            case ItemKind.FireResist:
                HasFireResist = true;
                break;
            case ItemKind.IceResist:
                HasIceResist = true;
                break;
            case ItemKind.ThrowKnife:
                ThrowKnife(item.magnitude);
                break;
            case ItemKind.RoomSmoke:
                JamCurrentRoom(item.magnitude);
                break;
            case ItemKind.RoomBomb:
                StartCoroutine(DetonateBomb(item.magnitude));
                break;
            case ItemKind.StunNearby:
                StunNearby(item.magnitude);
                break;
            case ItemKind.DamageResist:
                combat?.GrantDamageReduction(0.5f, item.magnitude);
                break;
        }
    }

    void ThrowKnife(float damage)
    {
        Vector3 aim = combat != null && combat.AimDirection.sqrMagnitude > 0.001f ? combat.AimDirection : transform.forward;
        Vector3 muzzle = transform.position + Vector3.up * 1.2f + aim.normalized * 0.8f;
        if (combat != null && combat.CurrentTarget != null)
        {
            Vector3 toTarget = combat.CurrentTarget.transform.position + Vector3.up * 1.2f - muzzle;
            if (toTarget.sqrMagnitude > 0.001f)
                aim = toTarget.normalized;
        }

        PlayerProjectile.Spawn(muzzle, aim, damage, transform, new Color(0.78f, 0.8f, 0.84f), 16f);
    }

    void JamCurrentRoom(float duration)
    {
        var room = RunDirector.Instance != null ? RunDirector.Instance.CurrentRoom : null;
        if (room == null)
        {
            StunNearby(duration);
            return;
        }

        var enemies = room.AliveEnemies.ToArray();
        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.Health != null && !enemy.Health.IsDead)
                enemy.Stun(duration);
        }
    }

    IEnumerator DetonateBomb(float delay)
    {
        RunDirector.Instance?.Hud?.FlashMessage("The bomb is lit.");
        yield return new WaitForSeconds(Mathf.Max(0.2f, delay));
        var room = RunDirector.Instance != null ? RunDirector.Instance.CurrentRoom : null;
        if (room == null)
            yield break;

        var enemies = room.AliveEnemies.ToArray();
        foreach (var enemy in enemies)
        {
            if (enemy != null && enemy.Health != null && !enemy.Health.IsDead)
                enemy.Health.ApplyDamage(9999f, true);
        }

        RunDirector.Instance?.Hud?.FlashMessage("The bomb clears the room.");
    }

    void StunNearby(float duration)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up, 6f);
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponentInParent<EnemyBrain>();
            if (enemy != null && enemy.Health != null && !enemy.Health.IsDead)
                enemy.Stun(duration);
        }
    }

    Vector3 DropPosition()
    {
        return transform.position + transform.forward * 1.8f;
    }

    void RefreshWeaponVisual()
    {
        var visual = transform.Find("Visual");
        var definition = character;
        if (definition == null && GetComponent<PlayerCombat>() != null)
            definition = GetComponent<PlayerCombat>().Definition;

        if (visual != null && definition != null && definition.visualPrefab != null)
        {
            CharacterVisual.Equip(visual, definition, CurrentWeapon);
            GetComponent<PlayerCombat>()?.BindWeaponVisual();
            return;
        }

        var weaponVisual = transform.Find("Visual/Weapon");
        if (weaponVisual != null && CurrentWeapon != null)
            PlaceholderFactory.ApplyColor(weaponVisual.gameObject, CurrentWeapon.bladeColor);
    }

    void ClearBag()
    {
        for (int i = 0; i < BagSlots; i++)
            bag[i] = null;
        for (int i = 0; i < HotbarSlots; i++)
            hotbar[i] = -1;
    }

    void ClearBagSlot(int bagIndex)
    {
        if (bagIndex < 0 || bagIndex >= BagSlots)
            return;

        bag[bagIndex] = null;
        for (int i = 0; i < HotbarSlots; i++)
        {
            if (hotbar[i] == bagIndex)
                hotbar[i] = -1;
        }

        if (SelectedBagIndex == bagIndex)
            SelectedBagIndex = -1;
        RefreshSelectionIndices();
    }

    void AutoMapHotbar(int bagIndex)
    {
        for (int i = 0; i < HotbarSlots; i++)
        {
            if (hotbar[i] < 0)
            {
                hotbar[i] = bagIndex;
                return;
            }
        }
    }

    void SelectHotbarForBag(int bagIndex)
    {
        for (int i = 0; i < HotbarSlots; i++)
        {
            if (hotbar[i] == bagIndex)
            {
                SelectedHotbarIndex = i;
                return;
            }
        }
    }

    int FirstEmptyBagSlot()
    {
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] == null || bag[i].IsEmpty)
                return i;
        }

        return -1;
    }

    int FindWeaponBagIndex(WeaponDefinition weapon)
    {
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] != null && bag[i].Weapon == weapon)
                return i;
        }

        return -1;
    }

    int BagIndexOfItem(int itemIndex)
    {
        int seen = 0;
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] == null || bag[i].Item == null)
                continue;
            if (seen == itemIndex)
                return i;
            seen++;
        }

        return -1;
    }

    int ItemIndexOfBag(int bagIndex)
    {
        int seen = 0;
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] == null || bag[i].Item == null)
                continue;
            if (i == bagIndex)
                return seen;
            seen++;
        }

        return -1;
    }

    int WeaponIndexOf(WeaponDefinition weapon)
    {
        int seen = 0;
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] == null || bag[i].Weapon == null)
                continue;
            if (bag[i].Weapon == weapon)
                return seen;
            seen++;
        }

        return -1;
    }

    void RefreshSelectionIndices()
    {
        var entry = GetHotbarEntry(SelectedHotbarIndex);
        if (entry != null && entry.Item != null)
            SelectedItemIndex = ItemIndexOfBag(hotbar[SelectedHotbarIndex]);
        else
            SelectedItemIndex = -1;

        SelectedWeaponIndex = CurrentWeapon != null ? WeaponIndexOf(CurrentWeapon) : -1;
    }

    int CountOccupied()
    {
        int count = 0;
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] != null && !bag[i].IsEmpty)
                count++;
        }

        return count;
    }

    List<ItemDefinition> ItemDefs()
    {
        var list = new List<ItemDefinition>();
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] != null && bag[i].Item != null)
                list.Add(bag[i].Item);
        }

        return list;
    }

    List<WeaponDefinition> WeaponDefs()
    {
        var list = new List<WeaponDefinition>();
        for (int i = 0; i < BagSlots; i++)
        {
            if (bag[i] != null && bag[i].Weapon != null)
                list.Add(bag[i].Weapon);
        }

        return list;
    }

    public string HotbarLabel(int hotbarIndex)
    {
        var entry = GetHotbarEntry(hotbarIndex);
        if (entry == null || entry.IsEmpty)
            return string.Empty;

        string label = entry.DisplayName;
        if (entry.Item != null && entry.Item.IsUtility && !CanUseBagItem(GetHotbarBagIndex(hotbarIndex)))
            label += " spent";
        if (entry.Weapon != null && entry.Weapon.style == WeaponStyle.Ranged)
            label += "  " + AmmoFor(entry.Weapon);
        return label;
    }

    public string SelectedHotbarLabel()
    {
        var entry = GetHotbarEntry(SelectedHotbarIndex);
        if (entry == null || entry.IsEmpty)
            return "Empty slot";
        return entry.DisplayName;
    }
}
