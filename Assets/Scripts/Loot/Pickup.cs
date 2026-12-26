using UnityEngine;

public class Pickup : MonoBehaviour
{
    public enum PickupType
    {
        Souls,
        Weapon,
        Item
    }

    PickupType type;
    int souls;
    WeaponDefinition weapon;
    ItemDefinition item;
    float bob;
    float pickupReadyTime;
    bool taken;

    public PickupType Type => type;

    public static Pickup SpawnSouls(Vector3 position, int amount)
    {
        var pickup = CreateBase(position, new Color(0.95f, 0.85f, 0.25f), PrimitiveType.Cylinder);
        pickup.type = PickupType.Souls;
        pickup.souls = amount;
        pickup.transform.localScale = new Vector3(0.35f, 0.08f, 0.35f);
        pickup.FitTrigger(1.1f);
        return pickup;
    }

    public static Pickup SpawnWeapon(Vector3 position, WeaponDefinition weapon)
    {
        var pickup = CreateBase(position, weapon.bladeColor, PrimitiveType.Cube);
        pickup.type = PickupType.Weapon;
        pickup.weapon = weapon;
        pickup.transform.localScale = new Vector3(0.15f, 0.15f, 0.9f);
        pickup.FitTrigger(1.2f);
        PlaceholderFactory.CreateWorldLabel(pickup.transform, weapon.displayName + "  " + weapon.damage.ToString("0") + " dmg", Color.white, new Vector3(0f, 1.4f, 0f));
        return pickup;
    }

    public static Pickup SpawnItem(Vector3 position, ItemDefinition item)
    {
        var pickup = CreateBase(position, item.color, PrimitiveType.Sphere);
        pickup.type = PickupType.Item;
        pickup.item = item;
        pickup.transform.localScale = Vector3.one * 0.4f;
        pickup.FitTrigger(1.15f);
        PlaceholderFactory.CreateWorldLabel(pickup.transform, item.displayName, Color.white, new Vector3(0f, 1.4f, 0f));
        return pickup;
    }

    public void DelayPickup(float seconds)
    {
        pickupReadyTime = Time.time + Mathf.Max(0f, seconds);
    }

    static Pickup CreateBase(Vector3 position, Color color, PrimitiveType primitive)
    {
        var go = GameObject.CreatePrimitive(primitive);
        go.name = "Pickup";
        go.transform.position = position + Vector3.up * 0.5f;
        Object.Destroy(go.GetComponent<Collider>());
        var collider = go.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 0.8f;
        PlaceholderFactory.ApplyColor(go, color);
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        return go.AddComponent<Pickup>();
    }

    void FitTrigger(float worldRadius)
    {
        var collider = GetComponent<SphereCollider>();
        if (collider == null)
            return;

        Vector3 scale = transform.localScale;
        float maxScale = Mathf.Max(0.05f, Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z))));
        collider.radius = worldRadius / maxScale;
    }

    void Update()
    {
        bob += Time.deltaTime * 3f;
        transform.position += Vector3.up * Mathf.Sin(bob) * 0.0025f;
        transform.Rotate(Vector3.up, 70f * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    void OnTriggerStay(Collider other)
    {
        TryCollect(other);
    }

    void TryCollect(Collider other)
    {
        if (taken || Time.time < pickupReadyTime)
            return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player == null)
            return;

        bool collected = true;
        switch (type)
        {
            case PickupType.Souls:
                player.Inventory.AddSouls(souls);
                break;
            case PickupType.Weapon:
                collected = player.Inventory.AddWeapon(weapon);
                break;
            case PickupType.Item:
                collected = player.Inventory.AddItem(item);
                break;
        }

        if (!collected)
        {
            RunDirector.Instance?.Hud?.FlashMessage("Bag full");
            pickupReadyTime = Time.time + 0.8f;
            return;
        }

        taken = true;
        RunDirector.Instance?.Hud?.Refresh();
        Destroy(gameObject);
    }
}
