using UnityEngine;

public static class RoomFactory
{
    public const float RoomWidth = 32f;
    public const float RoomLength = 36f;
    public const float RoomSize = RoomLength;
    public const float DoorWidth = 3.4f;
    public static readonly Color ShopFloor = new Color(0.28f, 0.2f, 0.12f);
    public static readonly Color ShopWall = new Color(0.42f, 0.3f, 0.16f);
    public static readonly Color ShopAccent = new Color(0.86f, 0.68f, 0.28f);
    public static readonly Color WaterColor = new Color(0.16f, 0.38f, 0.62f);
    public static readonly Color LavaColor = new Color(0.86f, 0.28f, 0.08f);

    public static RoomController Build(WorldDefinition world, int layoutIndex, RoomKind kind, Transform parent, Vector3 origin, bool southOpening)
    {
        return Build(world, layoutIndex, kind, PuzzleStyle.Buttons, parent, origin, southOpening, null);
    }

    public static RoomController Build(WorldDefinition world, int layoutIndex, RoomKind kind, PuzzleStyle puzzleStyle, Transform parent, Vector3 origin, bool southOpening)
    {
        return Build(world, layoutIndex, kind, puzzleStyle, parent, origin, southOpening, null);
    }

    public static RoomController Build(WorldDefinition world, int layoutIndex, RoomKind kind, PuzzleStyle puzzleStyle, Transform parent, Vector3 origin, bool southOpening, string bossId)
    {
        var root = new GameObject(kind + "Room");
        root.transform.SetParent(parent, false);
        root.transform.position = origin;

        bool shopLook = kind == RoomKind.Shop;
        Color floor = shopLook ? ShopFloor : world.floorColor;
        Color wall = shopLook ? ShopWall : world.wallColor;
        bool obbyPit = kind == RoomKind.Puzzle && puzzleStyle == PuzzleStyle.Obby;

        if (obbyPit)
            BuildObbyFloor(root.transform, floor, world);
        else
            CreateBox(root.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(RoomWidth, 0.5f, RoomLength), floor);

        CreateSplitWall(root.transform, "WallNorth", RoomLength * 0.5f, wall, true);
        CreateSplitWall(root.transform, "WallSouth", -RoomLength * 0.5f, wall, southOpening);
        CreateBox(root.transform, "WallEast", new Vector3(RoomWidth * 0.5f, 2f, 0f), new Vector3(0.6f, 4f, RoomLength), wall);
        CreateBox(root.transform, "WallWest", new Vector3(-RoomWidth * 0.5f, 2f, 0f), new Vector3(0.6f, 4f, RoomLength), wall);

        var dropWall = CreateBox(root.transform, "DropWall", new Vector3(0f, 1.6f, RoomLength * 0.5f), new Vector3(DoorWidth, 3.2f, 0.55f), Color.Lerp(wall, ShopAccent, shopLook ? 0.45f : 0.2f));

        if (kind == RoomKind.Start)
        {
            CreateStartFixtures(root.transform);
        }
        else if (kind == RoomKind.Shop)
        {
            BuildShopLayout(root.transform);
        }
        else if (kind == RoomKind.Puzzle)
        {
            BuildPuzzle(root.transform, puzzleStyle, world);
        }
        else if (kind == RoomKind.Boss)
        {
            BuildBossArena(root.transform, world, bossId);
        }
        else if (kind != RoomKind.Vault && kind != RoomKind.Empty && kind != RoomKind.Treasure)
        {
            BuildLayout(root.transform, layoutIndex, world);
        }

        if (!obbyPit)
            BuildRoomHazards(root.transform, kind, world);

        var spawn = new GameObject("PlayerSpawn").transform;
        spawn.SetParent(root.transform, false);
        spawn.localPosition = new Vector3(0f, 0.1f, -RoomLength * 0.5f + 3f);

        var exit = new GameObject("ExitPoint").transform;
        exit.SetParent(root.transform, false);
        exit.localPosition = new Vector3(0f, 0.1f, RoomLength * 0.5f - 1.4f);

        var controller = root.AddComponent<RoomController>();
        controller.Configure(kind, spawn, exit, dropWall, origin);
        controller.PuzzleStyle = puzzleStyle;
        controller.BossId = bossId;
        BindHazards(root.transform, controller);
        return controller;
    }

