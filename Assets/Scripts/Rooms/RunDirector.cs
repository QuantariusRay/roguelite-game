using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;

public class RunDirector : MonoBehaviour
{
    public static RunDirector Instance { get; private set; }

    public PlayerController Player { get; private set; }
    public GameHud Hud { get; private set; }
    public RoomController CurrentRoom { get; private set; }
    public int RunPoints { get; private set; }
    public int WorldIndex { get; private set; }
    public int RoomIndex { get; private set; }
    public BossDefinition HiddenBoss { get; private set; }
    public bool RunEnded { get; private set; }
    public GameDatabase Database => database;
    public int SoulsCollected => Player != null ? Player.Inventory.Souls : 0;

    GameDatabase database;
    CharacterDefinition character;
    Transform roomRoot;
    NavMeshSurface navSurface;
    Light sun;
    readonly List<RoomController> rooms = new List<RoomController>();
    readonly List<int> usedLayouts = new List<int>();
    int generatedCount;
    float worldStartedAt;
    float worldDamageTaken;
    float lastPlayerHealth;
    bool worldClockRunning;
    bool vaultOffered;

    public void Begin(GameDatabase db, CharacterDefinition selected)
    {
        Instance = this;
        database = db;
        character = selected;
        HiddenBoss = database.bosses[Random.Range(0, database.bosses.Length)];
        roomRoot = new GameObject("Rooms").transform;
        navSurface = roomRoot.gameObject.AddComponent<NavMeshSurface>();
        navSurface.collectObjects = CollectObjects.Children;
        Hud = GameHud.Create();
        CreateSun();
        SpawnPlayer();
        GenerateRoom(0, 0, RoomKind.Start, false);
        PrepareRoom(rooms[0]);
        EnterRoom(rooms[0], true);
    }

