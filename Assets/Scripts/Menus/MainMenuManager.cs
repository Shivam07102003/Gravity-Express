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

        GameAudio.EnsureMusicPlaying();
        CreateMainMenuBackdrop();
        ApplyMenuTheme();

        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
    }

    private void CreateMainMenuBackdrop()
    {
        Transform canvas = GameObject.Find("MainMenuCanvas")?.transform;
        if (canvas == null || canvas.Find("OrbitalBackdrop") != null)
            return;

        Sprite pixel = CreatePixelSprite();
        GameObject backdrop = new GameObject("OrbitalBackdrop", typeof(RectTransform));
        backdrop.transform.SetParent(canvas, false);
        backdrop.transform.SetAsFirstSibling();

        RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        Image baseImage = backdrop.AddComponent<Image>();
        baseImage.sprite = pixel;
        baseImage.color = new Color(.004f, .012f, .045f, 1f);
        baseImage.raycastTarget = false;

        // Soft color fields give the flat starfield a sense of depth.
        CreateBackdropField(backdrop.transform, pixel, new Vector2(-520f, 230f),
            new Vector2(900f, 360f), new Color(.02f, .16f, .3f, .22f), 18f);
        CreateBackdropField(backdrop.transform, pixel, new Vector2(560f, -260f),
            new Vector2(760f, 300f), new Color(.18f, .05f, .2f, .16f), -14f);
        CreateBackdropField(backdrop.transform, pixel, new Vector2(30f, -500f),
            new Vector2(1500f, 4f), new Color(.1f, .6f, .72f, .18f), 0f);

        Random.InitState(7319);
        Color[] starColors =
        {
            new Color(.72f, .95f, 1f, .8f),
            new Color(1f, .8f, .45f, .72f),
            new Color(.45f, .7f, 1f, .65f)
        };

        for (int i = 0; i < 90; i++)
        {
            GameObject star = new GameObject("Star", typeof(RectTransform), typeof(Image));
            star.transform.SetParent(backdrop.transform, false);
            RectTransform starRect = star.GetComponent<RectTransform>();
            starRect.anchorMin = new Vector2(.5f, .5f);
            starRect.anchorMax = new Vector2(.5f, .5f);
            starRect.pivot = new Vector2(.5f, .5f);
            float size = Random.Range(1.5f, 4.5f);
            starRect.sizeDelta = new Vector2(size, size);
            starRect.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));

            Image starImage = star.GetComponent<Image>();
            starImage.sprite = pixel;
            starImage.color = starColors[Random.Range(0, starColors.Length)];
            starImage.raycastTarget = false;
        }
    }

    private static void CreateBackdropField(Transform parent, Sprite pixel, Vector2 position,
        Vector2 size, Color color, float rotation)
    {
        GameObject field = new GameObject("NebulaField", typeof(RectTransform), typeof(Image));
        field.transform.SetParent(parent, false);
        RectTransform fieldRect = field.GetComponent<RectTransform>();
        fieldRect.anchorMin = new Vector2(.5f, .5f);
        fieldRect.anchorMax = new Vector2(.5f, .5f);
        fieldRect.pivot = new Vector2(.5f, .5f);
        fieldRect.anchoredPosition = position;
        fieldRect.sizeDelta = size;
        fieldRect.localRotation = Quaternion.Euler(0f, 0f, rotation);

        Image fieldImage = field.GetComponent<Image>();
        fieldImage.sprite = pixel;
        fieldImage.color = color;
        fieldImage.raycastTarget = false;
    }

    private static Sprite CreatePixelSprite()
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.name = "RuntimeMenuPixel";
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(.5f, .5f), 1f);
    }

    private void ApplyMenuTheme()
    {
        Transform panel = transform.root.Find("MainMenuCanvas/MainMenuPanel");
        if (panel == null)
            panel = GameObject.Find("MainMenuPanel")?.transform;
        if (panel == null)
            return;

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
            panelImage.color = new Color(.015f, .035f, .11f, .42f);

        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.035f, .16f, .28f, .96f);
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
                label.characterSpacing = 5f;
                label.outlineWidth = .18f;
                label.outlineColor = new Color(0f, .08f, .16f, 1f);
            }
        }

        TMP_Text title = panel.Find("GameTitle")?.GetComponent<TMP_Text>();
        if (title != null)
        {
            RectTransform rect = title.rectTransform;
            rect.anchorMin = new Vector2(.08f, .5f);
            rect.anchorMax = new Vector2(.92f, .5f);
            rect.anchoredPosition = new Vector2(0f, 212f);
            rect.sizeDelta = new Vector2(0f, 110f);
            title.alignment = TextAlignmentOptions.Center;
            title.enableAutoSizing = true;
            title.fontSizeMin = 28f;
            title.fontSizeMax = 92f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.color = new Color(.62f, .94f, 1f, 1f);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 8f;
            title.outlineWidth = .2f;
            title.outlineColor = new Color(.02f, .12f, .22f, 1f);
        }

        TMP_Text subtitle = panel.Find("Subtitle")?.GetComponent<TMP_Text>();
        if (subtitle != null)
        {
            // Keep the header and the first action in the same center-anchored layout.
            RectTransform rect = subtitle.rectTransform;
            rect.anchorMin = new Vector2(.08f, .5f);
            rect.anchorMax = new Vector2(.92f, .5f);
            rect.anchoredPosition = new Vector2(0f, 125f);
            rect.sizeDelta = new Vector2(0f, 44f);
            subtitle.alignment = TextAlignmentOptions.Center;
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMin = 18f;
            subtitle.fontSizeMax = 30f;
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;
            subtitle.text = "ORBITAL DELIVERY // KEEP THE CARGO INTACT";
            subtitle.color = new Color(1f, .72f, .32f, 1f);
            subtitle.characterSpacing = 3f;
        }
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
        contentRect.sizeDelta = new Vector2(980f, 470f);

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
        bodyRect.anchoredPosition = new Vector2(0f, -72f);
        bodyRect.sizeDelta = new Vector2(900f, 350f);
        TMP_Text body = bodyObject.GetComponent<TMP_Text>();
        body.font = font;
        body.text = "WASD / ARROWS    Move and turn\n" +
            "SHIFT             Charge and launch\n" +
            "MOUSE WHEEL       Adjust launch power\n" +
            "SPACE             Normal jump\n" +
            "F                 Boost while airborne\n" +
            "SPACE             Up while airborne\n" +
            "LEFT CTRL         Down while airborne\n" +
            "E                 Pick up / deliver package\n" +
            "Q                 Drop package\n" +
            "R                 Recover to last launch / start\n" +
            "ESC               Pause game\n\n" +
            "Land on the pickup planet, then reach the orange delivery marker.";
        body.fontSize = 22f;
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
