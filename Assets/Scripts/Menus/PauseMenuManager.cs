using System.Collections;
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
        GameAudio.PlayUi();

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
        GameAudio.PlayUi();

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
        title.color = new Color(1f, .78f, .25f);
        TMP_Text summary = Instantiate(title, title.transform.parent);
        summary.name = "DeliverySummary";
        summary.rectTransform.anchoredPosition = new Vector2(0f, 112f);
        summary.rectTransform.sizeDelta = new Vector2(1000f, 100f);
        summary.fontSize = 32f;
        float stars = GetStarRating(condition);
        summary.text = $"PACKAGE CONDITION  {condition}%\n{GetRatingLabel(stars)}";

        GameObject starDisplay = new GameObject("DeliveryStars", typeof(RectTransform));
        starDisplay.transform.SetParent(title.transform.parent, false);
        RectTransform starRow = starDisplay.GetComponent<RectTransform>();
        starRow.anchorMin = new Vector2(.5f, .5f);
        starRow.anchorMax = new Vector2(.5f, .5f);
        starRow.pivot = new Vector2(.5f, .5f);
        starRow.anchoredPosition = new Vector2(0f, 28f);
        starRow.sizeDelta = new Vector2(380f, 72f);

        for (int i = 0; i < 5; i++)
        {
            GameObject starObject = new GameObject(
                "Star_" + (i + 1),
                typeof(RectTransform),
                typeof(StarRatingGraphic));
            starObject.transform.SetParent(starDisplay.transform, false);
            RectTransform starRect = starObject.GetComponent<RectTransform>();
            starRect.anchorMin = new Vector2(.5f, .5f);
            starRect.anchorMax = new Vector2(.5f, .5f);
            starRect.pivot = new Vector2(.5f, .5f);
            starRect.anchoredPosition = new Vector2((i - 2) * 70f, 0f);
            starRect.sizeDelta = new Vector2(58f, 58f);

            StarRatingGraphic graphic = starObject.GetComponent<StarRatingGraphic>();
            graphic.SetFill(Mathf.Clamp01(stars - i));
            graphic.raycastTarget = false;
        }

        TMP_Text advice = Instantiate(title, title.transform.parent);
        advice.name = "DeliveryAdvice";
        advice.rectTransform.anchoredPosition = new Vector2(0f, -38f);
        advice.rectTransform.sizeDelta = new Vector2(1000f, 60f);
        advice.fontSize = 20f;
        advice.color = new Color(.76f, .82f, .9f);
        advice.text = GetRatingAdvice(stars);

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

        CanvasGroup group = results.GetComponent<CanvasGroup>();
        if (group == null) group = results.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        results.transform.localScale = Vector3.one * .94f;
        StartCoroutine(AnimateResults(results, group));
    }

    private static float GetStarRating(int condition)
    {
        if (condition >= 95) return 5f;
        if (condition >= 90) return 4.5f;
        if (condition >= 80) return 4f;
        if (condition >= 70) return 3.5f;
        if (condition >= 60) return 3f;
        if (condition >= 45) return 2.5f;
        if (condition >= 25) return 2f;
        if (condition > 0) return 1f;
        return 0;
    }

    private static string GetRatingLabel(float stars)
    {
        if (stars >= 5f) return "PERFECT DELIVERY  •  5 / 5";
        if (stars >= 4.5f) return "EXCELLENT DELIVERY  •  4.5 / 5";
        if (stars >= 4f) return "EXCELLENT DELIVERY  •  4 / 5";
        if (stars >= 3.5f) return "SOLID DELIVERY  •  3.5 / 5";
        if (stars >= 3f) return "SOLID DELIVERY  •  3 / 5";
        if (stars >= 2.5f) return "ROUGH DELIVERY  •  2.5 / 5";
        if (stars >= 2f) return "ROUGH DELIVERY  •  2 / 5";
        if (stars >= 1f) return "DAMAGED DELIVERY  •  1 / 5";
        return "PACKAGE LOST  •  0 / 5";
    }

    private static string GetRatingAdvice(float stars)
    {
        return stars >= 4
            ? "Clean landing. The route is ready for a faster run."
            : "Use a lower launch power and soften the next landing.";
    }

    private IEnumerator AnimateResults(GameObject results, CanvasGroup group)
    {
        float elapsed = 0f;
        while (elapsed < .28f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / .28f);
            group.alpha = t;
            results.transform.localScale = Vector3.Lerp(Vector3.one * .94f, Vector3.one, t);
            yield return null;
        }
        group.alpha = 1f;
        results.transform.localScale = Vector3.one;
    }

    public void RestartGame()
    {
        GameAudio.PlayUi();
        Time.timeScale = 1f;

        Scene currentScene =
            SceneManager.GetActiveScene();

        SceneManager.LoadScene(currentScene.name);
    }

    public void ReturnToMainMenu()
    {
        GameAudio.PlayUi();
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }
}
