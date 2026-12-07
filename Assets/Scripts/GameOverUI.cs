
using UnityEngine;
using UnityEngine.AI;

public class GameOverUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private EnemyAI enemy;
    [SerializeField] private GameObject gameOverScreen;

    private InvestigatorController playerController;

    private Vector3 enemyStartPosition;
    private Quaternion enemyStartRotation;

    private void Awake()
    {
        if (player != null)
            playerController = player.GetComponent<InvestigatorController>();

        if (enemy != null)
        {
            enemyStartPosition = enemy.transform.position;
            enemyStartRotation = enemy.transform.rotation;
        }
    }

    // Called when the enemy catches the player.
    public void ShowGameOver()
    {
        if (playerController != null)
            playerController.enabled = false;

        if (enemy != null)
            enemy.SetGameplayActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (gameOverScreen != null)
            gameOverScreen.SetActive(true);
    }

    // Called by the Retry Checkpoint button.
    public void RetryCheckpoint()
    {
        Debug.Log("RETRY BUTTON CLICKED!");
        
        if (!CabinExitCheckpoint.HasCheckpoint)
        {
            Debug.LogWarning("No checkpoint has been saved!");
            return;
        }

        if (player == null || enemy == null)
            return;

        CabinExitCheckpoint.RestorePlayer(player);

        // Keep the completed clues and replay only the escape setup.
        if (!enemy.RetryReturnToCar())
        {
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled) agent.Warp(enemyStartPosition);
            enemy.transform.rotation = enemyStartRotation;
            enemy.ResetEnemy();
            enemy.SetGameplayActive(true);
        }

        if (playerController != null)
            playerController.enabled = true;

        if (gameOverScreen != null)
            gameOverScreen.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game clicked!");

        Application.Quit();
    }

}
