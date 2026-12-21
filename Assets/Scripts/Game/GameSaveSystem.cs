using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerSaveData
{
    public Vector3 position;
    public float yRotation;
    public float health;
    public int ammo;
}

[Serializable]
public class ZombieSaveData
{
    public Vector3 position;
    public float yRotation;
    public float health;
}

[Serializable]
public class SpawnerSaveData
{
    public int[] remainingExtra = new int[0];
    public bool[] cleared = new bool[0];
    public float[] leaveTimer = new float[0];
    public int[] lastZombieIndex = new int[0];
}

[Serializable]
public class PickupSaveData
{
    public bool isHealth;
    public Vector3 position;
}

[Serializable]
public class MissionSaveData
{
    public float elapsedTime;
    public bool extractionUnlocked;
}

[Serializable]
public class CameraSaveData
{
    public float yaw;
    public float pitch;
}

[Serializable]
public class GameSnapshot
{
    public int version = GameSaveSystem.CurrentVersion;
    public string sceneName;
    public PlayerSaveData player = new PlayerSaveData();
    public List<ZombieSaveData> zombies = new List<ZombieSaveData>();
    public SpawnerSaveData spawner = new SpawnerSaveData();
    public List<PickupSaveData> pickups = new List<PickupSaveData>();
    public MissionSaveData mission = new MissionSaveData();
    public CameraSaveData camera = new CameraSaveData();
}

public static class GameSaveSystem
{
    public const int CurrentVersion = 1;
    private const string SnapshotKey = "GameSnapshotJson";

    // Continue'a basılınca doldurulur, GameSaveManager geri yükleyince boşaltılır.
    public static GameSnapshot PendingSnapshot { get; set; }

    // Sahnede GameSaveManager yoksa spawner'lar normal çalışsın diye ikisi birlikte kontrol edilir.
    public static bool IsRestoring
    {
        get { return PendingSnapshot != null && UnityEngine.Object.FindFirstObjectByType<GameSaveManager>() != null; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PendingSnapshot = null;
    }

    public static bool HasSnapshot()
    {
        GameSnapshot snapshot;
        return TryRead(out snapshot);
    }

    public static void Save(GameSnapshot snapshot)
    {
        if (snapshot == null) return;

        PlayerPrefs.SetString(SnapshotKey, JsonUtility.ToJson(snapshot));
        PlayerPrefs.Save();
    }

    public static bool PrepareContinue()
    {
        GameSnapshot snapshot;
        if (TryRead(out snapshot))
        {
            PendingSnapshot = snapshot;
            return true;
        }

        PendingSnapshot = null;
        return false;
    }

    public static void Clear()
    {
        PendingSnapshot = null;

        if (PlayerPrefs.HasKey(SnapshotKey))
        {
            PlayerPrefs.DeleteKey(SnapshotKey);
            PlayerPrefs.Save();
        }
    }

    private static bool TryRead(out GameSnapshot snapshot)
    {
        snapshot = null;

        string json = PlayerPrefs.GetString(SnapshotKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return false;

        try
        {
            snapshot = JsonUtility.FromJson<GameSnapshot>(json);
        }
        catch (Exception)
        {
            snapshot = null;
        }

        if (snapshot == null
            || snapshot.version != CurrentVersion
            || snapshot.player == null
            || snapshot.player.health <= 0f)
        {
            snapshot = null;
            return false;
        }

        return true;
    }
}