    void CreateSun()
    {
        var lightGo = GameObject.Find("Directional Light");
        if (lightGo == null)
        {
            lightGo = new GameObject("Directional Light");
            sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        else
        {
            sun = lightGo.GetComponent<Light>();
        }

        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    void SpawnPlayer()
    {
        var playerGo = new GameObject("Player");
        playerGo.tag = "Player";
        var body = playerGo.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var controller = playerGo.AddComponent<CharacterController>();
        controller.center = new Vector3(0f, 1f, 0f);
        controller.height = 2f;
        controller.radius = 0.4f;

        var startingWeapon = database.GetStartingWeapon();
        var visual = CharacterVisual.Create(character, startingWeapon, startingWeapon.bladeColor);
        visual.transform.SetParent(playerGo.transform, false);
        visual.transform.localRotation = CharacterVisual.FacingRotation;
        visual.transform.localPosition = new Vector3(0f, visual.transform.localPosition.y, 0f);

        playerGo.AddComponent<Health>().Configure(character.maxHealth);
        var inventory = playerGo.AddComponent<PlayerInventory>();
        inventory.Initialize(character, startingWeapon);
        var combat = playerGo.AddComponent<PlayerCombat>();
        combat.Initialize(character);
        var abilities = playerGo.AddComponent<PlayerAbilities>();
        abilities.Initialize(character);

        var cameraGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
        if (cameraGo.GetComponent<Camera>() == null)
            cameraGo.AddComponent<Camera>();
        cameraGo.tag = "MainCamera";
        var cameraRig = cameraGo.GetComponent<ThirdPersonCamera>() ?? cameraGo.AddComponent<ThirdPersonCamera>();
        cameraRig.target = playerGo.transform;

        Player = playerGo.AddComponent<PlayerController>();
        Player.Initialize(character, cameraRig);
        lastPlayerHealth = Player.Health.CurrentHealth;
        Player.Health.Changed += OnPlayerHealthChanged;
        Hud.Bind(this);
    }

    void OnPlayerHealthChanged(Health health)
    {
        if (health == null)
            return;

        if (worldClockRunning && health.CurrentHealth < lastPlayerHealth)
            worldDamageTaken += lastPlayerHealth - health.CurrentHealth;
        lastPlayerHealth = health.CurrentHealth;
    }

    void Update()
    {
        if (RunEnded || Player == null)
            return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Hud?.ToggleRunMenu();

        RoomController occupied = null;
        float best = float.MaxValue;
        foreach (var room in rooms)
        {
            if (room == null || !room.Contains(Player.transform.position))
                continue;

            float distance = Mathf.Abs(Player.transform.position.z - room.Origin.z);
            if (distance < best)
            {
                best = distance;
                occupied = room;
            }
        }

        if (occupied != null && occupied != CurrentRoom)
        {
            if (CurrentRoom != null && CurrentRoom.Kind == RoomKind.Shop && !CurrentRoom.Cleared)
                Hud.HideShop();
            if (CurrentRoom != null && CurrentRoom.Kind == RoomKind.Vault && !CurrentRoom.Cleared)
                Hud.HideVault();
            bool teleport = CurrentRoom != null && occupied.WorldIndex != CurrentRoom.WorldIndex;
            EnterRoom(occupied, teleport);
        }
    }

    RoomController GenerateRoom(int worldIndex, int roomIndex, RoomKind kind, bool southOpening)
    {
        var world = database.worlds[worldIndex];
        int layout = Random.Range(0, world.layoutCount);
        usedLayouts.Add(layout);
        Vector3 origin = new Vector3(0f, 0f, generatedCount * RoomFactory.RoomLength);
        PuzzleStyle puzzleStyle = (PuzzleStyle)Random.Range(0, 4);
        string bossId = kind == RoomKind.Boss && HiddenBoss != null ? HiddenBoss.id : null;
        var room = RoomFactory.Build(world, layout, kind, puzzleStyle, roomRoot, origin, southOpening, bossId);
        room.WorldIndex = worldIndex;
        room.RoomIndex = roomIndex;
        rooms.Add(room);
        generatedCount++;
        RebuildNavMesh();
        PrepareRoom(room);
        return room;
    }

    static RoomKind RollChallengeKind()
    {
        float roll = Random.value;
        if (roll < 0.72f)
            return RoomKind.Combat;
        if (roll < 0.95f)
            return RoomKind.Puzzle;
        if (roll < 0.975f)
            return RoomKind.Empty;
        return RoomKind.Treasure;
    }

    void PrepareRoom(RoomController room)
    {
        if (room == null || room.EncounterStarted)
            return;

        if (room.Kind == RoomKind.Combat)
        {
            room.EncounterStarted = true;
            SpawnEncounter(database.worlds[room.WorldIndex], room);
        }
        else if (room.Kind == RoomKind.Puzzle)
        {
            room.EncounterStarted = true;
            PuzzleController.Spawn(room);
        }
        else if (room.Kind == RoomKind.Treasure)
        {
            room.EncounterStarted = true;
            SpawnTreasure(room);
        }
        else if (room.Kind == RoomKind.Boss)
        {
            room.EncounterStarted = true;
            SpawnBoss(room);
        }
        else if (room.Kind == RoomKind.Empty)
        {
            room.EncounterStarted = true;
        }
    }

    void SpawnTreasure(RoomController room)
    {
        Vector3 position = room.Origin + new Vector3(0f, 0f, 1.5f);
        float roll = Random.value;
        if (roll < 0.34f)
            Pickup.SpawnWeapon(position, database.GetRandomWeaponForWorld(room.WorldIndex + 1));
        else if (roll < 0.67f)
            Pickup.SpawnItem(position, database.GetRandomItem(ItemCategory.Consumable));
        else
            Pickup.SpawnItem(position, database.GetRandomItem(ItemCategory.Utility));
    }

    void EnterRoom(RoomController room, bool teleport)
    {
        int previousWorld = CurrentRoom != null ? CurrentRoom.WorldIndex : room.WorldIndex;
        bool enteredNewWorld = room.WorldIndex > previousWorld;
        CurrentRoom = room;
        WorldIndex = room.WorldIndex;
        RoomIndex = room.RoomIndex;
        if (room.Kind == RoomKind.Shop)
            ApplyShopLook();
        else
            ApplyWorldLook(database.worlds[room.WorldIndex]);
        bool grantAmmo = room.Kind != RoomKind.Start;
        Player?.Inventory?.NotifyRoomEntered(room.WorldIndex, room.RoomIndex, grantAmmo);

        if (room.IsChallengeRoom && IsFirstChallengeRoom(room))
            BeginWorldClock();

        Player?.Abilities?.NotifyRoomEntered(room.WorldIndex, room.RoomIndex);

        if (teleport || enteredNewWorld)
        {
            Player.Controller.enabled = false;
            Player.transform.position = room.PlayerSpawn.position;
            Player.transform.rotation = Quaternion.identity;
            Player.Controller.enabled = true;
        }

        if (enteredNewWorld)
            PurgePreviousWorlds(room.WorldIndex, room);

        PrepareRoom(room);
        if (!room.EncounterStarted)
        {
            room.EncounterStarted = true;
            if (room.Kind == RoomKind.Shop)
                ShopController.Spawn(room, database, Player);
            else if (room.Kind == RoomKind.Vault)
                VaultController.Spawn(room, database, Player);
            else if (room.Kind == RoomKind.Start)
                StartGate.Spawn(room);
        }

        if ((room.Kind == RoomKind.Empty || room.Kind == RoomKind.Treasure) && !room.Cleared)
            room.MarkCleared();

        if (room.Kind == RoomKind.Shop && !room.Cleared)
        {
            var shop = room.GetComponentInChildren<ShopController>();
            if (shop != null)
                Hud.ShowShop(shop);
        }
        else if (room.Kind == RoomKind.Vault && !room.Cleared)
        {
            var vault = room.GetComponentInChildren<VaultController>();
            if (vault != null)
                Hud.ShowVault(vault);
        }

        Hud.Refresh();
        if (room.Kind == RoomKind.Boss)
        {
            Hud.RevealBoss(HiddenBoss);
            Hud.ShowBossFight(room.BossFight);
        }
        else
        {
            Hud.HideBossFight();
            if (room.Kind != RoomKind.Shop)
                Hud.FlashMessage(RoomEnterMessage(room));
        }
    }

    string RoomEnterMessage(RoomController room)
    {
        var world = database.worlds[room.WorldIndex];
        if (room.Kind == RoomKind.Start)
            return world.displayName + "  Start";
        if (room.Kind == RoomKind.Shop)
            return world.displayName + "  Room " + room.RoomIndex;
        if (room.Kind == RoomKind.Vault)
            return world.displayName + "  Vault";
        if (room.Kind == RoomKind.Boss)
            return world.displayName + "  Boss";
        return world.displayName + "  Room " + room.RoomIndex;
    }

    void BeginWorldClock()
    {
        worldStartedAt = Time.time;
        worldDamageTaken = 0f;
        worldClockRunning = true;
        vaultOffered = false;
        if (Player != null && Player.Health != null)
            lastPlayerHealth = Player.Health.CurrentHealth;
    }

    bool WorldQualifiesForVault()
    {
        if (!worldClockRunning)
            return false;
        bool fastClear = Time.time - worldStartedAt <= 120f;
        bool untouched = worldDamageTaken <= 0.01f;
        return fastClear || untouched;
    }

    void SpawnEncounter(WorldDefinition world, RoomController room)
    {
        int count = Random.Range(world.minEnemies, world.maxEnemies + 1);
        for (int i = 0; i < count; i++)
        {
            var definition = world.enemyPool[Random.Range(0, world.enemyPool.Length)];
            ModifierDefinition modifier = null;
            if (Random.value < database.modifierChance)
                modifier = database.modifiers[Random.Range(0, database.modifiers.Length)];

            Vector3 position = RandomSpawnPoint(room);
            SpawnEnemy(definition, modifier, position, false, definition.displayName, 1f, 1f, 1f, null, room);
        }
    }

    void SpawnBoss(RoomController room)
    {
        var boss = HiddenBoss;
        float healthMultiplier = boss.baseEnemy != null && boss.baseEnemy.maxHealth > 0f
            ? boss.ResolveMaxHealth() / boss.baseEnemy.maxHealth
            : boss.healthMultiplier;
        var brain = SpawnEnemy(boss.baseEnemy, null, room.Origin + new Vector3(0f, 0.1f, 4f), true, boss.displayName, healthMultiplier, boss.damageMultiplier, boss.scaleMultiplier, boss.accentColor, room);
        if (brain != null)
        {
            var fight = brain.gameObject.AddComponent<BossController>();
            fight.Initialize(boss, brain, room);
        }

        Hud.FlashMessage(boss.revealText);
    }

    public EnemyBrain SpawnBossAdd(EnemyDefinition definition, Vector3 position, RoomController room)
    {
        if (definition == null || room == null)
            return null;

        return SpawnEnemy(definition, null, position, false, definition.displayName, 1f, 1f, 1f, null, room);
    }

    EnemyBrain SpawnEnemy(EnemyDefinition definition, ModifierDefinition modifier, Vector3 position, bool isBoss, string displayName, float hp, float damage, float scale, Color? color, RoomController room)
    {
        var go = new GameObject(displayName);
        go.transform.position = position;
        var brain = go.AddComponent<EnemyBrain>();
        brain.Initialize(definition, modifier, Player.transform, isBoss, displayName, hp, damage, scale, color, room);
        room.RegisterEnemy(brain);
        return brain;
    }

    Vector3 RandomSpawnPoint(RoomController room)
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 point = room.Origin + new Vector3(Random.Range(-11f, 11f), 0.1f, Random.Range(-6f, 12f));
            if (Vector3.Distance(point, room.PlayerSpawn.position) > 5f)
                return point;
        }

        return room.Origin + new Vector3(0f, 0.1f, 4f);
    }

