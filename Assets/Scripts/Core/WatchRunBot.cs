using System.Collections.Generic;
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
    float guardUntil;
    float shopWait;
    bool startedRun;
    bool finished;

    float menuWait;
    Vector3 lastPosition;
    float stuckTimer;
    int puzzleRoom = -1;
    int lastLitSeal = -1;
    int sequenceStep;
    bool leavingSeal;
    readonly List<int> seenSequence = new List<int>();
    readonly HashSet<string> pressedButtons = new HashSet<string>();
    int obbyIndex;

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
        if (director.Hud != null)
        {
            if (director.Hud.MenuOpen)
                director.Hud.HideRunMenu();
            if (director.Hud.BagOpen)
                director.Hud.CloseBag();
        }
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
            HandlePuzzle(director);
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

        var abilities = player.GetComponent<PlayerAbilities>();
        if (abilities != null)
        {
            if (distance < 2.6f)
                abilities.TryUse(true);
            if (player.Health.CurrentHealth < player.Health.MaxHealth * 0.42f)
                abilities.TryUse(false);
        }

        bool incoming = NearbyTelegraph(4.2f);
        if (incoming)
            guardUntil = Time.time + 0.3f;
        if (incoming || Time.time < guardUntil)
        {
            player.Combat.BotGuard(true, true);
            Vector3 back = distance < 1.6f ? player.transform.position - toEnemy.normalized * 1.4f : player.transform.position;
            MoveToward(back, enemy.transform.position);
            return;
        }

        player.Combat.BotGuard(false, false);
        bool canSee = CombatQuery.HasLineOfSight(player.transform.position + Vector3.up * 1.1f, enemy.transform.position + Vector3.up * 1.2f, player.transform, enemy.transform);
        if (distance > 1.9f || !canSee)
        {
            Vector3 chase = enemy.transform.position;
            if (!canSee)
            {
                Vector3 side = Vector3.Cross(Vector3.up, toEnemy.normalized);
                chase += side * 1.8f;
            }

            MoveToward(chase, enemy.transform.position);
            return;
        }

        Vector3 strafe = player.transform.position + Vector3.Cross(Vector3.up, toEnemy.normalized) * 1.3f;
        MoveToward(strafe, enemy.transform.position);
        attackHold -= Time.deltaTime;
        if (attackHold <= 0f)
        {
            player.Combat.BotAttack();
            attackHold = 0.28f;
        }
    }

    bool NearbyTelegraph(float range)
    {
        var room = RunDirector.Instance != null ? RunDirector.Instance.CurrentRoom : null;
        if (room == null)
            return false;

        foreach (var enemy in room.AliveEnemies)
        {
            if (enemy == null || !enemy.IsTelegraphing)
                continue;
            if (Vector3.Distance(player.transform.position, enemy.transform.position) <= range)
                return true;
        }

        return false;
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

            if (item.kind == ItemKind.MaxHealthUp || item.kind == ItemKind.DamageUp || item.kind == ItemKind.RangedDamageUp || item.kind == ItemKind.SpeedUp || item.kind == ItemKind.LethalSave)
            {
                inventory.UseItem(i);
                return;
            }

            bool enemiesNearby = player.Combat != null && player.Combat.CurrentTarget != null;
            if (enemiesNearby && (item.kind == ItemKind.ThrowKnife || item.kind == ItemKind.RoomSmoke || item.kind == ItemKind.RoomBomb || item.kind == ItemKind.StunNearby))
            {
                inventory.UseItem(i);
                return;
            }

            if (item.kind == ItemKind.FireResist || item.kind == ItemKind.IceResist || item.kind == ItemKind.DamageResist)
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
            if (best != null && best.IsBoss && !enemy.IsBoss)
                continue;
            if (enemy.IsBoss && (best == null || !best.IsBoss))
            {
                best = enemy;
                bestDistance = distance;
                continue;
            }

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

    void HandlePuzzle(RunDirector director)
    {
        var room = director.CurrentRoom;
        if (puzzleRoom != room.RoomIndex)
        {
            puzzleRoom = room.RoomIndex;
            lastLitSeal = -1;
            sequenceStep = 0;
            leavingSeal = false;
            seenSequence.Clear();
            pressedButtons.Clear();
            obbyIndex = 0;
        }

        player.Combat.BotGuard(false, false);
        switch (room.PuzzleStyle)
        {
            case PuzzleStyle.Obby:
                SolveObby(room);
                break;
            case PuzzleStyle.Sequence:
                SolveSequence(room);
                break;
            case PuzzleStyle.Push:
                SolvePush(room);
                break;
            default:
                SolveButtons(room);
                break;
        }

        WriteStatus(Progress(director) + " solving " + room.PuzzleStyle + " puzzle hp=" + Mathf.CeilToInt(player.Health.CurrentHealth));
    }

    void SolveButtons(RoomController room)
    {
        string[] names = { "PuzzleButtonA", "PuzzleButtonB", "PuzzleButtonC", "PuzzleButtonD" };
        foreach (string name in names)
        {
            Transform button = FindNamed(room, name);
            if (button == null)
                continue;
            float distance = Vector3.Distance(Flat(player.transform.position), Flat(button.position));
            if (distance <= 1.05f)
                pressedButtons.Add(name);
            if (pressedButtons.Contains(name) || IsGold(button))
                continue;
            MoveToward(button.position, button.position);
            return;
        }

        player.BotWorldMove = Vector3.zero;
    }

    static Transform FindNamed(RoomController room, string name)
    {
        if (room == null)
            return null;

        Transform direct = room.transform.Find(name);
        if (direct != null)
            return direct;

        foreach (var child in room.GetComponentsInChildren<Transform>())
        {
            if (child != null && child.name == name)
                return child;
        }

        return null;
    }

    void SolveSequence(RoomController room)
    {
        var puzzle = room.GetComponentInChildren<PuzzleController>();
        string[] names = { "SequenceSealA", "SequenceSealB", "SequenceSealC", "SequenceSealD" };
        if (puzzle != null && puzzle.ShowingSequence)
        {
            player.BotWorldMove = Vector3.zero;
            for (int i = 0; i < names.Length; i++)
            {
                Transform seal = FindNamed(room, names[i]);
                if (seal == null || !IsWhite(seal) || lastLitSeal == i)
                    continue;
                seenSequence.Add(i);
                lastLitSeal = i;
            }

            if (seenSequence.Count > 0)
            {
                bool anyLit = false;
                for (int i = 0; i < names.Length; i++)
                {
                    Transform seal = FindNamed(room, names[i]);
                    if (seal != null && IsWhite(seal))
                        anyLit = true;
                }

                if (!anyLit)
                    lastLitSeal = -1;
            }

            return;
        }

        lastLitSeal = -1;
        if (seenSequence.Count < 4)
        {
            player.BotWorldMove = Vector3.zero;
            return;
        }

        if (sequenceStep >= seenSequence.Count)
        {
            player.BotWorldMove = Vector3.zero;
            return;
        }

        Transform target = FindNamed(room, names[seenSequence[sequenceStep]]);
        if (target == null)
            return;

        float distance = Vector3.Distance(Flat(player.transform.position), Flat(target.position));
        if (leavingSeal)
        {
            Vector3 away = room.Origin;
            MoveToward(away, away);
            if (distance > 1.6f)
            {
                leavingSeal = false;
                sequenceStep++;
            }
            return;
        }

        if (distance <= 1.05f)
        {
            leavingSeal = true;
            player.BotWorldMove = Vector3.zero;
            return;
        }

        MoveToward(target.position, target.position);
    }

    void SolvePush(RoomController room)
    {
        Transform crate = FindNamed(room, "PushCrate");
        Transform goal = FindNamed(room, "PushGoal");
        if (crate == null || goal == null)
            return;

        player.Combat.BotGuard(true, false);

        Vector3 cratePos = crate.position;
        Vector3 goalPos = goal.position;
        Vector3 toGoal = Flat(goalPos - cratePos);
        Vector3 stand = cratePos - toGoal.normalized * 1.35f;
        stand.y = player.transform.position.y;

        Vector3 playerPos = player.transform.position;
        Vector3 fromCrate = Flat(playerPos - cratePos);
        bool behind = toGoal.sqrMagnitude > 0.01f && Vector3.Dot(fromCrate.normalized, -toGoal.normalized) > 0.35f
            && fromCrate.magnitude <= 1.7f;
        if (!behind)
        {
            MoveToward(stand, cratePos);
            return;
        }

        MoveToward(cratePos + toGoal.normalized * 0.4f, goalPos);
    }

    void SolveObby(RoomController room)
    {
        string[] pads = { "ObbyStart", "ObbyA", "ObbyB", "ObbyC", "ObbyD", "ObbyE", "ObbyGoal" };
        if (obbyIndex >= pads.Length)
            obbyIndex = pads.Length - 1;

        Transform pad = FindNamed(room, pads[obbyIndex]);
        if (pad == null)
            return;

        Vector3 target = pad.position;
        float distance = Vector3.Distance(Flat(player.transform.position), Flat(target));
        if (distance <= 0.85f && player.transform.position.y >= target.y - 0.2f && obbyIndex < pads.Length - 1)
        {
            obbyIndex++;
            pad = FindNamed(room, pads[obbyIndex]);
            if (pad != null)
                target = pad.position;
        }

        MoveToward(target, target);
        if (player.IsGrounded && (target.y > player.transform.position.y + 0.18f || distance > 1.3f))
            player.BotJump = true;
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

    static bool IsGold(Transform target)
    {
        Color color = ReadColor(target);
        return color.r > 0.85f && color.g > 0.7f && color.b < 0.45f;
    }

    static bool IsWhite(Transform target)
    {
        Color color = ReadColor(target);
        return color.r > 0.92f && color.g > 0.92f && color.b > 0.92f;
    }

    static Color ReadColor(Transform target)
    {
        var renderer = target != null ? target.GetComponent<Renderer>() : null;
        if (renderer == null || renderer.material == null)
            return Color.black;
        if (renderer.material.HasProperty("_BaseColor"))
            return renderer.material.GetColor("_BaseColor");
        return renderer.material.color;
    }

    static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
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
        if (enemy != null && director.CurrentRoom != null && !HazardAt(director.CurrentRoom, enemy.transform.position))
            rescue = enemy.transform.position + (player.transform.position - enemy.transform.position).normalized * 1.6f;
        else if (director.CurrentRoom.Cleared)
            rescue = director.CurrentRoom.Origin + new Vector3(0f, 0.1f, RoomFactory.RoomLength * 0.5f + 3.2f);
        else
            rescue = director.CurrentRoom.Origin + new Vector3(0f, 0.1f, 0f);
        if (director.CurrentRoom != null && HazardAt(director.CurrentRoom, rescue))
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
        Vector3 dest = AvoidHazards(destination);
        Vector3 delta = dest - player.transform.position;
        delta.y = 0f;
        player.BotWorldMove = delta.sqrMagnitude > 0.04f ? delta.normalized : Vector3.zero;
        Vector3 look = lookAt - player.transform.position;
        look.y = 0f;
        player.BotLook = look;
    }

    Vector3 AvoidHazards(Vector3 destination)
    {
        var room = RunDirector.Instance != null ? RunDirector.Instance.CurrentRoom : null;
        if (room == null || room.PuzzleStyle == PuzzleStyle.Obby)
            return destination;

        Vector3 from = player.transform.position;
        bool destPad = NearPuzzlePad(room, destination);
        if (HazardAt(room, destination) && destPad)
            return destination;
        if (HazardAt(room, destination) && !destPad)
            destination = NearestDryNear(room, destination);
        if (HazardAt(room, from) && !NearPuzzlePad(room, from))
        {
            Vector3 escape = FindDryWaypoint(room, from, destination);
            escape.y = destination.y;
            return escape;
        }

        if (!HazardAt(room, from) && !HazardBetween(room, from, destination))
            return destination;

        Vector3 waypoint = FindDryWaypoint(room, from, destination);
        waypoint.y = destination.y;
        return waypoint;
    }

    bool NearPuzzlePad(RoomController room, Vector3 position)
    {
        foreach (Transform child in room.transform)
        {
            if (child == null)
                continue;
            if (!child.name.StartsWith("PuzzleButton") && !child.name.StartsWith("SequenceSeal") && !child.name.StartsWith("Obby") && child.name != "StartButton" && child.name != "PushGoal" && child.name != "PushCrate")
                continue;
            float radius = child.name == "PushCrate" ? 2.3f : 1.35f;
            if (Vector3.Distance(Flat(position), Flat(child.position)) <= radius)
                return true;
        }

        return false;
    }

    Vector3 NearestDryNear(RoomController room, Vector3 destination)
    {
        Vector3 best = room.Origin;
        float bestDistance = float.MaxValue;
        for (int x = -14; x <= 14; x += 2)
        {
            for (int z = -16; z <= 16; z += 2)
            {
                Vector3 point = room.Origin + new Vector3(x, 0f, z);
                if (HazardAt(room, point))
                    continue;
                float distance = Vector3.Distance(Flat(point), Flat(destination));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = point;
                }
            }
        }

        return best;
    }

    Vector3 FindDryWaypoint(RoomController room, Vector3 from, Vector3 destination)
    {
        Vector3 best = room.Origin;
        float bestScore = float.MaxValue;
        bool found = false;
        bool fromWet = HazardAt(room, from);

        for (int x = -14; x <= 14; x += 2)
        {
            for (int z = -16; z <= 16; z += 2)
            {
                Vector3 point = room.Origin + new Vector3(x, 0f, z);
                if (HazardAt(room, point))
                    continue;
                if (!fromWet && HazardBetween(room, from, point))
                    continue;
                if (HazardBetween(room, point, destination) && !HazardAt(room, destination))
                    continue;

                float score = Vector3.Distance(Flat(from), Flat(point)) + Vector3.Distance(Flat(point), Flat(destination));
                if (fromWet)
                    score = Vector3.Distance(Flat(from), Flat(point));
                if (score < bestScore)
                {
                    bestScore = score;
                    best = point;
                    found = true;
                }
            }
        }

        if (found)
            return best;

        bestScore = float.MaxValue;
        for (int x = -14; x <= 14; x += 2)
        {
            for (int z = -16; z <= 16; z += 2)
            {
                Vector3 point = room.Origin + new Vector3(x, 0f, z);
                if (HazardAt(room, point))
                    continue;
                if (!fromWet && HazardBetween(room, from, point))
                    continue;

                float score = Vector3.Distance(Flat(point), Flat(destination));
                if (score < bestScore)
                {
                    bestScore = score;
                    best = point;
                    found = true;
                }
            }
        }

        if (found)
            return best;

        Vector3 fallback = room.Origin;
        if (HazardBetween(room, from, fallback) && !fromWet)
            return from;
        fallback.y = destination.y;
        return fallback;
    }

    bool HazardBetween(RoomController room, Vector3 from, Vector3 to)
    {
        for (int i = 1; i <= 8; i++)
        {
            Vector3 point = Vector3.Lerp(from, to, i / 8f);
            if (HazardAt(room, point))
                return true;
        }

        return false;
    }

    bool HazardAt(RoomController room, Vector3 position)
    {
        foreach (Transform child in room.transform)
        {
            if (child == null || (!child.name.StartsWith("HazardWater") && !child.name.StartsWith("HazardLava")))
                continue;

            Vector3 local = position - child.position;
            Vector3 half = child.localScale * 0.5f;
            if (Mathf.Abs(local.x) <= half.x + 0.7f && Mathf.Abs(local.z) <= half.z + 0.7f)
                return true;
        }

        return false;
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
