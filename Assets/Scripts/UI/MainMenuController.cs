using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    enum MenuScreen
    {
        Splash,
        Main,
        SinglePlayer,
        CharacterSelect,
        Multiplayer,
        Settings
    }

    static bool splashSeen;

    Text pointsText;
    Text summaryText;
    Transform screenRoot;
    MenuScreen screen;
    float splashTimer;
    int previewIndex;
    CharacterSelectStage portraitStage;
    Coroutine portraitWarm;
    readonly System.Collections.Generic.List<RawImage> rosterPortraits = new System.Collections.Generic.List<RawImage>();

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BuildShell();
        Show(splashSeen ? MenuScreen.Main : MenuScreen.Splash);
    }

    void Update()
    {
        if (screen == MenuScreen.Splash)
        {
            splashTimer += Time.unscaledDeltaTime;
            if (splashTimer > 0.35f && (AnyAdvancePressed() || splashTimer > 3.2f))
                Show(MenuScreen.Main);
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            GoBack();

        if (screen == MenuScreen.CharacterSelect)
            HandleCharacterSelectInput();
    }

    void BuildShell()
    {
        var canvas = UiFactory.CreateCanvas("MainMenuCanvas");
        UiFactory.CreatePanel(canvas.transform, "Backdrop", Vector2.zero, new Vector2(1920f, 1080f), new Color(0.05f, 0.045f, 0.06f, 1f));
        screenRoot = new GameObject("Screens").transform;
        screenRoot.SetParent(canvas.transform, false);
    }

    void Show(MenuScreen next)
    {
        var previous = screen;
        screen = next;
        if (next == MenuScreen.Main)
            splashSeen = true;
        if (next == MenuScreen.CharacterSelect && previous != MenuScreen.CharacterSelect && GameSession.Instance != null)
            previewIndex = IndexOfCharacter(GameSession.Instance.Database.characters, GameSession.Instance.SelectedCharacter);

        if (portraitWarm != null)
        {
            StopCoroutine(portraitWarm);
            portraitWarm = null;
        }

        if (next != MenuScreen.CharacterSelect)
            ClearPortraitStage();

        foreach (Transform child in screenRoot)
            Destroy(child.gameObject);

        rosterPortraits.Clear();

        switch (next)
        {
            case MenuScreen.Splash:
                BuildSplash();
                break;
            case MenuScreen.Main:
                BuildMain();
                break;
            case MenuScreen.SinglePlayer:
                BuildSinglePlayer();
                break;
            case MenuScreen.CharacterSelect:
                BuildCharacterSelect();
                break;
            case MenuScreen.Multiplayer:
                BuildMultiplayer();
                break;
            case MenuScreen.Settings:
                BuildSettings();
                break;
        }
    }

    void BuildSplash()
    {
        splashTimer = 0f;
        UiFactory.CreateText(screenRoot, "Title", "Untitled Undead Roguelite", 64, TextAnchor.MiddleCenter, new Vector2(0f, 40f), new Vector2(1200f, 80f));
        UiFactory.CreateText(screenRoot, "Subtitle", "Clear the rooms. Guard the blow. Face whoever waits at the end.", 26, TextAnchor.MiddleCenter, new Vector2(0f, -30f), new Vector2(1200f, 40f));
        UiFactory.CreateText(screenRoot, "Prompt", "Click or press any key", 22, TextAnchor.MiddleCenter, new Vector2(0f, -220f), new Vector2(600f, 36f));
    }

    void BuildMain()
    {
        var session = GameSession.Instance;
        UiFactory.CreateText(screenRoot, "Title", "Untitled Undead Roguelite", 56, TextAnchor.MiddleCenter, new Vector2(0f, 360f), new Vector2(1200f, 70f));
        pointsText = UiFactory.CreateText(screenRoot, "Points", "Points: " + session.Save.totalPoints, 26, TextAnchor.MiddleCenter, new Vector2(0f, 300f), new Vector2(600f, 36f));
        summaryText = UiFactory.CreateText(screenRoot, "Summary", session.LastRunSummary, 22, TextAnchor.MiddleCenter, new Vector2(0f, 258f), new Vector2(1000f, 36f));

        UiFactory.CreateButton(screenRoot, "SinglePlayer", "Single Player", new Vector2(0f, 80f), new Vector2(360f, 64f), () => Show(MenuScreen.SinglePlayer));
        UiFactory.CreateButton(screenRoot, "Multiplayer", "Multi Player", new Vector2(0f, 0f), new Vector2(360f, 64f), () => Show(MenuScreen.Multiplayer));
        UiFactory.CreateButton(screenRoot, "Settings", "Settings", new Vector2(0f, -80f), new Vector2(360f, 64f), () => Show(MenuScreen.Settings));
        UiFactory.CreateButton(screenRoot, "Quit", "Quit", new Vector2(0f, -160f), new Vector2(360f, 64f), QuitGame);
        UiFactory.CreateText(screenRoot, "Help", "10 points per room. Victory doubles the run total.", 20, TextAnchor.MiddleCenter, new Vector2(0f, -280f), new Vector2(900f, 32f));
    }

    void BuildSinglePlayer()
    {
        UiFactory.CreateText(screenRoot, "Title", "Single Player", 48, TextAnchor.MiddleCenter, new Vector2(0f, 280f), new Vector2(800f, 60f));
        bool canContinue = SaveSystem.HasSavedRun();
        UiFactory.CreateButton(screenRoot, "Continue", canContinue ? "Continue" : "Continue", new Vector2(0f, 60f), new Vector2(360f, 64f), ContinueRun, canContinue);
        UiFactory.CreateButton(screenRoot, "NewRun", "New Run", new Vector2(0f, -20f), new Vector2(360f, 64f), () => Show(MenuScreen.CharacterSelect));
        UiFactory.CreateButton(screenRoot, "Back", "Back", new Vector2(0f, -140f), new Vector2(280f, 56f), () => Show(MenuScreen.Main));
        UiFactory.CreateText(screenRoot, "Hint", canContinue ? "" : "No saved run yet.", 20, TextAnchor.MiddleCenter, new Vector2(0f, -220f), new Vector2(700f, 32f));
    }

    void BuildCharacterSelect()
    {
        var session = GameSession.Instance;
        var characters = session.Database.characters;
        previewIndex = Mathf.Clamp(previewIndex, 0, characters.Length - 1);
        var preview = characters[previewIndex];
        bool unlocked = SaveSystem.IsUnlocked(session.Save, preview.id);
        var starter = session.Database.GetStartingWeapon();

        portraitStage = CharacterSelectStage.Ensure();
        portraitStage.Show(preview, starter);

        UiFactory.CreatePanel(screenRoot, "Wash", Vector2.zero, new Vector2(1920f, 1080f), new Color(0.07f, 0.06f, 0.08f, 1f));
        UiFactory.CreateRawImage(screenRoot, "Portrait", new Vector2(400f, 50f), new Vector2(780f, 820f), portraitStage.LargeTexture).raycastTarget = false;

        var panel = UiFactory.CreatePanel(screenRoot, "InfoPanel", new Vector2(-455f, 56f), new Vector2(560f, 700f), new Color(0.09f, 0.08f, 0.1f, 0.96f));
        panel.raycastTarget = false;
        UiFactory.CreatePanel(panel.transform, "InfoEdge", new Vector2(272f, 0f), new Vector2(6f, 700f), new Color(0.72f, 0.58f, 0.32f, 0.9f)).raycastTarget = false;

        var name = UiFactory.CreateText(panel.transform, "Name", preview.displayName.ToUpperInvariant(), 46, TextAnchor.MiddleLeft, new Vector2(0f, 292f), new Vector2(480f, 56f));
        name.color = new Color(0.93f, 0.86f, 0.62f, 1f);

        UiFactory.CreateText(panel.transform, "Health", "Health   " + preview.maxHealth.ToString("0"), 26, TextAnchor.MiddleLeft, new Vector2(0f, 228f), new Vector2(480f, 34f));
        UiFactory.CreateText(panel.transform, "Stamina", "Stamina  " + preview.maxStamina.ToString("0"), 26, TextAnchor.MiddleLeft, new Vector2(0f, 190f), new Vector2(480f, 34f));

        BuildAbilityRow(panel.transform, "Q", preview.abilityQName, AbilityText.Describe(preview.abilityQ), AbilityText.Cooldown(preview, true), 92f);
        BuildAbilityRow(panel.transform, "E", preview.abilityEName, AbilityText.Describe(preview.abilityE), AbilityText.Cooldown(preview, false), -48f);

        string footer = unlocked
            ? preview.description
            : "Locked. Costs " + preview.unlockCost + " points. You have " + session.Save.totalPoints + ".";
        summaryText = UiFactory.CreateText(panel.transform, "Summary", footer, 20, TextAnchor.UpperLeft, new Vector2(0f, -250f), new Vector2(480f, 80f));
        summaryText.color = unlocked ? new Color(0.78f, 0.76f, 0.72f, 1f) : new Color(0.9f, 0.62f, 0.42f, 1f);

        BuildRoster(characters, session, starter);
        CreateCornerButton("Back", "<", new Vector2(-860f, -430f), new Color(0.62f, 0.16f, 0.16f, 1f), () => Show(MenuScreen.SinglePlayer), true);
        var startButton = CreateCornerButton("Start", "", new Vector2(860f, -430f), new Color(0.16f, 0.42f, 0.58f, 1f), TryStartSelected, unlocked);
        if (unlocked)
            DrawCheck(startButton.transform);

        portraitWarm = StartCoroutine(WarmPortraits(characters, starter));
    }

    void BuildAbilityRow(Transform parent, string key, string abilityName, string description, string cooldown, float y)
    {
        var cap = UiFactory.CreatePanel(parent, key + "Key", new Vector2(-196f, y), new Vector2(54f, 54f), new Color(0.16f, 0.15f, 0.18f, 1f));
        cap.raycastTarget = false;
        var keyLabel = UiFactory.CreateText(cap.transform, "Glyph", key, 28, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(54f, 54f));
        keyLabel.raycastTarget = false;
        keyLabel.color = new Color(0.93f, 0.86f, 0.62f, 1f);

        var title = UiFactory.CreateText(parent, key + "Name", abilityName, 26, TextAnchor.MiddleLeft, new Vector2(46f, y + 12f), new Vector2(360f, 32f));
        title.raycastTarget = false;
        var body = UiFactory.CreateText(parent, key + "Desc", description, 18, TextAnchor.UpperLeft, new Vector2(46f, y - 28f), new Vector2(360f, 52f));
        body.raycastTarget = false;
        body.color = new Color(0.78f, 0.76f, 0.72f, 1f);
        var cool = UiFactory.CreateText(parent, key + "Cool", cooldown, 16, TextAnchor.MiddleLeft, new Vector2(46f, y - 62f), new Vector2(360f, 22f));
        cool.raycastTarget = false;
        cool.color = new Color(0.62f, 0.6f, 0.56f, 1f);
    }

    void BuildRoster(CharacterDefinition[] characters, GameSession session, WeaponDefinition starter)
    {
        float spacing = 108f;
        float startX = -((characters.Length - 1) * spacing) * 0.5f;
        for (int i = 0; i < characters.Length; i++)
        {
            var character = characters[i];
            bool unlocked = SaveSystem.IsUnlocked(session.Save, character.id);
            bool selected = i == previewIndex;
            float x = startX + i * spacing;
            var border = UiFactory.CreatePanel(screenRoot, character.id + "Border", new Vector2(x, -430f), new Vector2(92f, 92f), selected ? new Color(0.86f, 0.74f, 0.38f, 1f) : new Color(0.18f, 0.17f, 0.2f, 1f));
            var button = UiFactory.CreateButton(border.transform, character.id, "", Vector2.zero, new Vector2(84f, 84f), () => OnCharacterClicked(character));
            button.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 1f);

            Texture thumb = portraitStage != null ? portraitStage.GetThumb(character.id) : null;
            var portrait = UiFactory.CreateRawImage(button.transform, "Thumb", Vector2.zero, new Vector2(80f, 80f), thumb);
            portrait.raycastTarget = false;
            portrait.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.48f, 1f);
            if (thumb == null)
                portrait.color = unlocked ? character.bodyColor : new Color(0.2f, 0.2f, 0.22f, 1f);
            rosterPortraits.Add(portrait);

            if (!unlocked)
            {
                var cost = UiFactory.CreateText(border.transform, "Cost", character.unlockCost.ToString(), 16, TextAnchor.LowerCenter, new Vector2(0f, -34f), new Vector2(84f, 20f));
                cost.raycastTarget = false;
                cost.color = new Color(0.9f, 0.78f, 0.42f, 1f);
            }
        }
    }

    Button CreateCornerButton(string name, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick, bool interactable)
    {
        var button = UiFactory.CreateButton(screenRoot, name, label, pos, new Vector2(92f, 92f), onClick, interactable);
        button.GetComponent<Image>().color = interactable ? color : new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.85f);
        var text = button.GetComponentInChildren<Text>();
        if (text != null)
            text.fontSize = 48;
        return button;
    }

    static void DrawCheck(Transform startButton)
    {
        if (startButton == null)
            return;

        var shortArm = UiFactory.CreatePanel(startButton, "CheckShort", new Vector2(-12f, -8f), new Vector2(12f, 28f), Color.white);
        shortArm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 38f);
        shortArm.raycastTarget = false;
        var longArm = UiFactory.CreatePanel(startButton, "CheckLong", new Vector2(10f, 2f), new Vector2(12f, 48f), Color.white);
        longArm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -42f);
        longArm.raycastTarget = false;
    }

    System.Collections.IEnumerator WarmPortraits(CharacterDefinition[] characters, WeaponDefinition starter)
    {
        yield return null;
        yield return null;
        if (portraitStage == null || screen != MenuScreen.CharacterSelect)
            yield break;

        yield return portraitStage.CaptureThumbs(characters, starter);
        for (int i = 0; i < rosterPortraits.Count && i < characters.Length; i++)
        {
            var portrait = rosterPortraits[i];
            if (portrait == null)
                continue;
            var thumb = portraitStage.GetThumb(characters[i].id);
            if (thumb == null)
                continue;
            portrait.texture = thumb;
            bool unlocked = SaveSystem.IsUnlocked(GameSession.Instance.Save, characters[i].id);
            portrait.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.48f, 1f);
        }

        portraitWarm = null;
    }

    void HandleCharacterSelectInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            CyclePreview(-1);
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            CyclePreview(1);
        else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            TryStartSelected();
    }

    void CyclePreview(int delta)
    {
        var characters = GameSession.Instance.Database.characters;
        if (characters == null || characters.Length == 0)
            return;

        previewIndex = (previewIndex + delta + characters.Length) % characters.Length;
        var preview = characters[previewIndex];
        if (SaveSystem.IsUnlocked(GameSession.Instance.Save, preview.id))
            GameSession.Instance.SelectCharacter(preview);
        Show(MenuScreen.CharacterSelect);
    }

    void TryStartSelected()
    {
        var session = GameSession.Instance;
        var characters = session.Database.characters;
        var preview = characters[Mathf.Clamp(previewIndex, 0, characters.Length - 1)];
        if (!SaveSystem.IsUnlocked(session.Save, preview.id))
        {
            if (summaryText != null)
                summaryText.text = "Need " + preview.unlockCost + " points to unlock " + preview.displayName + ".";
            return;
        }

        session.SelectCharacter(preview);
        session.StartRun();
    }

    static int IndexOfCharacter(CharacterDefinition[] characters, CharacterDefinition selected)
    {
        if (characters == null || selected == null)
            return 0;

        for (int i = 0; i < characters.Length; i++)
        {
            if (characters[i] != null && characters[i].id == selected.id)
                return i;
        }

        return 0;
    }

    void ClearPortraitStage()
    {
        if (portraitStage == null)
            portraitStage = FindAnyObjectByType<CharacterSelectStage>();
        if (portraitStage != null)
            Destroy(portraitStage.gameObject);
        portraitStage = null;
    }

    void BuildMultiplayer()
    {
        UiFactory.CreateText(screenRoot, "Title", "Multi Player", 48, TextAnchor.MiddleCenter, new Vector2(0f, 280f), new Vector2(800f, 60f));
        UiFactory.CreateButton(screenRoot, "Host", "Host", new Vector2(0f, 60f), new Vector2(360f, 64f), null, false);
        UiFactory.CreateButton(screenRoot, "Join", "Join", new Vector2(0f, -20f), new Vector2(360f, 64f), null, false);
        UiFactory.CreateButton(screenRoot, "Back", "Back", new Vector2(0f, -140f), new Vector2(280f, 56f), () => Show(MenuScreen.Main));
        UiFactory.CreateText(screenRoot, "Hint", "Host and Join will open when co-op is ready.", 20, TextAnchor.MiddleCenter, new Vector2(0f, -220f), new Vector2(800f, 32f));
    }

    void BuildSettings()
    {
        UiFactory.CreateText(screenRoot, "Title", "Settings", 48, TextAnchor.MiddleCenter, new Vector2(0f, 300f), new Vector2(800f, 60f));

        UiFactory.CreateText(screenRoot, "VolumeLabel", "Master Volume", 22, TextAnchor.MiddleCenter, new Vector2(0f, 180f), new Vector2(400f, 30f));
        UiFactory.CreateSlider(screenRoot, "Volume", new Vector2(0f, 140f), new Vector2(420f, 24f), 0f, 1f, GameSettings.MasterVolume, GameSettings.SetMasterVolume);

        UiFactory.CreateText(screenRoot, "SensLabel", "Mouse Sensitivity", 22, TextAnchor.MiddleCenter, new Vector2(0f, 70f), new Vector2(400f, 30f));
        UiFactory.CreateSlider(screenRoot, "Sensitivity", new Vector2(0f, 30f), new Vector2(420f, 24f), 0.04f, 0.3f, GameSettings.MouseSensitivity, GameSettings.SetMouseSensitivity);

        string invertLabel = GameSettings.InvertY ? "Invert Y: On" : "Invert Y: Off";
        UiFactory.CreateButton(screenRoot, "InvertY", invertLabel, new Vector2(0f, -60f), new Vector2(280f, 56f), ToggleInvertY);
        UiFactory.CreateButton(screenRoot, "Back", "Back", new Vector2(0f, -180f), new Vector2(280f, 56f), () => Show(MenuScreen.Main));
    }

    void OnCharacterClicked(CharacterDefinition character)
    {
        var session = GameSession.Instance;
        var characters = session.Database.characters;
        previewIndex = IndexOfCharacter(characters, character);
        if (!SaveSystem.IsUnlocked(session.Save, character.id))
        {
            if (!session.TryUnlock(character))
            {
                Show(MenuScreen.CharacterSelect);
                if (summaryText != null)
                    summaryText.text = "Need " + character.unlockCost + " points to unlock " + character.displayName + ".";
                return;
            }
        }
        else
        {
            session.SelectCharacter(character);
        }

        Show(MenuScreen.CharacterSelect);
    }

    void ContinueRun()
    {
        if (!SaveSystem.HasSavedRun())
            return;
    }

    void ToggleInvertY()
    {
        GameSettings.SetInvertY(!GameSettings.InvertY);
        Show(MenuScreen.Settings);
    }

    void GoBack()
    {
        switch (screen)
        {
            case MenuScreen.SinglePlayer:
            case MenuScreen.Multiplayer:
            case MenuScreen.Settings:
                Show(MenuScreen.Main);
                break;
            case MenuScreen.CharacterSelect:
                Show(MenuScreen.SinglePlayer);
                break;
        }
    }

    static bool AnyAdvancePressed()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;
        return false;
    }

    static void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        var editorApp = System.Type.GetType("UnityEditor.EditorApplication, UnityEditor");
        if (editorApp != null)
            editorApp.GetProperty("isPlaying").SetValue(null, false);
#endif
    }
}
