using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class ZombieAI : MonoBehaviour
{
    [Header("Can ve Hedef")]
    public float maxHealth = 100f;
    public string playerTag = "Player";
    public ZombieHealthBar healthBar;

    [Header("Koku / Algılama ve Saldırı Mesafeleri")]
    public float sightRange = 14f;
    public float attackRange = 1.2f;
    public float handHitMaxDistance = 1.65f;
    public float maxVerticalHitDiff = 1.1f;
    public float elevatedWaitRadius = 4.5f;
    public float hitApplyDelay = 0.35f;
    public float loseSightDuration = 3f;

    [Header("Hızlar ve Saldırı")]
    public float walkSpeed = 1.5f;
    public float runSpeed = 4.0f;
    public float attackCooldown = 1.5f;
    public int attackDamage = 15;

    [Header("Hasar Tepkisi ve Ölüm")]
    public float hitStunDuration = 0.25f;
    public float destroyAfterDeathDelay = 4f;

    [Header("Gezinme (Roam)")]
    public float roamRadius = 22f;
    public float minWalkTime = 6f;
    public float maxWalkTime = 12f;
    public float minIdleTime = 2f;
    public float maxIdleTime = 4f;

    [Header("Ses (SFX)")]
    public AudioSource sfxSource;
    [Range(0f, 1f)]
    [Tooltip("Tüm zombi sesleri için genel kısma çarpanı")]
    public float sfxVolumeMultiplier = 0.45f;
    public AudioClip attackClip;
    public AudioClip deathClip;
    [Tooltip("zombiesound1..6 kliplerini sırayla buraya sürükle")]
    public AudioClip[] ambientClips;
    [Tooltip("Bir zombinin kendi ortam sesleri arasındaki rastgele bekleme süresi (sn)")]
    public Vector2 ambientIntervalRange = new Vector2(12f, 26f);
    [Tooltip("Sahnedeki tüm zombiler arasında minimum ses aralığı (koro önleme)")]
    public float minGlobalAmbientGap = 3.5f;
    [Tooltip("Bu mesafenin dışındaki zombiler ortam sesi çıkarmaz")]
    public float maxAmbientHearDistance = 18f;
    [Tooltip("3D sesin duyulacağı maksimum mesafe (AudioSource Max Distance)")]
    public float audioMaxDistance = 18f;

    private static float nextGlobalAmbientTime;
    private int lastAmbientClipIndex = -1;

    private NavMeshAgent agent;
    private Animator animator;
    private Transform player;
    private PlayerController playerController;

    private float currentHealth;
    private float idleTimer;
    private float walkTimer;
    private float loseSightTimer;
    private float attackTimer;
    private float hitStunTimer;
    private float repathTimer;
    private float ambientSoundTimer;
    private bool isChasing;
    private bool isRoaming;
    private bool isWaitingForElevatedPlayer;
    private bool isDead;
    private Coroutine pendingDamageCoroutine;

    public bool IsDead => isDead;
    public float CurrentHealth => currentHealth;

    public void ImportHealth(float health)
    {
        currentHealth = Mathf.Clamp(health, 1f, maxHealth);
        healthBar?.SetHealth(currentHealth, maxHealth);
    }

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsChasingHash = Animator.StringToHash("IsChasing");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
        }

        Configure3DAudioSource();

        if (healthBar == null)
        {
            healthBar = GetComponentInChildren<ZombieHealthBar>(true);
        }

        currentHealth = maxHealth;
        healthBar?.SetHealth(currentHealth, maxHealth);
    }

    private void Configure3DAudioSource()
    {
        if (sfxSource == null) return;

        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 1f;
        sfxSource.rolloffMode = AudioRolloffMode.Linear;
        sfxSource.minDistance = Mathf.Max(0.5f, Mathf.Min(2f, audioMaxDistance * 0.12f));
        sfxSource.maxDistance = Mathf.Max(2f, audioMaxDistance);
        sfxSource.dopplerLevel = 0f;
    }

    private void Start()
    {
        FindPlayerReference();

        if (healthBar == null)
        {
            healthBar = GetComponentInChildren<ZombieHealthBar>(true);
        }
        healthBar?.SetHealth(currentHealth, maxHealth);

        idleTimer = Random.Range(minIdleTime, maxIdleTime);
        ambientSoundTimer = Random.Range(4f, Mathf.Max(6f, ambientIntervalRange.y * 0.6f));
        agent.speed = walkSpeed;
        agent.stoppingDistance = Mathf.Max(1.0f, attackRange * 0.9f);
    }

    private void PlayZombieSFX(AudioClip clip, float volumeScale = 1f, float minPitch = 0.92f, float maxPitch = 1.06f)
    {
        if (clip == null || sfxSource == null) return;

        float vol = Mathf.Clamp01(volumeScale * sfxVolumeMultiplier);
        if (AudioManager.Instance != null)
        {
            vol *= AudioManager.Instance.GetSavedSFXVolume();
        }

        float oldPitch = sfxSource.pitch;
        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, vol);
        sfxSource.pitch = oldPitch;
    }

    private void FindPlayerReference()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerController = player.GetComponentInParent<PlayerController>();
        }
    }

    private void SetElevatedWaitState(bool wait)
    {
        if (isWaitingForElevatedPlayer == wait) return;
        isWaitingForElevatedPlayer = wait;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        if (wait)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.updatePosition = false;
            agent.updateRotation = false;
        }
        else
        {
            agent.nextPosition = transform.position;
            agent.updatePosition = true;
            agent.updateRotation = true;
            agent.isStopped = false;
        }
    }

    private void Update()
    {
        if (isDead) return;

        HandleAmbientZombieSounds();

        if (hitStunTimer > 0f)
        {
            hitStunTimer -= Time.deltaTime;
            UpdateAnimator();
            return;
        }

        if (!agent.isOnNavMesh) return;

        if (player == null)
        {
            FindPlayerReference();
        }

        attackTimer -= Time.deltaTime;
        repathTimer -= Time.deltaTime;

        bool playerInSenseRange = IsPlayerInSenseRange();

        if (playerInSenseRange)
        {
            isChasing = true;
            isRoaming = false;
            loseSightTimer = loseSightDuration;
        }
        else if (isChasing)
        {
            loseSightTimer -= Time.deltaTime;
            if (loseSightTimer <= 0f)
            {
                isChasing = false;
                SetElevatedWaitState(false);
                agent.isStopped = true;
                agent.ResetPath();
                idleTimer = Random.Range(minIdleTime, maxIdleTime);
            }
        }

        if (isChasing && player != null)
        {
            HandleChaseAndAttack();
        }
        else
        {
            SetElevatedWaitState(false);
            HandleRoam();
        }

        UpdateAnimator();
    }

    private void HandleAmbientZombieSounds()
    {
        if (ambientClips == null || ambientClips.Length == 0 || sfxSource == null) return;

        ambientSoundTimer -= Time.deltaTime;
        if (ambientSoundTimer > 0f) return;

        float minGap = Mathf.Max(3f, ambientIntervalRange.x);
        float maxGap = Mathf.Max(minGap + 1f, ambientIntervalRange.y);
        ambientSoundTimer = Random.Range(minGap, maxGap);

        if (sfxSource.isPlaying) return;
        if (Time.time < nextGlobalAmbientTime) return;

        if (player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist > maxAmbientHearDistance) return;
        }

        int index = Random.Range(0, ambientClips.Length);
        if (ambientClips.Length > 1 && index == lastAmbientClipIndex)
        {
            index = (index + 1) % ambientClips.Length;
        }
        lastAmbientClipIndex = index;

        AudioClip chosen = ambientClips[index];
        if (chosen == null) return;

        nextGlobalAmbientTime = Time.time + Mathf.Max(0.5f, minGlobalAmbientGap);
        float volumeScale = isChasing ? 0.5f : 0.35f;
        PlayZombieSFX(chosen, volumeScale, 0.88f, 1.08f);
    }

    private bool IsPlayerInSenseRange()
    {
        if (player == null) return false;
        return Vector3.Distance(transform.position, player.position) <= sightRange;
    }

    private float GetHorizontalDistanceToPlayer()
    {
        if (player == null) return float.MaxValue;
        Vector3 a = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 b = new Vector3(player.position.x, 0f, player.position.z);
        return Vector3.Distance(a, b);
    }

    private bool IsPlayerWithinHandReach()
    {
        if (player == null) return false;

        float verticalDiff = Mathf.Abs(player.position.y - transform.position.y);
        if (verticalDiff > maxVerticalHitDiff) return false;

        return GetHorizontalDistanceToPlayer() <= handHitMaxDistance;
    }

    private void HandleChaseAndAttack()
    {
        float flatDist = GetHorizontalDistanceToPlayer();
        bool playerElevated = (player.position.y - transform.position.y) > maxVerticalHitDiff;

        if (!playerElevated && flatDist <= attackRange && IsPlayerWithinHandReach())
        {
            SetElevatedWaitState(false);
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            FaceTarget(player.position);

            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                animator.SetTrigger(AttackHash);
                PlayZombieSFX(attackClip, 0.75f, 0.95f, 1.05f);

                if (pendingDamageCoroutine != null)
                {
                    StopCoroutine(pendingDamageCoroutine);
                }
                pendingDamageCoroutine = StartCoroutine(ApplyDelayedHandDamage());
            }
            return;
        }

        if (playerElevated && flatDist <= elevatedWaitRadius)
        {
            SetElevatedWaitState(true);
            FaceTarget(player.position);
            return;
        }

        SetElevatedWaitState(false);
        agent.isStopped = false;
        agent.speed = runSpeed;

        if (repathTimer <= 0f)
        {
            repathTimer = 0.2f;
            agent.SetDestination(player.position);
        }
    }

    private IEnumerator ApplyDelayedHandDamage()
    {
        yield return new WaitForSeconds(hitApplyDelay);
        pendingDamageCoroutine = null;

        if (isDead || hitStunTimer > 0f) yield break;

        if (playerController == null && player != null)
        {
            playerController = player.GetComponentInParent<PlayerController>();
        }

        if (playerController != null && IsPlayerWithinHandReach())
        {
            playerController.TakeDamage(attackDamage);
        }
    }

    private void HandleRoam()
    {
        agent.speed = walkSpeed;

        if (isRoaming)
        {
            walkTimer -= Time.deltaTime;

            bool reachedDestination = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;

            if (walkTimer <= 0f || reachedDestination)
            {
                isRoaming = false;
                agent.isStopped = true;
                agent.ResetPath();
                idleTimer = Random.Range(minIdleTime, maxIdleTime);
            }
        }
        else
        {
            agent.isStopped = true;
            idleTimer -= Time.deltaTime;

            if (idleTimer <= 0f)
            {
                if (TryGetRandomNavMeshPoint(transform.position, roamRadius, out Vector3 randomPoint))
                {
                    isRoaming = true;
                    walkTimer = Random.Range(minWalkTime, maxWalkTime);
                    agent.isStopped = false;
                    agent.SetDestination(randomPoint);
                }
                else
                {
                    idleTimer = Random.Range(minIdleTime, maxIdleTime);
                }
            }
        }
    }

    private bool TryGetRandomNavMeshPoint(Vector3 center, float radius, out Vector3 result)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomDir = Random.insideUnitSphere * radius;
            randomDir += center;

            if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }

        result = center;
        return false;
    }

    private void FaceTarget(Vector3 destination)
    {
        Vector3 dir = destination - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
        }
    }

    private void UpdateAnimator()
    {
        float currentSpeed = (isWaitingForElevatedPlayer || !agent.enabled || !agent.isOnNavMesh || agent.isStopped)
            ? 0f
            : agent.velocity.magnitude;
        animator.SetFloat(SpeedHash, currentSpeed);
        animator.SetBool(IsChasingHash, isChasing);
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        SetElevatedWaitState(false);
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        healthBar?.SetHealth(currentHealth, maxHealth);

        if (player != null)
        {
            isChasing = true;
            isRoaming = false;
            loseSightTimer = loseSightDuration;
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
        else
        {
            if (pendingDamageCoroutine != null)
            {
                StopCoroutine(pendingDamageCoroutine);
                pendingDamageCoroutine = null;
            }

            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            hitStunTimer = hitStunDuration;
            animator.SetFloat(SpeedHash, 0f);
            animator.ResetTrigger(HitHash);
            animator.SetTrigger(HitHash);
        }
    }

    private void Die()
    {
        isDead = true;
        isChasing = false;
        isRoaming = false;
        SetElevatedWaitState(false);
        healthBar?.SetHealth(0f, maxHealth);

        PlayZombieSFX(deathClip, 0.8f, 0.95f, 1.05f);

        if (pendingDamageCoroutine != null)
        {
            StopCoroutine(pendingDamageCoroutine);
            pendingDamageCoroutine = null;
        }

        if (agent != null)
        {
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }
            agent.enabled = false;
        }

        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        animator.ResetTrigger(HitHash);
        animator.SetTrigger(DieHash);

        if (destroyAfterDeathDelay > 0f)
        {
            StartCoroutine(DestroyAfterDelay(destroyAfterDeathDelay));
        }
    }

    private IEnumerator DestroyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}