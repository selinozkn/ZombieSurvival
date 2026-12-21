using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PickupSpawner : MonoBehaviour
{
    [Header("Pickup Prefab'ları")]
    public GameObject healthPickupPrefab;
    public GameObject ammoPickupPrefab;
    [Range(0f, 1f)]
    [Tooltip("0.45 = %45 Health, %55 Ammo")]
    public float healthChance = 0.45f;
    [Tooltip("Referans yüksekliğinin (örneğin zemin/areaCenter) ne kadar üstüne kadar spawn olabilsin")]
    public float maxHeightAboveReference = 1.2f;

    [Header("Adet ve Zamanlama Ayarları")]
    [Tooltip("Sahnede en az bulunması hedeflenen toplam pickup sayısı")]
    public int minActivePickups = 4;
    [Tooltip("Sahnede aynı anda bulunabilecek en fazla pickup sayısı")]
    public int maxActivePickups = 10;
    public float spawnInterval = 3.5f;
    [Tooltip("Yüzeyin ne kadar üzerinde spawn olsun")]
    public float yOffsetAboveSurface = 0.5f;

    [Header("Alan, Mesafe ve Yüzey Sınırları")]
    public Transform areaCenter;
    public float spawnAreaRadius = 25f;
    [Tooltip("Oyuncunun bu mesafesinden daha yakında spawn olmaz")]
    public float minDistanceFromPlayer = 6f;
    [Tooltip("Diğer pickup'larla arasındaki minimum mesafe")]
    public float minSpacingBetweenPickups = 3f;
    public float raycastStartHeight = 30f;
    public float raycastMaxDistance = 60f;
    [Tooltip("Yerdeki zemin ve oyuncunun çıkabileceği eşyaların layer'ı")]
    public LayerMask spawnableSurfaceLayer;
    [Range(0f, 1f)]
    [Tooltip("Yüzey eğimi sınırı (0.65 = yataya yakın zemin ve kasaların üstü)")]
    public float minSurfaceUpDot = 0.65f;
    public string playerTag = "Player";

    private readonly List<GameObject> activePickups = new List<GameObject>();
    private Transform playerTransform;
    private const int MaxPlacementAttempts = 25;

    private void Awake()
    {
        if (areaCenter == null)
        {
            areaCenter = transform;
        }
    }

    private void Start()
    {
        FindPlayer();
        StartCoroutine(SpawnLoop());
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    private IEnumerator SpawnLoop()
    {
        int clampedMin = Mathf.Max(0, minActivePickups);
        int clampedMax = Mathf.Max(clampedMin, maxActivePickups);

        int initialCount = GameSaveSystem.IsRestoring ? 0 : Mathf.Min(clampedMin, clampedMax);
        for (int i = 0; i < initialCount; i++)
        {
            TrySpawnSinglePickup();
        }

        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            CleanupDestroyedPickups();

            if (playerTransform == null)
            {
                FindPlayer();
            }

            clampedMin = Mathf.Max(0, minActivePickups);
            clampedMax = Mathf.Max(clampedMin, maxActivePickups);

            if (activePickups.Count >= clampedMax) continue;

            if (activePickups.Count < clampedMin)
            {
                int deficit = Mathf.Min(clampedMin - activePickups.Count, clampedMax - activePickups.Count);
                for (int i = 0; i < deficit; i++)
                {
                    TrySpawnSinglePickup();
                }
            }
            else
            {
                TrySpawnSinglePickup();
            }
        }
    }

    private void CleanupDestroyedPickups()
    {
        for (int i = activePickups.Count - 1; i >= 0; i--)
        {
            if (activePickups[i] == null)
            {
                activePickups.RemoveAt(i);
            }
        }
    }

    public bool TrySpawnSinglePickup()
    {
        CleanupDestroyedPickups();

        int clampedMax = Mathf.Max(0, maxActivePickups);
        if (activePickups.Count >= clampedMax) return false;

        GameObject chosenPrefab = GetRandomPickupPrefab();
        if (chosenPrefab == null) return false;

        if (!TryFindValidSpawnPosition(out Vector3 spawnPos))
        {
            return false;
        }

        GameObject spawned = Instantiate(chosenPrefab, spawnPos, Quaternion.identity);
        activePickups.Add(spawned);
        return true;
    }

    private GameObject GetRandomPickupPrefab()
    {
        if (healthPickupPrefab != null && ammoPickupPrefab != null)
        {
            return Random.value < healthChance ? healthPickupPrefab : ammoPickupPrefab;
        }

        return healthPickupPrefab != null ? healthPickupPrefab : ammoPickupPrefab;
    }

    private bool TryFindValidSpawnPosition(out Vector3 validPosition)
    {
        validPosition = Vector3.zero;
        Vector3 centerPos = areaCenter != null ? areaCenter.position : transform.position;
        LayerMask maskToUse = spawnableSurfaceLayer.value != 0 ? spawnableSurfaceLayer : ~0;

        for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * spawnAreaRadius;
            Vector3 rayOrigin = new Vector3(
                centerPos.x + randomCircle.x,
                centerPos.y + raycastStartHeight,
                centerPos.z + randomCircle.y
            );

            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, raycastMaxDistance, maskToUse, QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            float referenceY = playerTransform != null ? playerTransform.position.y : centerPos.y;
            if (hit.point.y > referenceY + maxHeightAboveReference)
            {
                continue;
            }

            if (Vector3.Dot(hit.normal, Vector3.up) < minSurfaceUpDot)
            {
                continue;
            }

            Vector3 candidatePos = hit.point + Vector3.up * yOffsetAboveSurface;

            if (playerTransform != null)
            {
                float distToPlayer = Vector3.Distance(
                    new Vector3(candidatePos.x, 0f, candidatePos.z),
                    new Vector3(playerTransform.position.x, 0f, playerTransform.position.z)
                );

                if (distToPlayer < minDistanceFromPlayer)
                {
                    continue;
                }
            }

            bool tooCloseToOtherPickup = false;
            for (int i = 0; i < activePickups.Count; i++)
            {
                if (activePickups[i] == null) continue;
                if (Vector3.Distance(candidatePos, activePickups[i].transform.position) < minSpacingBetweenPickups)
                {
                    tooCloseToOtherPickup = true;
                    break;
                }
            }

            if (tooCloseToOtherPickup)
            {
                continue;
            }

            validPosition = candidatePos;
            return true;
        }

        return false;
    }

    public List<PickupSaveData> ExportState()
    {
        CleanupDestroyedPickups();

        List<PickupSaveData> list = new List<PickupSaveData>();
        for (int i = 0; i < activePickups.Count; i++)
        {
            GameObject go = activePickups[i];
            if (go == null) continue;

            PickupItem item = go.GetComponentInChildren<PickupItem>();
            if (item == null) continue;

            list.Add(new PickupSaveData
            {
                isHealth = item.pickupType == PickupItem.PickupType.Health,
                position = go.transform.position
            });
        }

        return list;
    }

    public void ImportState(List<PickupSaveData> saved)
    {
        for (int i = activePickups.Count - 1; i >= 0; i--)
        {
            if (activePickups[i] != null) Destroy(activePickups[i]);
        }
        activePickups.Clear();

        if (saved == null) return;

        for (int i = 0; i < saved.Count; i++)
        {
            GameObject prefab = saved[i].isHealth ? healthPickupPrefab : ammoPickupPrefab;
            if (prefab == null) continue;

            activePickups.Add(Instantiate(prefab, saved[i].position, Quaternion.identity));
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 centerPos = areaCenter != null ? areaCenter.position : transform.position;

        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.4f);
        Gizmos.DrawWireSphere(centerPos, spawnAreaRadius);

        if (playerTransform != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.55f);
            Gizmos.DrawWireSphere(playerTransform.position, minDistanceFromPlayer);
        }
    }
}