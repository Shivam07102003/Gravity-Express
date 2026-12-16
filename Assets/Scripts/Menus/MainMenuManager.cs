using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject howToPlayPanel;

    [Header("Scene Settings")]
    public string gameplaySceneName = "Gameplay";

    private void Start()
    {
        Time.timeScale = 1f;

        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OpenHowToPlay()
    {
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(true);
    }

    public void CloseHowToPlay()
    {
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game");

        Application.Quit();
    }
}