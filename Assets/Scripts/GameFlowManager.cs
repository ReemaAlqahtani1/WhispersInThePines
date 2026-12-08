using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class GameFlowManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        Ending,
        Completed
    }

    [Header("Current State")]
    [SerializeField] private GameState currentState = GameState.Playing;

    [Header("References")]
    [SerializeField] private InvestigatorController playerController;
    [SerializeField] private EnemyAI enemy;

    [Header("Ending Events")]
    [SerializeField] private UnityEvent onEndingStarted;
    [SerializeField] private UnityEvent onGameCompleted;

    [Header("UI")]
    [SerializeField] private GameObject completedScreen;

    [Header("Win Condition")]
    [Tooltip("ON: the player wins by reaching Nora's car (EscapeZone) with all clues.\n" +
             "OFF: old behaviour - win after the enemy loses the player and returns to patrol.")]
    [SerializeField] private bool requireReachingCar = true;

    [Header("Styled Ending")]
    [Tooltip("ON: quiet black ending screen in the new HUD style. OFF: old Completed Screen.")]
    [SerializeField] private bool useStyledEnding = true;
    [TextArea(2, 4)] [SerializeField] private string finalLog =
        "12:58 AM. She wasn't running from the forest. She was answering it.";
    [SerializeField] private string finalTitle = "SHE WAS NOT ALONE";

    private bool showEnding;
    private float endingStart;
    private GUIStyle endLog, endTitle, endSmall;

    private CarClueInteraction journal;
    public GameState CurrentState => currentState;

    private void Start()
    {
        HudStyle.SuppressEnding = false;
        HudStyle.SuppressTranscript = false;
        journal = FindFirstObjectByType<CarClueInteraction>();
        if (enemy == null) enemy = FindFirstObjectByType<EnemyAI>();
        if (completedScreen != null)
            completedScreen.SetActive(false);
    }

    private void LateUpdate()
    {
        // New win condition is handled by EscapeZone -> TryCompleteAtCar().
        if (requireReachingCar) return;

        if (currentState != GameState.Playing || enemy == null || enemy.IsCaught) return;
        if (journal == null) journal = FindFirstObjectByType<CarClueInteraction>();
        if (journal != null && journal.HasAllEvidence && !journal.InteractionBusy
            && enemy.HasEscaped && enemy.CurrentState == EnemyAI.EnemyState.Patrol)
        {
            StartEnding();
            // The scene currently has no ending cinematic listener.
            if (onEndingStarted == null || onEndingStarted.GetPersistentEventCount() == 0)
                CompleteEnding();
        }
    }

    // Called by EscapeZone when the player reaches Nora's car.
    // Returns true if the ending was started.
    public bool TryCompleteAtCar()
    {
        if (!requireReachingCar || currentState != GameState.Playing) return false;
        if (enemy != null && enemy.IsCaught) return false;

        if (journal == null) journal = FindFirstObjectByType<CarClueInteraction>();
        if (journal == null || !journal.HasAllEvidence || journal.InteractionBusy)
            return false;

        StartEnding();
        // The scene currently has no ending cinematic listener.
        if (onEndingStarted == null || onEndingStarted.GetPersistentEventCount() == 0)
            CompleteEnding();
        return true;
    }

    // Called after all three clues and a successful escape.
    public void StartEnding()
    {
        if (currentState != GameState.Playing)
            return;

        currentState = GameState.Ending;

        // Stop player movement
        if (playerController != null)
            playerController.enabled = false;

        // Stop enemy AI
        if (enemy != null)
            enemy.SetGameplayActive(false);

        // Release cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("GameFlow: Ending Started");

        // Notify the cinematic system
        onEndingStarted?.Invoke();
    }

    // Called when the ending cinematic finishes
    public void CompleteEnding()
    {
        if (currentState != GameState.Ending)
            return;

        currentState = GameState.Completed;

        if (useStyledEnding)
        {
            showEnding = true;
            endingStart = Time.unscaledTime;
            HudStyle.SuppressEnding = true;
        }
        else if (completedScreen != null)
            completedScreen.SetActive(true);

        Debug.Log("GameFlow: Game Completed");

        onGameCompleted?.Invoke();
    }

    private void Update()
    {
        if (!showEnding || Keyboard.current == null) return;
        if (Time.unscaledTime - endingStart < 7f) return;
        if (Keyboard.current.rKey.wasPressedThisFrame) ReplayGame();
        else if (Keyboard.current.qKey.wasPressedThisFrame) QuitGame();
    }

    // Quiet ending: fade to black, the detective's last log, the title, then the options.
    private void OnGUI()
    {
        if (!showEnding) return;
        float t = Time.unscaledTime - endingStart;
        Matrix4x4 oldMatrix = GUI.matrix; Color oldColor = GUI.color; int oldDepth = GUI.depth;
        GUI.depth = -100;
        float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280f * s) / 2f, (Screen.height - 720f * s) / 2f, 0f),
            Quaternion.identity, Vector3.one * s);

        if (endLog == null)
        {
            endLog = new GUIStyle { fontSize = 20, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            endLog.normal.textColor = new Color(0.80f, 0.84f, 0.86f);
            endTitle = new GUIStyle { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            endTitle.normal.textColor = HudStyle.Gold;
            endSmall = new GUIStyle { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            endSmall.normal.textColor = HudStyle.FaintText;
        }

        GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / 2f));
        GUI.DrawTexture(new Rect(-4000f, -4000f, 9280f, 8720f), Texture2D.whiteTexture);

        float logA = Mathf.Clamp01((t - 2f) / 1.5f);
        GUI.color = new Color(1f, 1f, 1f, logA);
        GUI.Label(new Rect(240f, 270f, 800f, 80f), finalLog, endLog);

        float titleA = Mathf.Clamp01((t - 5f) / 1.5f);
        GUI.color = new Color(1f, 1f, 1f, titleA);
        GUI.Label(new Rect(240f, 380f, 800f, 30f), finalTitle, endTitle);
        GUI.Label(new Rect(240f, 412f, 800f, 20f), "WHISPERS IN THE PINES", endSmall);

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
        GUI.depth = oldDepth;

        if (t >= 7f)
        {
            HudStyle.SuppressEnding = false; // let the prompt draw
            HudStyle.Prompt(40f, "R", "Replay", "Q", "Quit");
            HudStyle.SuppressEnding = true;
        }
    }

    // Replay the game from the beginning
    public void ReplayGame()
    {
        Debug.Log("GameFlow: Restarting Game");
        HudStyle.SuppressEnding = false;
        HudStyle.SuppressTranscript = false;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    [ContextMenu("TEST / Start Ending")]
    private void TestStartEnding()
    {
        StartEnding();
    }

    [ContextMenu("TEST / Complete Ending")]
    private void TestCompleteEnding()
    {
        CompleteEnding();
    }


    public void QuitGame()
    {
        Debug.Log("GameFlow: Quitting Game");

        Application.Quit();

    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #endif
    }

}