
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

    private AudioSource audioSource;
    private GameObject player;

    private bool showMessage;
    private bool transcriptOpen;
    private bool hasListened;

    private bool stoppedManually;
    private int playbackSession;

    private string transcript =
        "I don't know if anyone will find this...\n\n" +
        "I thought I was alone in the forest. But something has been following me.\n\n" +
        "I can hear it outside the cabin... sometimes it sounds like footsteps, " +
        "sometimes... like it's calling my name.\n\n" +
        "If you're listening to this, please... don't stay here.\n\n" +
        "It knows you're here.";

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        player = GameObject.FindGameObjectWithTag("Player");

        if (audioSource == null)
            Debug.LogError("AudioSource is missing!");

        if (player == null)
            Debug.LogError("Player with tag 'Player' is missing!");

        if (audioSource != null && audioSource.clip == null)
            Debug.LogError("Cassette audio clip is missing!");

        if (checkpoint == null)
            Debug.LogError("Cabin Exit Checkpoint is not assigned!");
    }

    void Update()
    {
        if (player == null || audioSource == null)
            return;

        float distance = Vector3.Distance(
            player.transform.position,
            transform.position
        );

        showMessage = distance <= reachRange;

        if (transcriptOpen)
        {
            if (Keyboard.current != null &&
                Keyboard.current.rKey.wasPressedThisFrame)
            {
                CloseTranscript();
            }

            return;
        }

        if (!showMessage || Keyboard.current == null)
            return;

        // Play or stop cassette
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

        // Open transcript only after listening to the full recording
        if (hasListened &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            transcriptOpen = true;
        }
    }

    void CloseTranscript()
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
                "Cannot arm checkpoint: reference is missing!"
            );
        }
    }

    IEnumerator CheckPlaybackCompletion(int session)
    {
        while (audioSource != null &&
               audioSource.isPlaying &&
               session == playbackSession)
        {
            yield return null;
        }

        if (session == playbackSession &&
            !stoppedManually &&
            audioSource != null)
        {
            hasListened = true;
        }
    }

    string GetCurrentSubtitle()
    {
        if (!audioSource.isPlaying || subtitles == null)
            return "";

        float time = audioSource.time;

        foreach (SubtitleLine line in subtitles)
        {
            if (time >= line.startTime &&
                time < line.endTime)
            {
                return line.text;
            }
        }

        return "";
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 20;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleCenter;
        style.wordWrap = true;

        // Transcript window
        if (transcriptOpen)
        {
            float panelWidth = Screen.width * 0.65f;
            float panelHeight = Screen.height * 0.65f;

            float panelX = (Screen.width - panelWidth) / 2;
            float panelY = (Screen.height - panelHeight) / 2;

            GUI.color = new Color(0, 0, 0, 0.92f);

            GUI.Box(
                new Rect(
                    panelX,
                    panelY,
                    panelWidth,
                    panelHeight
                ),
                ""
            );

            GUI.color = Color.white;

            GUIStyle titleStyle = new GUIStyle(style);
            titleStyle.fontSize = 26;

            GUI.Label(
                new Rect(
                    panelX + 20,
                    panelY + 15,
                    panelWidth - 40,
                    45
                ),
                "RECORDED MESSAGE - E3",
                titleStyle
            );

            GUIStyle textStyle = new GUIStyle(style);
            textStyle.fontSize = 19;
            textStyle.fontStyle = FontStyle.Normal;
            textStyle.alignment = TextAnchor.UpperLeft;

            GUI.Label(
                new Rect(
                    panelX + 35,
                    panelY + 75,
                    panelWidth - 70,
                    panelHeight - 145
                ),
                transcript,
                textStyle
            );

            if (GUI.Button(
                new Rect(
                    panelX + panelWidth / 2 - 60,
                    panelY + panelHeight - 55,
                    120,
                    35
                ),
                "Close"
            ))
            {
                CloseTranscript();
            }

            return;
        }

        // Interaction prompts
        if (showMessage)
        {
            string message = audioSource.isPlaying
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
                style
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
                    style
                );
            }
        }

        // Subtitles
        string currentSubtitle = GetCurrentSubtitle();

        if (!string.IsNullOrEmpty(currentSubtitle))
        {
            GUI.color = new Color(0, 0, 0, 0.8f);

            GUI.Box(
                new Rect(
                    Screen.width * 0.12f,
                    Screen.height - 90,
                    Screen.width * 0.76f,
                    75
                ),
                ""
            );

            GUI.color = Color.white;

            GUI.Label(
                new Rect(
                    Screen.width * 0.14f,
                    Screen.height - 85,
                    Screen.width * 0.72f,
                    65
                ),
                currentSubtitle,
                style
            );
        }
    }
}
