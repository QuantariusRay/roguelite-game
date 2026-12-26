using UnityEngine;
using UnityEngine.InputSystem;

public class StartGate : MonoBehaviour
{
    RoomController room;
    Transform button;
    bool opened;

    public bool Opened => opened;

    public static StartGate Spawn(RoomController room)
    {
        var go = new GameObject("StartGate");
        go.transform.SetParent(room.transform, false);
        var gate = go.AddComponent<StartGate>();
        gate.room = room;
        gate.button = room.transform.Find("StartButton");
        PlaceholderFactory.CreateWorldLabel(room.transform, "Step on the seal or press E at the door", new Color(1f, 0.9f, 0.45f), new Vector3(0f, 3.1f, 6.5f));
        return gate;
    }

    public void Open()
    {
        if (opened || room == null)
            return;

        opened = true;
        room.UnlockExit();
        RunDirector.Instance?.NotifyStartOpened(room);
    }

    void Update()
    {
        if (opened || room == null)
            return;

        var director = RunDirector.Instance;
        var player = director != null ? director.Player : null;
        if (player == null)
            return;
        if (director.Hud != null && director.Hud.MenuOpen)
            return;

        if (button != null)
        {
            Vector3 delta = player.transform.position - button.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= 1.5f * 1.5f)
            {
                Open();
                return;
            }
        }

        var keyboard = Keyboard.current;
        bool interact = keyboard != null && keyboard.eKey.wasPressedThisFrame;
        if (!interact || room.ExitPoint == null)
            return;

        Vector3 toDoor = player.transform.position - room.ExitPoint.position;
        toDoor.y = 0f;
        if (toDoor.sqrMagnitude <= 3.4f * 3.4f)
            Open();
    }
}
