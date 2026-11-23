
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

    public GameState CurrentState => currentState;

    private void Start()
    {
        if (completedScreen != null)
            completedScreen.SetActive(false);
    }

    // Called when E4 is successfully collected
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
