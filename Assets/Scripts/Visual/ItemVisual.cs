using UnityEngine;

public static class ItemVisual
{
    public static GameObject Create(ItemDefinition item)
    {
        var root = new GameObject(item != null ? item.id : "item");
        string id = item != null ? item.id : string.Empty;
        Color color = item != null ? item.color : Color.gray;

        switch (id)
        {
            case "bandages":
                BuildBandages(root.transform, color);
                break;
            case "heart":
            case "heart_container":
                BuildHeart(root.transform, color);
                break;
            case "whetstone":
                BuildWhetstone(root.transform, color);
                break;
            case "paintball_mask":
                BuildMask(root.transform, color);
                break;
            case "coffee":
                BuildCoffee(root.transform, color);
                break;
            case "ankh":
                BuildAnkh(root.transform, color);
                break;
            case "chili_pepper":
                BuildChili(root.transform, color);
                break;
            case "sundae":
                BuildSundae(root.transform, color);
                break;
            case "throwing_knives":
                BuildKnives(root.transform, color);
                break;
            case "smoke_bomb":
            case "the_bomb":
                BuildBomb(root.transform, color, id == "the_bomb");
                break;
            case "grave_bell":
                BuildBell(root.transform, color);
                break;
            case "iron_charm":
                BuildCharm(root.transform, color);
                break;
            case "soul_lantern":
                BuildLantern(root.transform, color);
                break;
            default:
                Part(root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.45f, color);
                break;
        }

        return root;
    }

    static void BuildHeart(Transform root, Color color)
    {
        Part(root, PrimitiveType.Sphere, new Vector3(-0.16f, 0.1f, 0f), Vector3.one * 0.38f, color);
        Part(root, PrimitiveType.Sphere, new Vector3(0.16f, 0.1f, 0f), Vector3.one * 0.38f, color);
        Part(root, PrimitiveType.Cube, new Vector3(0f, -0.08f, 0f), new Vector3(0.42f, 0.42f, 0.28f), color, new Vector3(0f, 0f, 45f));
    }

