using UnityEngine;

public class EnemyHealthBar : MonoBehaviour
{
    Health health;
    Transform fill;
    float width = 1.1f;

    public void Bind(Health target, float barWidth)
    {
        health = target;
        width = barWidth;
        Build();
        health.Changed += OnChanged;
        Refresh();
    }

    void Build()
    {
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "BarBack";
        back.transform.SetParent(transform, false);
        back.transform.localScale = new Vector3(width, 0.1f, 0.08f);
        Object.Destroy(back.GetComponent<Collider>());
        PlaceholderFactory.ApplyColor(back, new Color(0.12f, 0.12f, 0.12f));

        var front = GameObject.CreatePrimitive(PrimitiveType.Cube);
        front.name = "BarFill";
        front.transform.SetParent(transform, false);
        front.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        front.transform.localScale = new Vector3(width, 0.08f, 0.08f);
        Object.Destroy(front.GetComponent<Collider>());
        PlaceholderFactory.ApplyColor(front, new Color(0.85f, 0.18f, 0.18f));
        fill = front.transform;
        gameObject.AddComponent<WorldBillboard>();
    }

    void OnChanged(Health _)
    {
        Refresh();
    }

    void Refresh()
    {
        if (health == null || fill == null)
            return;

        float ratio = health.MaxHealth <= 0f ? 0f : Mathf.Clamp01(health.CurrentHealth / health.MaxHealth);
        fill.localScale = new Vector3(width * ratio, 0.08f, 0.08f);
        fill.localPosition = new Vector3((-width * 0.5f) + (width * ratio * 0.5f), 0f, -0.02f);
    }

    void OnDestroy()
    {
        if (health != null)
            health.Changed -= OnChanged;
    }
}