    static void CreateSplitWall(Transform parent, string name, float z, Color color, bool opening)
    {
        if (!opening)
        {
            CreateBox(parent, name, new Vector3(0f, 2f, z), new Vector3(RoomWidth, 4f, 0.6f), color);
            return;
        }

        float side = (RoomWidth - DoorWidth) * 0.5f;
        float offset = DoorWidth * 0.5f + side * 0.5f;
        CreateBox(parent, name + "Left", new Vector3(-offset, 2f, z), new Vector3(side, 4f, 0.6f), color);
        CreateBox(parent, name + "Right", new Vector3(offset, 2f, z), new Vector3(side, 4f, 0.6f), color);
    }

    static void CreateStartFixtures(Transform parent)
    {
        var button = CreateBox(parent, "StartButton", new Vector3(0f, 0.08f, -4.5f), new Vector3(2.2f, 0.16f, 2.2f), Color.Lerp(ShopWall, Color.yellow, 0.55f));
        var collider = button.GetComponent<Collider>();
        if (collider != null)
            collider.isTrigger = true;
    }

    static void BuildShopLayout(Transform parent)
    {
        CreateBox(parent, "ShopCounter", new Vector3(0f, 0.7f, 3.2f), new Vector3(8.5f, 1.4f, 1.6f), ShopAccent);
        CreateBox(parent, "ShelfLeft", new Vector3(-10.5f, 1.4f, 1f), new Vector3(1.2f, 2.8f, 6f), ShopWall);
        CreateBox(parent, "ShelfRight", new Vector3(10.5f, 1.4f, 1f), new Vector3(1.2f, 2.8f, 6f), ShopWall);
        CreateBox(parent, "ShopPillarA", new Vector3(-6.5f, 1.6f, -7.5f), new Vector3(1.1f, 3.2f, 1.1f), ShopAccent);
        CreateBox(parent, "ShopPillarB", new Vector3(6.5f, 1.6f, -7.5f), new Vector3(1.1f, 3.2f, 1.1f), ShopAccent);
        CreateBox(parent, "ShopRug", new Vector3(0f, 0.03f, -1.5f), new Vector3(7f, 0.06f, 7f), new Color(0.45f, 0.12f, 0.1f));
    }

    static void BuildObbyFloor(Transform parent, Color floor, WorldDefinition world)
    {
        CreateBox(parent, "FloorSouth", new Vector3(0f, -0.25f, -14.4f), new Vector3(RoomWidth, 0.5f, 7.2f), floor);
        CreateBox(parent, "FloorNorth", new Vector3(0f, -0.25f, 15.1f), new Vector3(RoomWidth, 0.5f, 5.8f), floor);
        Color pit = world.hazard == HazardKind.Lava ? Color.Lerp(floor, LavaColor, 0.55f)
            : world.hazard == HazardKind.Water ? Color.Lerp(floor, WaterColor, 0.55f)
            : Color.Lerp(floor, Color.black, 0.28f);
        CreateBox(parent, "ObbyPit", new Vector3(0f, -0.55f, 0.4f), new Vector3(RoomWidth - 1.2f, 0.4f, 23.2f), pit);
        if (world.hazard != HazardKind.None)
            CreateHazard(parent, world.hazard == HazardKind.Lava ? "HazardLava" : "HazardWater", new Vector3(0f, 0.02f, 0.4f), new Vector3(RoomWidth - 1.4f, 0.12f, 22.8f), world.hazard);
    }

