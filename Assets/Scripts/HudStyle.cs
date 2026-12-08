using UnityEngine;

// One look for every on-screen instruction in the game (style B):
// small dark rounded cards, quiet text, keys shown as small outlined chips.
// All positions use a virtual 1280 x 720 screen, scaled to fit.
public static class HudStyle
{
    public static readonly Color CardColor = new Color(0.04f, 0.055f, 0.065f, 0.72f);
    public static readonly Color Gold = new Color(0.72f, 0.58f, 0.36f);
    public static readonly Color TextColor = new Color(0.85f, 0.87f, 0.88f);
    public static readonly Color SoftText = new Color(0.68f, 0.72f, 0.74f);
    public static readonly Color FaintText = new Color(0.45f, 0.50f, 0.52f);

    // While true, the small HUD (journal card, hints, banner, log) is hidden.
    public static bool SuppressTranscript;
    public static bool SuppressEnding;
    public static bool Suppress => SuppressTranscript || SuppressEnding;

    private static Texture2D cardTex, keyTex;
    private static GUIStyle cardStyle, keyStyle, headerStyle, bodyStyle, logStyle, promptStyle, hintStyle, bannerStyle;
    private static Matrix4x4 savedMatrix;
    private static Color savedColor;

    // ---------- public helpers ----------

    // Top-left: "CASE JOURNAL · 1/3" + current objective.
    public static void Objective(string header, string objective)
    {
        if (PauseMenu.Paused || Suppress) return;
        Push();
        float w = 250f;
        float h = 16f + 6f + bodyStyle.CalcHeight(new GUIContent(objective), w - 20f) + 14f;
        Rect r = new Rect(16f, 16f, w, h);
        Card(r);
        GUI.Label(new Rect(r.x + 10f, r.y + 8f, w - 20f, 16f), header, headerStyle);
        GUI.Label(new Rect(r.x + 10f, r.y + 26f, w - 20f, h - 30f), objective, bodyStyle);
        Pop();
    }

    // Top-right: the detective's log line.
    public static void Log(string text, string footer)
    {
        if (PauseMenu.Paused || Suppress) return;
        Push();
        float w = 300f;
        float textH = logStyle.CalcHeight(new GUIContent(text), w - 20f);
        float h = 10f + textH + (string.IsNullOrEmpty(footer) ? 8f : 24f);
        Rect r = new Rect(1280f - 16f - w, 16f, w, h);
        Card(r);
        GUI.Label(new Rect(r.x + 10f, r.y + 8f, w - 20f, textH), text, logStyle);
        if (!string.IsNullOrEmpty(footer))
            GUI.Label(new Rect(r.x + 10f, r.y + 10f + textH, w - 20f, 16f), footer, hintStyle);
        Pop();
    }

    // Bottom-left: small hint, e.g. "J  Journal     Esc  Menu".
    public static void Hint(string text)
    {
        if (PauseMenu.Paused || Suppress) return;
        Push();
        GUI.Label(new Rect(18f, 720f - 30f, 400f, 18f), text, hintStyle);
        Pop();
    }

    // Bottom-centre prompt. Pass pairs of (key, label). Use a null key for plain text.
    // Example: Prompt(0, "E", "Open door")   or   Prompt(0, "E", "Take phone", "S", "Back")
    public static void Prompt(float raise, params string[] keyLabelPairs)
    {
        if (PauseMenu.Paused) return;
        if (keyLabelPairs == null || keyLabelPairs.Length < 2) return;
        Push();

        const float chipGap = 6f, pairGap = 18f, padX = 12f, height = 30f;
        float total = 0f;
        for (int i = 0; i + 1 < keyLabelPairs.Length; i += 2)
        {
            if (i > 0) total += pairGap;
            string key = keyLabelPairs[i];
            if (!string.IsNullOrEmpty(key)) total += KeyWidth(key) + chipGap;
            total += promptStyle.CalcSize(new GUIContent(keyLabelPairs[i + 1])).x;
        }

        float w = total + padX * 2f;
        Rect r = new Rect((1280f - w) / 2f, 720f - 26f - height - raise, w, height);
        Card(r);

        float x = r.x + padX;
        for (int i = 0; i + 1 < keyLabelPairs.Length; i += 2)
        {
            if (i > 0) x += pairGap;
            string key = keyLabelPairs[i];
            if (!string.IsNullOrEmpty(key))
            {
                float kw = KeyWidth(key);
                GUI.Box(new Rect(x, r.y + 7f, kw, 16f), key, keyStyle);
                x += kw + chipGap;
            }
            string label = keyLabelPairs[i + 1];
            float lw = promptStyle.CalcSize(new GUIContent(label)).x;
            GUI.Label(new Rect(x, r.y, lw + 2f, height), label, promptStyle);
            x += lw;
        }
        Pop();
    }

