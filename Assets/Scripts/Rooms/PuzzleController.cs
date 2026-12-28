using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PuzzleController : MonoBehaviour
{
    static readonly string[] ButtonNames = { "PuzzleButtonA", "PuzzleButtonB", "PuzzleButtonC", "PuzzleButtonD" };
    static readonly string[] SequenceNames = { "SequenceSealA", "SequenceSealB", "SequenceSealC", "SequenceSealD" };
    static readonly Color[] SequenceColors =
    {
        new Color(0.78f, 0.22f, 0.2f),
        new Color(0.22f, 0.42f, 0.82f),
        new Color(0.24f, 0.68f, 0.32f),
        new Color(0.86f, 0.74f, 0.22f)
    };

    RoomController room;
    PuzzleStyle style;
    readonly bool[] pressed = new bool[4];
    readonly List<int> sequence = new List<int>();
    int sequenceProgress;
    bool showingSequence;
    bool sequenceStarted;
    bool solved;
    Vector3 lastPlayer;
    bool hasLastPlayer;

    public bool ShowingSequence => showingSequence;
    public bool Solved => solved;

    public static PuzzleController Spawn(RoomController room)
    {
        var go = new GameObject("Puzzle");
        go.transform.SetParent(room.transform, false);
        var puzzle = go.AddComponent<PuzzleController>();
        puzzle.room = room;
        puzzle.style = room.PuzzleStyle;
        PlaceholderFactory.CreateWorldLabel(room.transform, HintFor(puzzle.style), new Color(1f, 0.9f, 0.45f), new Vector3(0f, 3.1f, 0f));
        if (puzzle.style == PuzzleStyle.Sequence)
            puzzle.BuildSequence();
        return puzzle;
    }

    static string HintFor(PuzzleStyle style)
    {
        switch (style)
        {
            case PuzzleStyle.Obby:
                return "Jump the narrow platforms and reach the gold pad";
            case PuzzleStyle.Sequence:
                return "Watch the seals, then step them in that order";
            case PuzzleStyle.Push:
                return "Push the crate onto the gold pad";
            default:
                return "Find and step on the four hidden seals";
        }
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
            if (goal != null && Vector3.Distance(Flat(player), Flat(goal.position)) <= 1.55f && player.y >= goal.position.y - 0.15f)
                Solve();
            lastPlayer = player;
            hasLastPlayer = true;
            return;
        }

        if (style == PuzzleStyle.Sequence)
        {
            UpdateSequence(player);
            lastPlayer = player;
            hasLastPlayer = true;
            return;
        }

        if (style == PuzzleStyle.Push)
        {
            UpdatePush(player);
            lastPlayer = player;
            hasLastPlayer = true;
            return;
        }

        for (int i = 0; i < ButtonNames.Length; i++)
            CheckButton(i, ButtonNames[i], player);
        if (pressed[0] && pressed[1] && pressed[2] && pressed[3])
            Solve();

        lastPlayer = player;
        hasLastPlayer = true;
    }

    void BuildSequence()
    {
        sequence.Clear();
        var pool = new List<int> { 0, 1, 2, 3 };
        while (pool.Count > 0)
        {
            int pick = Random.Range(0, pool.Count);
            sequence.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    void UpdateSequence(Vector3 player)
    {
        if (!sequenceStarted)
        {
            sequenceStarted = true;
            StartCoroutine(PlaySequence());
            return;
        }

        if (showingSequence)
            return;

        for (int i = 0; i < SequenceNames.Length; i++)
        {
            Transform seal = room.transform.Find(SequenceNames[i]);
            if (seal == null)
                continue;
            if (Vector3.Distance(Flat(player), Flat(seal.position)) > 1.2f)
                continue;
            if (hasLastPlayer && Vector3.Distance(Flat(lastPlayer), Flat(seal.position)) <= 1.2f)
                continue;

            if (sequence[sequenceProgress] != i)
            {
                sequenceProgress = 0;
                RunDirector.Instance?.Hud?.FlashMessage("Wrong seal. Watch the order again.");
                StartCoroutine(PlaySequence());
                return;
            }

            sequenceProgress++;
            PlaceholderFactory.ApplyColor(seal.gameObject, Color.white);
            RunDirector.Instance?.Hud?.FlashMessage("Seal " + sequenceProgress + " / " + sequence.Count);
            if (sequenceProgress >= sequence.Count)
                Solve();
            return;
        }
    }

    IEnumerator PlaySequence()
    {
        showingSequence = true;
        sequenceProgress = 0;
        ResetSequenceColors();
        yield return new WaitForSeconds(0.45f);
        for (int i = 0; i < sequence.Count; i++)
        {
            Transform seal = room.transform.Find(SequenceNames[sequence[i]]);
            if (seal != null)
                PlaceholderFactory.ApplyColor(seal.gameObject, Color.white);
            yield return new WaitForSeconds(0.5f);
            ResetSequenceColors();
            yield return new WaitForSeconds(0.18f);
        }

        showingSequence = false;
    }

    void ResetSequenceColors()
    {
        for (int i = 0; i < SequenceNames.Length; i++)
        {
            Transform seal = room.transform.Find(SequenceNames[i]);
            if (seal != null)
                PlaceholderFactory.ApplyColor(seal.gameObject, SequenceColors[i]);
        }
    }

    void UpdatePush(Vector3 player)
    {
        Transform crate = room.transform.Find("PushCrate");
        Transform goal = room.transform.Find("PushGoal");
        if (crate == null || goal == null)
            return;

        var mover = RunDirector.Instance.Player;
        Vector3 move = mover != null ? Flat(mover.LastPlanarMove) : Vector3.zero;
        Vector3 toCrate = Flat(crate.position - player);
        if (move.sqrMagnitude > 0.01f && toCrate.magnitude <= 1.55f && Vector3.Dot(move.normalized, toCrate.normalized) > 0.3f)
        {
            float speed = mover.Inventory != null ? mover.Inventory.MoveSpeed : mover.Definition.moveSpeed;
            Vector3 next = crate.position + move.normalized * speed * 0.82f * Time.deltaTime;
            next.x = Mathf.Clamp(next.x, room.Origin.x - RoomFactory.RoomWidth * 0.5f + 1.6f, room.Origin.x + RoomFactory.RoomWidth * 0.5f - 1.6f);
            next.z = Mathf.Clamp(next.z, room.Origin.z - RoomFactory.RoomLength * 0.5f + 2.2f, room.Origin.z + RoomFactory.RoomLength * 0.5f - 2.2f);
            next.y = crate.position.y;
            if (!Blocked(crate, next))
                crate.position = next;
        }

        if (Vector3.Distance(Flat(crate.position), Flat(goal.position)) <= 1.35f)
            Solve();
    }

    bool Blocked(Transform crate, Vector3 next)
    {
        Vector3 half = crate.localScale * 0.45f;
        Collider[] hits = Physics.OverlapBox(next, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit == null || hit.transform == crate || hit.transform.IsChildOf(crate))
                continue;
            if (hit.transform == room.transform || hit.transform.IsChildOf(room.transform) && hit.name.StartsWith("Floor"))
                continue;
            if (hit.GetComponent<CharacterController>() != null)
                continue;
            if (hit.name.StartsWith("Wall") || hit.name.StartsWith("PushWall") || hit.name.StartsWith("DropWall"))
                return true;
        }

        return false;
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
