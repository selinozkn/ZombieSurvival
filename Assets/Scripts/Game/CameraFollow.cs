using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    [Header("Hedef")]
    public Transform target;
    public string playerTag = "Player";

    [Header("Kamera Mesafe ve Bakış Ayarları")]
    public float distance = 5.5f;
    public float heightOffset = 1.6f;
    public float lookAtHeight = 1.4f;
    public float followSmoothSpeed = 12f;

    [Header("Kamera Sarsıntısı (Shake)")]
    private float shakeTimer;
    private float shakeIntensity;

    [Header("Sağ Tık ile Döndürme Ayarları")]
    public float mouseSensitivityX = 0.18f;
    public float mouseSensitivityY = 0.14f;
    public float minPitch = -15f;
    public float maxPitch = 65f;
    public float yaw = 0f;
    public float pitch = 20f;

    [Header("Duvar / Engel Çarpışma Koruması")]
    public bool avoidObstacles = true;
    public LayerMask obstacleLayer;
    public float collisionBuffer = 0.3f;

    private bool isInitialized;
    private bool snapToTargetNextFrame;

    private void LateUpdate()
    {
        if (target == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                target = playerObj.transform;
            }
            else
            {
                return;
            }
        }

        if (!isInitialized)
        {
            Vector3 startAngles = transform.eulerAngles;
            yaw = startAngles.y;
            pitch = Mathf.Clamp(startAngles.x > 180f ? startAngles.x - 360f : startAngles.x, minPitch, maxPitch);
            isInitialized = true;
        }

        HandleRightClickOrbit();

        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * heightOffset;
        Vector3 desiredOffset = orbitRotation * new Vector3(0f, 0f, -distance);
        Vector3 desiredPosition = pivot + desiredOffset;

        if (avoidObstacles)
        {
            Vector3 rayOrigin = target.position + Vector3.up * lookAtHeight;
            Vector3 dir = desiredPosition - rayOrigin;
            float dist = dir.magnitude;

            if (dist > 0.01f && Physics.Raycast(rayOrigin, dir.normalized, out RaycastHit hit, dist, obstacleLayer, QueryTriggerInteraction.Ignore))
            {
                desiredPosition = rayOrigin + dir.normalized * Mathf.Max(0.5f, hit.distance - collisionBuffer);
            }
        }

        if (snapToTargetNextFrame)
        {
            transform.position = desiredPosition;
            snapToTargetNextFrame = false;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, desiredPosition, followSmoothSpeed * Time.deltaTime);
        }

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            transform.position += Random.insideUnitSphere * shakeIntensity;
            if (shakeTimer <= 0f)
            {
                shakeIntensity = 0f;
            }
        }

        Vector3 lookPoint = target.position + Vector3.up * lookAtHeight;
        transform.LookAt(lookPoint);
    }

    public void SetOrbitAndSnap(float newYaw, float newPitch)
    {
        yaw = newYaw;
        pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
        isInitialized = true;
        snapToTargetNextFrame = true;
    }

    public void TriggerShake(float intensity, float duration)
    {
        if (intensity > shakeIntensity || shakeTimer <= 0f)
        {
            shakeIntensity = intensity;
        }
        shakeTimer = Mathf.Max(shakeTimer, duration);
    }

    private void HandleRightClickOrbit()
    {
        if (Mouse.current == null) return;

        bool rightClickHeld = Mouse.current.rightButton.isPressed;
        if (!rightClickHeld) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        yaw += mouseDelta.x * mouseSensitivityX;
        pitch -= mouseDelta.y * mouseSensitivityY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }
}