using System.Collections.Generic;
using UnityEngine;

public static class ItemIcons
{
    public const string ResourceFolder = "ItemIcons";
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cache.Clear();
    }

    public static Sprite Get(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        if (cache.TryGetValue(id, out Sprite cached))
            return cached;

        Sprite sprite = Resources.Load<Sprite>(ResourceFolder + "/" + id);
        if (sprite == null)
        {
            var texture = Resources.Load<Texture2D>(ResourceFolder + "/" + id);
            if (texture != null)
                sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        cache[id] = sprite;
        return sprite;
    }

    public static Sprite Get(PlayerInventory.BagEntry entry)
    {
        if (entry == null || entry.IsEmpty)
            return null;

        Sprite rendered = ItemIconStudio.Get(entry);
        if (rendered != null)
            return rendered;
        if (entry.Weapon != null)
            return Get(entry.Weapon.id);
        if (entry.Item != null)
            return Get(entry.Item.id);
        return null;
    }

    public static Sprite LoadUi(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        Sprite sprite = Resources.Load<Sprite>("Ui/" + name);
        if (sprite != null)
            return sprite;

        var texture = Resources.Load<Texture2D>("Ui/" + name);
        if (texture == null)
            return null;
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }
}
