using UnityEngine;
using UnityEngine.InputSystem;

public class LakeNoteInteraction : MonoBehaviour
{
    public static bool IsInspecting { get; private set; }
    [TextArea(4, 12)] public string noteText = "I couldn't risk carrying the recording any farther.\n\nI left the tape inside the cabin. If you find this, listen to it.\n\nDon't let them hear you.";
    public float reach = 2.2f;
    private bool inspecting, collected, near, oldMove, oldFollow, oldCursor;
    private CursorLockMode oldLock;
    private InvestigatorController player;
    private DetectiveCameraFollow follow;
    private CarClueInteraction journal;
    private Material paperMaterial;
    void Start()
    {
        player = FindFirstObjectByType<InvestigatorController>();
        journal = FindFirstObjectByType<CarClueInteraction>();
        follow = FindFirstObjectByType<DetectiveCameraFollow>();
        if (transform.childCount == 0)
        {
            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Folded paper";
            paper.transform.SetParent(transform, false);
            paper.transform.localScale = new Vector3(.24f, .004f, .32f);
            Destroy(paper.GetComponent<Collider>());
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            paperMaterial = new Material(shader);
            paperMaterial.color = new Color(.86f, .81f, .66f);
            paper.GetComponent<Renderer>().sharedMaterial = paperMaterial;
        }
    }
    void Update()
    {
        if (collected || player == null || journal == null) return;
        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (inspecting)
        {
            if (k.eKey.wasPressedThisFrame)
            {
                journal.CollectLakeNote(noteText);
                collected = true;
                Close();
                gameObject.SetActive(false);
            }
            else if (k.escapeKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Close();
            return;
        }
        near = !journal.InteractionBusy && Vector3.Distance(player.transform.position + Vector3.up * .5f, transform.position) <= reach;
        if (near && k.eKey.wasPressedThisFrame && !IsInspecting)
        {
            inspecting = IsInspecting = true;
            oldMove = player.enabled; player.enabled = false;
            oldFollow = follow != null && follow.enabled;
            if (follow != null) follow.enabled = false;
            oldLock = Cursor.lockState; oldCursor = Cursor.visible;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
    }
    void Close()
    {
        if (!inspecting) return;
        inspecting = IsInspecting = false;
        if (player != null) player.enabled = oldMove;
        if (follow != null) follow.enabled = oldFollow;
        Cursor.lockState = oldLock; Cursor.visible = oldCursor;
        near = false;
    }
    void OnDisable() { Close(); }
    void OnDestroy() { if (paperMaterial != null) Destroy(paperMaterial); }
    void OnGUI()
    {
        if (collected) return;
        GUIStyle text = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
        if (!inspecting)
        {
            if (near)
            {
                float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                GUIStyle prompt = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                prompt.normal.textColor = new Color(.88f, .85f, .76f);
                float w = 360 * s, h = 48 * s;
                GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height - 110 * s, w, h), "[ E ] Inspect folded note", prompt);
            }
            return;
        }
        Matrix4x4 oldMatrix = GUI.matrix; Color oldColor = GUI.color; int oldDepth = GUI.depth;
        try
        {
            GUI.depth = -20;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale)/2, (Screen.height - 720 * scale)/2, 0), Quaternion.identity, Vector3.one * scale);
            GUI.color = new Color(0,0,0,.9f); GUI.DrawTexture(new Rect(-4000,-4000,9280,8720), Texture2D.whiteTexture);
            GUI.color = new Color(.87f,.83f,.71f); GUI.DrawTexture(new Rect(365,55,550,600),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUIStyle title = new GUIStyle(text) { fontSize = 28, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(.08f,.07f,.06f);
            GUIStyle body = new GUIStyle(text) { fontSize = 26 };
            body.normal.textColor = new Color(.05f,.05f,.05f);
            GUIStyle hint = new GUIStyle(text) { fontSize = 18 };
            hint.normal.textColor = new Color(.25f,.22f,.18f);
            GUI.Label(new Rect(405,100,465,45), "A NOTE BY THE WATER",title);
            GUI.contentColor = new Color(.05f,.05f,.05f);
            GUI.Label(new Rect(405,170,465,380),noteText,body);
            GUI.contentColor = Color.white;
            GUI.Label(new Rect(405,575,465,60),"[ E ] Collect evidence     [ S / Esc ] Back",hint);
        }
        finally { GUI.matrix=oldMatrix;GUI.color=oldColor;GUI.depth=oldDepth; }
    }
}