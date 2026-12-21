using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    [Header("Karakter Prefabları (2 Adet)")]
    public GameObject[] characterPrefabs;

    [Header("Spawn Noktası")]
    public Transform spawnPoint;
    public string spawnPointObjectName = "PlayerSpawnPoint";

    [Header("Varsayılan Seçim")]
    public int defaultCharacterIndex = 0;

    private const string SelectedCharacterKey = "SelectedCharacterIndex";

    private void Awake()
    {
        if (spawnPoint == null)
        {
            GameObject foundSpawn = GameObject.Find(spawnPointObjectName);
            if (foundSpawn != null)
            {
                spawnPoint = foundSpawn.transform;
            }
        }
    }

    private void Start()
    {
        SpawnSelectedPlayer();
    }

    public void SpawnSelectedPlayer()
    {
        if (characterPrefabs == null || characterPrefabs.Length == 0)
        {
            Debug.LogWarning("PlayerSpawner: characterPrefabs listesi boş!");
            return;
        }

        if (spawnPoint == null)
        {
            Debug.LogWarning("PlayerSpawner: PlayerSpawnPoint bulunamadı, (0,0,0) kullanılıyor.");
        }

        int selectedIndex = PlayerPrefs.GetInt(SelectedCharacterKey, defaultCharacterIndex);
        selectedIndex = Mathf.Clamp(selectedIndex, 0, characterPrefabs.Length - 1);

        GameObject prefabToSpawn = characterPrefabs[selectedIndex];
        if (prefabToSpawn == null)
        {
            Debug.LogError($"PlayerSpawner: {selectedIndex}. sıradaki karakter prefab'ı atanmamış!");
            return;
        }

        // Sahnede sahipsiz/eski Player objesi varsa çakışmayı önlemek için kaldır
        GameObject existingPlayer = GameObject.FindGameObjectWithTag("Player");
        if (existingPlayer != null)
        {
            Destroy(existingPlayer);
        }

        Vector3 targetPos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion targetRot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        GameObject spawnedPlayer = Instantiate(prefabToSpawn, targetPos, targetRot);
        spawnedPlayer.name = prefabToSpawn.name;

        // Kamera varsa spawnlanan oyuncuyu takip edecek şekilde bağla
        CameraFollow camFollow = FindFirstObjectByType<CameraFollow>();
        if (camFollow != null)
        {
            camFollow.target = spawnedPlayer.transform;
        }
    }
}