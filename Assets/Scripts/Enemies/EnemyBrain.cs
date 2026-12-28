using UnityEngine;
using UnityEngine.AI;

public class EnemyBrain : MonoBehaviour
{
    public Health Health { get; private set; }
    public EnemyDefinition Definition { get; private set; }
    public ModifierDefinition Modifier { get; private set; }
    public bool IsBoss { get; private set; }
    public string DisplayName { get; private set; }
    public RoomController HomeRoom => homeRoom;
    public bool IsTelegraphing => telegraphing;
    public bool IsAttacking => attackActiveTimer > 0f;

    NavMeshAgent agent;
    Transform player;
    PlayerCombat playerCombat;
    RoomController homeRoom;
    Renderer[] renderers;
    Color[] baseColors;
    MaterialPropertyBlock tintBlock;

    float attackDamage;
    float attackCooldown;
    float telegraphDuration;
    float bodyScale = 1f;
    float cooldownTimer;
    float telegraphTimer;
    float stunTimer;
    float attackActiveTimer;
    bool telegraphing;
    bool dying;
    bool hitThisSwing;
    Vector3 lungeDirection;

    public void Initialize(EnemyDefinition definition, ModifierDefinition modifier, Transform playerTransform, bool isBoss, string displayName, float healthMultiplier, float damageMultiplier, float scaleMultiplier, Color? overrideColor, RoomController room = null)
    {
        Definition = definition;
        Modifier = modifier;
        player = playerTransform;
        homeRoom = room;
        playerCombat = player != null ? player.GetComponent<PlayerCombat>() : null;
        IsBoss = isBoss;
        DisplayName = displayName;

        float health = definition.maxHealth * healthMultiplier * (modifier != null ? modifier.healthMultiplier : 1f);
        float moveSpeed = definition.moveSpeed * (modifier != null ? modifier.speedMultiplier : 1f);
        attackDamage = definition.attackDamage * damageMultiplier * (modifier != null ? modifier.damageMultiplier : 1f);
        attackCooldown = definition.attackCooldown / (modifier != null ? modifier.attackSpeedMultiplier : 1f);
        telegraphDuration = definition.telegraphDuration / (modifier != null ? modifier.attackSpeedMultiplier : 1f);
        bodyScale = Mathf.Max(1f, scaleMultiplier) * Mathf.Max(definition.scale.x, definition.scale.z);

        Health = gameObject.AddComponent<Health>();
        Health.Configure(health);
        Health.Died += OnDied;

        agent = gameObject.AddComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.angularSpeed = 360f;
        agent.acceleration = 18f;
        agent.stoppingDistance = definition.attackKind == AttackKind.RangedBolt ? 6.5f : 1.4f;
        agent.radius = 0.4f * scaleMultiplier;
        agent.height = 2f * scaleMultiplier;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        var collider = gameObject.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1f * scaleMultiplier, 0f);
        collider.height = 2f * scaleMultiplier;
        collider.radius = 0.4f * scaleMultiplier;

        Color body = overrideColor ?? definition.bodyColor;
        if (modifier != null)
            body = Color.Lerp(body, modifier.tint, 0.45f);

        Vector3 visualScale = Vector3.Scale(definition.scale * scaleMultiplier, modifier != null ? modifier.scaleMultiplier : Vector3.one);
        var visual = EnemyVisual.Create(definition, modifier, isBoss, displayName, visualScale, body);
        if (visual == null)
            visual = PlaceholderFactory.CreateHumanoid("Visual", body, visualScale, definition.attackKind != AttackKind.RangedBolt, Color.gray);
        visual.transform.SetParent(transform, false);
        visual.transform.localRotation = EnemyVisual.FacingRotation;
        visual.transform.localPosition = new Vector3(0f, visual.transform.localPosition.y, 0f);