    static void BuildWhetstone(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.72f, 0.18f, 0.34f), color, new Vector3(12f, 28f, -8f));
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.5f, 0.04f, 0.22f), Color.Lerp(color, Color.white, 0.25f), new Vector3(12f, 28f, -8f));
    }

    static void BuildBandages(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.16f, 0.42f), color, new Vector3(0f, 0f, 90f));
        Part(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.18f, 0.18f, 0.18f), Color.Lerp(color, Color.white, 0.35f), new Vector3(0f, 0f, 90f));
        Part(root, PrimitiveType.Cube, new Vector3(0.28f, -0.08f, 0.04f), new Vector3(0.28f, 0.06f, 0.16f), Color.Lerp(color, new Color(0.7f, 0.62f, 0.5f), 0.3f), new Vector3(0f, 18f, -12f));
    }

    static void BuildMask(Transform root, Color color)
    {
        Part(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.52f, 0.38f, 0.28f), color);
        Part(root, PrimitiveType.Sphere, new Vector3(-0.12f, 0.04f, 0.12f), Vector3.one * 0.12f, new Color(0.12f, 0.12f, 0.14f));
        Part(root, PrimitiveType.Sphere, new Vector3(0.12f, 0.04f, 0.12f), Vector3.one * 0.12f, new Color(0.12f, 0.12f, 0.14f));
        Part(root, PrimitiveType.Cube, new Vector3(0f, -0.08f, 0.12f), new Vector3(0.18f, 0.08f, 0.06f), Color.Lerp(color, Color.black, 0.25f));
    }

    static void BuildCoffee(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, -0.02f, 0f), new Vector3(0.34f, 0.2f, 0.34f), color);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.28f, 0.04f, 0.28f), new Color(0.18f, 0.1f, 0.06f));
        Part(root, PrimitiveType.Cube, new Vector3(0.24f, 0.02f, 0f), new Vector3(0.12f, 0.16f, 0.08f), Color.Lerp(color, Color.white, 0.15f));
    }

    static void BuildAnkh(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cube, new Vector3(0f, -0.08f, 0f), new Vector3(0.1f, 0.52f, 0.08f), color);
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.1f, 0.08f), color);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.28f, 0.05f, 0.28f), color, new Vector3(90f, 0f, 0f));
    }

    static void BuildChili(Transform root, Color color)
    {
        Part(root, PrimitiveType.Capsule, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.28f, 0.18f), color, new Vector3(0f, 0f, 28f));
        Part(root, PrimitiveType.Cube, new Vector3(0.08f, 0.28f, 0f), new Vector3(0.06f, 0.16f, 0.06f), new Color(0.22f, 0.48f, 0.18f), new Vector3(0f, 0f, -18f));
    }

    static void BuildSundae(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, -0.16f, 0f), new Vector3(0.16f, 0.1f, 0.16f), new Color(0.72f, 0.74f, 0.78f));
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f), new Vector3(0.34f, 0.08f, 0.34f), new Color(0.78f, 0.8f, 0.84f));
        Part(root, PrimitiveType.Sphere, new Vector3(-0.08f, 0.1f, 0f), Vector3.one * 0.22f, color);
        Part(root, PrimitiveType.Sphere, new Vector3(0.1f, 0.12f, 0.02f), Vector3.one * 0.2f, new Color(0.95f, 0.78f, 0.82f));
        Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.26f, 0f), Vector3.one * 0.1f, new Color(0.78f, 0.12f, 0.16f));
    }

    static void BuildKnives(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cube, new Vector3(-0.08f, 0.04f, 0f), new Vector3(0.08f, 0.46f, 0.04f), color, new Vector3(0f, 0f, 18f));
        Part(root, PrimitiveType.Cube, new Vector3(0.08f, 0.02f, 0.04f), new Vector3(0.08f, 0.46f, 0.04f), Color.Lerp(color, Color.white, 0.2f), new Vector3(0f, 0f, -16f));
        Part(root, PrimitiveType.Cube, new Vector3(-0.08f, -0.22f, 0f), new Vector3(0.1f, 0.12f, 0.06f), new Color(0.28f, 0.2f, 0.14f), new Vector3(0f, 0f, 18f));
        Part(root, PrimitiveType.Cube, new Vector3(0.08f, -0.24f, 0.04f), new Vector3(0.1f, 0.12f, 0.06f), new Color(0.28f, 0.2f, 0.14f), new Vector3(0f, 0f, -16f));
    }

    static void BuildBomb(Transform root, Color color, bool lit)
    {
        Part(root, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.46f, color);
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.12f, 0.06f, 0.12f), new Color(0.35f, 0.35f, 0.38f));
        Part(root, PrimitiveType.Cube, new Vector3(0.06f, 0.38f, 0f), new Vector3(0.04f, 0.16f, 0.04f), lit ? new Color(0.85f, 0.45f, 0.12f) : new Color(0.55f, 0.55f, 0.58f), new Vector3(0f, 0f, -20f));
    }

    static void BuildBell(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.22f, 0.42f), color);
        Part(root, PrimitiveType.Sphere, new Vector3(0f, -0.18f, 0f), Vector3.one * 0.16f, Color.Lerp(color, Color.black, 0.25f));
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.08f, 0.16f, 0.08f), new Color(0.35f, 0.28f, 0.16f));
        Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.18f, 0.04f, 0.18f), Color.Lerp(color, Color.white, 0.2f));
    }

    static void BuildCharm(Transform root, Color color)
    {
        Part(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.52f, 0.05f, 0.52f), color, new Vector3(90f, 0f, 0f));
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.18f, 0.18f, 0.08f), Color.Lerp(color, Color.white, 0.45f), new Vector3(0f, 0f, 45f));
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(0.06f, 0.16f, 0.06f), new Color(0.42f, 0.42f, 0.46f));
    }

    static void BuildLantern(Transform root, Color color)
    {
        Color metal = new Color(0.28f, 0.24f, 0.18f);
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.34f, 0.42f, 0.34f), metal);
        Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.28f, 0.22f), color);
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.4f, 0.08f, 0.4f), metal);
        Part(root, PrimitiveType.Cube, new Vector3(0f, -0.26f, 0f), new Vector3(0.4f, 0.08f, 0.4f), metal);
        Part(root, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(0.08f, 0.16f, 0.08f), metal);
    }

    static void Part(Transform parent, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Color color, Vector3 localEuler = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        Object.Destroy(go.GetComponent<Collider>());
        PlaceholderFactory.ApplyColor(go, color);
    }
}