    static void BuildPuzzle(Transform parent, PuzzleStyle style, WorldDefinition world)
    {
        if (style == PuzzleStyle.Obby)
        {
            CreateBox(parent, "ObbyStart", new Vector3(0f, 0.42f, -10.4f), new Vector3(2.6f, 0.55f, 2.4f), world.wallColor);
            CreateBox(parent, "ObbyA", new Vector3(-3.8f, 0.92f, -6.8f), new Vector3(1.9f, 0.42f, 1.9f), world.wallColor);
            CreateBox(parent, "ObbyB", new Vector3(-0.6f, 1.22f, -3.4f), new Vector3(1.8f, 0.42f, 1.8f), world.wallColor);
            CreateBox(parent, "ObbyC", new Vector3(3.2f, 1.48f, -0.2f), new Vector3(1.75f, 0.42f, 1.75f), world.wallColor);
            CreateBox(parent, "ObbyD", new Vector3(0.4f, 1.72f, 3.2f), new Vector3(1.65f, 0.42f, 1.65f), world.wallColor);
            CreateBox(parent, "ObbyE", new Vector3(4.2f, 1.96f, 6.4f), new Vector3(1.65f, 0.42f, 1.65f), world.wallColor);
            CreateBox(parent, "ObbyGoal", new Vector3(0.4f, 2.18f, 9.8f), new Vector3(2.5f, 0.46f, 2.5f), Color.Lerp(world.wallColor, Color.yellow, 0.4f));
            return;
        }

        if (style == PuzzleStyle.Sequence)
        {
            CreateSequenceSeal(parent, "SequenceSealA", new Vector3(-8.4f, 0.08f, -6.2f), new Color(0.78f, 0.22f, 0.2f));
            CreateSequenceSeal(parent, "SequenceSealB", new Vector3(8.6f, 0.08f, -5.4f), new Color(0.22f, 0.42f, 0.82f));
            CreateSequenceSeal(parent, "SequenceSealC", new Vector3(-7.2f, 0.08f, 7.4f), new Color(0.24f, 0.68f, 0.32f));
            CreateSequenceSeal(parent, "SequenceSealD", new Vector3(7.8f, 0.08f, 8.1f), new Color(0.86f, 0.74f, 0.22f));
            return;
        }

        if (style == PuzzleStyle.Push)
        {
            CreateBox(parent, "PushCrate", new Vector3(-6.4f, 0.7f, -5.2f), new Vector3(1.5f, 1.4f, 1.5f), Color.Lerp(world.wallColor, ShopAccent, 0.35f));
            var pad = CreateBox(parent, "PushGoal", new Vector3(7.6f, 0.08f, 8.4f), new Vector3(2.4f, 0.12f, 2.4f), Color.Lerp(world.wallColor, Color.yellow, 0.45f));
            var padCollider = pad.GetComponent<Collider>();
            if (padCollider != null)
                padCollider.isTrigger = true;
            CreateBox(parent, "PushWallA", new Vector3(-1.2f, 1.2f, 0.4f), new Vector3(9.5f, 2.4f, 1f), world.wallColor);
            CreateBox(parent, "PushWallB", new Vector3(3.4f, 1.2f, 4.6f), new Vector3(1f, 2.4f, 7.4f), world.wallColor);
            return;
        }

        CreateHiddenButton(parent, "PuzzleButtonA", new Vector3(-12.2f, 0.08f, -10.6f), world);
        CreateHiddenButton(parent, "PuzzleButtonB", new Vector3(12.4f, 0.08f, -1.4f), world);
        CreateHiddenButton(parent, "PuzzleButtonC", new Vector3(-3.4f, 0.08f, 12.2f), world);
        CreateHiddenButton(parent, "PuzzleButtonD", new Vector3(10.6f, 0.08f, 11.4f), world);
        CreateBox(parent, "PuzzleCoverA", new Vector3(-9.6f, 1.1f, -8.2f), new Vector3(2.2f, 2.2f, 2.2f), world.wallColor);
        CreateBox(parent, "PuzzleCoverB", new Vector3(9.8f, 1.1f, 1.6f), new Vector3(2.2f, 2.2f, 2.2f), world.wallColor);
        CreateBox(parent, "PuzzleCoverC", new Vector3(8.4f, 1.1f, 9.2f), new Vector3(2.2f, 2.2f, 2.2f), world.wallColor);
    }

    static void CreateHiddenButton(Transform parent, string name, Vector3 position, WorldDefinition world)
    {
        position.y = 0.14f;
        CreateBox(parent, name, position, new Vector3(1.3f, 0.28f, 1.3f), Color.Lerp(world.floorColor, world.wallColor, 0.35f));
    }

    static void CreateSequenceSeal(Transform parent, string name, Vector3 position, Color color)
    {
        position.y = 0.14f;
        CreateBox(parent, name, position, new Vector3(1.8f, 0.28f, 1.8f), color);
    }

