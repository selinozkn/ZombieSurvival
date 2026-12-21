using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ZombieSpawner : MonoBehaviour
{
    [Header("Prefab ve Noktalar")]
    public GameObject zombiePrefab;
    public Transform spawnPointsParent;

    [Header("Spawn Ayarları")]
    [Tooltip("Oyun başında her spawn noktasından 1 kez spawn yapılsın mı")]
    public bool spawnOnceAtStartPerPoint = true;
    [Tooltip("Oyun başından sonra her spawn noktasından kaç kez daha spawn yapılsın (1 = toplam 2 kez)")]
    public int extraSpawnsPerPoint = 1;
    [Tooltip("Çıkan zombi noktadan uzaklaştıktan sonra 2. zombi çıkmadan önce beklenecek süre (saniye)")]
    public float delayAfterZombieLeavesPoint = 4f;
    [Tooltip("Kontrol tarama sıklığı (saniye)")]
    public float spawnInterval = 0.5f;

    [Header("Zombi ve Oyuncu Mesafe Kontrolü")]
    [Tooltip("Önceki zombinin spawn noktasından sayılmış olması için gereken minimum uzaklık")]
    public float zombieClearedDistance = 5f;
    [Tooltip("Zombi yok olmuşsa/ölmüşse doğrudan uzaklaşmış sayılsın mı")]
    public bool countDestroyedZombieAsCleared = true;
    public string playerTag = "Player";
    [Tooltip("Oyuncu bu mesafeden daha yakınsa o noktadan 2. spawn yapılmaz")]
    public float minSpawnDistanceFromPlayer = 10f;
    [Tooltip("Spawn noktasında NavMesh arama yarıçapı")]
    public float navMeshSampleRadius = 6.0f;

    private readonly List<Transform> spawnPoints = new List<Transform>();
    private readonly List<int> remainingExtraSpawns = new List<int>();
    private readonly List<Transform> lastSpawnedZombies = new List<Transform>();
    private readonly List<bool> zombieClearedPoint = new List<bool>();
    private readonly List<float> leaveTimers = new List<float>();

    private Transform playerTransform;
    private float checkTimer;
    private bool initialized;
    private bool initialSpawnDone;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (initialized && spawnPoints.Count > 0) return;

        Transform parent = spawnPointsParent != null ? spawnPointsParent : transform;
        spawnPoints.Clear();
        remainingExtraSpawns.Clear();
        lastSpawnedZombies.Clear();
        zombieClearedPoint.Clear();
        leaveTimers.Clear();

        int extraCount = Mathf.Max(0, extraSpawnsPerPoint);

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child != null && child != parent)
            {
                AddSpawnPoint(child, extraCount);
            }
        }

        if (spawnPoints.Count == 0 && parent != transform)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child != null && child != transform)
                {
                    AddSpawnPoint(child, extraCount);
                }
            }
        }

        initialized = true;
    }

    private void AddSpawnPoint(Transform point, int extraCount)
    {
        spawnPoints.Add(point);
        remainingExtraSpawns.Add(extraCount);
        lastSpawnedZombies.Add(null);
        zombieClearedPoint.Add(false);
        leaveTimers.Add(0f);
    }

    private void Start()
    {
        EnsureInitialized();
        FindPlayer();

        if (zombiePrefab == null)
        {
            Debug.LogWarning("[ZombieSpawner] zombiePrefab atanmamış!");
            return;
        }

        if (spawnPoints.Count == 0)
        {
            Debug.LogWarning("[ZombieSpawner] Hiç spawn noktası bulunamadı! spawnPointsParent altında çocuk objeler olmalı.");
            return;
        }

        if (GameSaveSystem.IsRestoring)
        {
            // Continue: zombiler GameSaveManager tarafından kayıttan geri yüklenecek
            initialSpawnDone = true;
            checkTimer = Mathf.Max(0.1f, spawnInterval);
            return;
        }

        if (spawnOnceAtStartPerPoint)
        {
            for (int i = 0; i < spawnPoints.Count; i++)
            {
                if (spawnPoints[i] != null)
                {
                    GameObject spawned = SpawnAtPoint(spawnPoints[i]);
                    lastSpawnedZombies[i] = spawned != null ? spawned.transform : null;
                    zombieClearedPoint[i] = false;
                    leaveTimers[i] = 0f;
                }
            }
        }
        else
        {
            for (int i = 0; i < spawnPoints.Count; i++)
            {
                zombieClearedPoint[i] = true;
                leaveTimers[i] = Mathf.Max(0.2f, delayAfterZombieLeavesPoint);
            }
        }

        initialSpawnDone = true;
        checkTimer = Mathf.Max(0.1f, spawnInterval);
    }

    private void Update()
    {
        if (!initialSpawnDone || zombiePrefab == null || spawnPoints.Count == 0) return;

        if (!HasAnyRemainingExtraSpawn()) return;

        if (playerTransform == null)
        {
            FindPlayer();
        }

        UpdateLeaveTimers(Time.deltaTime);

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = Mathf.Max(0.1f, spawnInterval);
            EvaluatePointsForExtraSpawn();
        }
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    public bool HasAnyRemainingExtraSpawnPublic()
    {
        return HasAnyRemainingExtraSpawn();
    }

    private bool HasAnyRemainingExtraSpawn()
    {
        for (int i = 0; i < remainingExtraSpawns.Count; i++)
        {
            if (remainingExtraSpawns[i] > 0) return true;
        }
        return false;
    }

    private void UpdateLeaveTimers(float deltaTime)
    {
        for (int i = 0; i < spawnPoints.Count; i++)
        {
            if (remainingExtraSpawns[i] <= 0) continue;

            Transform point = spawnPoints[i];
            if (point == null) continue;

            Transform currentZombie = lastSpawnedZombies[i];
            bool zombieMissingOrInactive = currentZombie == null || !currentZombie.gameObject.activeInHierarchy;

            if (zombieMissingOrInactive)
            {
                if (countDestroyedZombieAsCleared && !zombieClearedPoint[i])
                {
                    zombieClearedPoint[i] = true;
                    leaveTimers[i] = Mathf.Max(0.2f, delayAfterZombieLeavesPoint);
                }
            }
            else
            {
                float flatDistFromPoint = GetFlatDistance(currentZombie.position, point.position);
                if (flatDistFromPoint >= zombieClearedDistance && !zombieClearedPoint[i])
                {
                    zombieClearedPoint[i] = true;
                    leaveTimers[i] = Mathf.Max(0.2f, delayAfterZombieLeavesPoint);
                }
            }

            if (zombieClearedPoint[i] && leaveTimers[i] > 0f)
            {
                leaveTimers[i] -= deltaTime;
            }
        }
    }

    private void EvaluatePointsForExtraSpawn()
    {
        for (int i = 0; i < spawnPoints.Count; i++)
        {
            if (remainingExtraSpawns[i] <= 0) continue;

            Transform point = spawnPoints[i];
            if (point == null) continue;

            if (!zombieClearedPoint[i] || leaveTimers[i] > 0f) continue;
            if (!IsPlayerFarFromPoint(point.position)) continue;

            GameObject spawned = SpawnAtPoint(point);
            remainingExtraSpawns[i]--;
            lastSpawnedZombies[i] = spawned != null ? spawned.transform : null;
            zombieClearedPoint[i] = false;
            leaveTimers[i] = 0f;
        }
    }

    private bool IsPlayerFarFromPoint(Vector3 pointPos)
    {
        if (playerTransform == null) return true;
        return GetFlatDistance(playerTransform.position, pointPos) >= minSpawnDistanceFromPlayer;
    }

    private float GetFlatDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    private GameObject SpawnAtPoint(Transform point)
    {
        Vector3 spawnPos = point.position;
        bool snappedToNavMesh = false;

        if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
        {
            spawnPos = hit.position;
            snappedToNavMesh = true;
        }

        GameObject zombieObj = Instantiate(zombiePrefab, spawnPos, point.rotation);

        NavMeshAgent agent = zombieObj.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (snappedToNavMesh)
            {
                agent.Warp(spawnPos);
            }
            else if (!agent.isOnNavMesh && NavMesh.SamplePosition(zombieObj.transform.position, out NavMeshHit fallbackHit, 15f, NavMesh.AllAreas))
            {
                agent.Warp(fallbackHit.position);
            }
        }

        return zombieObj;
    }

    public SpawnerSaveData ExportState(IList<ZombieAI> savedZombies)
    {
        EnsureInitialized();

        int n = spawnPoints.Count;
        SpawnerSaveData data = new SpawnerSaveData
        {
            remainingExtra = new int[n],
            cleared = new bool[n],
            leaveTimer = new float[n],
            lastZombieIndex = new int[n]
        };

        for (int i = 0; i < n; i++)
        {
            data.remainingExtra[i] = remainingExtraSpawns[i];
            data.cleared[i] = zombieClearedPoint[i];
            data.leaveTimer[i] = leaveTimers[i];

            int foundIndex = -1;
            Transform last = lastSpawnedZombies[i];
            if (last != null && savedZombies != null)
            {
                for (int j = 0; j < savedZombies.Count; j++)
                {
                    if (savedZombies[j] != null && savedZombies[j].transform == last)
                    {
                        foundIndex = j;
                        break;
                    }
                }
            }
            data.lastZombieIndex[i] = foundIndex;
        }

        return data;
    }

    public void ImportState(SpawnerSaveData data, IList<ZombieAI> restoredZombies)
    {
        EnsureInitialized();
        if (data == null || data.remainingExtra == null) return;

        int n = Mathf.Min(spawnPoints.Count, data.remainingExtra.Length);
        for (int i = 0; i < n; i++)
        {
            remainingExtraSpawns[i] = data.remainingExtra[i];
            zombieClearedPoint[i] = data.cleared[i];
            leaveTimers[i] = data.leaveTimer[i];

            int idx = data.lastZombieIndex[i];
            bool valid = restoredZombies != null && idx >= 0 && idx < restoredZombies.Count && restoredZombies[idx] != null;
            lastSpawnedZombies[i] = valid ? restoredZombies[idx].transform : null;
        }

        initialSpawnDone = true;
    }

    public ZombieAI RestoreZombie(ZombieSaveData data)
    {
        if (zombiePrefab == null || data == null) return null;

        Vector3 pos = data.position;
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            pos = hit.position;
        }

        GameObject zombieObj = Instantiate(zombiePrefab, pos, Quaternion.Euler(0f, data.yRotation, 0f));

        NavMeshAgent agent = zombieObj.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.Warp(pos);
        }

        ZombieAI ai = zombieObj.GetComponent<ZombieAI>();
        if (ai != null)
        {
            ai.ImportHealth(data.health);
        }

        return ai;
    }

    private void OnDrawGizmosSelected()
    {
        Transform parent = spawnPointsParent != null ? spawnPointsParent : transform;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null || child == parent) continue;

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(child.position, 0.35f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(child.position, zombieClearedDistance);

            Gizmos.color = new Color(0f, 1f, 0.4f, 0.16f);
            Gizmos.DrawWireSphere(child.position, minSpawnDistanceFromPlayer);
        }
    }
}