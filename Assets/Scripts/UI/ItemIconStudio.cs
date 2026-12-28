using System.Collections.Generic;
using UnityEngine;

public static class ItemIconStudio
{
    const int Size = 192;
    static readonly Vector3 StageOrigin = new Vector3(0f, -480f, 0f);
    static readonly Color KeyColor = new Color(1f, 0f, 1f, 1f);
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Camera captureCamera;
    static Light captureLight;
    static Light fillLight;
    static RenderTexture target;
    static Transform stage;
    static bool ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cache.Clear();
        captureCamera = null;
        captureLight = null;
        fillLight = null;
        target = null;
        stage = null;
        ready = false;
    }

    public static Sprite Get(PlayerInventory.BagEntry entry)
    {
        if (entry == null || entry.IsEmpty)
            return null;
        if (entry.Weapon != null)
            return GetWeapon(entry.Weapon);
        if (entry.Item != null)
            return GetItem(entry.Item);
        return null;
    }

    public static Sprite GetWeapon(WeaponDefinition weapon)
    {
        if (weapon == null || string.IsNullOrEmpty(weapon.id))
            return null;
        if (cache.TryGetValue(weapon.id, out Sprite cached))
            return cached;
        if (weapon.visualPrefab == null)
            return null;

        Sprite sprite = null;
        try
        {
            sprite = CapturePrefab(weapon.visualPrefab, weapon.id);
        }
        catch (System.Exception)
        {
            sprite = null;
        }

        cache[weapon.id] = sprite;
        return sprite;
    }

    public static Sprite GetItem(ItemDefinition item)
    {
        if (item == null || string.IsNullOrEmpty(item.id))
            return null;
        if (cache.TryGetValue(item.id, out Sprite cached))
            return cached;

        Sprite sprite = null;
        try
        {
            EnsureStudio();
            var visual = ItemVisual.Create(item);
            sprite = CaptureObject(visual, item.id);
        }
        catch (System.Exception)
        {
            sprite = null;
        }

        cache[item.id] = sprite;
        return sprite;
    }

    static Sprite CapturePrefab(GameObject prefab, string id)
    {
        EnsureStudio();
        var visual = Object.Instantiate(prefab);
        visual.name = id;
        StripGameplay(visual);
        return CaptureObject(visual, id);
    }

    static Sprite CaptureObject(GameObject visual, string id)
    {
        if (visual == null)
            return null;

        visual.transform.SetParent(stage, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = Vector3.one;
        PresentLargestFace(visual);
        Frame(visual);

        var previous = RenderTexture.active;
        RenderTexture.active = target;
        captureCamera.Render();

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.name = id + "_icon";
        texture.filterMode = FilterMode.Bilinear;
        texture.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;
        PunchKey(texture);

        DestroyStudioObject(visual);
        if (CountOpaque(texture) < 48)
        {
            DestroyStudioObject(texture);
            return null;
        }

        return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
    }

    static void PresentLargestFace(GameObject visual)
    {
        visual.transform.localRotation = Quaternion.identity;
        if (!TryGetBounds(visual, out Bounds bounds))
            return;

        Vector3 size = bounds.size;
        int thin = 0;
        if (size.y < size[thin])
            thin = 1;
        if (size.z < size[thin])
            thin = 2;

        if (thin == 0)
            visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        else if (thin == 1)
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        if (!TryGetBounds(visual, out bounds))
            return;

        size = bounds.size;
        Vector3 desired = size.y >= size.x
            ? new Vector3(0.42f, 0.91f, 0f)
            : new Vector3(0.91f, 0.42f, 0f);
        Vector3 current = size.y >= size.x ? Vector3.up : Vector3.right;
        float angle = Vector3.SignedAngle(current, desired.normalized, Vector3.forward);
        visual.transform.localRotation = Quaternion.AngleAxis(angle, Vector3.forward) * visual.transform.localRotation;
        visual.transform.localRotation = Quaternion.Euler(10f, -16f, 0f) * visual.transform.localRotation;
    }

    static void Frame(GameObject visual)
    {
        if (!TryGetBounds(visual, out Bounds bounds))
        {
            captureCamera.transform.position = StageOrigin + new Vector3(0f, 0f, -2.2f);
            captureCamera.transform.LookAt(StageOrigin);
            captureCamera.orthographicSize = 0.6f;
            return;
        }

        Vector3 center = bounds.center;
        float radius = Mathf.Max(0.12f, Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.08f);
        captureCamera.transform.position = center + new Vector3(0f, 0f, -Mathf.Max(1.6f, bounds.extents.magnitude * 3.2f));
        captureCamera.transform.LookAt(center);
        captureCamera.orthographicSize = radius;
        if (captureLight != null)
            captureLight.transform.position = center + new Vector3(-0.6f, 0.8f, -1.1f);
        if (fillLight != null)
            fillLight.transform.position = center + new Vector3(0.7f, 0.2f, -1.2f);
    }

    static bool TryGetBounds(GameObject visual, out Bounds bounds)
    {
        bounds = new Bounds();
        var renderers = visual.GetComponentsInChildren<Renderer>();
        bool found = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || !renderers[i].enabled)
                continue;
            if (!found)
            {
                bounds = renderers[i].bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        return found;
    }

    static void PunchKey(Texture2D texture)
    {
        var pixels = texture.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            float magenta = Mathf.Min(c.r, c.b) - c.g;
            if (magenta > 0.28f && c.r > 0.45f && c.b > 0.45f)
            {
                c.a = 0f;
                pixels[i] = c;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
    }

    static int CountOpaque(Texture2D texture)
    {
        var pixels = texture.GetPixels();
        int count = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a > 0.2f)
                count++;
        }

        return count;
    }

    static void EnsureStudio()
    {
        if (ready && captureCamera != null && stage != null && target != null)
            return;

        var root = new GameObject("ItemIconStudio");
        Object.DontDestroyOnLoad(root);
        stage = root.transform;
        stage.position = StageOrigin;

        var cameraGo = new GameObject("IconCamera");
        cameraGo.transform.SetParent(stage, false);
        captureCamera = cameraGo.AddComponent<Camera>();
        captureCamera.enabled = false;
        captureCamera.clearFlags = CameraClearFlags.SolidColor;
        captureCamera.backgroundColor = KeyColor;
        captureCamera.orthographic = true;
        captureCamera.nearClipPlane = 0.01f;
        captureCamera.farClipPlane = 12f;
        captureCamera.allowHDR = false;
        captureCamera.allowMSAA = false;

        var lightGo = new GameObject("IconLight");
        lightGo.transform.SetParent(stage, false);
        captureLight = lightGo.AddComponent<Light>();
        captureLight.type = LightType.Directional;
        captureLight.intensity = 1.25f;
        captureLight.color = new Color(1f, 0.96f, 0.9f);
        captureLight.shadows = LightShadows.None;
        lightGo.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

        var fillGo = new GameObject("IconFill");
        fillGo.transform.SetParent(stage, false);
        fillLight = fillGo.AddComponent<Light>();
        fillLight.type = LightType.Point;
        fillLight.range = 6f;
        fillLight.intensity = 2.1f;
        fillLight.color = new Color(0.78f, 0.84f, 1f);
        fillLight.shadows = LightShadows.None;

        target = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32);
        target.name = "ItemIconTarget";
        captureCamera.targetTexture = target;
        ready = true;
    }

    static void DestroyStudioObject(UnityEngine.Object targetObject)
    {
        if (targetObject == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(targetObject);
        else
            Object.DestroyImmediate(targetObject);
    }

    static void StripGameplay(GameObject visual)
    {
        foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
            Object.Destroy(collider);
        foreach (var body in visual.GetComponentsInChildren<Rigidbody>(true))
            Object.Destroy(body);
        foreach (var animator in visual.GetComponentsInChildren<Animator>(true))
            animator.enabled = false;
    }
}
