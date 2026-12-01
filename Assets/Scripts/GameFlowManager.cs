using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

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

    private CarClueInteraction journal;
    public GameState CurrentState => currentState;

    private void Start()
    {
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

        if (completedScreen != null)
            completedScreen.SetActive(true);

        Debug.Log("GameFlow: Game Completed");

        onGameCompleted?.Invoke();
    }

    // Replay the game from the beginning
    public void ReplayGame()
    {
        Debug.Log("GameFlow: Restarting Game");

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