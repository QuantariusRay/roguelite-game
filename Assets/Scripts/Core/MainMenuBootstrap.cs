using UnityEngine;

public class MainMenuBootstrap : MonoBehaviour
{
    void Awake()
    {
        if (FindAnyObjectByType<MainMenuController>() == null)
            gameObject.AddComponent<MainMenuController>();
        WatchRunBot.Ensure();
    }
}
