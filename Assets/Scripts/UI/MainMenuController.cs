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
        screen = next;
        if (next == MenuScreen.Main)
            splashSeen = true;

        foreach (Transform child in screenRoot)
            Destroy(child.gameObject);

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
        UiFactory.CreateText(screenRoot, "Title", "Choose Your Fighter", 46, TextAnchor.MiddleCenter, new Vector2(0f, 360f), new Vector2(900f, 60f));
        pointsText = UiFactory.CreateText(screenRoot, "Points", "Points: " + session.Save.totalPoints, 24, TextAnchor.MiddleCenter, new Vector2(0f, 310f), new Vector2(500f, 32f));
        summaryText = UiFactory.CreateText(screenRoot, "Summary", "", 20, TextAnchor.MiddleCenter, new Vector2(0f, 274f), new Vector2(900f, 30f));

        var characters = session.Database.characters;
        for (int i = 0; i < characters.Length; i++)
        {
            var character = characters[i];
            bool unlocked = SaveSystem.IsUnlocked(session.Save, character.id);
            bool selected = session.SelectedCharacter != null && session.SelectedCharacter.id == character.id;
            string label = character.displayName;
            if (!unlocked)
                label += "  [" + character.unlockCost + "]";
            else if (selected)
                label += "  (Selected)";

            float y = 160f - i * 100f;
            UiFactory.CreateButton(screenRoot, character.id, label, new Vector2(0f, y), new Vector2(520f, 64f), () => OnCharacterClicked(character));
            UiFactory.CreateText(screenRoot, character.id + "Desc", character.description, 18, TextAnchor.MiddleCenter, new Vector2(0f, y - 40f), new Vector2(760f, 28f));
        }

        UiFactory.CreateButton(screenRoot, "Start", "Start Run", new Vector2(0f, -280f), new Vector2(280f, 60f), () => GameSession.Instance.StartRun());
        UiFactory.CreateButton(screenRoot, "Back", "Back", new Vector2(0f, -360f), new Vector2(220f, 50f), () => Show(MenuScreen.SinglePlayer));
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
        if (!SaveSystem.IsUnlocked(session.Save, character.id))
        {
            if (!session.TryUnlock(character))
            {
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
