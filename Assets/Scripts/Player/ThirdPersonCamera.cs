using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);
    public float distance = 5.2f;
    public float minPitch = -25f;
    public float maxPitch = 55f;
    public float sensitivity = 0.12f;

    float yaw;
    float pitch = 12f;

    public Vector3 PlanarForward
    {
        get
        {
            var forward = transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }
    }

    public Vector3 PlanarRight
    {
        get
        {
            var right = transform.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        var mouse = Mouse.current;
        var follow = target != null ? target.GetComponent<PlayerController>() : null;
        if (WatchRunBot.Active || (follow != null && follow.BotControlled))
        {
            yaw = target.eulerAngles.y;
            pitch = 16f;
        }
        else if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue();
            float lookSensitivity = GameSettings.MouseSensitivity;
            yaw += delta.x * lookSensitivity;
            pitch += (GameSettings.InvertY ? delta.y : -delta.y) * lookSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + pivotOffset;
        Vector3 desired = pivot - rotation * Vector3.forward * distance;

        if (Physics.SphereCast(pivot, 0.2f, (desired - pivot).normalized, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != target && !hit.transform.IsChildOf(target))
                desired = hit.point + hit.normal * 0.2f;
        }

        transform.position = desired;
        transform.rotation = rotation;
    }
}
