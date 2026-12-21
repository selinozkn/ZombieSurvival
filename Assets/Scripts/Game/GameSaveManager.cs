using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// GameScene'e boş bir GameObject açıp bu script'i ekle (adı: GameSaveManager).
public class GameSaveManager : MonoBehaviour
{
    private bool isRestoring;

    private void Start()
    {
        if (GameSaveSystem.IsRestoring)
        {
            StartCoroutine(RestoreRoutine());
        }
    }

    // Telefonda uygulama arka plana atılınca (ana ekrana çıkış, çağrı, kilit) otomatik kaydet.
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveSnapshot();
        }
    }

    public void SaveSnapshot()
    {
        if (isRestoring) return;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null || player.CurrentHealth <= 0f) return;

        MissionFlowManager mission = FindFirstObjectByType<MissionFlowManager>();
        if (mission != null && mission.IsGameOver) return;

        ZombieSpawner spawner = FindFirstObjectByType<ZombieSpawner>();
        PickupSpawner pickupSpawner = FindFirstObjectByType<PickupSpawner>();
        CameraFollow cam = FindFirstObjectByType<CameraFollow>();

        GameSnapshot snapshot = new GameSnapshot();
        snapshot.sceneName = SceneManager.GetActiveScene().name;

        snapshot.player = new PlayerSaveData
        {
            position = player.transform.position,
            yRotation = player.transform.eulerAngles.y,
            health = player.CurrentHealth,
            ammo = player.currentAmmo
        };

        List<ZombieAI> living = new List<ZombieAI>();
        ZombieAI[] allZombies = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        for (int i = 0; i < allZombies.Length; i++)
        {
            ZombieAI z = allZombies[i];
            if (z != null && z.gameObject.activeInHierarchy && !z.IsDead)
            {
                living.Add(z);
            }
        }

        for (int i = 0; i < living.Count; i++)
        {
            snapshot.zombies.Add(new ZombieSaveData
            {
                position = living[i].transform.position,
                yRotation = living[i].transform.eulerAngles.y,
                health = living[i].CurrentHealth
            });
        }

        if (spawner != null) snapshot.spawner = spawner.ExportState(living);
        if (pickupSpawner != null) snapshot.pickups = pickupSpawner.ExportState();
        if (mission != null) snapshot.mission = mission.ExportState();
        if (cam != null) snapshot.camera = new CameraSaveData { yaw = cam.yaw, pitch = cam.pitch };

        GameSaveSystem.Save(snapshot);
    }

    private IEnumerator RestoreRoutine()
    {
        isRestoring = true;
        GameSnapshot snapshot = GameSaveSystem.PendingSnapshot;

        // PlayerSpawner oyuncuyu Start'ta oluşturuyor; en az 1 kare bekleyip oyuncuyu bul.
        PlayerController player = null;
        float waited = 0f;
        while (player == null && waited < 3f)
        {
            yield return null;
            waited += Time.unscaledDeltaTime;
            player = FindFirstObjectByType<PlayerController>();
        }

        try
        {
            ApplySnapshot(snapshot, player);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }

        GameSaveSystem.PendingSnapshot = null;
        isRestoring = false;
    }

    private void ApplySnapshot(GameSnapshot snapshot, PlayerController player)
    {
        if (snapshot == null) return;

        if (player != null && snapshot.player != null)
        {
            player.ImportState(
                snapshot.player.position,
                snapshot.player.yRotation,
                snapshot.player.health,
                snapshot.player.ammo);
        }
        else
        {
            Debug.LogWarning("[GameSaveManager] Oyuncu bulunamadı, oyuncu durumu geri yüklenemedi.");
        }

        ZombieSpawner spawner = FindFirstObjectByType<ZombieSpawner>();
        if (spawner != null)
        {
            List<ZombieAI> restored = new List<ZombieAI>();
            for (int i = 0; i < snapshot.zombies.Count; i++)
            {
                restored.Add(spawner.RestoreZombie(snapshot.zombies[i]));
            }

            spawner.ImportState(snapshot.spawner, restored);
        }

        PickupSpawner pickupSpawner = FindFirstObjectByType<PickupSpawner>();
        if (pickupSpawner != null)
        {
            pickupSpawner.ImportState(snapshot.pickups);
        }

        MissionFlowManager mission = FindFirstObjectByType<MissionFlowManager>();
        if (mission != null)
        {
            mission.ImportState(snapshot.mission);
        }

        CameraFollow cam = FindFirstObjectByType<CameraFollow>();
        if (cam != null && snapshot.camera != null)
        {
            cam.SetOrbitAndSnap(snapshot.camera.yaw, snapshot.camera.pitch);
        }
    }
}