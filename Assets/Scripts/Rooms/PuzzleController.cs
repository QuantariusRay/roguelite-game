using UnityEngine;

public class PuzzleController : MonoBehaviour
{
    RoomController room;
    PuzzleStyle style;
    readonly bool[] pressed = new bool[3];
    bool solved;

    public static PuzzleController Spawn(RoomController room)
    {
        var go = new GameObject("Puzzle");
        go.transform.SetParent(room.transform, false);
        var puzzle = go.AddComponent<PuzzleController>();
        puzzle.room = room;
        puzzle.style = room.PuzzleStyle;
        string hint = puzzle.style == PuzzleStyle.Obby
            ? "Jump the platforms and reach the gold pad"
            : "Find and step on the three hidden seals";
        PlaceholderFactory.CreateWorldLabel(room.transform, hint, new Color(1f, 0.9f, 0.45f), new Vector3(0f, 3.1f, 0f));
        return puzzle;
    }

    public void Solve()
    {
        if (solved || room == null)
            return;

        solved = true;
        room.MarkCleared();
        RunDirector.Instance?.Hud?.FlashMessage("Puzzle solved. Next room is open.");
    }

    void Update()
    {
        if (solved || room == null || RunDirector.Instance == null || RunDirector.Instance.Player == null)
            return;
        if (RunDirector.Instance.CurrentRoom != room)
            return;

        Vector3 player = RunDirector.Instance.Player.transform.position;
        if (style == PuzzleStyle.Obby)
        {
            Transform goal = room.transform.Find("ObbyGoal");
            if (goal != null && Vector3.Distance(Flat(player), Flat(goal.position)) <= 1.8f && player.y >= goal.position.y - 0.2f)
                Solve();
            return;
        }

        CheckButton(0, "PuzzleButtonA", player);
        CheckButton(1, "PuzzleButtonB", player);
        CheckButton(2, "PuzzleButtonC", player);
        if (pressed[0] && pressed[1] && pressed[2])
            Solve();
    }

    void CheckButton(int index, string name, Vector3 player)
    {
        if (pressed[index])
            return;

        Transform button = room.transform.Find(name);
        if (button == null)
            return;
        if (Vector3.Distance(Flat(player), Flat(button.position)) > 1.15f)
            return;

        pressed[index] = true;
        PlaceholderFactory.ApplyColor(button.gameObject, new Color(0.95f, 0.82f, 0.28f));
        RunDirector.Instance?.Hud?.FlashMessage("Seal activated");
    }

    static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }
}
