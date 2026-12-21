using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CharacterSelectController : MonoBehaviour
{
    [Serializable]
    public class CharacterChoice
    {
        public string displayName = "LIS";
        public GameObject characterPrefab;
        public Vector3 localPositionOffset = Vector3.zero;
        public Vector3 localEulerOffset = Vector3.zero;
        public float previewScale = 1f;
    }

    [Header("Karakter Listesi (0 = LIS, 1 = SHAUN)")]
    [SerializeField]
    private List<CharacterChoice> characters = new List<CharacterChoice>
    {
        new CharacterChoice { displayName = "LIS" },
        new CharacterChoice { displayName = "SHAUN" }
    };
    [SerializeField] private int defaultCharacterIndex = 0;

    [Header("3D Ön İzleme")]
    [SerializeField] private Transform previewSpawnPoint;
    [SerializeField] private float previewRotationSpeed = 25f;
    [SerializeField] private string idleStateName = "character_Idle";
    [SerializeField] private string fallbackStateName = "Movement";

    [Header("UI Referansları")]
    [SerializeField] private TextMeshProUGUI characterNameText;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button playButton;
    [SerializeField] private Button backButton;

    [Header("Sahne ve Kayıt")]
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private MainMenuController mainMenuController;

    private const string SELECTED_CHARACTER_KEY = "SelectedCharacterIndex";
    private const string SAVE_LEVEL_KEY = "SavedLevel";
    private const string HAS_STARTED_GAME_KEY = "HasStartedGame";

    private int currentIndex;
    private GameObject currentPreviewInstance;

    private void OnEnable()
    {
        if (prevButton != null) prevButton.onClick.AddListener(PreviousCharacter);
        if (nextButton != null) nextButton.onClick.AddListener(NextCharacter);
        if (playButton != null) playButton.onClick.AddListener(StartGame);
        if (backButton != null) backButton.onClick.AddListener(OnBackClicked);

        ResetToDefaultCharacter();
    }

    private void OnDisable()
    {
        if (prevButton != null) prevButton.onClick.RemoveListener(PreviousCharacter);
        if (nextButton != null) nextButton.onClick.RemoveListener(NextCharacter);
        if (playButton != null) playButton.onClick.RemoveListener(StartGame);
        if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);

        ClearPreviewInstance();
    }

    private void Start()
    {
        if (gameObject.activeInHierarchy && currentPreviewInstance == null)
        {
            ResetToDefaultCharacter();
        }
    }

    private void Update()
    {
        if (currentPreviewInstance != null && previewRotationSpeed != 0f)
        {
            currentPreviewInstance.transform.Rotate(Vector3.up, previewRotationSpeed * Time.deltaTime, Space.Self);
        }
    }

    public void ResetToDefaultCharacter()
    {
        if (characters == null || characters.Count == 0)
        {
            Debug.LogWarning("[CharacterSelectController] Characters listesi boş! Inspector'dan LIS ve SHAUN prefablarını ekle.");
            return;
        }

        currentIndex = Mathf.Clamp(defaultCharacterIndex, 0, characters.Count - 1);
        UpdateCharacterDisplay();
    }

    public void NextCharacter()
    {
        if (characters == null || characters.Count == 0) return;
        currentIndex = (currentIndex + 1) % characters.Count;
        UpdateCharacterDisplay();
    }

    public void PreviousCharacter()
    {
        if (characters == null || characters.Count == 0) return;
        currentIndex--;
        if (currentIndex < 0)
        {
            currentIndex = characters.Count - 1;
        }
        UpdateCharacterDisplay();
    }

    private void ClearPreviewInstance()
    {
        if (currentPreviewInstance != null)
        {
            Destroy(currentPreviewInstance);
            currentPreviewInstance = null;
        }
    }

    private void UpdateCharacterDisplay()
    {
        if (characters == null || characters.Count == 0) return;

        currentIndex = Mathf.Clamp(currentIndex, 0, characters.Count - 1);
        CharacterChoice choice = characters[currentIndex];

        if (characterNameText != null)
        {
            string fallbackLabel = currentIndex == 0
                ? "LIS"
                : (currentIndex == 1 ? "SHAUN" : $"CHARACTER {currentIndex + 1}");

            characterNameText.text = !string.IsNullOrWhiteSpace(choice.displayName)
                ? choice.displayName
                : fallbackLabel;
        }

        ClearPreviewInstance();

        if (choice.characterPrefab == null)
        {
            Debug.LogWarning($"[CharacterSelectController] {currentIndex}. sıradaki karakter için Character Prefab atanmamış!");
            return;
        }

        Transform parent = previewSpawnPoint != null ? previewSpawnPoint : transform;
        currentPreviewInstance = Instantiate(choice.characterPrefab, parent);
        currentPreviewInstance.name = $"Preview_{choice.characterPrefab.name}";
        currentPreviewInstance.transform.localPosition = choice.localPositionOffset;
        currentPreviewInstance.transform.localRotation = Quaternion.Euler(choice.localEulerOffset);

        float scale = choice.previewScale > 0f ? choice.previewScale : 1f;
        currentPreviewInstance.transform.localScale = Vector3.one * scale;

        PreparePreviewCharacter(currentPreviewInstance);
    }

    private void PreparePreviewCharacter(GameObject previewObj)
    {
        foreach (MonoBehaviour mb in previewObj.GetComponentsInChildren<MonoBehaviour>(true))
        {
            mb.enabled = false;
        }

        foreach (CharacterController cc in previewObj.GetComponentsInChildren<CharacterController>(true))
        {
            cc.enabled = false;
        }

        foreach (NavMeshAgent agent in previewObj.GetComponentsInChildren<NavMeshAgent>(true))
        {
            agent.enabled = false;
        }

        foreach (Rigidbody rb in previewObj.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        Animator anim = previewObj.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;

            if (anim.runtimeAnimatorController != null)
            {
                anim.enabled = true;
                anim.SetFloat("Speed", 0f);
                anim.SetBool("IsShooting", false);

                if (!string.IsNullOrWhiteSpace(idleStateName) && anim.HasState(0, Animator.StringToHash(idleStateName)))
                {
                    anim.Play(idleStateName, 0, 0f);
                }
                else if (!string.IsNullOrWhiteSpace(fallbackStateName) && anim.HasState(0, Animator.StringToHash(fallbackStateName)))
                {
                    anim.Play(fallbackStateName, 0, 0f);
                }
            }
            else
            {
                anim.enabled = false;
            }
        }
    }

    public void StartGame()
    {
        GameSaveSystem.Clear();

        PlayerPrefs.SetInt(SELECTED_CHARACTER_KEY, currentIndex);
        PlayerPrefs.SetString(SAVE_LEVEL_KEY, gameSceneName);
        PlayerPrefs.SetInt(HAS_STARTED_GAME_KEY, 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(gameSceneName);
    }

    private void OnBackClicked()
    {
        if (mainMenuController != null)
        {
            mainMenuController.CloseCharacterSelectToMainMenu();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}