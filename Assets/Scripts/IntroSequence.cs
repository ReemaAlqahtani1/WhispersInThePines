
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class IntroSequence : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private Image introPanel;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private Button skipButton;

    [Header("Player")]
    [SerializeField] private InvestigatorController playerController;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip carDoorOpen;
    [SerializeField] private AudioClip carDoorClose;

    [Header("Timing")]
    [SerializeField] private float fadeDuration = 2.5f;
    [SerializeField] private float doorSoundDelay = 1f;
    [SerializeField] private float lineFadeDuration = 1.2f;
    [SerializeField] private float lineDelay = 1.5f;
    [SerializeField] private float holdAfterText = 6f;

    [Header("Text Style")]
    [SerializeField] private int titleFontSize = 28;
    [SerializeField] private int bodyFontSize = 22;
    [SerializeField] private int headerFontSize = 14;
    [SerializeField] private int buttonFontSize = 17;

    private static bool hasPlayedThisSession;

    private Coroutine introCoroutine;
    private bool introFinished;

    private CanvasGroup visualGroup;
    private GameObject visualRoot;

    private readonly List<CanvasGroup> storyLineGroups =
        new List<CanvasGroup>();

    private readonly string[] storyLines =
    {
        "The last signal came from somewhere deep in these woods.",
        "No one has heard from Nora since.",
        "I need to find out what happened.",
        "And then... get out."
    };

    private readonly Color panelColor =
        new Color(0.055f, 0.045f, 0.04f, 0.98f);

    private readonly Color borderColor =
        new Color(0.40f, 0.30f, 0.20f, 1f);

    private readonly Color headerColor =
        new Color(0.15f, 0.11f, 0.085f, 1f);

    private readonly Color textColor =
        new Color(0.88f, 0.85f, 0.79f, 1f);

    private readonly Color titleColor =
        new Color(0.94f, 0.89f, 0.80f, 1f);

    private readonly Color accentColor =
        new Color(0.72f, 0.57f, 0.37f, 1f);

    private readonly Color buttonColor =
        new Color(0.25f, 0.19f, 0.13f, 1f);

    private readonly Color buttonHoverColor =
        new Color(0.42f, 0.30f, 0.19f, 1f);

    private void Start()
    {
        if (blackScreen == null ||
            introPanel == null ||
            subtitleText == null ||
            skipButton == null)
        {
            Debug.LogError(
                "IntroSequence: UI references are missing!"
            );
            return;
        }

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        CreateVisualGroup();
        ApplyTranscriptStyle();
        CreateStoryLines();

        skipButton.onClick.AddListener(SkipIntro);

        if (hasPlayedThisSession)
        {
            FinishIntro();
            return;
        }

        hasPlayedThisSession = true;

        if (playerController != null)
            playerController.enabled = false;

        visualGroup.alpha = 1f;
        visualGroup.interactable = true;
        visualGroup.blocksRaycasts = true;

        visualRoot.SetActive(true);

        blackScreen.alpha = 1f;
        blackScreen.gameObject.SetActive(true);

        introPanel.gameObject.SetActive(true);
        subtitleText.gameObject.SetActive(true);
        skipButton.gameObject.SetActive(true);

        foreach (CanvasGroup group in storyLineGroups)
            group.alpha = 0f;

        introCoroutine = StartCoroutine(PlayIntro());
    }

    // Keeps the black screen separate so it can fade
    // at the same time as the intro elements.
    private void CreateVisualGroup()
    {
        Transform parent = introPanel.transform.parent;

        visualRoot = new GameObject(
            "IntroVisualGroup",
            typeof(RectTransform),
            typeof(CanvasGroup)
        );

        RectTransform rootRect =
            visualRoot.GetComponent<RectTransform>();

        rootRect.SetParent(parent, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        visualGroup = visualRoot.GetComponent<CanvasGroup>();

        introPanel.transform.SetParent(rootRect, true);
        skipButton.transform.SetParent(rootRect, true);

        subtitleText.transform.SetParent(introPanel.transform, true);

        // Black screen stays behind the intro panel.
        blackScreen.transform.SetAsFirstSibling();
        visualRoot.transform.SetAsLastSibling();

        RectTransform blackRect =
            blackScreen.GetComponent<RectTransform>();

        blackRect.anchorMin = Vector2.zero;
        blackRect.anchorMax = Vector2.one;
        blackRect.offsetMin = Vector2.zero;
        blackRect.offsetMax = Vector2.zero;
    }

    private void ApplyTranscriptStyle()
    {
        // Main panel
        RectTransform panelRect =
            introPanel.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.15f, 0.24f);
        panelRect.anchorMax = new Vector2(0.85f, 0.76f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        introPanel.color = panelColor;

        Outline outline = introPanel.GetComponent<Outline>();

        if (outline == null)
            outline = introPanel.gameObject.AddComponent<Outline>();

        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(2f, 2f);

        // Header bar
        Image headerBar = CreateImage(
            "HeaderBar",
            introPanel.transform,
            headerColor
        );

        SetRect(
            headerBar.rectTransform,
            new Vector2(0f, 0.84f),
            new Vector2(1f, 1f)
        );

        // Header text
        TextMeshProUGUI headerText = CreateText(
            "HeaderText",
            headerBar.transform,
            "FIELD REPORT",
            headerFontSize,
            accentColor,
            FontStyles.Bold
        );

        SetRect(
            headerText.rectTransform,
            new Vector2(0.05f, 0f),
            new Vector2(0.95f, 1f)
        );

        headerText.alignment = TextAlignmentOptions.MidlineLeft;

        // Main title
        TextMeshProUGUI titleText = CreateText(
            "IntroTitle",
            introPanel.transform,
            "THE LAST SIGNAL",
            titleFontSize,
            titleColor,
            FontStyles.Bold
        );

        SetRect(
            titleText.rectTransform,
            new Vector2(0.07f, 0.65f),
            new Vector2(0.93f, 0.81f)
        );

        titleText.alignment = TextAlignmentOptions.MidlineLeft;

        // Divider
        Image divider = CreateImage(
            "TitleDivider",
            introPanel.transform,
            borderColor
        );

        SetRect(
            divider.rectTransform,
            new Vector2(0.07f, 0.63f),
            new Vector2(0.93f, 0.635f)
        );

        // Original text component is used as a reference.
        subtitleText.text = "";

        SetRect(
            subtitleText.rectTransform,
            new Vector2(0.07f, 0.10f),
            new Vector2(0.93f, 0.58f)
        );

        // Skip button
        RectTransform buttonRect =
            skipButton.GetComponent<RectTransform>();

        buttonRect.anchorMin = new Vector2(1f, 0f);
        buttonRect.anchorMax = new Vector2(1f, 0f);
        buttonRect.pivot = new Vector2(1f, 0f);
        buttonRect.anchoredPosition = new Vector2(-55f, 35f);
        buttonRect.sizeDelta = new Vector2(155f, 42f);

        Image buttonImage = skipButton.GetComponent<Image>();

        if (buttonImage != null)
            buttonImage.color = buttonColor;

        ColorBlock colors = skipButton.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHoverColor;
        colors.pressedColor = new Color(0.15f, 0.11f, 0.08f);
        colors.selectedColor = buttonHoverColor;
        skipButton.colors = colors;

        TMP_Text buttonText =
            skipButton.GetComponentInChildren<TMP_Text>();

        if (buttonText != null)
        {
            buttonText.text = "SKIP INTRO";
            buttonText.fontSize = buttonFontSize;
            buttonText.fontStyle = FontStyles.Bold;
            buttonText.color = titleColor;
            buttonText.alignment = TextAlignmentOptions.Center;
        }
    }

    // Creates separate text objects for each story sentence.
    private void CreateStoryLines()
    {
        float[] topPositions =
            { 0.58f, 0.44f, 0.30f, 0.16f };

        float[] bottomPositions =
            { 0.48f, 0.34f, 0.20f, 0.06f };

        for (int i = 0; i < storyLines.Length; i++)
        {
            Color lineColor = i == 3
                ? accentColor
                : textColor;

            FontStyles style = i == 3
                ? FontStyles.Italic
                : FontStyles.Normal;

            TextMeshProUGUI lineText = CreateText(
                "StoryLine_" + (i + 1),
                introPanel.transform,
                storyLines[i],
                bodyFontSize,
                lineColor,
                style
            );

            SetRect(
                lineText.rectTransform,
                new Vector2(0.07f, bottomPositions[i]),
                new Vector2(0.93f, topPositions[i])
            );

            lineText.alignment =
                TextAlignmentOptions.MidlineLeft;

            lineText.enableWordWrapping = true;
            lineText.lineSpacing = 4f;

            CanvasGroup lineGroup =
                lineText.gameObject.AddComponent<CanvasGroup>();

            lineGroup.alpha = 0f;

            storyLineGroups.Add(lineGroup);
        }
    }

    private Image CreateImage(
        string objectName,
        Transform parent,
        Color color)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        Image image = obj.GetComponent<Image>();
        image.color = color;

        return image;
    }

    private TextMeshProUGUI CreateText(
        string objectName,
        Transform parent,
        string content,
        int size,
        Color color,
        FontStyles style)
    {
        GameObject obj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        obj.transform.SetParent(parent, false);

        TextMeshProUGUI text =
            obj.GetComponent<TextMeshProUGUI>();

        text.font = subtitleText.font;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.text = content;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;

        return text;
    }

    private void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private IEnumerator PlayIntro()
    {
        // Wait before playing the car door sounds.
        yield return new WaitForSeconds(doorSoundDelay);

        if (carDoorOpen != null && audioSource != null)
        {
            audioSource.PlayOneShot(carDoorOpen);
            yield return new WaitForSeconds(carDoorOpen.length);
        }

        if (carDoorClose != null && audioSource != null)
        {
            audioSource.PlayOneShot(carDoorClose);
            yield return new WaitForSeconds(carDoorClose.length);
        }

        // Reveal each sentence separately.
        for (int i = 0; i < storyLineGroups.Count; i++)
        {
            yield return StartCoroutine(
                FadeInLine(storyLineGroups[i])
            );

            if (i < storyLineGroups.Count - 1)
                yield return new WaitForSeconds(lineDelay);
        }

        // Keep the complete story visible after the last line.
        yield return new WaitForSeconds(holdAfterText);

        // Fade the intro and black screen together.
        yield return FadeOut();

        FinishIntro();
    }

    private IEnumerator FadeInLine(CanvasGroup group)
    {
        float timer = 0f;

        while (timer < lineFadeDuration)
        {
            timer += Time.deltaTime;

            group.alpha = Mathf.Lerp(
                0f,
                1f,
                Mathf.Clamp01(timer / lineFadeDuration)
            );

            yield return null;
        }

        group.alpha = 1f;
    }

    // The panel, text, button and black screen fade together.
    private IEnumerator FadeOut()
    {
        float timer = 0f;

        float panelStartAlpha = visualGroup.alpha;
        float screenStartAlpha = blackScreen.alpha;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;

            float progress = Mathf.Clamp01(timer / fadeDuration);

            visualGroup.alpha = Mathf.Lerp(
                panelStartAlpha,
                0f,
                progress
            );

            blackScreen.alpha = Mathf.Lerp(
                screenStartAlpha,
                0f,
                progress
            );

            yield return null;
        }

        visualGroup.alpha = 0f;
        blackScreen.alpha = 0f;
    }

    public void SkipIntro()
    {
        if (introFinished)
            return;

        if (introCoroutine != null)
            StopCoroutine(introCoroutine);

        FinishIntro();
    }

    private void FinishIntro()
    {
        if (introFinished)
            return;

        introFinished = true;
        hasPlayedThisSession = true;

        if (audioSource != null)
            audioSource.Stop();

        if (visualGroup != null)
        {
            visualGroup.alpha = 0f;
            visualGroup.interactable = false;
            visualGroup.blocksRaycasts = false;
        }

        if (blackScreen != null)
        {
            blackScreen.alpha = 0f;
            blackScreen.gameObject.SetActive(false);
        }

        if (visualRoot != null)
            visualRoot.SetActive(false);

        if (playerController != null)
            playerController.enabled = true;

        Debug.Log("IntroSequence: Intro completed.");
    }

    private void OnDestroy()
    {
        if (skipButton != null)
            skipButton.onClick.RemoveListener(SkipIntro);
    }
}
