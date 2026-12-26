using UnityEngine;

public static class PlaceholderFactory
{
    public static Material MakeMaterial(Color color, bool transparent = false)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
        }

        return material;
    }

    public static GameObject CreateHumanoid(string name, Color bodyColor, Vector3 scale, bool withSword, Color swordColor)
    {
        var root = new GameObject(name);
        root.transform.localScale = scale;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        Object.Destroy(body.GetComponent<Collider>());
        ApplyColor(body, bodyColor);

        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 2.05f, 0f);
        head.transform.localScale = Vector3.one * 0.45f;
        Object.Destroy(head.GetComponent<Collider>());
        ApplyColor(head, Color.Lerp(bodyColor, Color.white, 0.25f));

        if (withSword)
        {
            var sword = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sword.name = "Weapon";
            sword.transform.SetParent(root.transform, false);
            sword.transform.localPosition = new Vector3(0.45f, 1.05f, 0.35f);
            sword.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            sword.transform.localScale = new Vector3(0.08f, 0.08f, 1.1f);
            Object.Destroy(sword.GetComponent<Collider>());
            ApplyColor(sword, swordColor);
        }

        return root;
    }

    public static void Recolor(GameObject root, Color color)
    {
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
        {
            if (renderer.gameObject.name == "Weapon")
                continue;
            ApplyColor(renderer.gameObject, color);
        }
    }

    public static void ApplyColor(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer == null)
            return;

        bool transparent = color.a < 0.99f;
        renderer.material = MakeMaterial(color, transparent);
    }

    public static TextMesh CreateWorldLabel(Transform parent, string text, Color color, Vector3 localPosition)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = 32;
        mesh.characterSize = 0.08f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = color;
        go.AddComponent<WorldBillboard>();
        return mesh;
    }
}
