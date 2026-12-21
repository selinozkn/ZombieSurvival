using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    public enum VoiceGender
    {
        Female,
        Male
    }

    [Header("Can ve Kamera")]
    public float maxHealth = 100f;
    public Transform cameraTransform;

    [Header("Cephane")]
    public int maxAmmo = 100;
    public int currentAmmo = 75;

    [Header("Hareket Hızları")]
    public float walkSpeed = 1.5f;
    public float runSpeed = 4.5f;
    public float rotationSpeed = 12f;

    [Header("Zıplama ve Yerçekimi")]
    public float jumpHeight = 1.1f;
    public float gravity = -22f;
    public Transform groundCheck;
    public float groundCheckRadius = 0.25f;
    public LayerMask groundLayer;

    [Header("Ateş Etme ve Menzil Sınırı")]
    public float fireCooldown = 0.25f;
    public int gunDamage = 25;
    public float minShootDistance = 2.0f;
    public float maxAttackDistance = 12f;
    public float shootRange = 12f;
    public LayerMask zombieLayer;
    public float aimRotationSpeed = 14f;
    public float maxAimAngle = 25f;
    public bool fireFromMuzzleForward = true;

    [Header("Namlu, Mermi İzi ve Çarpma Efektleri")]
    public Transform muzzlePoint;
    public Transform weaponPivot;
    public float tracerDuration = 0.05f;
    public float tracerStartWidth = 0.035f;
    public float tracerEndWidth = 0.005f;
    public Color tracerColor = new Color(1f, 0.85f, 0.35f, 1f);
    public GameObject zombieHitEffectPrefab;
    public GameObject surfaceHitEffectPrefab;
    public float zombieEffectLifetime = 0.6f;
    public float surfaceEffectLifetime = 2.0f;

    [Header("Harita Sınırları (Bullet Mark Engeli)")]
    public string mapBoundsRootName = "MapBounds";
    public Transform mapBoundsRoot;
    public string mapBoundsTag = "MapBounds";
    public LayerMask mapBoundsLayer;
    public bool blockOutsideMapBoundsArea = true;

    [Header("Ses (SFX)")]
    public AudioSource sfxSource;
    public VoiceGender voiceGender = VoiceGender.Female;
    public AudioClip shootingClip;
    public AudioClip jumpLandingClip;
    public AudioClip walkStepClip;
    public AudioClip runStepClip;
    public AudioClip femaleHurtClip;
    public AudioClip femaleDeathClip;
    public AudioClip maleHurtClip;
    public AudioClip maleDeathClip;
    public AudioClip pickupHealthClip;
    public AudioClip reloadPickupBulletClip;
    public float reloadPickupStartOffset = 0.85f;
    public float walkStepInterval = 0.45f;
    public float runStepInterval = 0.28f;
    public float runPitchWhenSharingWalkClip = 1.04f;

    [Header("Vuruş Hissi (Game Feel)")]
    public float fireShakeIntensity = 0.03f;
    public float fireShakeDuration = 0.04f;
    public float hitConfirmShakeIntensity = 0.07f;
    public float hitConfirmShakeDuration = 0.07f;
    public float hitstopDuration = 0.02f;

    [Header("Dokunmatik Giriş")]
    public Vector2 mobileMoveInput;
    public bool mobileRunHeld;
    public bool mobileFireHeld;

    private CharacterController controller;
    private Animator animator;
    private CameraFollow cameraFollow;
    private AudioSource pickupClipSource;

    private float currentHealth;
    private float verticalVelocity;
    private float fireTimer;
    private float jumpCooldownTimer;
    private float stepTimer;
    private bool wasRunningStepState;
    private bool isGrounded = true;
    private bool isShooting;
    private bool isDead;
    private bool isHitstopping;
    private bool mouseFireBlockedByUI;

    public float CurrentHealth => currentHealth;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsShootingHash = Animator.StringToHash("IsShooting");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        currentHealth = maxHealth;
        currentAmmo = Mathf.Clamp(currentAmmo, 0, maxAmmo);

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
        }

        pickupClipSource = gameObject.AddComponent<AudioSource>();
        pickupClipSource.playOnAwake = false;
        pickupClipSource.spatialBlend = sfxSource != null ? sfxSource.spatialBlend : 0f;
        if (sfxSource != null && sfxSource.outputAudioMixerGroup != null)
        {
            pickupClipSource.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform != null)
        {
            cameraFollow = cameraTransform.GetComponent<CameraFollow>();
        }
        if (cameraFollow == null)
        {
            cameraFollow = FindFirstObjectByType<CameraFollow>();
        }

        EnsureMapBoundsReference();
    }

    private void EnsureMapBoundsReference()
    {
        if (mapBoundsRoot == null && !string.IsNullOrEmpty(mapBoundsRootName))
        {
            GameObject found = GameObject.Find(mapBoundsRootName);
            if (found != null)
            {
                mapBoundsRoot = found.transform;
            }
        }
    }

    private void Update()
    {
        if (isDead) return;
        if (Time.timeScale <= 0.001f) return;

        currentAmmo = Mathf.Clamp(currentAmmo, 0, maxAmmo);

        fireTimer -= Time.deltaTime;
        if (jumpCooldownTimer > 0f)
        {
            jumpCooldownTimer -= Time.deltaTime;
        }

        UpdateGroundedState();
        HandleShootingState();
        HandleMovementAndJump();
        UpdateAnimator();
    }

    private void PlayPlayerSFX(AudioClip clip, float volumeScale = 1f, float minPitch = 0.96f, float maxPitch = 1.04f)
    {
        if (clip == null) return;

        float vol = Mathf.Clamp01(volumeScale);
        if (AudioManager.Instance != null)
        {
            vol *= AudioManager.Instance.GetSavedSFXVolume();
        }

        if (sfxSource != null)
        {
            float oldPitch = sfxSource.pitch;
            sfxSource.pitch = Random.Range(minPitch, maxPitch);
            sfxSource.PlayOneShot(clip, vol);
            sfxSource.pitch = oldPitch;
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip, volumeScale);
        }
    }

    private void PlayReloadPickupClip()
    {
        if (reloadPickupBulletClip == null) return;

        float vol = 0.9f;
        if (AudioManager.Instance != null)
        {
            vol *= AudioManager.Instance.GetSavedSFXVolume();
        }

        if (pickupClipSource != null)
        {
            pickupClipSource.Stop();
            pickupClipSource.clip = reloadPickupBulletClip;
            pickupClipSource.volume = Mathf.Clamp01(vol);
            pickupClipSource.pitch = 1f;

            float maxOffset = Mathf.Max(0f, reloadPickupBulletClip.length - 0.1f);
            pickupClipSource.time = Mathf.Clamp(reloadPickupStartOffset, 0f, maxOffset);
            pickupClipSource.Play();
        }
        else
        {
            PlayPlayerSFX(reloadPickupBulletClip, 0.9f, 1f, 1f);
        }
    }

    private void UpdateGroundedState()
    {
        bool previousGrounded = isGrounded;

        if (jumpCooldownTimer > 0f)
        {
            isGrounded = false;
            return;
        }

        bool sphereGrounded = false;
        if (groundCheck != null)
        {
            sphereGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundLayer, QueryTriggerInteraction.Ignore);
        }

        isGrounded = controller.isGrounded || sphereGrounded;

        if (!previousGrounded && isGrounded)
        {
            PlayPlayerSFX(jumpLandingClip, 0.85f, 0.95f, 1.05f);
        }

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
    }

    private Vector3 GetHorizontalAimForward()
    {
        Vector3 charForward = transform.forward;
        charForward.y = 0f;
        if (charForward.sqrMagnitude > 0.001f)
        {
            return charForward.normalized;
        }
        return Vector3.forward;
    }

    private bool IsHorizontallyAlignedToPoint(Vector3 worldPoint)
    {
        if (maxAimAngle <= 0f) return true;

        Vector3 flatOrigin = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatTarget = new Vector3(worldPoint.x, 0f, worldPoint.z);
        Vector3 flatToTarget = flatTarget - flatOrigin;

        if (flatToTarget.sqrMagnitude < 0.0001f) return true;

        float yawAngle = Vector3.Angle(GetHorizontalAimForward(), flatToTarget.normalized);
        return yawAngle <= maxAimAngle;
    }

    private void HandleShootingState()
    {
        if (mobileFireHeld)
        {
            if (currentAmmo <= 0)
            {
                isShooting = false;
                return;
            }

            Vector3 forwardAim = GetMuzzlePosition() + GetHorizontalAimForward() * GetEffectiveMaxRange();
            isShooting = true;

            if (fireTimer <= 0f)
            {
                fireTimer = fireCooldown;
                FireWeapon(forwardAim);
            }
            return;
        }

        bool mouseHeld = false;
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                mouseFireBlockedByUI = EventSystem.current != null
                                       && EventSystem.current.IsPointerOverGameObject();
            }

            if (!Mouse.current.leftButton.isPressed)
            {
                mouseFireBlockedByUI = false;
            }

            mouseHeld = Mouse.current.leftButton.isPressed && !mouseFireBlockedByUI;
        }

        if (!mouseHeld || currentAmmo <= 0)
        {
            isShooting = false;
            return;
        }

        if (!TryGetAimPoint(out Vector3 aimPoint, out bool aboveMinDistance))
        {
            isShooting = false;
            return;
        }

        RotateTowardsPointHorizontal(aimPoint);

        if (!aboveMinDistance)
        {
            isShooting = false;
            return;
        }

        bool aligned = IsHorizontallyAlignedToPoint(aimPoint);
        isShooting = aligned;

        if (aligned && fireTimer <= 0f)
        {
            fireTimer = fireCooldown;
            FireWeapon(aimPoint);
        }
    }

    private void HandleMovementAndJump()
    {
        Vector2 keyboardMove = ReadKeyboardMoveInput();
        Vector2 moveInput = mobileMoveInput.sqrMagnitude > 0.01f ? mobileMoveInput : keyboardMove;
        bool hasMoveInput = moveInput.sqrMagnitude > 0.01f;

        bool shiftHeld = Keyboard.current != null &&
                         (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        bool isRunning = hasMoveInput && !isShooting && (shiftHeld || mobileRunHeld);

        float animSpeed = 0f;
        float moveSpeed = 0f;

        if (hasMoveInput)
        {
            if (isRunning)
            {
                animSpeed = 4.5f;
                moveSpeed = runSpeed;
            }
            else
            {
                animSpeed = 1.5f;
                moveSpeed = walkSpeed;
            }
        }

        Vector3 moveDir = GetMovementDirection(moveInput);

        if (!isShooting && moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        bool jumpPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (jumpPressed && isGrounded)
        {
            StartJump();
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalVelocity = moveDir * moveSpeed;
        finalVelocity.y = verticalVelocity;

        controller.Move(finalVelocity * Time.deltaTime);

        HandleFootsteps(hasMoveInput, isRunning);

        animator.SetFloat(SpeedHash, animSpeed);
    }

    private void HandleFootsteps(bool hasMoveInput, bool isRunning)
    {
        if (!isGrounded || !hasMoveInput)
        {
            stepTimer = 0f;
            wasRunningStepState = false;
            return;
        }

        if (isRunning != wasRunningStepState)
        {
            stepTimer = 0f;
            wasRunningStepState = isRunning;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            AudioClip clip = isRunning
                ? (runStepClip != null ? runStepClip : walkStepClip)
                : walkStepClip;

            float vol = isRunning ? 0.45f : 0.35f;
            bool sharingWalkClip = isRunning && (runStepClip == null || runStepClip == walkStepClip);
            float basePitch = sharingWalkClip ? Mathf.Max(1f, runPitchWhenSharingWalkClip) : 1.0f;

            PlayPlayerSFX(clip, vol, basePitch * 0.98f, basePitch * 1.02f);

            float interval = isRunning ? runStepInterval : walkStepInterval;
            stepTimer = Mathf.Max(0.14f, interval);
        }
    }

    private void StartJump()
    {
        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        isGrounded = false;
        jumpCooldownTimer = 0.15f;
        animator.ResetTrigger(JumpHash);
        animator.SetTrigger(JumpHash);
    }

    public void ImportState(Vector3 position, float yRotation, float health, int ammo)
    {
        currentHealth = Mathf.Clamp(health, 1f, maxHealth);
        currentAmmo = Mathf.Clamp(ammo, 0, maxAmmo);
        verticalVelocity = 0f;

        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yRotation, 0f));
        controller.enabled = wasEnabled;
    }

    public void TriggerMobileJump()
    {
        if (isDead || !isGrounded) return;
        StartJump();
    }

    private Vector2 ReadKeyboardMoveInput()
    {
        if (Keyboard.current == null) return Vector2.zero;

        float x = 0f;
        float y = 0f;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;

        return new Vector2(x, y).normalized;
    }

    private Vector3 GetMovementDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.001f) return Vector3.zero;

        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;
            forward.y = 0f;
            right.y = 0f;

            if (forward.sqrMagnitude > 0.001f && right.sqrMagnitude > 0.001f)
            {
                forward.Normalize();
                right.Normalize();
                return (forward * input.y + right * input.x).normalized;
            }
        }

        return new Vector3(input.x, 0f, input.y).normalized;
    }

    private bool IsSelfCollider(Collider col)
    {
        if (col == null) return false;
        return col.transform == transform || col.transform.IsChildOf(transform);
    }

    private float GetEffectiveMaxRange()
    {
        float minDist = Mathf.Max(0.2f, minShootDistance);
        float range = maxAttackDistance > 0f ? maxAttackDistance : shootRange;
        if (shootRange > 0f)
        {
            range = Mathf.Min(range, shootRange);
        }
        return Mathf.Max(minDist + 0.5f, range);
    }

    private Vector3 ClampPointToMaxRange(Vector3 rawPoint)
    {
        float maxRange = GetEffectiveMaxRange();
        Vector3 flatOrigin = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatTarget = new Vector3(rawPoint.x, 0f, rawPoint.z);
        Vector3 toTarget = flatTarget - flatOrigin;

        if (toTarget.magnitude > maxRange)
        {
            Vector3 clampedFlat = flatOrigin + toTarget.normalized * maxRange;
            return new Vector3(clampedFlat.x, rawPoint.y, clampedFlat.z);
        }

        return rawPoint;
    }

    private bool TryGetAimPoint(out Vector3 aimPoint, out bool aboveMinDistance)
    {
        aimPoint = Vector3.zero;
        aboveMinDistance = false;

        if (Mouse.current == null) return false;

        Camera cam = null;
        if (cameraTransform != null)
        {
            cam = cameraTransform.GetComponent<Camera>();
        }
        if (cam == null)
        {
            cam = Camera.main;
        }
        if (cam == null) return false;

        float maxRange = GetEffectiveMaxRange();
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(mousePos);

        Vector3 rawPoint = Vector3.zero;
        bool foundPoint = false;

        RaycastHit[] hits = Physics.RaycastAll(ray, maxRange * 3f, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length > 0)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                if (!IsSelfCollider(hits[i].collider))
                {
                    rawPoint = hits[i].point;
                    foundPoint = true;
                    break;
                }
            }
        }

        if (!foundPoint)
        {
            float planeY = muzzlePoint != null ? muzzlePoint.position.y : transform.position.y + 1.1f;
            Plane aimPlane = new Plane(Vector3.up, new Vector3(transform.position.x, planeY, transform.position.z));
            if (aimPlane.Raycast(ray, out float enterDist))
            {
                rawPoint = ray.GetPoint(enterDist);
                foundPoint = true;
            }
        }

        if (!foundPoint)
        {
            rawPoint = transform.position + GetHorizontalAimForward() * Mathf.Min(5f, maxRange);
            rawPoint.y = muzzlePoint != null ? muzzlePoint.position.y : transform.position.y + 1.1f;
        }

        float flatDist = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(rawPoint.x, rawPoint.z)
        );

        aboveMinDistance = flatDist >= minShootDistance;
        aimPoint = ClampPointToMaxRange(rawPoint);
        return true;
    }

    private void RotateTowardsPointHorizontal(Vector3 worldPoint)
    {
        Vector3 lookDir = worldPoint - transform.position;
        lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, aimRotationSpeed * Time.deltaTime);
        }
    }

    private bool IsMapBoundsObject(Collider targetCollider)
    {
        if (targetCollider == null) return false;

        EnsureMapBoundsReference();

        Transform t = targetCollider.transform;
        if (mapBoundsRoot != null && (t == mapBoundsRoot || t.IsChildOf(mapBoundsRoot)))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(mapBoundsTag) &&
            (targetCollider.CompareTag(mapBoundsTag) || t.root.CompareTag(mapBoundsTag)))
        {
            return true;
        }

        int targetLayerMask = 1 << targetCollider.gameObject.layer;
        if ((mapBoundsLayer.value & targetLayerMask) != 0)
        {
            return true;
        }

        return false;
    }

    private bool IsPointInsideMapBounds(Vector3 hitPoint)
    {
        if (!blockOutsideMapBoundsArea) return true;

        EnsureMapBoundsReference();
        if (mapBoundsRoot == null) return true;

        Collider[] childColliders = mapBoundsRoot.GetComponentsInChildren<Collider>();
        if (childColliders == null || childColliders.Length == 0) return true;

        Bounds combined = childColliders[0].bounds;
        for (int i = 1; i < childColliders.Length; i++)
        {
            if (childColliders[i] != null)
            {
                combined.Encapsulate(childColliders[i].bounds);
            }
        }

        combined.Expand(new Vector3(0.25f, 100f, 0.25f));
        return hitPoint.x >= combined.min.x &&
               hitPoint.x <= combined.max.x &&
               hitPoint.z >= combined.min.z &&
               hitPoint.z <= combined.max.z;
    }

    private bool CanSpawnSurfaceMarkAt(Vector3 hitPoint, Collider targetCollider)
    {
        if (IsMapBoundsObject(targetCollider)) return false;
        if (!IsPointInsideMapBounds(hitPoint)) return false;
        return true;
    }

    private void FireWeapon(Vector3 aimPoint)
    {
        if (currentAmmo <= 0)
        {
            isShooting = false;
            return;
        }

        currentAmmo = Mathf.Clamp(currentAmmo - 1, 0, maxAmmo);
        PlayPlayerSFX(shootingClip, 0.9f, 0.96f, 1.04f);

        float maxRange = GetEffectiveMaxRange();
        Vector3 startPos = GetMuzzlePosition();

        Vector3 shotDir = fireFromMuzzleForward
            ? GetHorizontalAimForward()
            : new Vector3(aimPoint.x - startPos.x, 0f, aimPoint.z - startPos.z);

        if (shotDir.sqrMagnitude <= 0.001f)
        {
            shotDir = GetHorizontalAimForward();
        }
        shotDir.Normalize();

        Vector3 endPoint = startPos + shotDir * maxRange;
        Vector3 hitNormal = Vector3.up;

        ZombieAI zombie = null;
        Collider hitSurfaceCollider = null;
        bool hasSurfaceHit = false;

        RaycastHit[] hits = Physics.RaycastAll(startPos, shotDir, maxRange, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length > 0)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsSelfCollider(hits[i].collider)) continue;

                ZombieAI hitZombie = hits[i].collider.GetComponentInParent<ZombieAI>();
                if (hitZombie != null)
                {
                    zombie = hitZombie;
                    endPoint = hits[i].point;
                    hitNormal = hits[i].normal;
                    break;
                }

                if (!hasSurfaceHit)
                {
                    endPoint = hits[i].point;
                    hitNormal = hits[i].normal;
                    hitSurfaceCollider = hits[i].collider;
                    hasSurfaceHit = true;
                }
            }
        }

        SpawnBulletTracer(startPos, endPoint);

        if (cameraFollow != null)
        {
            cameraFollow.TriggerShake(fireShakeIntensity, fireShakeDuration);
        }

        if (zombie != null)
        {
            zombie.TakeDamage(gunDamage);
            SpawnImpactEffect(zombieHitEffectPrefab, endPoint, hitNormal, zombieEffectLifetime);

            if (cameraFollow != null)
            {
                cameraFollow.TriggerShake(hitConfirmShakeIntensity, hitConfirmShakeDuration);
            }

            if (hitstopDuration > 0f && !isHitstopping)
            {
                StartCoroutine(HitstopRoutine(hitstopDuration));
            }
        }
        else if (hasSurfaceHit && CanSpawnSurfaceMarkAt(endPoint, hitSurfaceCollider))
        {
            SpawnImpactEffect(surfaceHitEffectPrefab, endPoint, hitNormal, surfaceEffectLifetime);
        }
    }

    private Vector3 GetMuzzlePosition()
    {
        if (muzzlePoint != null)
        {
            return muzzlePoint.position;
        }

        return transform.position + Vector3.up * 1.3f + transform.forward * 0.8f;
    }

    private void SpawnBulletTracer(Vector3 start, Vector3 end)
    {
        GameObject tracerObj = new GameObject("BulletTracer");
        LineRenderer lr = tracerObj.AddComponent<LineRenderer>();

        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);

        lr.startWidth = tracerStartWidth;
        lr.endWidth = tracerEndWidth;
        lr.useWorldSpace = true;
        lr.numCapVertices = 2;

        Shader unlitShader = Shader.Find("Sprites/Default");
        if (unlitShader != null)
        {
            lr.material = new Material(unlitShader);
        }

        lr.startColor = tracerColor;
        lr.endColor = new Color(tracerColor.r, tracerColor.g, tracerColor.b, 0f);

        Destroy(tracerObj, tracerDuration);
    }

    private void SpawnImpactEffect(GameObject prefab, Vector3 position, Vector3 normal, float lifetime)
    {
        if (prefab == null) return;

        Vector3 safeNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up;
        Vector3 spawnPos = position + safeNormal * 0.02f;
        Quaternion rot = Quaternion.LookRotation(safeNormal);

        GameObject fx = Instantiate(prefab, spawnPos, rot);
        Destroy(fx, lifetime);
    }

    private IEnumerator HitstopRoutine(float duration)
    {
        isHitstopping = true;
        float originalScale = Time.timeScale;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = originalScale > 0f ? originalScale : 1f;
        isHitstopping = false;
    }

    private void UpdateAnimator()
    {
        animator.SetBool(IsShootingHash, isShooting);
        animator.SetBool(IsGroundedHash, isGrounded);
    }

    public bool Heal(int amount)
    {
        if (isDead || amount <= 0) return false;
        if (currentHealth >= maxHealth) return false;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        PlayPlayerSFX(pickupHealthClip, 0.9f, 1f, 1f);
        return true;
    }

    public bool AddAmmo(int amount)
    {
        if (isDead || amount <= 0) return false;
        if (currentAmmo >= maxAmmo) return false;

        currentAmmo = Mathf.Clamp(currentAmmo + amount, 0, maxAmmo);
        PlayReloadPickupClip();
        return true;
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            Die();
        }
        else
        {
            AudioClip hurtClip = voiceGender == VoiceGender.Female ? femaleHurtClip : maleHurtClip;
            PlayPlayerSFX(hurtClip, 1f, 0.96f, 1.04f);

            animator.ResetTrigger(HitHash);
            animator.SetTrigger(HitHash);
        }
    }

    private void Die()
    {
        isDead = true;
        isShooting = false;
        animator.SetBool(IsShootingHash, false);
        animator.SetFloat(SpeedHash, 0f);
        animator.ResetTrigger(HitHash);
        animator.ResetTrigger(JumpHash);
        animator.SetTrigger(DieHash);

        AudioClip deathClip = voiceGender == VoiceGender.Female ? femaleDeathClip : maleDeathClip;
        PlayPlayerSFX(deathClip, 1f, 1f, 1f);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, minShootDistance);

        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, GetEffectiveMaxRange());
    }
}