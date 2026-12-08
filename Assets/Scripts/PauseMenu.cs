
using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject checkpointWarningPanel;

    [Header("Settings")]
    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private SettingsMenu settingsMenu;

    [Header("Player")]
    [SerializeField] private Transform player;

    private bool isPaused;
    private bool isControlsOpen;
    private bool isSettingsOpen;
    private bool isCheckpointWarningOpen;

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        pausePanel.SetActive(false);
        controlsPanel.SetActive(false);
        settingsWindow.SetActive(false);
        checkpointWarningPanel.SetActive(false);

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        isPaused = false;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isCheckpointWarningOpen)
            {
                CloseCheckpointWarning();
            }
            else if (isControlsOpen)
            {
                CloseControls();
            }
            else if (isSettingsOpen)
            {
                CloseSettings();
            }
            else if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;

        Time.timeScale = 0f;
        AudioListener.pause = true;

        pausePanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;

        pausePanel.SetActive(false);
        controlsPanel.SetActive(false);
        settingsWindow.SetActive(false);
        checkpointWarningPanel.SetActive(false);

        isControlsOpen = false;
        isSettingsOpen = false;
        isCheckpointWarningOpen = false;

        AudioListener.pause = false;
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenControls()
    {
        pausePanel.SetActive(false);
        controlsPanel.SetActive(true);

        isControlsOpen = true;
    }

    public void CloseControls()
    {
        controlsPanel.SetActive(false);
        pausePanel.SetActive(true);

        isControlsOpen = false;
    }

    public void OpenSettings()
    {
        pausePanel.SetActive(false);
        settingsMenu.OpenSettings();

        isSettingsOpen = true;
    }

    public void CloseSettings()
    {
        settingsMenu.CloseSettings();

        isSettingsOpen = false;
        pausePanel.SetActive(true);
    }

    public void RestartCheckpoint()
    {
        if (!CabinExitCheckpoint.HasCheckpoint)
        {
            pausePanel.SetActive(false);
            checkpointWarningPanel.SetActive(true);

            isCheckpointWarningOpen = true;
            return;
        }

        if (player == null)
        {
            Debug.LogError("Player reference is missing!");
            return;
        }

        AudioListener.pause = false;
        Time.timeScale = 1f;

        CabinExitCheckpoint.RestorePlayer(player);

        isPaused = false;
        isCheckpointWarningOpen = false;

        pausePanel.SetActive(false);
        checkpointWarningPanel.SetActive(false);

        isControlsOpen = false;
        isSettingsOpen = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void CloseCheckpointWarning()
    {
        checkpointWarningPanel.SetActive(false);
        isCheckpointWarningOpen = false;

        pausePanel.SetActive(true);
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
