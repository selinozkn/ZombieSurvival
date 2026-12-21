using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Paneller")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject characterSelectPanel;

    [Header("Ana Menü Butonları")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Ayarlar Kontrolleri")]
    [SerializeField] private Button backButton;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Button bgmMuteButton;
    [SerializeField] private Image bgmIconImage;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button sfxMuteButton;
    [SerializeField] private Image sfxIconImage;

    [Header("Ses İkonları")]
    [SerializeField] private Sprite soundOnIcon;
    [SerializeField] private Sprite soundOffIcon;

    [Header("Sahne ve Kayıt Ayarları")]
    [SerializeField] private string gameSceneName = "GameScene";

    private const string SAVE_LEVEL_KEY = "SavedLevel";
    private const string HAS_STARTED_GAME_KEY = "HasStartedGame";
    private const string SELECTED_CHARACTER_KEY = "SelectedCharacterIndex";
    private const string BGM_KEY = "BGMVol";
    private const string SFX_KEY = "SFXVol";
    private const string LAST_BGM_VOL_KEY = "LastNonZeroBGMVol";
    private const string LAST_SFX_VOL_KEY = "LastNonZeroSFXVol";

    private InputAction cancelAction;
    private bool isSyncingAudioUI;
    private float currentBGMVol;
    private float currentSFXVol;

    private void Awake()
    {
        cancelAction = new InputAction("Cancel", binding: "<Keyboard>/escape");
        cancelAction.AddBinding("<Gamepad>/buttonEast");
    }

    private void OnEnable()
    {
        cancelAction.Enable();
        cancelAction.performed += OnCancelPerformed;
    }

    private void OnDisable()
    {
        cancelAction.performed -= OnCancelPerformed;
        cancelAction.Disable();
    }

    private void OnCancelPerformed(InputAction.CallbackContext context)
    {
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            OnBackClicked();
        }
        else if (characterSelectPanel != null && characterSelectPanel.activeSelf)
        {
            CloseCharacterSelectToMainMenu();
        }
    }

    private void Start()
    {
        ShowMainPanel();

        bool hasSave = GameSaveSystem.HasSnapshot();
        if (continueButton != null)
        {
            continueButton.interactable = hasSave;
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        if (backButton != null) backButton.onClick.AddListener(OnBackClicked);

        InitializeAudioUI();

        if (newGameButton != null)
        {
            SelectUIElement(newGameButton.gameObject);
        }
    }

    private void InitializeAudioUI()
    {
        isSyncingAudioUI = true;

        float bgmVol = AudioManager.Instance != null
            ? AudioManager.Instance.GetSavedBGMVolume()
            : PlayerPrefs.GetFloat(BGM_KEY, 0.75f);

        float sfxVol = AudioManager.Instance != null
            ? AudioManager.Instance.GetSavedSFXVolume()
            : PlayerPrefs.GetFloat(SFX_KEY, 0.75f);

        currentBGMVol = Mathf.Clamp01(bgmVol);
        currentSFXVol = Mathf.Clamp01(sfxVol);

        if (currentBGMVol > 0.001f) PlayerPrefs.SetFloat(LAST_BGM_VOL_KEY, currentBGMVol);
        if (currentSFXVol > 0.001f) PlayerPrefs.SetFloat(LAST_SFX_VOL_KEY, currentSFXVol);

        if (bgmSlider != null)
        {
            bgmSlider.minValue = 0f;
            bgmSlider.maxValue = 1f;
            bgmSlider.value = currentBGMVol;
            bgmSlider.onValueChanged.AddListener(OnBGMSliderChanged);
        }

        if (bgmMuteButton != null)
        {
            bgmMuteButton.onClick.AddListener(OnBGMMuteButtonClicked);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.value = currentSFXVol;
            sfxSlider.onValueChanged.AddListener(OnSFXSliderChanged);
        }

        if (sfxMuteButton != null)
        {
            sfxMuteButton.onClick.AddListener(OnSFXMuteButtonClicked);
        }

        UpdateAudioIcon(bgmIconImage, currentBGMVol > 0.001f);
        UpdateAudioIcon(sfxIconImage, currentSFXVol > 0.001f);

        isSyncingAudioUI = false;
    }

    private void ShowMainPanel()
    {
        if (mainPanel != null) mainPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
    }

    public void CloseCharacterSelectToMainMenu()
    {
        ShowMainPanel();
        if (newGameButton != null)
        {
            SelectUIElement(newGameButton.gameObject);
        }
    }

    private void OnNewGameClicked()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (characterSelectPanel != null) characterSelectPanel.SetActive(true);
    }

    private void OnContinueClicked()
    {
        if (!GameSaveSystem.PrepareContinue())
        {
            if (continueButton != null) continueButton.interactable = false;
            return;
        }

        if (!PlayerPrefs.HasKey(SELECTED_CHARACTER_KEY))
        {
            PlayerPrefs.SetInt(SELECTED_CHARACTER_KEY, 0);
        }

        string sceneToLoad = PlayerPrefs.HasKey(SAVE_LEVEL_KEY)
            ? PlayerPrefs.GetString(SAVE_LEVEL_KEY, gameSceneName)
            : gameSceneName;

        if (string.IsNullOrEmpty(sceneToLoad))
        {
            sceneToLoad = gameSceneName;
        }

        PlayerPrefs.SetString(SAVE_LEVEL_KEY, sceneToLoad);
        PlayerPrefs.SetInt(HAS_STARTED_GAME_KEY, 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(sceneToLoad);
    }

    private void OnSettingsClicked()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);

        if (bgmSlider != null)
        {
            SelectUIElement(bgmSlider.gameObject);
        }
    }

    private void OnBackClicked()
    {
        PlayerPrefs.Save();
        ShowMainPanel();

        if (newGameButton != null)
        {
            SelectUIElement(newGameButton.gameObject);
        }
    }

    private void OnQuitClicked()
    {
        PlayerPrefs.Save();
        Application.Quit();
    }

    private void OnBGMSliderChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        currentBGMVol = clamped;

        if (clamped > 0.001f)
        {
            PlayerPrefs.SetFloat(LAST_BGM_VOL_KEY, clamped);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetBGMVolume(clamped);
        }
        else
        {
            PlayerPrefs.SetFloat(BGM_KEY, clamped);
        }

        UpdateAudioIcon(bgmIconImage, clamped > 0.001f);
    }

    private void OnBGMMuteButtonClicked()
    {
        if (isSyncingAudioUI) return;

        isSyncingAudioUI = true;
        bool isCurrentlyOn = currentBGMVol > 0.001f;
        float targetVol = isCurrentlyOn
            ? 0f
            : Mathf.Max(0.1f, PlayerPrefs.GetFloat(LAST_BGM_VOL_KEY, 0.75f));

        currentBGMVol = targetVol;

        if (bgmSlider != null)
        {
            bgmSlider.value = targetVol;
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetBGMVolume(targetVol);
        }

        UpdateAudioIcon(bgmIconImage, targetVol > 0.001f);
        isSyncingAudioUI = false;
    }

    private void OnSFXSliderChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        currentSFXVol = clamped;

        if (clamped > 0.001f)
        {
            PlayerPrefs.SetFloat(LAST_SFX_VOL_KEY, clamped);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(clamped);
        }
        else
        {
            PlayerPrefs.SetFloat(SFX_KEY, clamped);
        }

        UpdateAudioIcon(sfxIconImage, clamped > 0.001f);
    }

    private void OnSFXMuteButtonClicked()
    {
        if (isSyncingAudioUI) return;

        isSyncingAudioUI = true;
        bool isCurrentlyOn = currentSFXVol > 0.001f;
        float targetVol = isCurrentlyOn
            ? 0f
            : Mathf.Max(0.1f, PlayerPrefs.GetFloat(LAST_SFX_VOL_KEY, 0.75f));

        currentSFXVol = targetVol;

        if (sfxSlider != null)
        {
            sfxSlider.value = targetVol;
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(targetVol);
        }

        UpdateAudioIcon(sfxIconImage, targetVol > 0.001f);
        isSyncingAudioUI = false;
    }

    private void UpdateAudioIcon(Image targetIcon, bool isOn)
    {
        if (targetIcon == null) return;

        if (isOn && soundOnIcon != null)
        {
            targetIcon.sprite = soundOnIcon;
        }
        else if (!isOn && soundOffIcon != null)
        {
            targetIcon.sprite = soundOffIcon;
        }
    }

    private void SelectUIElement(GameObject element)
    {
        if (EventSystem.current != null && element != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(element);
        }
    }
}