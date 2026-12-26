using UnityEngine;

public static class RoomFactory
{
    public const float RoomSize = 28f;
    public const float DoorWidth = 3.4f;
    public static readonly Color ShopFloor = new Color(0.28f, 0.2f, 0.12f);
    public static readonly Color ShopWall = new Color(0.42f, 0.3f, 0.16f);
    public static readonly Color ShopAccent = new Color(0.86f, 0.68f, 0.28f);

    public static RoomController Build(WorldDefinition world, int layoutIndex, RoomKind kind, Transform parent, Vector3 origin, bool southOpening)
    {
        return Build(world, layoutIndex, kind, PuzzleStyle.Buttons, parent, origin, southOpening);
    }

    public static RoomController Build(WorldDefinition world, int layoutIndex, RoomKind kind, PuzzleStyle puzzleStyle, Transform parent, Vector3 origin, bool southOpening)
    {
        var root = new GameObject(kind + "Room");
        root.transform.SetParent(parent, false);
        root.transform.position = origin;

        bool shopLook = kind == RoomKind.Shop || kind == RoomKind.Start;
        Color floor = shopLook ? ShopFloor : world.floorColor;
        Color wall = shopLook ? ShopWall : world.wallColor;

        CreateBox(root.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(RoomSize, 0.5f, RoomSize), floor);
        CreateSplitWall(root.transform, "WallNorth", RoomSize * 0.5f, wall, true);
        CreateSplitWall(root.transform, "WallSouth", -RoomSize * 0.5f, wall, southOpening);
        CreateBox(root.transform, "WallEast", new Vector3(RoomSize * 0.5f, 2f, 0f), new Vector3(0.6f, 4f, RoomSize), wall);
        CreateBox(root.transform, "WallWest", new Vector3(-RoomSize * 0.5f, 2f, 0f), new Vector3(0.6f, 4f, RoomSize), wall);

        var dropWall = CreateBox(root.transform, "DropWall", new Vector3(0f, 1.6f, RoomSize * 0.5f), new Vector3(DoorWidth, 3.2f, 0.55f), Color.Lerp(wall, ShopAccent, shopLook ? 0.45f : 0.2f));

        if (kind == RoomKind.Start)
        {
            BuildShopLayout(root.transform);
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
        else if (kind != RoomKind.Vault && kind != RoomKind.Empty && kind != RoomKind.Treasure)
        {
            BuildLayout(root.transform, layoutIndex, world);
        }

        var spawn = new GameObject("PlayerSpawn").transform;
        spawn.SetParent(root.transform, false);
        spawn.localPosition = new Vector3(0f, 0.1f, -RoomSize * 0.5f + 3f);

        var exit = new GameObject("ExitPoint").transform;
        exit.SetParent(root.transform, false);
        exit.localPosition = new Vector3(0f, 0.1f, RoomSize * 0.5f - 1.4f);

        var controller = root.AddComponent<RoomController>();
        controller.Configure(kind, spawn, exit, dropWall, origin);
        controller.PuzzleStyle = puzzleStyle;
        return controller;
    }

    static void CreateSplitWall(Transform parent, string name, float z, Color color, bool opening)
    {
        if (!opening)
        {
            CreateBox(parent, name, new Vector3(0f, 2f, z), new Vector3(RoomSize, 4f, 0.6f), color);
            return;
        }

        float side = (RoomSize - DoorWidth) * 0.5f;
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
        CreateBox(parent, "ShelfLeft", new Vector3(-8.5f, 1.4f, 1f), new Vector3(1.2f, 2.8f, 6f), ShopWall);
        CreateBox(parent, "ShelfRight", new Vector3(8.5f, 1.4f, 1f), new Vector3(1.2f, 2.8f, 6f), ShopWall);
        CreateBox(parent, "ShopPillarA", new Vector3(-5.5f, 1.6f, -6f), new Vector3(1.1f, 3.2f, 1.1f), ShopAccent);
        CreateBox(parent, "ShopPillarB", new Vector3(5.5f, 1.6f, -6f), new Vector3(1.1f, 3.2f, 1.1f), ShopAccent);
        CreateBox(parent, "ShopRug", new Vector3(0f, 0.03f, -1.5f), new Vector3(7f, 0.06f, 7f), new Color(0.45f, 0.12f, 0.1f));
    }

    static void BuildPuzzle(Transform parent, PuzzleStyle style, WorldDefinition world)
    {
        if (style == PuzzleStyle.Obby)
        {
            CreateBox(parent, "ObbyStart", new Vector3(-8f, 0.35f, -6f), new Vector3(3f, 0.7f, 3f), world.wallColor);
            CreateBox(parent, "ObbyA", new Vector3(-4.2f, 0.85f, -2.5f), new Vector3(2.4f, 0.5f, 2.4f), world.wallColor);
            CreateBox(parent, "ObbyB", new Vector3(-0.4f, 1.25f, 0.6f), new Vector3(2.4f, 0.5f, 2.4f), world.wallColor);
            CreateBox(parent, "ObbyC", new Vector3(3.6f, 1.55f, 3.4f), new Vector3(2.4f, 0.5f, 2.4f), world.wallColor);
            CreateBox(parent, "ObbyGoal", new Vector3(8f, 1.85f, 7f), new Vector3(3f, 0.5f, 3f), Color.Lerp(world.wallColor, Color.yellow, 0.4f));
            var goal = parent.Find("ObbyGoal");
            if (goal != null)
            {
                var collider = goal.GetComponent<Collider>();
                if (collider != null)
                    collider.isTrigger = false;
            }
            return;
        }

        CreateHiddenButton(parent, "PuzzleButtonA", new Vector3(-10.2f, 0.08f, -8.4f), world);
        CreateHiddenButton(parent, "PuzzleButtonB", new Vector3(10.4f, 0.08f, 1.2f), world);
        CreateHiddenButton(parent, "PuzzleButtonC", new Vector3(-2.2f, 0.08f, 9.6f), world);
        CreateBox(parent, "PuzzleCoverA", new Vector3(-8.4f, 1.1f, -6.2f), new Vector3(2.2f, 2.2f, 2.2f), world.wallColor);
        CreateBox(parent, "PuzzleCoverB", new Vector3(8.2f, 1.1f, 3.4f), new Vector3(2.2f, 2.2f, 2.2f), world.wallColor);
    }

    static void CreateHiddenButton(Transform parent, string name, Vector3 position, WorldDefinition world)
    {
        var button = CreateBox(parent, name, position, new Vector3(1.3f, 0.12f, 1.3f), Color.Lerp(world.floorColor, world.wallColor, 0.35f));
        var collider = button.GetComponent<Collider>();
        if (collider != null)
            collider.isTrigger = true;
    }

    static void BuildLayout(Transform parent, int layoutIndex, WorldDefinition world)
    {
        int layout = Mathf.Abs(layoutIndex) % Mathf.Max(1, world.layoutCount);
        switch (layout)
        {
            case 1:
                CreateBox(parent, "PillarA", new Vector3(-5f, 1.5f, 0f), new Vector3(1.4f, 3f, 1.4f), world.wallColor);
                CreateBox(parent, "PillarB", new Vector3(5f, 1.5f, 0f), new Vector3(1.4f, 3f, 1.4f), world.wallColor);
                break;
            case 2:
                CreateBox(parent, "CenterBlock", new Vector3(0f, 1f, 1f), new Vector3(4f, 2f, 4f), world.wallColor);
                break;
            case 3:
                CreateBox(parent, "LWallA", new Vector3(-4f, 1.25f, 3f), new Vector3(8f, 2.5f, 1f), world.wallColor);
                CreateBox(parent, "LWallB", new Vector3(-7.5f, 1.25f, -1f), new Vector3(1f, 2.5f, 8f), world.wallColor);
                break;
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

        CreateBox(room.transform, "WallSouth", new Vector3(0f, 2f, -RoomSize * 0.5f), new Vector3(RoomSize, 4f, 0.6f), wall);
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
