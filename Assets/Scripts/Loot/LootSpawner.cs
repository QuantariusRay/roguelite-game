using UnityEngine;

public static class LootSpawner
{
    public static void SpawnDrops(Vector3 position, int souls)
    {
        Pickup.SpawnSouls(position, souls);
    }
}
