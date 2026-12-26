using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class WatchRunLauncher
{
    const string FlagPath = "Temp/watch-run.flag";

    static WatchRunLauncher()
    {
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!File.Exists(FlagPath))
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;
        if (EditorApplication.isPlaying)
        {
            FocusGameView();
            EditorApplication.isPaused = false;
            return;
        }

        if (!File.Exists("Assets/Scenes/MainMenu.unity"))
            return;

        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        FocusGameView();
        EditorApplication.isPlaying = true;
        Debug.Log("Watch run starting in the Game view.");
    }

    static void FocusGameView()
    {
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType == null)
            return;

        var window = EditorWindow.GetWindow(gameViewType);
        window.Focus();
        window.Repaint();
    }
}
