using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseController : MonoBehaviour
{
    [Header("UI Referansları")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private CanvasGroup playingCanvasGroup;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button returnMainMenuButton;

    /*
    [Header("Shooter Image Alpha")]
    [SerializeField] private Image shootButtonImage;
    [Range(0f, 1f)]
    [SerializeField] private float pausedShootImageAlpha = 0.35f;
    */

    [Header("Bağlantılar")]
    [SerializeField] private MobileInputController mobileInputController;
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";

    private bool isPaused;
    //private float originalShootImageAlpha = 1f;
    //private bool hasCachedShootAlpha;

    private void Awake()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (mobileInputController == null)
        {
            mobileInputController = FindFirstObjectByType<MobileInputController>();
        }

        //CacheShootImageAlpha();
        SetPlayingControlsInteractable(true);
        //SetShootImagePausedAlpha(false);
    }

    private void OnEnable()
    {
        if (pauseButton != null) pauseButton.onClick.AddListener(PauseGame);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (returnMainMenuButton != null)
        {
            returnMainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
            returnMainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }
    }

    private void OnDisable()
    {
        if (pauseButton != null) pauseButton.onClick.RemoveListener(PauseGame);
        if (resumeButton != null) resumeButton.onClick.RemoveListener(ResumeGame);
        if (returnMainMenuButton != null) returnMainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
    }

    public void PauseGame()
    {
        if (isPaused) return;
        isPaused = true;

        Time.timeScale = 0f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }

        //CacheShootImageAlpha();
        SetPlayingControlsInteractable(false);
        //SetShootImagePausedAlpha(true);

        if (mobileInputController != null)
        {
            mobileInputController.SetPaused(true);
            mobileInputController.gameObject.SetActive(false);
        }
    }

    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;

        Time.timeScale = 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        SetPlayingControlsInteractable(true);
        //SetShootImagePausedAlpha(false);

        if (mobileInputController != null)
        {
            mobileInputController.gameObject.SetActive(true);
            mobileInputController.SetPaused(false);
        }
    }

    public void ReturnToMainMenu()
    {
        GameSaveManager saveManager = FindFirstObjectByType<GameSaveManager>();
        if (saveManager != null)
        {
            saveManager.SaveSnapshot();
        }

        isPaused = false;
        Time.timeScale = 1f;
        SetPlayingControlsInteractable(true);
        //SetShootImagePausedAlpha(false);
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    /*
    private void CacheShootImageAlpha()
    {
        if (shootButtonImage != null && !hasCachedShootAlpha)
        {
            originalShootImageAlpha = shootButtonImage.color.a;
            hasCachedShootAlpha = true;
        }
    }

    private void SetShootImagePausedAlpha(bool paused)
    {
        if (shootButtonImage == null) return;

        Color c = shootButtonImage.color;
        c.a = paused ? Mathf.Min(originalShootImageAlpha, pausedShootImageAlpha) : originalShootImageAlpha;
        shootButtonImage.color = c;
    }
    */

    private void SetPlayingControlsInteractable(bool interactable)
    {
        if (playingCanvasGroup != null)
        {
            playingCanvasGroup.interactable = interactable;
            playingCanvasGroup.blocksRaycasts = interactable;
        }
    }
}