    static void BuildBossArena(Transform parent, WorldDefinition world, string bossId)
    {
        Color floor = world != null ? world.floorColor : Color.gray;
        Color wall = world != null ? world.wallColor : Color.gray;
        Color accent = Color.Lerp(floor, Color.black, 0.28f);
        CreateBox(parent, "BossArena", new Vector3(0f, 0.04f, 3.2f), new Vector3(12f, 0.08f, 12f), accent);
        CreateBox(parent, "BossPillarNE", new Vector3(12.2f, 1.7f, 13.2f), new Vector3(1.5f, 3.4f, 1.5f), wall);
        CreateBox(parent, "BossPillarNW", new Vector3(-12.2f, 1.7f, 13.2f), new Vector3(1.5f, 3.4f, 1.5f), wall);
        CreateBox(parent, "BossPillarSE", new Vector3(12.2f, 1.7f, -12.4f), new Vector3(1.5f, 3.4f, 1.5f), wall);
        CreateBox(parent, "BossPillarSW", new Vector3(-12.2f, 1.7f, -12.4f), new Vector3(1.5f, 3.4f, 1.5f), wall);

        if (string.IsNullOrEmpty(bossId))
            return;

        var marker = new GameObject("BossArena_" + bossId);
        marker.transform.SetParent(parent, false);
    }

    static void BuildLayout(Transform parent, int layoutIndex, WorldDefinition world)
    {
        int layout = Mathf.Abs(layoutIndex) % Mathf.Max(1, world.layoutCount);
        switch (layout)
        {
            case 1:
                CreateBox(parent, "PillarA", new Vector3(-6.5f, 1.5f, 0f), new Vector3(1.4f, 3f, 1.4f), world.wallColor);
                CreateBox(parent, "PillarB", new Vector3(6.5f, 1.5f, 0f), new Vector3(1.4f, 3f, 1.4f), world.wallColor);
                break;
            case 2:
                CreateBox(parent, "CenterBlock", new Vector3(0f, 1f, 1f), new Vector3(4.4f, 2f, 4.4f), world.wallColor);
                break;
            case 3:
                CreateBox(parent, "LWallA", new Vector3(-5f, 1.25f, 4f), new Vector3(10f, 2.5f, 1f), world.wallColor);
                CreateBox(parent, "LWallB", new Vector3(-9.5f, 1.25f, -1f), new Vector3(1f, 2.5f, 10f), world.wallColor);
                break;
        }
    }

    static void BuildRoomHazards(Transform parent, RoomKind kind, WorldDefinition world)
    {
        if (world == null || world.hazard == HazardKind.None)
            return;
        if (kind == RoomKind.Start || kind == RoomKind.Shop || kind == RoomKind.Vault || kind == RoomKind.Boss)
            return;

        string prefix = world.hazard == HazardKind.Lava ? "HazardLava" : "HazardWater";
        CreateHazard(parent, prefix + "A", new Vector3(-9.2f, 0.03f, -5.4f), new Vector3(5.6f, 0.1f, 4.8f), world.hazard);
        CreateHazard(parent, prefix + "B", new Vector3(8.8f, 0.03f, 1.6f), new Vector3(5.2f, 0.1f, 5.4f), world.hazard);
        CreateHazard(parent, prefix + "C", new Vector3(-5.4f, 0.03f, 9.4f), new Vector3(4.8f, 0.1f, 4.4f), world.hazard);
    }

    static void CreateHazard(Transform parent, string name, Vector3 position, Vector3 scale, HazardKind kind)
    {
        Color color = kind == HazardKind.Lava ? LavaColor : WaterColor;
        var hazard = CreateBox(parent, name, position, scale, color);
        var collider = hazard.GetComponent<Collider>();
        if (collider != null)
            collider.isTrigger = true;
        hazard.AddComponent<HazardVolume>();
    }

    static void BindHazards(Transform root, RoomController room)
    {
        foreach (var volume in root.GetComponentsInChildren<HazardVolume>())
        {
            Vector3 size = volume.transform.localScale;
            volume.Configure(volume.name.Contains("Lava") ? HazardKind.Lava : HazardKind.Water, room, size);
        }
    }

    public static void SealSouthEntrance(RoomController room)
    {
        if (room == null)
            return;

        Transform left = room.transform.Find("WallSouthLeft");
        Transform right = room.transform.Find("WallSouthRight");
        if (left == null && right == null)
            return;

        Color wall = ShopWall;
        Transform east = room.transform.Find("WallEast");
        if (east != null)
        {
            var renderer = east.GetComponent<Renderer>();
            if (renderer != null)
                wall = renderer.material.color;
        }

        if (left != null)
            Object.DestroyImmediate(left.gameObject);
        if (right != null)
            Object.DestroyImmediate(right.gameObject);

        CreateBox(room.transform, "WallSouth", new Vector3(0f, 2f, -RoomLength * 0.5f), new Vector3(RoomWidth, 4f, 0.6f), wall);
    }

    public static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        PlaceholderFactory.ApplyColor(box, color);
        return box;
    }
}
