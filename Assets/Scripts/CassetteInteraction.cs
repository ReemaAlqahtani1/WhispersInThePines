using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections;

[Serializable]
public class SubtitleLine
{
    [TextArea(2, 4)]
    public string text;

    public float startTime;
    public float endTime;
}

public class CassetteInteraction : MonoBehaviour
{
    [Header("Interaction")]
    public float reachRange = 3.5f;

    [Header("Subtitles")]
    public SubtitleLine[] subtitles;

    [Header("Checkpoint")]
    public CabinExitCheckpoint checkpoint;

    [Header("Enemy")]
    [SerializeField] private EnemyAI enemy;

    private AudioSource audioSource;
    private GameObject player;

    private bool showMessage;
    private bool transcriptOpen;
    private bool hasListened;
    private bool stoppedManually;
    private bool enemyStarted;

    private int playbackSession;

     private string transcript =
        "I was driven by curiosity.\n\n" +
        "Every night, I followed the whispers a little deeper.\n\n" +
        "Tonight, one of them said my name.\n\n" +
        "It doesn't feel like fear anymore. It feels like home.\n\n" +
        "They're waiting in the pines. I'm going to them.";

    // UI Textures
    private Texture2D panelTexture;
    private Texture2D borderTexture;
    private Texture2D headerTexture;
    private Texture2D dividerTexture;
    private Texture2D buttonTexture;
    private Texture2D buttonHoverTexture;
    private Texture2D buttonActiveTexture;

    // UI Styles
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle buttonStyle;
    private GUIStyle promptStyle;
    private GUIStyle subtitleStyle;

    private bool uiInitialized;

    // INITIALIZATION

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        player = GameObject.FindGameObjectWithTag("Player");

        if (audioSource == null)
            Debug.LogError("AudioSource is missing!", this);

        if (player == null)
            Debug.LogError("Player with tag 'Player' is missing!", this);

        if (audioSource != null && audioSource.clip == null)
            Debug.LogError("Cassette audio clip is missing!", this);

        if (checkpoint == null)
            Debug.LogError("Cabin Exit Checkpoint is not assigned!", this);

