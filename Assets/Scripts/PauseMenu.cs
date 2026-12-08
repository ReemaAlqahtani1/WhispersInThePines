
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

    [Header("Look")]
    [Tooltip("Draw the pause menu, settings and controls in the same style as the HUD. Untick to use the old panels.")]
    [SerializeField] private bool useStyledMenu = true;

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

        isPaused = false; Paused = false;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        // No pause menu while the intro video is playing.
        if (IntroSequence.IsPlaying)
            return;

        // Esc also closes the phone, the journal and the note.
        // If one of them is open (or was open last frame), Esc belongs to it.
        bool busyNow = IsInteractionOpen();
        bool escBelongsToInteraction = busyNow || wasBusyLastFrame;
        wasBusyLastFrame = busyNow;

        if (Keyboard.current.escapeKey.wasPressedThisFrame && !(escBelongsToInteraction && !isPaused))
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

    // Lets the HUD hide itself while the pause menu is open.
    public static bool Paused { get; private set; }

    private bool wasBusyLastFrame;
    private CarClueInteraction clueJournal;

    private bool IsInteractionOpen()
    {
        if (clueJournal == null) clueJournal = FindFirstObjectByType<CarClueInteraction>();
        return (clueJournal != null && clueJournal.InteractionBusy) || LakeNoteInteraction.IsInspecting || HudStyle.Suppress;
    }

    public void PauseGame()
    {
        isPaused = true; Paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        Show(pausePanel, true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false; Paused = false;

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
        Show(controlsPanel, true);

        isControlsOpen = true;
    }

    public void CloseControls()
    {
        controlsPanel.SetActive(false);
        Show(pausePanel, true);

        isControlsOpen = false;
    }

    public void OpenSettings()
    {
        pausePanel.SetActive(false);
        if (!useStyledMenu) settingsMenu.OpenSettings();

        isSettingsOpen = true;
    }

    public void CloseSettings()
    {
        settingsMenu.CloseSettings();

        isSettingsOpen = false;
        Show(pausePanel, true);
    }

    public void RestartCheckpoint()
    {
        if (!CabinExitCheckpoint.HasCheckpoint)
        {
            pausePanel.SetActive(false);
            Show(checkpointWarningPanel, true);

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

        isPaused = false; Paused = false;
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

        Show(pausePanel, true);
    }

    private void Show(GameObject panel, bool visible)
    {
        if (panel != null) panel.SetActive(visible && !useStyledMenu);
    }

    // ---------- styled menu (drawn with HudStyle) ----------

    private void OnGUI()
    {
        if (!useStyledMenu || !isPaused) return;

        HudStyle.Begin();
        HudStyle.Dim(0.55f);

        if (isSettingsOpen) DrawSettings();
        else if (isControlsOpen) DrawControls();
        else if (isCheckpointWarningOpen) DrawCheckpointWarning();
        else DrawMain();

        HudStyle.End();
    }

    private Rect MenuCard(float height)
    {
        Rect r = new Rect((1280f - 320f) / 2f, (720f - height) / 2f - 10f, 320f, height);
        HudStyle.Card(r);
        return r;
    }

    private void DrawMain()
    {
        Rect r = MenuCard(318f);
        float x = r.x + 22f, w = r.width - 44f, y = r.y + 24f;
        HudStyle.MenuHeader(new Rect(x, y, w, 40f), "PAUSED", "WHISPERS IN THE PINES");
        y += 54f;

        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 38f), "Resume")) ResumeGame();
        y += 38f;
        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 38f), "Restart from checkpoint")) RestartCheckpoint();
        y += 38f;
        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 38f), "Controls")) OpenControls();
        y += 38f;
        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 38f), "Settings")) OpenSettings();
        y += 38f;
        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 38f), "Quit game", true)) QuitGame();

        HudStyle.MenuNote(new Rect(x, r.yMax - 26f, w, 14f), "Esc   Resume");
    }

    private void DrawSettings()
    {
        Rect r = MenuCard(268f);
        float x = r.x + 22f, w = r.width - 44f, y = r.y + 24f;
        HudStyle.MenuHeader(new Rect(x, y, w, 24f), "SETTINGS");
        y += 42f;

        if (settingsMenu != null)
        {
            float music = HudStyle.MenuSlider(new Rect(x, y, w, 36f), "Music", settingsMenu.MusicVolume01);
            if (!Mathf.Approximately(music, settingsMenu.MusicVolume01)) settingsMenu.MusicVolume01 = music;
            y += 50f;

            float sfx = HudStyle.MenuSlider(new Rect(x, y, w, 36f), "Sound effects", settingsMenu.SfxVolume01);
            if (!Mathf.Approximately(sfx, settingsMenu.SfxVolume01)) settingsMenu.SfxVolume01 = sfx;
            y += 50f;

            bool rain = HudStyle.MenuToggle(new Rect(x, y, w, 22f), "Rain", settingsMenu.RainEnabled);
            if (rain != settingsMenu.RainEnabled) settingsMenu.RainEnabled = rain;
            y += 38f;
        }

        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 34f), "Back")) CloseSettings();
        HudStyle.MenuNote(new Rect(x, r.yMax - 26f, w, 14f), "Esc   Back");
    }

    private void DrawControls()
    {
        Rect r = MenuCard(352f);
        float x = r.x + 22f, w = r.width - 44f, y = r.y + 24f;
        HudStyle.MenuHeader(new Rect(x, y, w, 24f), "CONTROLS");
        y += 40f;

        HudStyle.KeyRow(x, y, "W / S", "Walk forward / back"); y += 26f;
        HudStyle.KeyRow(x, y, "A / D", "Turn"); y += 26f;
        HudStyle.KeyRow(x, y, "Shift", "Run"); y += 26f;
        HudStyle.KeyRow(x, y, "E", "Interact"); y += 26f;
        HudStyle.KeyRow(x, y, "S", "Step back from a clue"); y += 26f;
        HudStyle.KeyRow(x, y, "R", "Read transcript"); y += 26f;
        HudStyle.KeyRow(x, y, "F", "Flashlight"); y += 26f;
        HudStyle.KeyRow(x, y, "J", "Case journal"); y += 26f;
        HudStyle.KeyRow(x, y, "Esc", "Menu"); y += 30f;

        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 34f), "Back")) CloseControls();
    }

    private void DrawCheckpointWarning()
    {
        Rect r = MenuCard(160f);
        float x = r.x + 22f, w = r.width - 44f, y = r.y + 24f;
        HudStyle.MenuHeader(new Rect(x, y, w, 24f), "NO CHECKPOINT YET");
        y += 38f;
        HudStyle.MenuNote(new Rect(x, y, w, 30f), "A checkpoint is saved when you leave the cabin.");
        y += 30f;
        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 34f), "Back")) CloseCheckpointWarning();
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDisable()
    {
        Paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
