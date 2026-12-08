using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using System.Collections;
using UnityEngine.InputSystem;

// Plays the intro video once at the start of the game.
// Skippable, and does not replay after Retry.
[RequireComponent(typeof(AudioSource))]
public class IntroSequence : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private Image introPanel;
    [SerializeField] private Button skipButton;

    [Header("Player")]
    [SerializeField] private InvestigatorController playerController;

    [Header("Video")]
    [SerializeField] private VideoClip introVideo;
    [SerializeField, Range(0f, 1f)] private float videoVolume = 1f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private float fadeDuration = 2f;

    [Header("Skip Button Style")]
    [SerializeField] private int buttonFontSize = 17;

    private static bool hasPlayedThisSession;

    // True while the intro video is on screen (PauseMenu ignores Esc then).
    public static bool IsPlaying { get; private set; }

    private Coroutine introCoroutine;
    private bool introFinished;

    private VideoPlayer videoPlayer;
    private RenderTexture videoTexture;
    private RawImage videoImage;
    private readonly System.Collections.Generic.List<AudioSource> mutedSources = new System.Collections.Generic.List<AudioSource>();

    private readonly Color buttonColor = new Color(0.25f, 0.19f, 0.13f, 1f);
    private readonly Color buttonHoverColor = new Color(0.42f, 0.30f, 0.19f, 1f);
    private readonly Color buttonTextColor = new Color(0.94f, 0.89f, 0.80f, 1f);

    private void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Keep the Skip button on the same canvas as the black screen,
        // in case it was placed inside the old text panel.
        if (skipButton != null && blackScreen != null)
            skipButton.transform.SetParent(blackScreen.transform.parent, false);

        // The old text panel is not used anymore.
        if (introPanel != null)
            introPanel.gameObject.SetActive(false);

        if (hasPlayedThisSession || blackScreen == null || introVideo == null)
        {
            if (!hasPlayedThisSession && introVideo == null)
                Debug.LogWarning("IntroSequence: no Intro Video assigned, skipping intro.");
            FinishIntro();
            return;
        }

        hasPlayedThisSession = true;
        IsPlaying = true;

        if (playerController != null)
            playerController.enabled = false;

        // If the start screen is up, the video waits for "Start".
        if (StartScreen.Showing) StartCoroutine(WaitForStartScreen());
        else BeginVideo();
    }

    private IEnumerator WaitForStartScreen()
    {
        while (StartScreen.Showing) yield return null;
        if (!introFinished) BeginVideo();
    }

    private float videoBeganAt = -1f;

    private void BeginVideo()
    {
        videoBeganAt = Time.unscaledTime;
        blackScreen.alpha = 1f;
        blackScreen.gameObject.SetActive(true);
        RectTransform blackRect = blackScreen.GetComponent<RectTransform>();
        blackRect.anchorMin = Vector2.zero;
        blackRect.anchorMax = Vector2.one;
        blackRect.offsetMin = Vector2.zero;
        blackRect.offsetMax = Vector2.zero;

        if (skipButton != null)
        {
            StyleSkipButton();
            skipButton.onClick.AddListener(SkipIntro);
            skipButton.gameObject.SetActive(true);
            skipButton.transform.SetAsLastSibling(); // above the video
        }

        introCoroutine = StartCoroutine(PlayVideoIntro());
    }

    private IEnumerator PlayVideoIntro()
    {
        videoTexture = new RenderTexture(1280, 720, 0);

        GameObject imageObject = new GameObject("IntroVideo", typeof(RectTransform), typeof(RawImage));
        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.SetParent(blackScreen.transform, false);
        imageRect.anchorMin = Vector2.zero;
        imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        videoImage = imageObject.GetComponent<RawImage>();
        videoImage.texture = videoTexture;
        videoImage.raycastTarget = false;

        // Keep 16:9 on any screen size.
        AspectRatioFitter fitter = imageObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;

        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.clip = introVideo;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        videoPlayer.SetTargetAudioSource(0, audioSource);
        audioSource.volume = videoVolume;

        videoPlayer.Prepare();
        while (!videoPlayer.isPrepared)
            yield return null;

        videoPlayer.Play();

        // Wait until the video ends (with a safety limit).
        float limit = (float)introVideo.length + 2f;
        float timer = 0f;
        float nextMute = 0f;
        while (timer < 0.5f || (videoPlayer.isPlaying && timer < limit))
        {
            // Keep game sounds (rain, wind...) quiet so the voice is clear.
            if (timer >= nextMute) { MuteGameAudio(); nextMute = timer + 0.5f; }
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        // The video ends on black; fade into the game.
        if (videoImage != null) videoImage.gameObject.SetActive(false);
        yield return FadeOut();

        FinishIntro();
    }

    private IEnumerator FadeOut()
    {
        float timer = 0f;
        float start = blackScreen.alpha;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            blackScreen.alpha = Mathf.Lerp(start, 0f, Mathf.Clamp01(timer / fadeDuration));
            yield return null;
        }
        blackScreen.alpha = 0f;
    }

    // Space, Enter or Esc also skip, so the player never needs the mouse.
    private void Update()
    {
        // The Space that pressed "Start" on the start screen must not also skip
        // the video: only listen once the video has been running for a moment.
        if (!IsPlaying || introFinished || StartScreen.Showing) return;
        if (videoBeganAt < 0f || Time.unscaledTime - videoBeganAt < 0.5f) return;
        Keyboard k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
            SkipIntro();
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
        IsPlaying = false;

        if (videoPlayer != null)
            videoPlayer.Stop();

        foreach (AudioSource source in mutedSources)
            if (source != null) source.mute = false;
        mutedSources.Clear();

        if (audioSource != null)
            audioSource.Stop();

        if (videoImage != null)
            videoImage.gameObject.SetActive(false);

        if (videoTexture != null)
        {
            videoTexture.Release();
            Destroy(videoTexture);
            videoTexture = null;
        }

        if (blackScreen != null)
        {
            blackScreen.alpha = 0f;
            blackScreen.gameObject.SetActive(false);
        }

        if (skipButton != null)
            skipButton.gameObject.SetActive(false);

        if (playerController != null)
            playerController.enabled = true;

        Debug.Log("IntroSequence: Intro completed.");
    }

    private void MuteGameAudio()
    {
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (source == audioSource || source.mute) continue;
            source.mute = true;
            mutedSources.Add(source);
        }
    }

    private void StyleSkipButton()
    {
        RectTransform buttonRect = skipButton.GetComponent<RectTransform>();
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

        TMP_Text buttonText = skipButton.GetComponentInChildren<TMP_Text>();
        if (buttonText != null)
        {
            buttonText.text = "SKIP  \u00b7  SPACE";
            buttonText.fontSize = buttonFontSize;
            buttonText.fontStyle = FontStyles.Bold;
            buttonText.color = buttonTextColor;
            buttonText.alignment = TextAlignmentOptions.Center;
        }
    }

    private void OnDestroy()
    {
        if (skipButton != null)
            skipButton.onClick.RemoveListener(SkipIntro);
    }
}
