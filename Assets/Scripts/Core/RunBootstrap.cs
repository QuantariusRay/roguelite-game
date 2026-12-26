using UnityEngine;

public class RunBootstrap : MonoBehaviour
{
    void Start()
    {
        var session = GameSession.Instance;
        if (session == null)
        {
            var go = new GameObject("GameSession");
            session = go.AddComponent<GameSession>();
        }

        if (Camera.main == null)
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
        }

        WatchRunBot.Ensure();
        var director = gameObject.GetComponent<RunDirector>() ?? gameObject.AddComponent<RunDirector>();
        var character = session.SelectedCharacter != null ? session.SelectedCharacter : session.Database.characters[0];
        director.Begin(session.Database, character);
    }
}
