using UnityEngine;
using UnityEngine.EventSystems;

public class MobileInputController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Referanslar")]
    public FixedJoystick joystick;
    public PlayerController targetPlayer;

    [Header("Joystick Yürüme / Koşma Eşiği")]
    [Range(0.1f, 0.9f)]
    public float runThreshold = 0.65f;
    [Range(0.05f, 0.5f)]
    public float walkDeadZone = 0.15f;
    public float inputSmoothSpeed = 14f;

    [Header("Ateş Etme")]
    public bool shootOnlyInLookDirection = true;

    private Vector2 smoothedInput;
    private bool isShootHeld;
    private bool isPaused;

    private void Update()
    {
        EnsurePlayerReference();

        if (targetPlayer == null) return;

        if (isPaused || targetPlayer.CurrentHealth <= 0f)
        {
            ResetPlayerInputs();
            return;
        }

        Vector2 rawInput = joystick != null ? joystick.Direction : Vector2.zero;
        float magnitude = rawInput.magnitude;

        if (magnitude < walkDeadZone)
        {
            rawInput = Vector2.zero;
            magnitude = 0f;
        }
        else if (magnitude > 1f)
        {
            rawInput.Normalize();
            magnitude = 1f;
        }

        smoothedInput = Vector2.Lerp(smoothedInput, rawInput, Time.unscaledDeltaTime * inputSmoothSpeed);

        targetPlayer.mobileMoveInput = smoothedInput;
        targetPlayer.mobileRunHeld = magnitude >= runThreshold;
        targetPlayer.mobileFireHeld = isShootHeld;
    }

    public void OnShootButtonDown()
    {
        if (isPaused) return;
        isShootHeld = true;
    }

    public void OnShootButtonUp()
    {
        isShootHeld = false;
        if (targetPlayer != null)
        {
            targetPlayer.mobileFireHeld = false;
        }
    }

    public void OnJumpButtonClicked()
    {
        if (isPaused) return;
        EnsurePlayerReference();
        if (targetPlayer != null)
        {
            targetPlayer.TriggerMobileJump();
        }
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        if (isPaused)
        {
            ResetPlayerInputs();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnShootButtonDown();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        OnShootButtonUp();
    }

    private void OnDisable()
    {
        ResetPlayerInputs();
    }

    private void ResetPlayerInputs()
    {
        isShootHeld = false;
        smoothedInput = Vector2.zero;

        if (targetPlayer != null)
        {
            targetPlayer.mobileMoveInput = Vector2.zero;
            targetPlayer.mobileRunHeld = false;
            targetPlayer.mobileFireHeld = false;
        }
    }

    private void EnsurePlayerReference()
    {
        if (targetPlayer != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            targetPlayer = playerObj.GetComponent<PlayerController>();
        }
    }
}
