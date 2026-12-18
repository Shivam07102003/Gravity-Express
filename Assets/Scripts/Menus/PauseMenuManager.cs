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
    [SerializeField] private Texture2D emptyStar, halfStar, fullStar;
#if UNITY_EDITOR
    private GameObject previewPanel;
#endif

    [Header("Scene Names")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Settings")]
    public KeyCode pauseKey = KeyCode.Escape;

    private bool isPaused = false;
    private bool showingResults;

    private void Start()
    {
        Time.timeScale = 1f;
        GameAudio.EnsureMusicPlaying();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        isPaused = false;

        ApplyPauseTheme();

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    private void ApplyPauseTheme()
    {
        if (pauseMenuPanel == null)
            return;

        Image panelImage = pauseMenuPanel.GetComponent<Image>();
        if (panelImage != null)
            panelImage.color = new Color(.01f, .025f, .09f, .92f);

        TMP_Text title = pauseMenuPanel.transform.Find("PauseTitle")?.GetComponent<TMP_Text>();
        if (title != null)
        {
            title.text = "FLIGHT HOLD";
            title.color = new Color(.62f, .94f, 1f, 1f);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 8f;
        }

        foreach (Button button in pauseMenuPanel.GetComponentsInChildren<Button>(true))
        {
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.035f, .16f, .28f, .98f);
            colors.highlightedColor = new Color(.08f, .62f, .72f, 1f);
            colors.pressedColor = new Color(1f, .55f, .23f, 1f);
            colors.selectedColor = new Color(.08f, .62f, .72f, 1f);
            colors.fadeDuration = .12f;
            button.colors = colors;

            Image image = button.GetComponent<Image>();
            if (image != null)
                image.color = colors.normalColor;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.white;
                label.fontStyle = FontStyles.Bold;
                label.characterSpacing = 4f;
            }
        }
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (previewPanel != null && (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(pauseKey)))
        {
            ResumeGame();
            return;
        }
        if (Input.GetKeyDown(KeyCode.F8))
        {
            if (!showingResults && !isPaused)
            {
                Package cargo = FindAnyObjectByType<Package>();
                if (cargo != null) previewPanel = BuildResults(cargo.Condition, true);
            }
            return;
        }
#endif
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
#if UNITY_EDITOR
        if (previewPanel != null)
        {
            previewPanel.SetActive(false);
            Destroy(previewPanel);
            previewPanel = null;
        }
#endif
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
        if (!showingResults) BuildResults(condition);
    }

    private GameObject BuildResults(int condition, bool preview = false)
    {

        // Reuse the gameplay canvas, styling and scene navigation buttons.
        pauseMenuPanel.SetActive(false);
        GameObject results = Instantiate(pauseMenuPanel, pauseMenuPanel.transform.parent);
        results.name = "DeliveryResultsPanel";
        Transform resume = results.transform.Find("ResumeButton");
        resume.gameObject.SetActive(preview);

        TMP_Text title = results.transform.Find("PauseTitle").GetComponent<TMP_Text>();
        title.text = preview ? "SCORE PREVIEW" : "DELIVERY COMPLETE";
        SetResultRow(title.rectTransform, .04f, .96f, .77f, .95f);
        FitResultText(title, 70f);
        title.color = new Color(1f, .78f, .25f);
        TMP_Text summary = Instantiate(title, title.transform.parent);
        summary.name = "DeliverySummary";
        SetResultRow(summary.rectTransform, .05f, .95f, .61f, .76f);
        FitResultText(summary, 32f);
        float stars = GetStarRating(condition);
        summary.text = $"CARGO INTEGRITY  {condition}%\n{GetRatingLabel(stars)}";

        GameObject starDisplay = new GameObject("DeliveryStars", typeof(RectTransform));
        starDisplay.transform.SetParent(title.transform.parent, false);
        RectTransform starRow = starDisplay.GetComponent<RectTransform>();
        starRow.anchorMin = new Vector2(.5f, .5f);
        starRow.anchorMax = new Vector2(.5f, .5f);
        starRow.pivot = new Vector2(.5f, .5f);
        SetResultRow(starRow, .34f, .66f, .45f, .59f);

        for (int i = 0; i < 5; i++)
        {
            float fill = Mathf.Clamp01(stars - i);
            Texture2D texture = fill >= 1f ? fullStar : fill >= .5f ? halfStar : emptyStar;
            GameObject starObject = new GameObject(
                "Star_" + (i + 1),
                typeof(RectTransform));
            starObject.transform.SetParent(starDisplay.transform, false);
            RectTransform starRect = starObject.GetComponent<RectTransform>();
            starRect.anchorMin = new Vector2(.5f, .5f);
            starRect.anchorMax = new Vector2(.5f, .5f);
            starRect.pivot = new Vector2(.5f, .5f);
            GameObject slot = new GameObject("Slot", typeof(RectTransform));
            slot.transform.SetParent(starRow, false);
            SetResultRow((RectTransform)slot.transform, i / 5f, (i + 1) / 5f, 0f, 1f);
            starRect.SetParent(slot.transform, false);
            var fit = starObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 1f;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            if (texture != null)
            {
                var graphic = starObject.AddComponent<RawImage>();
                graphic.texture = texture;
                graphic.raycastTarget = false;
            }
            else
            {
                var graphic = starObject.AddComponent<StarRatingGraphic>();
                graphic.SetFill(fill);
                graphic.raycastTarget = false;
            }
        }

        TMP_Text advice = Instantiate(title, title.transform.parent);
        advice.name = "DeliveryAdvice";
        SetResultRow(advice.rectTransform, .05f, .95f, .35f, .43f);
        FitResultText(advice, 20f);
        advice.color = new Color(.76f, .82f, .9f);
        advice.text = GetRatingAdvice(stars);

        Transform retry = results.transform.Find("RestartButton");
        retry.GetComponentInChildren<TMP_Text>(true).text = "RESTART";
        SetResultRow((RectTransform)retry, .34f, .66f, .19f, .32f);
        SetResultRow((RectTransform)results.transform.Find("MainMenuButton"), .34f, .66f, .03f, .16f);
        // Start navigation on a visible button when switching from gameplay.
        retry.gameObject.SetActive(!preview);
        results.transform.Find("MainMenuButton").gameObject.SetActive(!preview);
        if (preview)
        {
            resume.GetComponentInChildren<TMP_Text>(true).text = "CONTINUE";
            SetResultRow((RectTransform)resume, .34f, .66f, .19f, .32f);
        }
        showingResults = !preview;
        isPaused = preview;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        results.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(preview ? resume.gameObject : retry.gameObject);

        CanvasGroup group = results.GetComponent<CanvasGroup>();
        if (group == null) group = results.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        results.transform.localScale = Vector3.one * .94f;
        StartCoroutine(AnimateResults(results, group));
        return results;
    }

    private static void SetResultRow(RectTransform rect, float left, float right, float bottom, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void FitResultText(TMP_Text text, float maxSize)
    {
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = maxSize;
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
        while (results != null && elapsed < .28f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / .28f);
            group.alpha = t;
            results.transform.localScale = Vector3.Lerp(Vector3.one * .94f, Vector3.one, t);
            yield return null;
        }
        if (results == null) yield break;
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