        if (enemy == null)
            Debug.LogError("Enemy reference is not assigned!", this);
    }

    // UI INITIALIZATION

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();

        return texture;
    }

    private void InitializeTranscriptUI()
    {
        if (uiInitialized)
            return;

        // Textures
        borderTexture = MakeTexture(
            new Color(0.40f, 0.30f, 0.20f, 1f)
        );

        panelTexture = MakeTexture(
            new Color(0.07f, 0.06f, 0.05f, 0.96f)
        );

        headerTexture = MakeTexture(
            new Color(0.22f, 0.17f, 0.12f, 1f)
        );

        dividerTexture = MakeTexture(
            new Color(0.48f, 0.36f, 0.23f, 1f)
        );

        buttonTexture = MakeTexture(
            new Color(0.25f, 0.19f, 0.13f, 1f)
        );

        buttonHoverTexture = MakeTexture(
            new Color(0.42f, 0.30f, 0.19f, 1f)
        );

        buttonActiveTexture = MakeTexture(
            new Color(0.15f, 0.11f, 0.08f, 1f)
        );

        // Title Style
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 25,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        titleStyle.normal.textColor =
            new Color(0.94f, 0.89f, 0.80f);

        // Transcript Text Style
        textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            padding = new RectOffset(5, 5, 5, 5)
        };

        textStyle.normal.textColor =
            new Color(0.91f, 0.88f, 0.82f);

        // Button Style
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        buttonStyle.normal.textColor =
            new Color(0.94f, 0.89f, 0.80f);

        buttonStyle.hover.textColor = Color.white;

        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = buttonHoverTexture;
        buttonStyle.active.background = buttonActiveTexture;

        // Interaction Prompt Style
        promptStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };

        promptStyle.normal.textColor =
            new Color(0.94f, 0.89f, 0.80f);

        // Subtitle Style
        subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            clipping = TextClipping.Clip,
            padding = new RectOffset(12, 12, 6, 6)
        };

        subtitleStyle.normal.textColor =
            new Color(0.91f, 0.88f, 0.82f);

        uiInitialized = true;

        Debug.Log("Cassette UI initialized successfully.");
    }

    // UPDATE

    private void Update()
    {
        if (player == null || audioSource == null)
            return;

        float distance = Vector3.Distance(
            player.transform.position,
            transform.position
        );

        showMessage = distance <= reachRange;

        // Transcript Controls
        if (transcriptOpen)
        {
            if (Keyboard.current != null &&
                Keyboard.current.rKey.wasPressedThisFrame)
            {
                CloseTranscript();
            }

            return;
        }

        if (!showMessage || Keyboard.current == null || audioSource.clip == null)
            return;

        // Play or Stop Cassette
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (audioSource.isPlaying)
            {
                stoppedManually = true;
                playbackSession++;

                audioSource.Stop();
            }
            else
            {
                stoppedManually = false;

                audioSource.time = 0f;
                audioSource.Play();


                playbackSession++;

                StartCoroutine(
                    CheckPlaybackCompletion(playbackSession)
                );
            }
        }

        // Open Transcript After Full Recording
        if (hasListened &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            transcriptOpen = true;
        }
    }

    // CHECKPOINT

    private void CloseTranscript()
    {
        if (!transcriptOpen)
            return;

        transcriptOpen = false;

        Debug.Log("E3 transcript closed.");

        if (checkpoint != null)
        {
            checkpoint.ArmCheckpoint();
        }
        else
        {
            Debug.LogError(
                "Cannot arm checkpoint: reference is missing!",
                this
            );
        }
    }

    // AUDIO COMPLETION

    private IEnumerator CheckPlaybackCompletion(int session)
    {
        while (audioSource != null &&
               audioSource.isPlaying &&
               session == playbackSession)
        {
            yield return null;
        }

        if (session == playbackSession &&
            !stoppedManually &&
            audioSource != null && audioSource.clip != null)
        {
            hasListened = true;
            CarClueInteraction journal = FindFirstObjectByType<CarClueInteraction>();
            if (journal != null) journal.CollectCassetteEvidence(transcript);

            // Finishing the recording arms the exit, even if the player
            // never opens the optional transcript. Replays do not restart it.
            if (!enemyStarted)
            {
                if (enemy != null) enemy.ArmReturnToCar();
                if (checkpoint != null) checkpoint.ArmCheckpoint();
                enemyStarted = true;
            }

            Debug.Log("Cassette playback completed.");
        }
    }

    // SUBTITLES

    private string GetCurrentSubtitle()
    {
        if (audioSource == null ||
            !audioSource.isPlaying ||
            subtitles == null)
        {
            return string.Empty;
        }

        float time = audioSource.time;

        foreach (SubtitleLine line in subtitles)
        {
            if (line != null &&
                time >= line.startTime &&
                time < line.endTime)
            {
                return line.text;
            }
        }

        return string.Empty;
    }

    // TRANSCRIPT PANEL

    private void DrawTranscriptPanel(
        float x,
        float y,
        float width,
        float height)
    {
        GUI.color = Color.white;

        // Outer Border
        GUI.DrawTexture(
            new Rect(x, y, width, height),
            borderTexture
        );

        // Inner Background
        GUI.DrawTexture(
            new Rect(
                x + 2,
                y + 2,
                width - 4,
                height - 4
            ),
            panelTexture
        );

        // Header
        GUI.DrawTexture(
            new Rect(
                x + 3,
                y + 3,
                width - 6,
                42
            ),
            headerTexture
        );

        // Divider
        GUI.DrawTexture(
            new Rect(
                x + 20,
                y + 48,
                width - 40,
                2
            ),
            dividerTexture
        );
    }

    // ON GUI

    private void OnGUI()
    {
        // Initialize UI inside OnGUI
        if (!uiInitialized)
        {
            InitializeTranscriptUI();
        }

        GUI.color = Color.white;

        // Transcript Window
        if (transcriptOpen)
        {
            float panelWidth = Screen.width * 0.68f;
            float panelHeight = Screen.height * 0.68f;

            float panelX =
                (Screen.width - panelWidth) / 2f;

            float panelY =
                (Screen.height - panelHeight) / 2f;

            DrawTranscriptPanel(
                panelX,
                panelY,
                panelWidth,
                panelHeight
            );

            // Title
            GUI.Label(
                new Rect(
                    panelX + 20,
                    panelY + 7,
                    panelWidth - 40,
                    38
                ),
                "RECORDED MESSAGE - E3",
                titleStyle
            );

            // Transcript Text
            GUI.Label(
                new Rect(
                    panelX + 28,
                    panelY + 65,
                    panelWidth - 56,
                    panelHeight - 145
                ),
                transcript,
                textStyle
            );

            // Close Button
            if (GUI.Button(
                new Rect(
                    panelX + panelWidth / 2f - 65,
                    panelY + panelHeight - 55,
                    130,
                    35
                ),
                "CLOSE",
                buttonStyle
            ))
            {
                CloseTranscript();
            }

            GUI.color = Color.white;

            return;
        }

        // Interaction Prompts
        if (showMessage)
        {
            string message = audioSource != null &&
                             audioSource.isPlaying
                ? "Press E to Stop"
                : "Press E to Play Cassette";

            GUI.Label(
                new Rect(
                    0,
                    Screen.height - 200,
                    Screen.width,
                    35
                ),
                message,
                promptStyle
            );

            if (hasListened)
            {
                GUI.Label(
                    new Rect(
                        0,
                        Screen.height - 165,
                        Screen.width,
                        30
                    ),
                    "Press R to Read Transcript",
                    promptStyle
                );
            }
        }

        // Subtitles - Matching Transcript UI Style
        string currentSubtitle = GetCurrentSubtitle();

        if (!string.IsNullOrEmpty(currentSubtitle))
        {
            float boxWidth = Screen.width * 0.76f;
            float boxHeight = 85f;

            float boxX = (Screen.width - boxWidth) / 2f;
            float boxY = Screen.height - 115f;

            // Outer Border
            GUI.color = Color.white;

            GUI.DrawTexture(
                new Rect(
                    boxX,
                    boxY,
                    boxWidth,
                    boxHeight
                ),
                borderTexture
            );

            // Inner Background
            GUI.DrawTexture(
                new Rect(
                    boxX + 2,
                    boxY + 2,
                    boxWidth - 4,
                    boxHeight - 4
                ),
                panelTexture
            );

            // Subtitle Text
            GUI.Label(
                new Rect(
                    boxX + 12,
                    boxY + 8,
                    boxWidth - 24,
                    boxHeight - 16
                ),
                currentSubtitle,
                subtitleStyle
            );
        }

        GUI.color = Color.white;
    }

    // CLEANUP

    private void OnDestroy()
    {
        if (panelTexture != null)
            Destroy(panelTexture);

        if (borderTexture != null)
            Destroy(borderTexture);

        if (headerTexture != null)
            Destroy(headerTexture);

        if (dividerTexture != null)
            Destroy(dividerTexture);

        if (buttonTexture != null)
            Destroy(buttonTexture);

        if (buttonHoverTexture != null)
            Destroy(buttonHoverTexture);

        if (buttonActiveTexture != null)
            Destroy(buttonActiveTexture);
    }
}