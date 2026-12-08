using UnityEngine;
using UnityEngine.InputSystem;

// Start screen, drawn in the same style as the HUD.
// Shows once when the game opens (not after Retry/Replay), over a dimmed view
// of the scene. "Start" (or Space / Enter) hands over to the intro video.
// Put it on any object that stays active (e.g. GameFlowManager).
public class StartScreen : MonoBehaviour
{
    public static bool Showing { get; private set; }
    private static bool shownThisSession;

    [SerializeField] private string title = "WHISPERS IN THE PINES";
    [SerializeField] private string tagline = "A detective. A missing girl. A forest that listens.";
    [Tooltip("Optional font for the title (e.g. a serif or horror font in the project).")]
    [SerializeField] private Font titleFont;
    [SerializeField, Range(0f, 1f)] private float dim = 0.72f;
    [Tooltip("The title flickers now and then, like a failing light.")]
    [SerializeField] private bool titleFlicker = true;

    private bool controlsOpen;
    private CursorLockMode oldLock;
    private bool oldVisible;
    private GUIStyle titleStyle, taglineStyle, itemStyle, pressStyle;
    private Texture2D shadeTex;
    private float shownAt;
    private float flickerUntil, nextFlicker;

    private void Awake()
    {
        // Awake runs before IntroSequence.Start, so the intro sees Showing = true.
        if (shownThisSession) { Showing = false; return; }
        shownThisSession = true;
        Showing = true;
    }

    private void Start()
    {
        if (!Showing) return;
        oldLock = Cursor.lockState;
        oldVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        shownAt = Time.unscaledTime;
        nextFlicker = shownAt + 3f;
    }

    private void Update()
    {
        if (!Showing) return;
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (controlsOpen)
        {
            if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) controlsOpen = false;
            return;
        }
        if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) StartGame();
    }

    private void StartGame()
    {
        Showing = false;
        controlsOpen = false;
        Cursor.lockState = oldLock;
        Cursor.visible = oldVisible;
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDisable()
    {
        Showing = false;
    }

    private void OnGUI()
    {
        if (!Showing) return;
        GUI.depth = -500;
        HudStyle.Begin();
        Init();

        // Fade in from black over the first 1.5 seconds.
        float fadeIn = Mathf.Clamp01((Time.unscaledTime - shownAt) / 1.5f);
        HudStyle.Dim(Mathf.Lerp(1f, dim, fadeIn));
        // Darker at the top and bottom, so the middle reads like a lit stage.
        Color c = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(-4000f, -10f, 9280f, 740f), shadeTex, ScaleMode.StretchToFill);
        GUI.color = c;

        if (controlsOpen) DrawControls();
        else DrawMain(fadeIn);

        HudStyle.End();
    }

    private void Init()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle { fontSize = 46, alignment = TextAnchor.MiddleCenter, font = titleFont };
        titleStyle.normal.textColor = HudStyle.Gold;
        taglineStyle = new GUIStyle { fontSize = 14, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
        taglineStyle.normal.textColor = HudStyle.SoftText;
        itemStyle = new GUIStyle { fontSize = 15, alignment = TextAnchor.MiddleCenter };
        pressStyle = new GUIStyle { fontSize = 11, alignment = TextAnchor.MiddleCenter };

        // Vertical shade: dark at top and bottom, clear in the middle.
        shadeTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < 64; y++)
        {
            float v = y / 63f;
            float edge = Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 2.2f);
            shadeTex.SetPixel(0, y, new Color(0f, 0f, 0f, edge * 0.85f));
        }
        shadeTex.Apply();
    }

    // Spread the letters out: "W H I S P E R S".
    private static string Spaced(string s)
    {
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        foreach (char ch in s) { b.Append(ch); b.Append(ch == ' ' ? "  " : " "); }
        return b.ToString().TrimEnd();
    }

    private void DrawMain(float fadeIn)
    {
        float t = Time.unscaledTime;

        // Title, with an occasional flicker.
        float alpha = fadeIn;
        if (titleFlicker)
        {
            if (t > nextFlicker) { flickerUntil = t + Random.Range(0.12f, 0.35f); nextFlicker = t + Random.Range(3f, 7f); }
            if (t < flickerUntil) alpha *= Random.value < 0.5f ? 0.25f : 0.8f;
        }
        Color c = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f * alpha);
        GUI.Label(new Rect(3f, 203f, 1280f, 70f), Spaced(title), titleStyle);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(new Rect(0f, 200f, 1280f, 70f), Spaced(title), titleStyle);
        GUI.color = new Color(1f, 1f, 1f, fadeIn);
        GUI.Label(new Rect(0f, 272f, 1280f, 24f), tagline, taglineStyle);

        // Thin gold rule with soft ends.
        for (int i = 0; i < 40; i++)
        {
            float k = 1f - Mathf.Abs(i - 19.5f) / 20f;
            GUI.color = new Color(HudStyle.Gold.r, HudStyle.Gold.g, HudStyle.Gold.b, 0.45f * k * fadeIn);
            GUI.DrawTexture(new Rect(640f - 160f + i * 8f, 312f, 8f, 1f), Texture2D.whiteTexture);
        }
        GUI.color = new Color(1f, 1f, 1f, fadeIn);

        float y = 350f;
        if (Item(new Rect(540f, y, 200f, 34f), "Start")) StartGame();
        y += 36f;
        if (Item(new Rect(540f, y, 200f, 34f), "Controls")) controlsOpen = true;
        y += 36f;
        if (Item(new Rect(540f, y, 200f, 34f), "Quit")) Quit();

        // "Press Space" breathes slowly.
        float pulse = 0.35f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 2f));
        pressStyle.normal.textColor = new Color(HudStyle.SoftText.r, HudStyle.SoftText.g, HudStyle.SoftText.b, pulse * fadeIn);
        GUI.Label(new Rect(0f, 640f, 1280f, 20f), "PRESS  SPACE  TO  BEGIN", pressStyle);
        GUI.color = c;
    }

    // Centred menu item: soft text, gold with small marks on hover.
    private bool Item(Rect r, string label)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        itemStyle.normal.textColor = hover ? HudStyle.Gold : HudStyle.SoftText;
        GUI.Label(r, hover ? "—   " + label + "   —" : label, itemStyle);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    private void DrawControls()
    {
        Rect r = new Rect((1280f - 320f) / 2f, (720f - 352f) / 2f - 10f, 320f, 352f);
        HudStyle.Card(r);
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
        if (HudStyle.MenuButton(new Rect(x - 8f, y, w + 16f, 34f), "Back")) controlsOpen = false;
    }
}
