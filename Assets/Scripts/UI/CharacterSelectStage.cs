using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterSelectStage : MonoBehaviour
{
    const int LargeWidth = 768;
    const int LargeHeight = 896;
    const int ThumbSize = 192;
    const int PreviewLayer = 8;

    Camera portraitCamera;
    RenderTexture largeTexture;
    readonly Dictionary<string, RenderTexture> thumbs = new Dictionary<string, RenderTexture>();
    GameObject currentRoot;
    GameObject currentVisual;
    string currentId;

    public RenderTexture LargeTexture => largeTexture;

    public static CharacterSelectStage Ensure()
    {
        var existing = FindAnyObjectByType<CharacterSelectStage>();
        if (existing != null)
            return existing;

        var go = new GameObject("CharacterSelectStage");
        return go.AddComponent<CharacterSelectStage>();
    }

    void Awake()
    {
        transform.position = new Vector3(0f, -240f, 0f);
        largeTexture = CreateTexture(LargeWidth, LargeHeight);

        var camGo = new GameObject("PortraitCamera");
        camGo.transform.SetParent(transform, false);
        portraitCamera = camGo.AddComponent<Camera>();
        portraitCamera.clearFlags = CameraClearFlags.SolidColor;
        portraitCamera.backgroundColor = new Color(0.07f, 0.06f, 0.08f, 1f);
        portraitCamera.fieldOfView = 28f;
        portraitCamera.nearClipPlane = 0.05f;
        portraitCamera.farClipPlane = 10f;
        portraitCamera.allowHDR = false;
        portraitCamera.allowMSAA = true;
        portraitCamera.cullingMask = 1 << PreviewLayer;
        portraitCamera.targetTexture = largeTexture;
        portraitCamera.enabled = false;
        portraitCamera.depth = -20f;

        var key = new GameObject("KeyLight");
        key.transform.SetParent(transform, false);
        key.transform.rotation = Quaternion.Euler(26f, 155f, 0f);
        var keyLight = key.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = 1.45f;
        keyLight.color = new Color(1f, 0.96f, 0.9f);
        keyLight.shadows = LightShadows.None;
        keyLight.cullingMask = 1 << PreviewLayer;

        var fill = new GameObject("FillLight");
        fill.transform.SetParent(transform, false);
        fill.transform.localPosition = new Vector3(-0.7f, 1.7f, -1.2f);
        var fillLight = fill.AddComponent<Light>();
        fillLight.type = LightType.Point;
        fillLight.range = 7f;
        fillLight.intensity = 2.4f;
        fillLight.color = new Color(0.72f, 0.8f, 1f);
        fillLight.shadows = LightShadows.None;
        fillLight.cullingMask = 1 << PreviewLayer;
    }

    public void Show(CharacterDefinition character, WeaponDefinition weapon)
    {
        if (character == null)
            return;
        if (currentId == character.id && currentVisual != null)
            return;

        ClearVisual();
        currentId = character.id;
        currentVisual = Spawn(character, weapon);
        PoseIdle(currentVisual);
        FrameCamera();
        RenderLarge();
    }

    public RenderTexture GetThumb(string characterId)
    {
        if (string.IsNullOrEmpty(characterId))
            return null;
        return thumbs.TryGetValue(characterId, out RenderTexture thumb) ? thumb : null;
    }

    public IEnumerator CaptureThumbs(CharacterDefinition[] characters, WeaponDefinition weapon)
    {
        if (characters == null)
            yield break;

        string keepId = currentId;
        CharacterDefinition keep = null;
        foreach (var character in characters)
        {
            if (character == null)
                continue;
            if (character.id == keepId)
                keep = character;

            ClearVisual();
            currentId = character.id;
            currentVisual = Spawn(character, weapon);
            PoseIdle(currentVisual);
            FrameCamera();

            // Wait until Destroyed preview models are gone and the held weapon pose has applied.
            yield return null;
            yield return new WaitForEndOfFrame();

            if (!thumbs.TryGetValue(character.id, out RenderTexture thumb) || thumb == null)
            {
                thumb = CreateTexture(ThumbSize, ThumbSize);
                thumbs[character.id] = thumb;
            }

            portraitCamera.targetTexture = thumb;
            portraitCamera.Render();
        }

        portraitCamera.targetTexture = largeTexture;
        if (keep != null)
        {
            currentId = null;
            Show(keep, weapon);
        }
    }

    void LateUpdate()
    {
        RenderLarge();
    }

    void RenderLarge()
    {
        if (portraitCamera == null || currentVisual == null || largeTexture == null)
            return;

        FrameCamera();
        portraitCamera.targetTexture = largeTexture;
        portraitCamera.Render();
    }

    GameObject Spawn(CharacterDefinition character, WeaponDefinition weapon)
    {
        Color fallback = character != null ? character.bodyColor : Color.gray;
        currentRoot = new GameObject("PreviewPlayer");
        currentRoot.transform.SetParent(transform, false);
        currentRoot.layer = PreviewLayer;

        var visual = CharacterVisual.Create(character, weapon, fallback);
        visual.transform.SetParent(currentRoot.transform, false);
        visual.transform.localRotation = CharacterVisual.FacingRotation;
        visual.transform.localPosition = new Vector3(0f, visual.transform.localPosition.y, 0f);
        SetLayerRecursively(currentRoot, PreviewLayer);

        var weaponPose = visual.GetComponent<HeldWeaponPose>();
        if (weaponPose != null)
            weaponPose.BindDefinition(character);
        var offhandPose = visual.GetComponent<HeldOffhandPose>();
        if (offhandPose != null)
            offhandPose.BindDefinition(character);

        return visual;
    }

    static void PoseIdle(GameObject visual)
    {
        if (visual == null)
            return;

        foreach (var animator in visual.GetComponentsInChildren<Animator>())
        {
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play(0, 0, 0.18f);
            animator.Update(0.2f);
            animator.Update(0.2f);
        }
    }

    void FrameCamera()
    {
        Vector3 focus = transform.position + new Vector3(0f, 1.42f, 0f);
        portraitCamera.transform.position = focus + new Vector3(0.1f, 0.08f, 2.15f);
        portraitCamera.transform.LookAt(focus);
    }

    void ClearVisual()
    {
        if (currentRoot == null && currentVisual == null)
            return;

        if (currentRoot != null)
        {
            currentRoot.SetActive(false);
            DestroyImmediate(currentRoot);
        }
        else
        {
            currentVisual.SetActive(false);
            DestroyImmediate(currentVisual);
        }

        currentRoot = null;
        currentVisual = null;
        currentId = null;
    }

    static void SetLayerRecursively(GameObject root, int layer)
    {
        if (root == null)
            return;

        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    static RenderTexture CreateTexture(int width, int height)
    {
        var texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
        {
            antiAliasing = 2,
            filterMode = FilterMode.Bilinear
        };
        texture.Create();
        return texture;
    }

    void OnDestroy()
    {
        ClearVisual();
        if (largeTexture != null)
        {
            largeTexture.Release();
            Destroy(largeTexture);
        }

        foreach (var pair in thumbs)
        {
            if (pair.Value == null)
                continue;
            pair.Value.Release();
            Destroy(pair.Value);
        }

        thumbs.Clear();
    }
}
