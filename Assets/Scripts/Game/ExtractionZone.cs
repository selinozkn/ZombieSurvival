using UnityEngine;
using UnityEngine.SceneManagement;

public class ExtractionZone : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string endingSceneName = "EndingScene";

    private bool isLoadingEnding;

    private void OnTriggerEnter(Collider other)
    {
        if (isLoadingEnding) return;
        if (!gameObject.activeInHierarchy) return;

        if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
        {
            isLoadingEnding = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(endingSceneName);
        }
    }
}