    void ApplyWorldLook(WorldDefinition world)
    {
        RenderSettings.fog = true;
        RenderSettings.fogColor = world.fogColor;
        RenderSettings.fogDensity = 0.02f;
        RenderSettings.ambientLight = world.lightColor * 0.45f;
        if (sun != null)
            sun.color = world.lightColor;
        if (Camera.main != null)
            Camera.main.backgroundColor = world.fogColor;
    }

    void ApplyShopLook()
    {
        Color fog = new Color(0.18f, 0.12f, 0.07f);
        Color light = new Color(1f, 0.86f, 0.62f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = 0.016f;
        RenderSettings.ambientLight = light * 0.5f;
        if (sun != null)
            sun.color = light;
        if (Camera.main != null)
            Camera.main.backgroundColor = fog;
    }

    void PurgePreviousWorlds(int currentWorld, RoomController currentRoom)
    {
        var doomed = new List<RoomController>();
        foreach (var room in rooms)
        {
            if (room != null && room.WorldIndex < currentWorld)
                doomed.Add(room);
        }

        foreach (var enemy in FindObjectsByType<EnemyBrain>())
        {
            if (enemy == null)
                continue;
            if (enemy.HomeRoom == null || enemy.HomeRoom.WorldIndex < currentWorld)
                Destroy(enemy.gameObject);
        }

        foreach (var pickup in FindObjectsByType<Pickup>())
        {
            if (pickup == null)
                continue;

            bool keep = false;
            foreach (var room in rooms)
            {
                if (room != null && room.WorldIndex >= currentWorld && room.Contains(pickup.transform.position))
                {
                    keep = true;
                    break;
                }
            }

            if (!keep)
                Destroy(pickup.gameObject);
        }

        foreach (var projectile in FindObjectsByType<Projectile>())
        {
            if (projectile != null)
                Destroy(projectile.gameObject);
        }

        foreach (var projectile in FindObjectsByType<PlayerProjectile>())
        {
            if (projectile != null)
                Destroy(projectile.gameObject);
        }

        foreach (var room in doomed)
        {
            rooms.Remove(room);
            if (room != null)
                Destroy(room.gameObject);
        }

        RoomFactory.SealSouthEntrance(currentRoom);
        RebuildNavMesh();
    }

    public void RebuildNavMesh()
    {
        if (navSurface != null)
            navSurface.BuildNavMesh();
    }

    public void HandleEnemyKilled(EnemyBrain enemy)
    {
        if (enemy == null)
            return;

        int souls = enemy.Definition.soulDrop + (enemy.IsBoss ? 20 : 0);
        LootSpawner.SpawnDrops(enemy.transform.position, souls);
        Hud?.Refresh();
    }

    public void HandleRoomCleared(RoomController room)
    {
        if (RunEnded)
            return;

        if (room.Kind == RoomKind.Boss)
        {
            AwardRoomPoints();
            EndRun(true);
            return;
        }

        if (!room.IsChallengeRoom)
            return;

        AwardRoomPoints();
        if (IsLastChallengeRoom(room))
        {
            vaultOffered = WorldQualifiesForVault();
            worldClockRunning = false;
        }

        EnsureNextRoom(room);
        Hud.FlashMessage(vaultOffered && IsLastChallengeRoom(room) ? "Vault opened. Next room is open." : "Wall dropped. Next room is open.");
        Hud.Refresh();
    }

    public void NotifyStartOpened(RoomController startRoom)
    {
        if (startRoom == null || startRoom.Kind != RoomKind.Start)
            return;

        EnsureNextRoom(startRoom);
        Hud.FlashMessage("The door is open. Begin the run.");
        Hud.Refresh();
    }

    public void NotifyVaultComplete(RoomController vaultRoom)
    {
        if (vaultRoom == null || vaultRoom.Kind != RoomKind.Vault || vaultRoom.Cleared)
            return;

        vaultRoom.UnlockExit();
        EnsureNextRoom(vaultRoom);
        Hud.HideVault();
        Hud.FlashMessage("Vault closed. Next room is open.");
    }

    public void NotifyShopComplete(RoomController shopRoom)
    {
        if (shopRoom == null || shopRoom.Kind != RoomKind.Shop || shopRoom.Cleared)
            return;

        AwardRoomPoints();
        shopRoom.UnlockExit();
        EnsureNextRoom(shopRoom);
        Hud.HideShop();
        Hud.FlashMessage("Shop closed. Next room is open.");
    }

    void EnsureNextRoom(RoomController fromRoom)
    {
        if (fromRoom == null)
            return;

        if (!TryGetNextRoom(fromRoom, out int nextWorld, out int nextRoom, out RoomKind nextKind))
            return;

        foreach (var room in rooms)
        {
            if (room.WorldIndex == nextWorld && room.RoomIndex == nextRoom)
                return;
        }

        if (fromRoom.Kind == RoomKind.Shop || fromRoom.Kind == RoomKind.Vault || IsLastChallengeRoom(fromRoom))
            usedLayouts.Clear();

        GenerateRoom(nextWorld, nextRoom, nextKind, true);
    }

    bool TryGetNextRoom(RoomController fromRoom, out int nextWorld, out int nextRoom, out RoomKind nextKind)
    {
        nextWorld = fromRoom.WorldIndex;
        nextRoom = 0;
        nextKind = RoomKind.Combat;

        if (fromRoom.Kind == RoomKind.Start)
        {
            nextRoom = FirstChallengeRoom(fromRoom.WorldIndex);
            nextKind = RollChallengeKind();
            return true;
        }

        if (fromRoom.Kind == RoomKind.Shop)
        {
            if (fromRoom.WorldIndex >= database.worlds.Length - 1)
            {
                nextRoom = ShopRoomIndex(fromRoom.WorldIndex) + 1;
                nextKind = RoomKind.Boss;
                return true;
            }

            nextWorld = fromRoom.WorldIndex + 1;
            nextRoom = FirstChallengeRoom(nextWorld);
            nextKind = RollChallengeKind();
            return nextWorld < database.worlds.Length;
        }

        if (fromRoom.IsChallengeRoom && !IsLastChallengeRoom(fromRoom))
        {
            nextRoom = fromRoom.RoomIndex + 1;
            nextKind = RollChallengeKind();
            return true;
        }

        if (IsLastChallengeRoom(fromRoom) || fromRoom.Kind == RoomKind.Vault)
        {
            if (IsLastChallengeRoom(fromRoom) && vaultOffered)
            {
                nextRoom = VaultRoomIndex(fromRoom.WorldIndex);
                nextKind = RoomKind.Vault;
                return true;
            }

            nextRoom = ShopRoomIndex(fromRoom.WorldIndex);
            nextKind = RoomKind.Shop;
            return true;
        }

        return false;
    }

    public static int FirstChallengeRoom(int worldIndex)
    {
        return worldIndex * 10 + 1;
    }

    public static int LastChallengeRoom(int worldIndex)
    {
        return worldIndex * 10 + 9;
    }

    public static int ShopRoomIndex(int worldIndex)
    {
        return (worldIndex + 1) * 10;
    }

    public static int VaultRoomIndex(int worldIndex)
    {
        return 100 + worldIndex;
    }

    static bool IsFirstChallengeRoom(RoomController room)
    {
        return room != null && room.IsChallengeRoom && room.RoomIndex == FirstChallengeRoom(room.WorldIndex);
    }

    static bool IsLastChallengeRoom(RoomController room)
    {
        return room != null && room.IsChallengeRoom && room.RoomIndex == LastChallengeRoom(room.WorldIndex);
    }

    public void AdvanceRoom()
    {
        if (RunEnded || CurrentRoom == null || !CurrentRoom.Cleared)
            return;

        EnsureNextRoom(CurrentRoom);
        RoomController next = FindNextRoom(CurrentRoom);
        if (next != null)
            EnterRoom(next, true);
    }

    RoomController FindNextRoom(RoomController fromRoom)
    {
        if (fromRoom == null)
            return null;

        if (!TryGetNextRoom(fromRoom, out int nextWorld, out int nextRoom, out _))
            return null;

        foreach (var room in rooms)
        {
            if (room.WorldIndex == nextWorld && room.RoomIndex == nextRoom)
                return room;
        }

        return null;
    }

    void AwardRoomPoints()
    {
        RunPoints += database.scoring.pointsPerRoom;
    }

    public void HandlePlayerDeath()
    {
        if (RunEnded)
            return;

        RunEnded = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSession.Instance.BankRun(RunPoints, false);
        Hud?.ShowDeathScreen(RunPoints);
    }

    public void ReturnFromDeath()
    {
        GameSession.Instance.ReturnToMenu();
    }

    public void AbandonRun()
    {
        if (RunEnded)
            return;

        RunEnded = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSession.Instance.AbandonRun(RunPoints);
    }

    void EndRun(bool victory)
    {
        if (RunEnded)
            return;

        RunEnded = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSession.Instance.CompleteRun(RunPoints, victory);
    }

    public string GetProgressLabel()
    {
        if (database == null)
            return string.Empty;
        var world = database.worlds[Mathf.Clamp(WorldIndex, 0, database.worlds.Length - 1)];
        if (CurrentRoom != null && CurrentRoom.Kind == RoomKind.Start)
            return world.displayName + "  |  Start";
        if (CurrentRoom != null && CurrentRoom.Kind == RoomKind.Shop)
            return world.displayName + "  |  Room " + RoomIndex;
        if (CurrentRoom != null && CurrentRoom.Kind == RoomKind.Vault)
            return world.displayName + "  |  Vault";
        if (CurrentRoom != null && CurrentRoom.Kind == RoomKind.Boss)
            return world.displayName + "  |  Boss";
        return world.displayName + "  |  Room " + RoomIndex;
    }

    public string GetBossLabel()
    {
        if (WorldIndex >= database.worlds.Length - 1 && CurrentRoom != null && CurrentRoom.Kind == RoomKind.Boss)
            return HiddenBoss.displayName;
        return string.Empty;
    }

    public void DebugKillAllEnemies()
    {
        CurrentRoom?.DebugForceClear();
    }
}
