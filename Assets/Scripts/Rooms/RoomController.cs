using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoomController : MonoBehaviour
{
    public RoomKind Kind { get; private set; }
    public PuzzleStyle PuzzleStyle { get; set; }
    public Transform PlayerSpawn { get; private set; }
    public Transform ExitPoint { get; private set; }
    public bool Cleared { get; private set; }
    public bool EncounterStarted { get; set; }
    public int WorldIndex { get; set; }
    public int RoomIndex { get; set; }
    public string BossId { get; set; }
    public Vector3 Origin { get; private set; }
    public readonly List<EnemyBrain> AliveEnemies = new List<EnemyBrain>();

    public BossController BossFight
    {
        get
        {
            foreach (var enemy in AliveEnemies)
            {
                if (enemy != null && enemy.IsBoss)
                    return enemy.GetComponent<BossController>();
            }

            return null;
        }
    }

    public bool IsChallengeRoom =>
        Kind == RoomKind.Combat || Kind == RoomKind.Puzzle || Kind == RoomKind.Empty || Kind == RoomKind.Treasure;

    GameObject dropWall;
    bool dropping;

    public void Configure(RoomKind kind, Transform spawn, Transform exit, GameObject wall, Vector3 origin)
    {
        Kind = kind;
        PlayerSpawn = spawn;
        ExitPoint = exit;
        dropWall = wall;
        Origin = origin;
        Cleared = false;
    }

    public void RegisterEnemy(EnemyBrain enemy)
    {
        AliveEnemies.Add(enemy);
        enemy.Health.Died += _ => OnEnemyDied(enemy);
    }

    void OnEnemyDied(EnemyBrain enemy)
    {
        AliveEnemies.Remove(enemy);
        if (Kind == RoomKind.Boss)
        {
            if (HasLivingBoss())
                return;

            DismissAdds();
            MarkCleared();
            return;
        }

        if (AliveEnemies.Count == 0)
            MarkCleared();
    }

    bool HasLivingBoss()
    {
        foreach (var enemy in AliveEnemies)
        {
            if (enemy != null && enemy.IsBoss && enemy.Health != null && !enemy.Health.IsDead)
                return true;
        }

        return false;
    }

    void DismissAdds()
    {
        var leftover = AliveEnemies.ToArray();
        AliveEnemies.Clear();
        foreach (var add in leftover)
        {
            if (add != null)
                Destroy(add.gameObject);
        }
    }

    public void MarkCleared()
    {
        if (Cleared)
            return;

        Cleared = true;
        DropWall();
        RunDirector.Instance?.HandleRoomCleared(this);
    }

    public void UnlockExit()
    {
        Cleared = true;
        DropWall();
    }

    public void DebugForceClear()
    {
        if (Cleared)
            return;

        if (Kind == RoomKind.Combat || Kind == RoomKind.Boss)
        {
            var enemies = AliveEnemies.ToArray();
            foreach (var enemy in enemies)
            {
                if (enemy != null && enemy.Health != null && !enemy.Health.IsDead)
                    enemy.Health.ApplyDamage(9999f, true);
            }
            return;
        }

        MarkCleared();
    }

    public bool Contains(Vector3 position)
    {
        Vector3 local = position - Origin;
        float halfX = RoomFactory.RoomWidth * 0.5f - 0.4f;
        float halfZ = RoomFactory.RoomLength * 0.5f - 0.4f;
        return Mathf.Abs(local.x) <= halfX && Mathf.Abs(local.z) <= halfZ + 1.2f;
    }

    void DropWall()
    {
        if (dropWall == null || dropping)
            return;

        dropping = true;
        StartCoroutine(AnimateDrop());
    }

    IEnumerator AnimateDrop()
    {
        Vector3 start = dropWall.transform.localPosition;
        Vector3 end = start + Vector3.down * 3.4f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2.4f;
            dropWall.transform.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        dropWall.SetActive(false);
        RunDirector.Instance?.RebuildNavMesh();
    }
}
