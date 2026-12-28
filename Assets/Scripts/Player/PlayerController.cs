using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public CharacterController Controller { get; private set; }
    public ThirdPersonCamera CameraRig { get; private set; }
    public PlayerCombat Combat { get; private set; }
    public PlayerInventory Inventory { get; private set; }
    public Health Health { get; private set; }
    public PlayerAbilities Abilities { get; private set; }
    public CharacterDefinition Definition { get; private set; }

    float gravity = -24f;
    float jumpSpeed = 9.2f;
    float verticalVelocity;
    bool dead;
    public bool IsGrounded => Controller != null && Controller.isGrounded;
    public bool BotControlled { get; set; }
    public Vector3 BotWorldMove { get; set; }
    public Vector3 BotLook { get; set; }
    public bool BotJump { get; set; }
    public Vector3 LastPlanarMove { get; private set; }

    public void Initialize(CharacterDefinition definition, ThirdPersonCamera cameraRig)
    {
        Definition = definition;
        CameraRig = cameraRig;
        Controller = GetComponent<CharacterController>();
        Combat = GetComponent<PlayerCombat>();
        Inventory = GetComponent<PlayerInventory>();
        Abilities = GetComponent<PlayerAbilities>();
        Health = GetComponent<Health>();
        Health.Died += OnDied;
        var heroAnimator = GetComponent<HeroAnimator>() ?? gameObject.AddComponent<HeroAnimator>();
        heroAnimator.Bind();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (dead || Controller == null)
            return;

        bool menuOpen = RunDirector.Instance != null && RunDirector.Instance.Hud != null && RunDirector.Instance.Hud.BlocksGameplayInput;
        Vector3 planar = Vector3.zero;
        if (BotControlled)
        {
            planar = BotWorldMove;
            planar.y = 0f;
        }
        else if (!menuOpen && (Abilities == null || !Abilities.IsBusy))
        {
            Vector2 moveInput = ReadMove();
            if (CameraRig != null)
                planar = CameraRig.PlanarForward * moveInput.y + CameraRig.PlanarRight * moveInput.x;
        }

        if (planar.sqrMagnitude > 1f)
            planar.Normalize();
        LastPlanarMove = planar;

        Vector3 lookSource = BotControlled && BotLook.sqrMagnitude > 0.01f ? BotLook : planar;
        lookSource.y = 0f;
        if (Combat != null && Combat.IsAttacking)
        {
            Combat.RefreshAim();
            Combat.FaceAim(false);
        }
        else if (lookSource.sqrMagnitude > 0.01f)
        {
            Quaternion look = Quaternion.LookRotation(lookSource, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 12f * Time.deltaTime);
        }
        else if (Combat != null && Combat.IsBlocking)
        {
            Vector3 blockLook = BotControlled && BotLook.sqrMagnitude > 0.01f
                ? BotLook
                : CameraRig != null ? CameraRig.PlanarForward : transform.forward;
            blockLook.y = 0f;
            if (blockLook.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(blockLook, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }
        }

        if (Controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        bool jumpPressed = BotControlled
            ? BotJump
            : !menuOpen && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (!menuOpen && Controller.isGrounded && jumpPressed)
            verticalVelocity = jumpSpeed;
        if (BotControlled)
            BotJump = false;
        verticalVelocity += gravity * Time.deltaTime;

        float speed = Inventory != null ? Inventory.MoveSpeed : Definition.moveSpeed;
        Vector3 velocity = planar * speed + Vector3.up * verticalVelocity;
        Controller.Move(velocity * Time.deltaTime);
    }

    static Vector2 ReadMove()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        Vector2 move = Vector2.zero;
        if (keyboard.wKey.isPressed) move.y += 1f;
        if (keyboard.sKey.isPressed) move.y -= 1f;
        if (keyboard.dKey.isPressed) move.x += 1f;
        if (keyboard.aKey.isPressed) move.x -= 1f;
        return move;
    }

    void OnDied(Health health)
    {
        dead = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RunDirector.Instance?.HandlePlayerDeath();
    }
}