        float visualHeight = EnemyVisual.Height(visual, 2.2f * scaleMultiplier);
        var barGo = new GameObject("HealthBar");
        barGo.transform.SetParent(transform, false);
        barGo.transform.localPosition = new Vector3(0f, visualHeight + 0.28f, 0f);
        var bar = barGo.AddComponent<EnemyHealthBar>();
        bar.Bind(Health, isBoss ? 1.8f : 1.15f);

        renderers = visual.GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        tintBlock = new MaterialPropertyBlock();
        for (int i = 0; i < renderers.Length; i++)
            baseColors[i] = ReadColor(renderers[i]);

        string labelText = modifier != null ? modifier.displayName + " " + displayName : displayName;
        PlaceholderFactory.CreateWorldLabel(transform, labelText, modifier != null ? modifier.tint : Color.white, new Vector3(0f, visualHeight + 0.55f, 0f));
        cooldownTimer = Random.Range(0.2f, 0.8f);
    }

    void Update()
    {
        if (dying || Health == null || Health.IsDead || player == null)
            return;

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (agent.enabled)
                agent.isStopped = true;
            SetTelegraph(false);
            return;
        }

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        float distance = Vector3.Distance(Flat(transform.position), Flat(player.position));
        bool canSee = IsBoss || distance <= Definition.aggroRange;
        bool hasLos = CombatQuery.HasLineOfSight(transform.position + Vector3.up * 1.4f, player.position + Vector3.up * 1.1f, transform, player);

        if (telegraphing)
        {
            telegraphTimer -= Time.deltaTime;
            FacePlayer();
            if (agent.enabled)
                agent.isStopped = true;
            SetTelegraph(true);
            if (telegraphTimer <= 0f)
                ExecuteAttack();
            return;
        }

        if (attackActiveTimer > 0f)
        {
            attackActiveTimer -= Time.deltaTime;
            if (Definition.attackKind == AttackKind.Lunge)
                transform.position += lungeDirection * (10f * Time.deltaTime);
            if (Definition.attackKind != AttackKind.RangedBolt)
                TryHitPlayer();
            return;
        }

        SetTelegraph(false);
        if (!canSee)
        {
            if (agent.enabled)
                agent.isStopped = true;
            return;
        }

        if (agent.enabled)
            agent.isStopped = false;

        if (agent.enabled && agent.isOnNavMesh)
            agent.SetDestination(player.position);

        bool canAttack = canSee && distance <= EngageRange() && cooldownTimer <= 0f;
        if (Definition.attackKind == AttackKind.RangedBolt)
            canAttack = canAttack && hasLos;
        if (canAttack)
            BeginTelegraph();
    }

    void BeginTelegraph()
    {
        telegraphing = true;
        telegraphTimer = telegraphDuration;
        FacePlayer();
    }

    float EngageRange()
    {
        if (Definition.attackKind == AttackKind.RangedBolt || Definition.attackKind == AttackKind.Lunge)
            return Definition.attackRange;

        float reach = 1.88f * bodyScale;
        return Mathf.Min(Definition.attackRange, reach);
    }

    void ExecuteAttack()
    {
        telegraphing = false;
        SetTelegraph(false);
        cooldownTimer = attackCooldown;
        FacePlayer();

        if (Definition.attackKind == AttackKind.RangedBolt)
        {
            Vector3 origin = transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
            Vector3 target = player.position + Vector3.up * 1.1f;
            if (!CombatQuery.HasLineOfSight(origin, target, transform, player))
                return;

            Vector3 direction = (target - origin).normalized;
            Projectile.Spawn(origin, direction, attackDamage, this);
            attackActiveTimer = 0.28f;
            return;
        }

        hitThisSwing = false;
        attackActiveTimer = Definition.attackKind == AttackKind.Lunge ? 0.34f : 0.3f;
        lungeDirection = transform.forward;
        TryHitPlayer();
    }

    void TryHitPlayer()
    {
        if (playerCombat == null || hitThisSwing || player == null)
            return;
        if (!WeaponHitsPlayer())
            return;

        hitThisSwing = true;
        float dealt = playerCombat.ReceiveAttack(attackDamage, this);
        if (dealt > 0f && Definition.kind == EnemyKind.Vampire && Health != null)
            Health.Heal(dealt);
        attackActiveTimer = 0f;
    }

    bool WeaponHitsPlayer()
    {
        var controller = player.GetComponent<CharacterController>();
        Bounds playerBounds = controller != null
            ? controller.bounds
            : new Bounds(player.position + Vector3.up, new Vector3(0.8f, 2f, 0.8f));
        playerBounds.Expand(0.16f);

        Transform weapon = FindWeapon();
        if (weapon != null)
        {
            var renderers = weapon.GetComponentsInChildren<Renderer>();
            bool foundBounds = false;
            Bounds weaponBounds = new Bounds(weapon.position, Vector3.one * 0.2f);
            foreach (var renderer in renderers)
            {
                if (renderer == null || !renderer.enabled)
                    continue;
                if (!foundBounds)
                {
                    weaponBounds = renderer.bounds;
                    foundBounds = true;
                }
                else
                {
                    weaponBounds.Encapsulate(renderer.bounds);
                }
            }

            if (foundBounds)
            {
                weaponBounds.Expand(0.22f);
                if (weaponBounds.Intersects(playerBounds))
                    return CombatQuery.HasLineOfSight(weapon.position, player.position + Vector3.up * 1.1f, transform, player);

                Vector3 closest = weaponBounds.ClosestPoint(playerBounds.center);
                if (Vector3.Distance(closest, playerBounds.ClosestPoint(closest)) <= 0.28f)
                    return CombatQuery.HasLineOfSight(weapon.position, player.position + Vector3.up * 1.1f, transform, player);
            }
        }

        Vector3 strike = transform.position + Vector3.up * 1.05f + transform.forward * 0.95f;
        if (!playerBounds.Contains(strike) && Vector3.Distance(Flat(strike), Flat(player.position)) > 0.85f)
            return false;
        if (Definition.attackKind != AttackKind.Lunge)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f && Vector3.Dot(transform.forward, toPlayer.normalized) < 0.2f)
                return false;
        }

        return CombatQuery.HasLineOfSight(transform.position + Vector3.up * 1.2f, player.position + Vector3.up * 1.1f, transform, player);
    }

    Transform FindWeapon()
    {
        foreach (var child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Weapon")
                return child;
        }

        return null;
    }

    public void Stun(float duration)
    {
        stunTimer = Mathf.Max(stunTimer, duration);
        telegraphing = false;
        attackActiveTimer = 0f;
        hitThisSwing = false;
        SetTelegraph(false);
    }

    void FacePlayer()
    {
        Vector3 look = player.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 10f * Time.deltaTime);
    }

    void SetTelegraph(bool active)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            Color color = active ? Color.Lerp(baseColors[i], Color.red, 0.65f) : baseColors[i];
            renderers[i].GetPropertyBlock(tintBlock);
            tintBlock.SetColor("_BaseColor", color);
            tintBlock.SetColor("_Color", color);
            renderers[i].SetPropertyBlock(tintBlock);
        }
    }

    static Color ReadColor(Renderer renderer)
    {
        if (renderer == null)
            return Color.white;

        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        if (block.HasProperty("_BaseColor"))
            return block.GetColor("_BaseColor");
        if (block.HasProperty("_Color"))
            return block.GetColor("_Color");

        if (renderer.sharedMaterial == null)
            return Color.white;
        if (renderer.sharedMaterial.HasProperty("_BaseColor"))
            return renderer.sharedMaterial.GetColor("_BaseColor");
        if (renderer.sharedMaterial.HasProperty("_Color"))
            return renderer.sharedMaterial.GetColor("_Color");
        return Color.white;
    }

    void OnDied(Health health)
    {
        if (dying)
            return;

        dying = true;
        if (agent != null)
            agent.enabled = false;
        RunDirector.Instance?.HandleEnemyKilled(this);
        Destroy(gameObject, 0.05f);
    }

    static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }
}
