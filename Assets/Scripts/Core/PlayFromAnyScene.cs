using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayFromAnyScene
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureSceneBootstrap()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "MainMenu" && Object.FindAnyObjectByType<MainMenuBootstrap>() == null && Object.FindAnyObjectByType<MainMenuController>() == null)
        {
            var go = new GameObject("MainMenuBootstrap");
            go.AddComponent<MainMenuBootstrap>();
        }
        else if (scene == "Run" && Object.FindAnyObjectByType<RunBootstrap>() == null)
        {
            var go = new GameObject("RunBootstrap");
            go.AddComponent<RunBootstrap>();
        }
        else if (scene == "SampleScene")
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
