using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject pauseMenuPanel;

    [Header("Scene Names")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Settings")]
    public KeyCode pauseKey = KeyCode.Escape;

    private bool isPaused = false;
    private bool showingResults;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        isPaused = false;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    private void Update()
    {
        if (!showingResults && Input.GetKeyDown(pauseKey))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused || showingResults)
            return;

        isPaused = true;

        Time.timeScale = 0f;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!isPaused || showingResults)
            return;

        isPaused = false;

        Time.timeScale = 1f;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ShowDeliveryResults(int condition)
    {
        if (showingResults)
            return;

        // Reuse the gameplay canvas, styling and scene navigation buttons.
        pauseMenuPanel.SetActive(false);
        GameObject results = Instantiate(pauseMenuPanel, pauseMenuPanel.transform.parent);
        results.name = "DeliveryResultsPanel";
        results.transform.Find("ResumeButton").gameObject.SetActive(false);

        TMP_Text title = results.transform.Find("PauseTitle").GetComponent<TMP_Text>();
        title.text = "DELIVERY COMPLETE";
        TMP_Text summary = Instantiate(title, title.transform.parent);
        summary.name = "DeliverySummary";
        summary.rectTransform.anchoredPosition = new Vector2(0f, 112f);
        summary.rectTransform.sizeDelta = new Vector2(1000f, 100f);
        summary.fontSize = 32f;
        int halfStars = (condition + 5) / 10;
        summary.text = $"Package condition: {condition}%\nRating: {halfStars / 2f:0.#} / 5 stars";

        Transform retry = results.transform.Find("RestartButton");
        retry.GetComponentInChildren<TMP_Text>().text = "RETRY";
        // Start navigation on a visible button when switching from gameplay.
        showingResults = true;
        isPaused = false;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        results.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(retry.GetComponent<Button>().gameObject);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        Scene currentScene =
            SceneManager.GetActiveScene();

        SceneManager.LoadScene(currentScene.name);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }
}