    // Accepts old-style text like "E - Open door" and draws it as a prompt.
    public static void PromptFromText(string text, float raise = 0f)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (text.Length > 4 && text.Substring(1, 3) == " - ")
            Prompt(raise, text.Substring(0, 1), text.Substring(4));
        else
            Prompt(raise, null, text);
    }

    // Top-centre banner, e.g. "Return to Nora's car" / "RUN".
    public static void Banner(string text, bool urgent)
    {
        if (PauseMenu.Paused || Suppress) return;
        Push();
        Vector2 size = bannerStyle.CalcSize(new GUIContent(text));
        float w = size.x + 28f, h = 30f;
        Rect r = new Rect((1280f - w) / 2f, 16f, w, h);
        Card(r);
        if (urgent)
        {
            Color c = GUI.color;
            GUI.color = new Color(0.75f, 0.22f, 0.18f, 0.9f);
            GUI.DrawTexture(new Rect(r.x + 8f, r.yMax - 3f, r.width - 16f, 1.5f), Texture2D.whiteTexture);
            GUI.color = c;
        }
        GUI.Label(r, text, bannerStyle);
        Pop();
    }

    // Bottom-centre subtitle: plain text with a soft shadow, no box.
    public static void Subtitle(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Push();
        if (subtitleStyle == null)
        {
            subtitleStyle = Text(17, new Color(0.90f, 0.92f, 0.93f), FontStyle.Normal);
            subtitleStyle.alignment = TextAnchor.MiddleCenter;
            subtitleStyle.wordWrap = true;
            subtitleShadow = new GUIStyle(subtitleStyle);
            subtitleShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        }
        Rect r = new Rect(140f, 720f - 78f, 1000f, 44f);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, subtitleShadow);
        GUI.Label(r, text, subtitleStyle);
        Pop();
    }

    private static GUIStyle subtitleStyle, subtitleShadow;

    // Centre panel for reading longer text (transcripts, notes).
    public static void Panel(string title, string body)
    {
        Push();
        if (panelBody == null)
        {
            panelBody = Text(15, new Color(0.80f, 0.84f, 0.86f), FontStyle.Italic);
            panelBody.wordWrap = true;
        }
        float w = 520f;
        float bodyH = panelBody.CalcHeight(new GUIContent(body), w - 48f);
        float h = 24f + 16f + 14f + bodyH + 24f;
        Rect r = new Rect((1280f - w) / 2f, (720f - h) / 2f - 20f, w, h);
        Color c = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(new Rect(-4000f, -4000f, 9280f, 8720f), Texture2D.whiteTexture);
        GUI.color = c;
        Card(r);
        GUI.Label(new Rect(r.x + 24f, r.y + 22f, w - 48f, 16f), title, headerStyle);
        GUI.color = new Color(0.72f, 0.58f, 0.36f, 0.35f);
        GUI.DrawTexture(new Rect(r.x + 24f, r.y + 44f, w - 48f, 1f), Texture2D.whiteTexture);
        GUI.color = c;
        GUI.Label(new Rect(r.x + 24f, r.y + 56f, w - 48f, bodyH), body, panelBody);
        Pop();
    }

    private static GUIStyle panelBody;

    // A plain card, for anyone who needs one.
    public static void Card(Rect r)
    {
        Init();
        Color c = GUI.color;
        GUI.color = CardColor;
        GUI.Box(r, GUIContent.none, cardStyle);
        GUI.color = c;
    }

    // ---------- menu widgets (pause + settings) ----------
    // Call Begin() at the start of a menu's OnGUI and End() at the end.

    public static void Begin() { Push(); }
    public static void End() { Pop(); }

    public static void Dim(float alpha)
    {
        Color c = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTexture(new Rect(-4000f, -4000f, 9280f, 8720f), Texture2D.whiteTexture);
        GUI.color = c;
    }

    // Gold small-caps header with a thin rule under it.
    public static void MenuHeader(Rect r, string text, string sub = null)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 16f), text, headerStyle);
        if (!string.IsNullOrEmpty(sub))
            GUI.Label(new Rect(r.x, r.y + 18f, r.width, 16f), sub, hintStyle);
        Color c = GUI.color;
        GUI.color = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
        GUI.DrawTexture(new Rect(r.x, r.y + (sub == null ? 24f : 40f), r.width, 1f), Texture2D.whiteTexture);
        GUI.color = c;
    }

    // Text-only button: soft text, turns bright with a gold bar on hover.
    public static bool MenuButton(Rect r, string label, bool danger = false)
    {
        if (menuButtonStyle == null)
        {
            menuButtonStyle = Text(13, TextColor, FontStyle.Normal);
            menuButtonStyle.alignment = TextAnchor.MiddleLeft;
        }
        bool hover = r.Contains(Event.current.mousePosition);
        Color c = GUI.color;
        if (hover)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.05f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = danger ? new Color(0.75f, 0.25f, 0.22f) : Gold;
            GUI.DrawTexture(new Rect(r.x, r.y + 9f, 2f, r.height - 18f), Texture2D.whiteTexture);
        }
        GUI.color = c;
        menuButtonStyle.normal.textColor = hover ? Color.white : (danger ? new Color(0.78f, 0.55f, 0.52f) : SoftText);
        GUI.Label(new Rect(r.x + 16f, r.y, r.width - 16f, r.height), label, menuButtonStyle);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // Thin gold slider, 0..1. Label on the left, percent on the right.
    public static float MenuSlider(Rect r, string label, float value01)
    {
        MenuInit();
        GUI.Label(new Rect(r.x, r.y, r.width, 16f), label, menuLabelStyle);
        GUI.Label(new Rect(r.x, r.y, r.width, 16f), Mathf.RoundToInt(value01 * 100f) + "%", menuValueStyle);

        Rect track = new Rect(r.x, r.y + 28f, r.width, 2f);
        Rect hit = new Rect(track.x - 8f, track.y - 10f, track.width + 16f, 22f);
        int id = GUIUtility.GetControlID(FocusType.Passive);
        Event e = Event.current;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (hit.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    value01 = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
                    GUI.changed = true; e.Use();
                }
                break;
            case EventType.MouseDrag:
                if (GUIUtility.hotControl == id)
                {
                    value01 = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
                    GUI.changed = true; e.Use();
                }
                break;
            case EventType.MouseUp:
                if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
                break;
        }

        Color c = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.15f);
        GUI.DrawTexture(track, Texture2D.whiteTexture);
        GUI.color = Gold;
        GUI.DrawTexture(new Rect(track.x, track.y, track.width * value01, 2f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(track.x + track.width * value01 - 6f, track.y - 5f, 12f, 12f), dotTex);
        GUI.color = c;
        return value01;
    }

    // ON / OFF switch on the right, label on the left.
    public static bool MenuToggle(Rect r, string label, bool on)
    {
        MenuInit();
        GUI.Label(new Rect(r.x, r.y + 3f, r.width, 16f), label, menuLabelStyle);

        Rect pill = new Rect(r.xMax - 34f, r.y + 2f, 34f, 18f);
        Color c = GUI.color;
        GUI.color = on ? new Color(Gold.r, Gold.g, Gold.b, 0.85f) : new Color(1f, 1f, 1f, 0.15f);
        GUI.Box(pill, GUIContent.none, cardStyle);
        GUI.color = on ? new Color(0.08f, 0.08f, 0.08f) : SoftText;
        GUI.DrawTexture(new Rect(on ? pill.xMax - 16f : pill.x + 2f, pill.y + 2f, 14f, 14f), dotTex);
        GUI.color = c;

        if (GUI.Button(new Rect(r.x, r.y, r.width, 22f), GUIContent.none, GUIStyle.none)) return !on;
        return on;
    }

    // One "[Key]  Action" row, for the controls list.
    public static void KeyRow(float x, float y, string key, string action)
    {
        MenuInit();
        float kw = KeyWidth(key);
        GUI.Box(new Rect(x + 70f - kw, y, kw, 18f), key, keyStyle);
        GUI.Label(new Rect(x + 84f, y + 1f, 220f, 18f), action, menuLabelStyle);
    }

    public static void MenuNote(Rect r, string text)
    {
        GUI.Label(r, text, hintStyle);
    }

    private static void MenuInit()
    {
        if (menuLabelStyle != null && dotTex != null) return;
        menuLabelStyle = Text(12, SoftText, FontStyle.Normal);
        menuValueStyle = Text(11, FaintText, FontStyle.Normal);
        menuValueStyle.alignment = TextAnchor.UpperRight;
        dotTex = RoundedTexture(16, 8, false);
    }

    private static GUIStyle menuButtonStyle, menuLabelStyle, menuValueStyle;
    private static Texture2D dotTex;

    // ---------- internals ----------

    private static float KeyWidth(string key)
    {
        return Mathf.Max(18f, keyStyle.CalcSize(new GUIContent(key)).x + 8f);
    }

    private static void Push()
    {
        Init();
        savedMatrix = GUI.matrix;
        savedColor = GUI.color;
        GUI.color = Color.white;
        float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280f * s) / 2f, (Screen.height - 720f * s) / 2f, 0f),
            Quaternion.identity, Vector3.one * s);
    }

    private static void Pop()
    {
        GUI.matrix = savedMatrix;
        GUI.color = savedColor;
    }

    private static void Init()
    {
        if (cardStyle != null && cardTex != null) return;

        cardTex = RoundedTexture(32, 7, false);
        keyTex = RoundedTexture(16, 4, true);

        cardStyle = new GUIStyle();
        cardStyle.normal.background = cardTex;
        cardStyle.border = new RectOffset(8, 8, 8, 8);

        keyStyle = new GUIStyle();
        keyStyle.normal.background = keyTex;
        keyStyle.border = new RectOffset(5, 5, 5, 5);
        keyStyle.alignment = TextAnchor.MiddleCenter;
        keyStyle.fontSize = 10;
        keyStyle.fontStyle = FontStyle.Bold;
        keyStyle.normal.textColor = TextColor;
        keyStyle.padding = new RectOffset(0, 0, 0, 1);

        headerStyle = Text(10, Gold, FontStyle.Bold);
        bodyStyle = Text(13, TextColor, FontStyle.Normal);
        bodyStyle.wordWrap = true;
        logStyle = Text(12, SoftText, FontStyle.Italic);
        logStyle.wordWrap = true;
        promptStyle = Text(13, TextColor, FontStyle.Normal);
        promptStyle.alignment = TextAnchor.MiddleLeft;
        hintStyle = Text(10, FaintText, FontStyle.Normal);
        bannerStyle = Text(13, TextColor, FontStyle.Normal);
        bannerStyle.alignment = TextAnchor.MiddleCenter;
    }

    private static GUIStyle Text(int size, Color color, FontStyle fontStyle)
    {
        GUIStyle s = new GUIStyle();
        s.fontSize = size;
        s.fontStyle = fontStyle;
        s.normal.textColor = color;
        s.richText = false;
        s.clipping = TextClipping.Overflow;
        return s;
    }

    // White rounded square (filled, or 1px outline) used as a 9-slice background.
    private static Texture2D RoundedTexture(int size, int radius, bool outline)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.hideFlags = HideFlags.HideAndDontSave;
        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
            float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
            float inside = Mathf.Clamp01(radius - d + 0.5f);
            if (outline)
            {
                float inner = Mathf.Clamp01((radius - 1.2f) - d + 0.5f);
                float a = Mathf.Clamp01(inside - inner);
                t.SetPixel(x, y, new Color(0.55f, 0.60f, 0.63f, a * 0.9f));
            }
            else
            {
                t.SetPixel(x, y, inside <= 0f ? clear : new Color(1f, 1f, 1f, inside));
            }
        }
        t.Apply();
        return t;
    }
}
