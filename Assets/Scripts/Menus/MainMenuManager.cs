using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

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
        GameAudio.PlayUi();
        Time.timeScale = 1f;

        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OpenHowToPlay()
    {
        GameAudio.PlayUi();
        if (howToPlayPanel != null)
        {
            EnsureHowToPlayContent();
            howToPlayPanel.SetActive(true);
        }
    }

    public void CloseHowToPlay()
    {
        GameAudio.PlayUi();
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
    }

    private void EnsureHowToPlayContent()
    {
        if (howToPlayPanel.transform.Find("HowToPlayContent") != null)
            return;

        TMP_Text template = howToPlayPanel.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = template != null ? template.font : null;

        // Hide all legacy panel text except the BACK button label so only the
        // single clean list below is rendered.
        TMP_Text[] legacyText = howToPlayPanel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < legacyText.Length; i++)
        {
            if (!legacyText[i].transform.IsChildOf(howToPlayPanel.transform.Find("BackButton")))
                legacyText[i].gameObject.SetActive(false);
        }

        GameObject content = new GameObject("HowToPlayContent", typeof(RectTransform));
        content.transform.SetParent(howToPlayPanel.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(.5f, .5f);
        contentRect.anchorMax = new Vector2(.5f, .5f);
        contentRect.pivot = new Vector2(.5f, .5f);
        contentRect.anchoredPosition = new Vector2(0f, 25f);
        contentRect.sizeDelta = new Vector2(980f, 420f);

        GameObject titleObject = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObject.transform.SetParent(content.transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(.5f, 1f);
        titleRect.anchorMax = new Vector2(.5f, 1f);
        titleRect.pivot = new Vector2(.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, 0f);
        titleRect.sizeDelta = new Vector2(900f, 60f);
        TMP_Text title = titleObject.GetComponent<TMP_Text>();
        title.font = font;
        title.text = "HOW TO PLAY";
        title.fontSize = 42f;
        title.alignment = TextAlignmentOptions.Center;
        title.color = Color.white;

        GameObject bodyObject = new GameObject("Instructions", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyObject.transform.SetParent(content.transform, false);
        RectTransform bodyRect = bodyObject.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(.5f, .5f);
        bodyRect.anchorMax = new Vector2(.5f, .5f);
        bodyRect.pivot = new Vector2(.5f, .5f);
        bodyRect.anchoredPosition = new Vector2(0f, -60f);
        bodyRect.sizeDelta = new Vector2(900f, 270f);
        TMP_Text body = bodyObject.GetComponent<TMP_Text>();
        body.font = font;
        body.text = "WASD / ARROWS    Move and turn\n" +
            "SHIFT             Charge and launch\n" +
            "MOUSE WHEEL       Adjust launch power\n" +
            "SPACE             Normal jump\n" +
            "E                 Pick up / deliver package\n" +
            "Q                 Drop package\n" +
            "R                 Recover to last launch\n" +
            "ESC               Pause game\n\n" +
            "Land on the pickup planet, then reach the orange delivery marker.";
        body.fontSize = 24f;
        body.alignment = TextAlignmentOptions.Left;
        body.textWrappingMode = TextWrappingModes.NoWrap;
        body.color = new Color(.82f, .9f, 1f);
        body.raycastTarget = false;
    }

    public void QuitGame()
    {
        GameAudio.PlayUi();
        Debug.Log("Quit Game");

        Application.Quit();

#if UNITY_EDITOR
        // Application.Quit is intentionally ignored by the Unity editor,
        // which made the menu button appear broken during play-mode testing.
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
