using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MissionFlowManager : MonoBehaviour
{
    [Header("Hedef İşareti ve Yönlendirme Oku")]
    [SerializeField] private GameObject extractionMarker;
    [SerializeField] private GameObject directionArrow;
    [SerializeField] private float abovePlayerHeight = 2.4f;
    [SerializeField] private float arrowTurnSpeed = 16f;
    [SerializeField] private Vector3 arrowModelRotationOffset = new Vector3(0f, 180f, 0f);

    [Header("Zombi ve Oyuncu Kontrolü")]
    [SerializeField] private ZombieSpawner zombieSpawner;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float zombieCheckInterval = 0.05f;
    [SerializeField] private float initialGraceDelay = 0.5f;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";

    private Transform playerTransform;
    private PlayerController playerController;
    private float checkTimer;
    private float elapsedTime;
    private bool extractionUnlocked;
    private bool gameOverTriggered;

    private void Awake()
    {
        if (extractionMarker != null) extractionMarker.SetActive(false);
        if (directionArrow != null) directionArrow.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (zombieSpawner == null)
        {
            zombieSpawner = FindFirstObjectByType<ZombieSpawner>();
        }
    }

    private void OnEnable()
    {
        if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    private void OnDisable()
    {
        if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        EnsurePlayerReference();

        if (!gameOverTriggered && IsPlayerDead())
        {
            TriggerGameOver();
            return;
        }

        if (gameOverTriggered) return;

        if (!extractionUnlocked)
        {
            checkTimer -= Time.deltaTime;
            if (checkTimer <= 0f)
            {
                checkTimer = Mathf.Max(0.02f, zombieCheckInterval);
                if (elapsedTime >= initialGraceDelay && AreAllZombiesEliminated())
                {
                    UnlockExtraction();
                }
            }
        }
        else
        {
            UpdateDirectionArrow();
        }
    }

    private void EnsurePlayerReference()
    {
        if (playerTransform != null && playerController != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerController = playerObj.GetComponent<PlayerController>();
        }
    }

    private bool IsPlayerDead()
    {
        if (playerController == null) return false;
        return playerController.CurrentHealth <= 0f;
    }

    private bool AreAllZombiesEliminated()
    {
        if (zombieSpawner != null && zombieSpawner.HasAnyRemainingExtraSpawnPublic())
        {
            return false;
        }

        ZombieAI[] activeZombies = FindObjectsByType<ZombieAI>(FindObjectsSortMode.None);
        for (int i = 0; i < activeZombies.Length; i++)
        {
            ZombieAI z = activeZombies[i];
            if (z != null && z.gameObject.activeInHierarchy && !z.IsDead)
            {
                return false;
            }
        }

        return true;
    }

    private void UnlockExtraction()
    {
        extractionUnlocked = true;

        if (extractionMarker != null)
        {
            extractionMarker.SetActive(true);
        }

        if (directionArrow != null)
        {
            directionArrow.SetActive(true);
            UpdateDirectionArrow();
        }
    }

    private void UpdateDirectionArrow()
    {
        if (directionArrow == null || extractionMarker == null) return;

        if (playerTransform == null)
        {
            EnsurePlayerReference();
            if (playerTransform == null) return;
        }

        Vector3 arrowPos = playerTransform.position + Vector3.up * abovePlayerHeight;
        directionArrow.transform.position = arrowPos;

        Vector3 toMarker = extractionMarker.transform.position - arrowPos;
        toMarker.y = 0f;

        if (toMarker.sqrMagnitude > 0.001f)
        {
            Quaternion lookRot = Quaternion.LookRotation(toMarker.normalized, Vector3.up);
            Quaternion targetRot = lookRot * Quaternion.Euler(arrowModelRotationOffset);
            directionArrow.transform.rotation = Quaternion.Slerp(
                directionArrow.transform.rotation,
                targetRot,
                arrowTurnSpeed * Time.deltaTime
            );
        }
    }

    public bool IsGameOver => gameOverTriggered;

    public MissionSaveData ExportState()
    {
        return new MissionSaveData
        {
            elapsedTime = elapsedTime,
            extractionUnlocked = extractionUnlocked
        };
    }

    public void ImportState(MissionSaveData data)
    {
        if (data == null) return;

        elapsedTime = data.elapsedTime;
        if (data.extractionUnlocked && !extractionUnlocked)
        {
            UnlockExtraction();
        }
    }

    private void TriggerGameOver()
    {
        gameOverTriggered = true;
        GameSaveSystem.Clear();

        if (directionArrow != null)
        {
            directionArrow.SetActive(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    private void OnRetryClicked()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}