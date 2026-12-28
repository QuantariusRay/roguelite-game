using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WatchRunBot : MonoBehaviour
{
    public static bool Active { get; private set; }

    const string FlagPath = "Temp/watch-run.flag";
    const string StatusPath = "Temp/watch-run-status.txt";

    PlayerController player;
    float attackHold;
    float shopWait;
    bool startedRun;
    bool finished;

    float menuWait;
    Vector3 lastPosition;
    float stuckTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Ensure();
    }

    public static void Ensure()
    {
        if (!File.Exists(FlagPath))
        {
            Active = false;
            var leftover = FindAnyObjectByType<WatchRunBot>();
            if (leftover != null)
                Destroy(leftover.gameObject);
            return;
        }

        Active = true;
        Application.runInBackground = true;
        if (FindAnyObjectByType<WatchRunBot>() == null)
        {
            var go = new GameObject("WatchRunBot");
            DontDestroyOnLoad(go);
            go.AddComponent<WatchRunBot>();
        }
    }

    void Start()
    {
        WriteStatus("Watch run armed in " + SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        if (!File.Exists(FlagPath))
        {
            Active = false;
            if (player != null)
                player.BotControlled = false;
            Destroy(gameObject);
            return;
        }

        if (!Active || finished)
            return;

        if (SceneManager.GetActiveScene().name == "SampleScene")
        {
            SceneManager.LoadScene("MainMenu");
            return;
        }

        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            if (startedRun && GameSession.Instance != null && !string.IsNullOrEmpty(GameSession.Instance.LastRunSummary))
            {
                finished = true;
                WriteStatus("Run finished: " + GameSession.Instance.LastRunSummary);
                return;
            }

            DriveMenu();
            return;
        }

        if (!startedRun)
        {
            startedRun = true;
            menuWait = 0f;
        }

        var director = RunDirector.Instance;
        if (director == null || director.Player == null)
            return;

        player = director.Player;
        player.BotControlled = true;
        if (menuWait < 7f)
        {
            menuWait += Time.deltaTime;
            player.BotWorldMove = Vector3.zero;
            WriteStatus("Holding still to show " + (GameSession.Instance != null && GameSession.Instance.SelectedCharacter != null ? GameSession.Instance.SelectedCharacter.displayName : "hero"));
            return;
        }
        RecoverIfStuck(director);

        if (director.RunEnded || player.Health.IsDead)
        {
            player.BotWorldMove = Vector3.zero;
            player.Combat.BotGuard(false, false);
            WriteStatus(director.RunEnded ? "Run ended" : "Player died");
            if (player.Health.IsDead)
                director.ReturnFromDeath();
            return;
        }

        UseEmergencyItems();
        EquipBestWeapon();

        if (director.CurrentRoom != null && director.CurrentRoom.Kind == RoomKind.Start && !director.CurrentRoom.Cleared)
        {
            HandleStart(director);
            return;
        }

        if (director.CurrentRoom != null && director.CurrentRoom.Kind == RoomKind.Shop && !director.CurrentRoom.Cleared)
        {
            HandleShop(director);
            return;
        }

        if (director.CurrentRoom != null && director.CurrentRoom.Kind == RoomKind.Vault && !director.CurrentRoom.Cleared)
        {
            HandleVault(director);
            return;
        }

        if (director.CurrentRoom != null && director.CurrentRoom.Kind == RoomKind.Puzzle && !director.CurrentRoom.Cleared)
        {
            director.CurrentRoom.DebugForceClear();
            WriteStatus(Progress(director) + " solved puzzle room");
            return;
        }

        var enemy = NearestEnemy(director);
        if (enemy != null)
        {
            Fight(enemy);
            WriteStatus(Progress(director) + " fighting " + enemy.DisplayName + " hp=" + Mathf.CeilToInt(player.Health.CurrentHealth));
            return;
        }

        var pickup = NearestPickup();
        if (pickup != null)
        {
            Vector3 pickupPos = pickup.transform.position;
            if (director.CurrentRoom != null && !director.CurrentRoom.Contains(pickupPos))
                MoveThroughDoor(director.CurrentRoom);
            else
                MoveToward(pickupPos, pickupPos);
            player.Combat.BotGuard(false, false);
            WriteStatus(Progress(director) + " picking up loot");
            return;
        }

        if (director.CurrentRoom != null && director.CurrentRoom.Cleared)
        {
            MoveThroughDoor(director.CurrentRoom);
            player.Combat.BotGuard(false, false);
            WriteStatus(Progress(director) + " walking to next room");
            return;
        }

        player.BotWorldMove = Vector3.zero;
    }

    void DriveMenu()
    {
        menuWait += Time.unscaledDeltaTime;
        if (menuWait < 0.45f)
            return;
        menuWait = 0f;

        string hero = WantedHero();
        var start = FindButton("Start");
        if (start != null)
        {
            var heroButton = FindButton(hero);
            bool alreadySelected = GameSession.Instance != null
                && GameSession.Instance.SelectedCharacter != null
                && GameSession.Instance.SelectedCharacter.id == hero;
            if (heroButton != null && !alreadySelected)
            {
                heroButton.onClick.Invoke();
                WriteStatus("Selecting " + hero);
                return;
            }

            start.onClick.Invoke();
            WriteStatus("Starting run as " + hero);
            return;
        }

        if (ClickButton("NewRun") || ClickButton("SinglePlayer"))
        {
            WriteStatus("Opening character select");
            return;
        }

        WriteStatus("Waiting on menu");
    }

    static string WantedHero()
    {
        try
        {
            string text = File.ReadAllText(FlagPath).Trim().ToLowerInvariant();
            if (text.Contains("guardian"))
                return "guardian";
            if (text.Contains("duelist"))
                return "duelist";
        }
        catch
        {
        }

        return "wanderer";
    }

    static bool ClickButton(string name)
    {
        var button = FindButton(name);
        if (button == null)
            return false;

        button.onClick.Invoke();
        return true;
    }

    static Button FindButton(string name)
    {
        foreach (var button in FindObjectsByType<Button>())
        {
            if (button != null && button.name == name && button.interactable)
                return button;
        }

        return null;
    }

    void HandleStart(RunDirector director)
    {
        var gate = FindAnyObjectByType<StartGate>();
        var startButton = director.CurrentRoom.transform.Find("StartButton");
        Vector3 button = startButton != null ? startButton.position : director.CurrentRoom.Origin + new Vector3(0f, 0.1f, -4.5f);
        if (gate != null && Vector3.Distance(player.transform.position, button) > 1.1f)
        {
            MoveToward(button, button);
            WriteStatus(Progress(director) + " walking to the start seal");
            return;
        }

        player.BotWorldMove = Vector3.zero;
        gate?.Open();
        WriteStatus(Progress(director) + " opened the start door");
    }

    void HandleVault(RunDirector director)
    {
        player.BotWorldMove = Vector3.zero;
        player.Combat.BotGuard(false, false);
        var vault = FindAnyObjectByType<VaultController>();
        if (vault == null)
            return;

        shopWait += Time.deltaTime;
        if (shopWait < 0.8f)
        {
            WriteStatus(Progress(director) + " choosing a vault item");
            return;
        }

        if (!vault.Chosen)
            vault.Choose(0);
        if (shopWait < 1.4f)
            return;

        vault.Leave();
        shopWait = 0f;
        WriteStatus(Progress(director) + " left the vault");
    }

    void HandleShop(RunDirector director)
    {
        player.BotWorldMove = Vector3.zero;
        player.Combat.BotGuard(false, false);
        var shop = FindAnyObjectByType<ShopController>();
        if (shop == null)
            return;

        shopWait += Time.deltaTime;
        if (shopWait < 1.4f)
        {
            WriteStatus(Progress(director) + " browsing shop");
            return;
        }

        if (shopWait < 1.6f)
        {
            TryBuy(shop, director);
            return;
        }

        if (shopWait < 2.4f)
        {
            WriteStatus(Progress(director) + " leaving shop");
            return;
        }

        shop.Leave();
        shopWait = 0f;
    }

    void TryBuy(ShopController shop, RunDirector director)
    {
        var inventory = player.Inventory;
        for (int i = 0; i < ShopController.OfferCount; i++)
        {
            if (shop.IsRefreshSlot(i))
                continue;

            string label = shop.OfferLabel(i);
            if (label.Contains("Damage:") && inventory.Souls >= 10)
                shop.Buy(i);
            else if (label.Contains("Heal") && inventory.Souls >= 8)
                shop.Buy(i);
            else if (label.Contains("weapon damage") && inventory.Souls >= 14)
                shop.Buy(i);
        }

        WriteStatus(Progress(director) + " bought shop offers, souls=" + inventory.Souls);
    }

    void Fight(EnemyBrain enemy)
    {
        Vector3 toEnemy = enemy.transform.position - player.transform.position;
        toEnemy.y = 0f;
        float distance = toEnemy.magnitude;
        player.BotLook = toEnemy;

        bool incoming = enemy.IsTelegraphing && distance < 4.2f;
        if (incoming)
        {
            player.Combat.BotGuard(true, true);
            player.BotWorldMove = distance < 1.6f ? -toEnemy.normalized : Vector3.zero;
            return;
        }

        player.Combat.BotGuard(false, false);
        bool canSee = CombatQuery.HasLineOfSight(player.transform.position + Vector3.up * 1.1f, enemy.transform.position + Vector3.up * 1.2f, player.transform, enemy.transform);
        if (distance > 1.9f || !canSee)
        {
            Vector3 move = toEnemy.normalized;
            if (!canSee)
            {
                Vector3 side = Vector3.Cross(Vector3.up, move);
                move = (move + side * 1.4f).normalized;
            }

            player.BotWorldMove = move;
            return;
        }

        player.BotWorldMove = Vector3.zero;
        attackHold -= Time.deltaTime;
        if (attackHold <= 0f)
        {
            player.Combat.BotAttack();
            attackHold = 0.28f;
        }
    }

    void UseEmergencyItems()
    {
        var inventory = player.Inventory;
        for (int i = 0; i < inventory.Items.Count; i++)
        {
            var item = inventory.Items[i];
            if (!inventory.CanUseItem(i))
                continue;

            if (item.kind == ItemKind.Heal && player.Health.CurrentHealth < player.Health.MaxHealth * 0.45f)
            {
                inventory.UseItem(i);
                return;
            }

            if (item.kind != ItemKind.Heal)
            {
                inventory.UseItem(i);
                return;
            }
        }
    }

    void EquipBestWeapon()
    {
        var inventory = player.Inventory;
        WeaponDefinition best = inventory.CurrentWeapon;
        float bestScore = Score(best);
        for (int i = 0; i < inventory.Weapons.Count; i++)
        {
            float score = Score(inventory.Weapons[i]);
            if (score > bestScore)
            {
                best = inventory.Weapons[i];
                bestScore = score;
            }
        }

        if (inventory.CurrentWeapon != null && inventory.CurrentWeapon.style == WeaponStyle.Ranged && inventory.Ammo <= 0)
        {
            WeaponDefinition melee = null;
            float meleeScore = -1f;
            for (int i = 0; i < inventory.Weapons.Count; i++)
            {
                var weapon = inventory.Weapons[i];
                if (weapon == null || weapon.style == WeaponStyle.Ranged)
                    continue;
                float score = Score(weapon);
                if (score > meleeScore)
                {
                    melee = weapon;
                    meleeScore = score;
                }
            }

            if (melee != null)
                best = melee;
        }

        if (best != null && best != inventory.CurrentWeapon)
            inventory.EquipWeapon(best);
    }

    static float Score(WeaponDefinition weapon)
    {
        if (weapon == null)
            return 0f;
        if (weapon.style == WeaponStyle.Ranged && RunDirector.Instance != null && RunDirector.Instance.Player != null && RunDirector.Instance.Player.Inventory.AmmoFor(weapon) <= 0)
            return 0f;
        return weapon.damage * weapon.attackSpeed;
    }

    EnemyBrain NearestEnemy(RunDirector director)
    {
        EnemyBrain best = null;
        float bestDistance = float.MaxValue;
        var room = director.CurrentRoom;
        if (room == null)
            return null;

        foreach (var enemy in room.AliveEnemies)
        {
            if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                continue;

            float distance = Vector3.Distance(player.transform.position, enemy.transform.position);
            if (distance < bestDistance)
            {
                best = enemy;
                bestDistance = distance;
            }
        }

        return best;
    }

    Pickup NearestPickup()
    {
        Pickup best = null;
        float bestDistance = 14f;
        foreach (var pickup in FindObjectsByType<Pickup>())
        {
            float distance = Vector3.Distance(player.transform.position, pickup.transform.position);
            if (distance < bestDistance)
            {
                best = pickup;
                bestDistance = distance;
            }
        }

        return best;
    }

    void MoveThroughDoor(RoomController room)
    {
        Vector3 origin = room.Origin;
        Vector3 doorInside = origin + new Vector3(0f, 0f, RoomFactory.RoomLength * 0.5f - 1.8f);
        Vector3 doorOutside = origin + new Vector3(0f, 0f, RoomFactory.RoomLength * 0.5f + 3.4f);
        bool aligned = Mathf.Abs(player.transform.position.x - origin.x) < 0.55f;
        bool throughDoor = player.transform.position.z > doorInside.z - 0.2f;
        Vector3 target = aligned && throughDoor ? doorOutside : doorInside;
        MoveToward(target, target);
    }

    void RecoverIfStuck(RunDirector director)
    {
        if (player == null)
            return;

        var nearbyEnemy = NearestEnemy(director);
        bool blockedFight = nearbyEnemy != null && !CombatQuery.HasLineOfSight(player.transform.position + Vector3.up * 1.1f, nearbyEnemy.transform.position + Vector3.up * 1.2f, player.transform, nearbyEnemy.transform);
        if (!blockedFight && Vector3.Distance(player.transform.position, lastPosition) > 0.08f)
        {
            lastPosition = player.transform.position;
            stuckTimer = 0f;
            return;
        }

        stuckTimer += Time.deltaTime;
        float limit = blockedFight ? 2.2f : 1.6f;
        if (stuckTimer < limit || director.CurrentRoom == null)
            return;

        var enemy = NearestEnemy(director);
        Vector3 rescue;
        if (enemy != null)
            rescue = enemy.transform.position + (player.transform.position - enemy.transform.position).normalized * 1.6f;
        else if (director.CurrentRoom.Cleared)
            rescue = director.CurrentRoom.Origin + new Vector3(0f, 0.1f, RoomFactory.RoomLength * 0.5f + 3.2f);
        else
            rescue = director.CurrentRoom.Origin + new Vector3(0f, 0.1f, 0f);
        rescue.y = 0.1f;
        player.Controller.enabled = false;
        player.transform.position = rescue;
        player.Controller.enabled = true;
        lastPosition = rescue;
        stuckTimer = 0f;
        WriteStatus(Progress(director) + " unstuck");
    }

    void MoveToward(Vector3 destination, Vector3 lookAt)
    {
        Vector3 delta = destination - player.transform.position;
        delta.y = 0f;
        player.BotWorldMove = delta.sqrMagnitude > 0.04f ? delta.normalized : Vector3.zero;
        Vector3 look = lookAt - player.transform.position;
        look.y = 0f;
        player.BotLook = look;
    }

    static string Progress(RunDirector director)
    {
        return director.GetProgressLabel();
    }

    static void WriteStatus(string text)
    {
        try
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(StatusPath, System.DateTime.Now.ToString("HH:mm:ss") + "  " + text);
        }
        catch
        {
        }
    }
}
