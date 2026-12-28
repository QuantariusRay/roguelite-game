using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FullRunSmokeTest
{
    [UnityTest]
    public IEnumerator FullRun_ClearsWorldsShopsAndHiddenBoss()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        yield return null;

        Assert.IsNotNull(GameSession.Instance, "GameSession should exist on the menu.");
        Assert.IsNotNull(Object.FindAnyObjectByType<MainMenuController>(), "Main menu UI should build.");

        int pointsBefore = GameSession.Instance.Save.totalPoints;
        GameSession.Instance.StartRun();

        float timeout = 8f;
        while (SceneManager.GetActiveScene().name != "Run" && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        Assert.AreEqual("Run", SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;

        var director = RunDirector.Instance;
        Assert.IsNotNull(director, "RunDirector should start.");
        Assert.IsNotNull(director.Player, "Player should spawn.");
        Assert.IsTrue(string.IsNullOrEmpty(director.GetBossLabel()), "Boss identity stays hidden before the last room.");
        Assert.AreEqual(RoomKind.Start, director.CurrentRoom.Kind, "A run should begin in the start room.");
        Assert.AreEqual(0, director.CurrentRoom.RoomIndex, "The opening room should be room 0.");
        Assert.AreEqual(0, director.CurrentRoom.AliveEnemies.Count, "The start room should have no enemies.");
        Assert.IsNull(Object.FindAnyObjectByType<ShopController>(), "The starting room should not be a shop.");
        Assert.IsNotNull(ItemIcons.Get("rusty_sword"), "The starter sword should have a bag icon.");
        Assert.IsNotNull(ItemIcons.Get("heart"), "Consumables should have a bag icon.");
        Assert.IsNull(director.Database.GetItem("boots"), "Swift Boots should be gone from the consumable pool.");
        Assert.IsNotNull(director.Database.GetItem("bandages"), "Bandages should be in the item catalog.");
        Assert.IsNotNull(director.Database.GetItem("coffee"), "Coffee should replace Swift Boots.");
        Assert.IsNotNull(director.Database.GetItem("ankh"), "Ankh should be in the item catalog.");
        Assert.AreEqual(3, director.Database.GetItem("throwing_knives").Uses, "Throwing Knives should keep 3 uses.");
        EnemyDefinition skeletonDef = null;
        EnemyDefinition zombieDef = null;
        EnemyDefinition mummyDef = null;
        EnemyDefinition vampireDef = null;
        foreach (var enemy in director.Database.enemies)
        {
            if (enemy == null)
                continue;
            if (enemy.id == "skeleton") skeletonDef = enemy;
            if (enemy.id == "zombie") zombieDef = enemy;
            if (enemy.id == "mummy") mummyDef = enemy;
            if (enemy.id == "vampire") vampireDef = enemy;
        }
        Assert.IsNotNull(skeletonDef, "Skeleton definition should exist.");
        Assert.IsNotNull(zombieDef, "Zombie definition should exist.");
        Assert.IsNotNull(mummyDef, "Mummy definition should exist.");
        Assert.IsNotNull(vampireDef, "Vampire definition should exist.");
        Assert.Less(skeletonDef.attackDamage, zombieDef.attackDamage, "Skeletons should deal less damage than zombies.");
        Assert.Less(skeletonDef.attackCooldown, vampireDef.attackCooldown, "Skeletons should attack faster than vampires.");
        Assert.Greater(zombieDef.attackCooldown, vampireDef.attackCooldown, "Zombies should attack more slowly than vampires.");
        Assert.Greater(zombieDef.attackDamage, vampireDef.attackDamage, "Zombies should hit harder than vampires.");
        Assert.Less(mummyDef.attackCooldown, zombieDef.attackCooldown, "Mummies should attack faster than zombies.");
        Assert.Greater(mummyDef.attackDamage, vampireDef.attackDamage, "Mummies should deal high damage.");
        Assert.Less(zombieDef.attackRange, 2.1f, "Zombies should wait until they are in hitting range before swinging.");
        Assert.AreEqual(0, director.Player.Inventory.Ammo, "A starting melee weapon should not grant ammo.");
        var inventory = director.Player.Inventory;
        Assert.AreEqual("Rusty Sword", inventory.GetBagEntry(0).DisplayName, "The starter sword should occupy bag slot 0.");
        Assert.AreEqual(0, inventory.GetHotbarBagIndex(0), "The starter sword should be mapped to hotbar slot 1.");
        Assert.IsTrue(inventory.DropSlot(false, 0, false, 5), "Dragging a bag item onto another bag slot should swap them.");
        Assert.IsTrue(inventory.GetBagEntry(0) == null || inventory.GetBagEntry(0).IsEmpty, "The original bag slot should be empty after the swap.");
        Assert.AreEqual("Rusty Sword", inventory.GetBagEntry(5).DisplayName, "The dragged sword should land in the target bag slot.");
        Assert.AreEqual(5, inventory.GetHotbarBagIndex(0), "Hotbar mapping should follow a bag swap.");
        Assert.IsTrue(inventory.DropSlot(false, 5, true, 3), "Dragging a bag item onto the hotbar should map it.");
        Assert.AreEqual(5, inventory.GetHotbarBagIndex(3), "The target hotbar slot should hold the dragged bag item.");
        Assert.AreEqual(-1, inventory.GetHotbarBagIndex(0), "A bag item should occupy only one hotbar slot.");
        Assert.IsTrue(inventory.DropSlot(true, 3, true, 1), "Dragging between hotbar slots should swap their mappings.");
        Assert.AreEqual(5, inventory.GetHotbarBagIndex(1), "The hotbar drag should move the mapping to the target slot.");
        Assert.AreEqual(-1, inventory.GetHotbarBagIndex(3), "The source hotbar slot should be empty after the mapping swap.");
        Assert.IsTrue(inventory.DropSlot(true, 1, false, 0), "Dragging a hotbar item onto a bag slot should move the bag item.");
        Assert.AreEqual("Rusty Sword", inventory.GetBagEntry(0).DisplayName, "The hotbar drag should put the sword back in bag slot 0.");
        Assert.AreEqual(0, inventory.GetHotbarBagIndex(1), "Hotbar mapping should follow the moved bag item.");
        inventory.AssignHotbar(0, 0);
        Assert.AreEqual(0, inventory.GetHotbarBagIndex(0), "The starter sword should be restored to hotbar slot 1.");
        Assert.AreEqual(-1, inventory.GetHotbarBagIndex(1), "Restoring the starter mapping should clear the temporary hotbar slot.");
        if (director.Player.Abilities.Definition.abilityE == AbilityKind.SecondWind)
        {
            director.Player.Health.ApplyDamage(60f);
            Assert.IsTrue(director.Player.Abilities.TryUse(false), "Second Wind should be ready at the start of a run.");
            Assert.AreEqual(90f, director.Player.Health.CurrentHealth, 0.1f, "Second Wind should heal half of max HP.");
            Assert.IsFalse(director.Player.Abilities.TryUse(false), "Second Wind should not be usable again immediately.");
            Assert.AreEqual(PlayerAbilities.SecondWindRoomCooldown, director.Player.Abilities.SecondWindRoomsRemaining, "Second Wind should cool down over 10 rooms.");
        }
        var gate = Object.FindAnyObjectByType<StartGate>();
        Assert.IsNotNull(gate, "The start room should have a start gate.");
        gate.Open();
        director.AdvanceRoom();
        yield return null;
        Assert.AreEqual(1, director.CurrentRoom.RoomIndex, "Opening the start door should lead into room 1.");
        Assert.IsTrue(director.CurrentRoom.IsChallengeRoom, "Room 1 should be a challenge room.");
        Assert.AreEqual(RoomFactory.RoomLength, director.CurrentRoom.Origin.z, 0.01f, "Rooms should be spaced by the longer room length.");
        Transform eastWall = director.CurrentRoom.transform.Find("WallEast");
        Assert.IsNotNull(eastWall, "Challenge rooms should keep the east wall.");
        Assert.AreEqual(RoomFactory.RoomLength, eastWall.localScale.z, 0.01f, "Rooms should be a little longer than the old square size.");
        Assert.AreEqual(RoomFactory.RoomWidth, director.CurrentRoom.transform.Find("WallNorthLeft").localScale.x + RoomFactory.DoorWidth + director.CurrentRoom.transform.Find("WallNorthRight").localScale.x, 0.05f, "Rooms should be a little wider than the old square size.");
        director.Player.Health.Configure(9999f);

        if (director.CurrentRoom.Kind == RoomKind.Combat)
        {
            Assert.Greater(director.CurrentRoom.AliveEnemies.Count, 0, "Combat rooms should spawn enemies as soon as the room opens.");
            var enemy = director.CurrentRoom.AliveEnemies[0];
            director.Player.Combat.DebugForceParry();
            float healthBefore = director.Player.Health.CurrentHealth;
            director.Player.Combat.ReceiveAttack(20f, enemy);
            Assert.AreEqual(healthBefore, director.Player.Health.CurrentHealth, "Parry should negate the hit.");

            yield return new WaitForSeconds(0.25f);
            director.Player.Combat.DebugForceBlock();
            director.Player.transform.LookAt(enemy.transform);
            float staminaBefore = director.Player.Combat.CurrentStamina;
            director.Player.Combat.ReceiveAttack(20f, enemy);
            Assert.Less(director.Player.Health.CurrentHealth, healthBefore, "Blocked hits still deal reduced damage.");
            Assert.Greater(director.Player.Health.CurrentHealth, healthBefore - 20f, "Block should reduce incoming damage.");
            Assert.Less(director.Player.Combat.CurrentStamina, staminaBefore, "Blocking a hit should spend stamina.");

            var combatRoom = director.CurrentRoom;
            Vector3 outside = combatRoom.Origin + new Vector3(0f, 0.1f, -RoomFactory.RoomLength * 0.5f - 1.6f);
            if (director.Database.worlds[0].hazard == HazardKind.Water)
                Assert.IsNotNull(combatRoom.transform.Find("HazardWaterA"), "Graveyard combat rooms should include water hazards.");
            Assert.IsFalse(combatRoom.Contains(outside), "The leave-room probe should stand outside the combat room.");

            EnemyBrain chaser = null;
            float startDistance = 0f;
            foreach (var candidate in combatRoom.AliveEnemies)
            {
                if (candidate == null || candidate.Definition == null)
                    continue;

                float dist = Vector3.Distance(Flat(candidate.transform.position), Flat(outside));
                if (dist > candidate.Definition.aggroRange || dist <= candidate.Definition.attackRange + 0.6f)
                    continue;
                if (chaser != null && dist >= startDistance)
                    continue;

                chaser = candidate;
                startDistance = dist;
            }

            Assert.IsNotNull(chaser, "At least one enemy should still be in aggro range just outside the south door.");
            var playerController = director.Player.Controller;
            playerController.enabled = false;
            director.Player.transform.position = outside;
            playerController.enabled = true;

            yield return new WaitForSeconds(2f);
            Assert.IsNotNull(chaser, "The chasing enemy should still be alive.");
            Assert.IsFalse(combatRoom.Contains(director.Player.transform.position), "The player should stay outside the combat room during the aggro check.");
            float endDistance = Vector3.Distance(Flat(chaser.transform.position), Flat(director.Player.transform.position));
            Assert.Less(endDistance, startDistance - 0.35f, "Enemies should keep chasing after the player leaves the room.");

            playerController.enabled = false;
            director.Player.transform.position = combatRoom.PlayerSpawn.position;
            playerController.enabled = true;
            yield return null;
            yield return null;
            Assert.AreEqual(combatRoom, director.CurrentRoom, "Returning through the south door should put the player back in the combat room.");
        }

        bool firstRoomWasCombat = director.CurrentRoom.Kind == RoomKind.Combat;
        int weaponsBefore = director.Player.Inventory.Weapons.Count;
        int itemsBefore = director.Player.Inventory.Items.Count;
        director.DebugKillAllEnemies();
        yield return null;
        yield return null;
        if (firstRoomWasCombat)
        {
            int soulDrops = 0;
            int weaponDrops = 0;
            int itemDrops = 0;
            foreach (var pickup in Object.FindObjectsByType<Pickup>())
            {
                if (pickup.Type == Pickup.PickupType.Souls)
                    soulDrops++;
                else if (pickup.Type == Pickup.PickupType.Weapon)
                    weaponDrops++;
                else if (pickup.Type == Pickup.PickupType.Item)
                    itemDrops++;
            }
            Assert.Greater(soulDrops, 0, "Enemies should still drop souls.");
            Assert.AreEqual(0, weaponDrops, "Enemies should not drop weapons.");
            Assert.AreEqual(0, itemDrops, "Enemies should not drop items.");
            Assert.AreEqual(weaponsBefore, director.Player.Inventory.Weapons.Count, "Killing enemies should not grant weapons.");
            Assert.AreEqual(itemsBefore, director.Player.Inventory.Items.Count, "Killing enemies should not grant items.");
        }

        int safety = 0;
        float healthBeforeShop = -1f;
        while (SceneManager.GetActiveScene().name == "Run" && safety < 100)
        {
            safety++;
            director = RunDirector.Instance;
            if (director == null || director.RunEnded)
                break;

            if (director.CurrentRoom.Kind == RoomKind.Shop)
            {
                var shop = Object.FindAnyObjectByType<ShopController>();
                Assert.IsNotNull(shop, "Shop room should create a shop.");
                if (healthBeforeShop >= 0f)
                {
                    float expected = Mathf.Min(director.Player.Health.MaxHealth, healthBeforeShop + ShopController.EnterHeal);
                    Assert.AreEqual(expected, director.Player.Health.CurrentHealth, 0.1f, "Entering a shop should heal 50 HP, up to max.");
                    healthBeforeShop = -1f;
                }
                Assert.AreEqual(ShopController.OfferCount, 4, "The world shop should have 4 slots.");
                Assert.IsNotNull(shop.OfferedWeapon(0), "Shop slot 1 should always be a weapon.");
                Assert.AreEqual(WeaponStyle.Melee, shop.OfferedWeapon(0).style, "Shop slot 1 should always be melee.");
                Assert.IsNotNull(shop.OfferedWeapon(1), "Shop slot 2 should be a weapon.");
                Assert.IsNotNull(shop.OfferedItem(2), "Shop slot 3 should be a consumable or utility.");
                Assert.IsTrue(shop.IsRefreshSlot(3), "Shop slot 4 should be the refresh offer.");
                Assert.AreEqual(ShopController.StartingRefreshCost, shop.RefreshCost, "Shop refresh should start at 10 souls.");
                Assert.AreEqual(RunDirector.ShopRoomIndex(director.CurrentRoom.WorldIndex), director.CurrentRoom.RoomIndex, "Shops should sit at the end of the world.");
                int offerWorld = director.Database.GetShopOfferWorld(director.CurrentRoom.WorldIndex + 1);
                Assert.IsTrue(shop.OfferedWeapon(0).buyable, "Shop weapons should be buyable.");
                Assert.IsTrue(shop.OfferedWeapon(0).IsAvailableInWorld(offerWorld), "Shops should sell the next world's weapons.");
                Assert.AreNotEqual("rusty_sword", shop.OfferedWeapon(0).id, "The starter sword should not be sold.");
                Assert.IsTrue(shop.OfferedWeapon(1).buyable, "The second shop weapon should be buyable.");
                Assert.IsTrue(shop.OfferedWeapon(1).IsAvailableInWorld(offerWorld), "The second shop weapon should match the offer world.");
                foreach (var room in Object.FindObjectsByType<RoomController>())
                    Assert.AreEqual(director.CurrentRoom.WorldIndex, room.WorldIndex, "Previous worlds should be removed after leaving them.");
                director.Player.Inventory.AddSouls(50);
                shop.Buy(1);
                shop.Leave();
                director.AdvanceRoom();
            }
            else if (director.CurrentRoom.Kind == RoomKind.Vault)
            {
                var vault = Object.FindAnyObjectByType<VaultController>();
                Assert.IsNotNull(vault, "A fast world clear should open the vault.");
                int soulsBeforeVault = director.Player.Inventory.Souls;
                if (director.Player.Inventory.OccupiedBagSlots < PlayerInventory.BagSlots)
                    vault.Choose(0);
                Assert.AreEqual(soulsBeforeVault, director.Player.Inventory.Souls, "Vault items should be free.");
                vault.Leave();
                director.AdvanceRoom();
            }
            else
            {
                if (director.CurrentRoom.Kind != RoomKind.Boss)
                    Assert.IsTrue(string.IsNullOrEmpty(director.GetBossLabel()), "The boss name should stay hidden before the boss room.");
                if (director.CurrentRoom.Kind == RoomKind.Puzzle && director.CurrentRoom.PuzzleStyle == PuzzleStyle.Sequence)
                {
                    var seal = director.CurrentRoom.transform.Find("SequenceSealA");
                    Assert.IsNotNull(seal, "The seal sequence puzzle should spawn colored seals.");
                    var sealCollider = seal.GetComponent<Collider>();
                    Assert.IsNotNull(sealCollider, "Sequence seals should have a collider.");
                    Assert.IsFalse(sealCollider.isTrigger, "Sequence seals should be solid so the player can stand on them.");
                    if (director.CurrentRoom.transform.Find("HazardWaterA") != null)
                    {
                        float healthBeforeSeal = director.Player.Health.CurrentHealth;
                        var sealController = director.Player.Controller;
                        if (sealController != null)
                            sealController.enabled = false;
                        director.Player.transform.position = seal.position + Vector3.up * 0.22f;
                        if (sealController != null)
                            sealController.enabled = true;
                        yield return new WaitForSeconds(1.3f);
                        Assert.AreEqual(healthBeforeSeal, director.Player.Health.CurrentHealth, 0.1f, "Standing on a sequence seal in water should not deal water damage.");
                        Assert.Greater(director.Player.transform.position.y, 0.2f, "The player should stand on the sequence seal instead of clipping through it.");
                    }
                }
                if (director.CurrentRoom.Kind == RoomKind.Puzzle && director.CurrentRoom.PuzzleStyle == PuzzleStyle.Buttons)
                {
                    var button = director.CurrentRoom.transform.Find("PuzzleButtonA");
                    Assert.IsNotNull(button, "The hidden seal puzzle should spawn buttons.");
                    var buttonCollider = button.GetComponent<Collider>();
                    Assert.IsNotNull(buttonCollider, "Hidden seals should have a collider.");
                    Assert.IsFalse(buttonCollider.isTrigger, "Hidden seals should be solid so the player can stand on them.");
                }
                if (director.CurrentRoom.Kind == RoomKind.Boss)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(director.GetBossLabel()), "The boss room should reveal the boss name.");
                    Assert.IsNotNull(director.CurrentRoom.transform.Find("BossArena"), "The boss room should use the shared arena.");
                    Assert.IsNull(director.CurrentRoom.transform.Find("PillarA"), "The boss room should not use a random combat layout.");
                    var fight = director.CurrentRoom.BossFight;
                    Assert.IsNotNull(fight, "The boss room should spawn a boss fight controller.");
                    Assert.AreEqual(1, fight.Phase, "The boss should start in phase 1.");
                    Assert.GreaterOrEqual(fight.Brain.Health.MaxHealth, 400f, "Boss HP should use the raised fight scale.");
                    fight.Brain.Health.ApplyDamage(fight.Brain.Health.MaxHealth * 0.4f);
                    Assert.AreEqual(2, fight.Phase, "Dropping below 66% HP should enter phase 2.");
                    Assert.IsTrue(fight.Brain.Health.IsInvulnerable, "A phase change should grant a short shield.");
                    float shieldedHealth = fight.Brain.Health.CurrentHealth;
                    fight.Brain.Health.ApplyDamage(20f);
                    Assert.AreEqual(shieldedHealth, fight.Brain.Health.CurrentHealth, 0.1f, "The phase shield should block damage.");
                }

                director.DebugKillAllEnemies();
                yield return null;
                yield return null;
                if (director.CurrentRoom != null && director.CurrentRoom.Cleared && director.CurrentRoom.IsChallengeRoom && director.CurrentRoom.RoomIndex == RunDirector.ShopRoomIndex(director.CurrentRoom.WorldIndex) - 1)
                {
                    director.Player.Health.ApplyDamage(80f);
                    healthBeforeShop = director.Player.Health.CurrentHealth;
                }
                if (director.CurrentRoom != null && director.CurrentRoom.Cleared && (director.CurrentRoom.IsChallengeRoom || director.CurrentRoom.Kind == RoomKind.Boss))
                    director.AdvanceRoom();
            }

            yield return null;
        }

        timeout = 5f;
        while (SceneManager.GetActiveScene().name != "MainMenu" && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "Victory should return to the menu.");
        Assert.IsTrue(GameSession.Instance.LastRunVictory, "The automated run should win.");
        Assert.AreEqual(410, GameSession.Instance.LastRunPoints / 2, "A full clear is 36 challenge rooms, 4 shops, and the boss at 10 points, then doubled.");
        Assert.Greater(GameSession.Instance.Save.totalPoints, pointsBefore, "Victory points should persist.");
    }

    static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }
}
