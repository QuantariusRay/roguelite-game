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
        Assert.AreEqual("Final Boss: ???", director.GetBossLabel(), "Boss identity stays hidden before the last room.");
        Assert.AreEqual(RoomKind.Start, director.CurrentRoom.Kind, "A run should begin in the start room.");
        Assert.AreEqual(0, director.CurrentRoom.RoomIndex, "The opening room should be room 0.");
        Assert.AreEqual(0, director.CurrentRoom.AliveEnemies.Count, "The start room should have no enemies.");
        Assert.IsNull(Object.FindAnyObjectByType<ShopController>(), "The starting room should not be a shop.");
        Assert.IsNotNull(ItemIcons.Get("rusty_sword"), "The starter sword should have a bag icon.");
        Assert.IsNotNull(ItemIcons.Get("heart"), "Consumables should have a bag icon.");
        Assert.AreEqual(0, director.Player.Inventory.Ammo, "A starting melee weapon should not grant ammo.");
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
                Assert.AreNotEqual("Final Boss: ???", director.CurrentRoom.Kind == RoomKind.Boss ? director.GetBossLabel() : "revealed-or-combat");
                if (director.CurrentRoom.Kind == RoomKind.Boss)
                    Assert.AreNotEqual("Final Boss: ???", director.GetBossLabel());

                director.DebugKillAllEnemies();
                yield return null;
                yield return null;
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
}
