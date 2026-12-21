using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingSceneController : MonoBehaviour
{
    //[SerializeField] private TextMeshProUGUI victoryMessageText;
    //[SerializeField] private string victoryMessage = "MISSION COMPLETE! YOU SURVIVED.";
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";
    [SerializeField] private string gameSceneName = "GameScene";

    private void Start()
    {
        Time.timeScale = 1f;
        GameSaveSystem.Clear();

        /*
        if (victoryMessageText != null && !string.IsNullOrWhiteSpace(victoryMessage))
        {
            victoryMessageText.text = victoryMessage;
        }
        */
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
        }
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnPlayAgainClicked()
    {
        SceneManager.LoadScene(gameSceneName);
    }
}