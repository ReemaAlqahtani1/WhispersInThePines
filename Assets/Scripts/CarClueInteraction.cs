using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// One owner of the E key for this car: opening and pickup cannot fire together.
public class CarClueInteraction : MonoBehaviour
{
    [SerializeField] private CarDoor door;
    [SerializeField] private Transform phone;
    [SerializeField] private float doorReach = 1.8f;
    [SerializeField] private float phoneReach = 2.5f;
    [SerializeField] private Vector3 heldPosition = new Vector3(0.03f, 0.07f, 0.02f);
    [SerializeField] private Vector3 heldRotation = new Vector3(0f, 0f, 90f);
    [Header("Phone visibility and inspection")]
    [SerializeField] private Vector3 inspectionRotation = new Vector3(0f, 180f, 0f);
    [Header("Door camera")]
    [SerializeField] private float cameraDuration = 0.8f;
    [SerializeField] private float cameraOutsideDistance = 1.1f;
    private Camera viewCamera;
    private DetectiveCameraFollow follow;
    private bool followWasEnabled;
    private Vector3 cameraPosition;
    private Quaternion cameraRotation;
    private bool cameraOwned;
    private bool doorView;
    private bool cameraMoving;
    private bool journalOpen;
    private CursorLockMode oldCursorLock;
    private bool oldCursorVisible;
    private GameObject screenGlow;
    private Material screenMaterial;
    private Mesh screenMesh;

    private readonly System.Collections.Generic.Dictionary<string, string> evidence = new System.Collections.Generic.Dictionary<string, string>();
    private string objective = "Investigate the car.";
    private Vector2 journalScroll;
    private string selectedEvidence;
    private AudioSource notification;
    private AudioClip notificationClip;
    private bool inspecting;
    private bool restoreMovement;
    private bool movementLocked;
    public UnityEvent onPhoneCollected = new UnityEvent();
    public bool PhoneCollected { get; private set; }

    private InvestigatorController player;
    private Transform hand;
    private bool collecting;
    private bool nearDoor;
    private bool canTakePhone;
    private string message;

    private void Start()
    {
        player = FindFirstObjectByType<InvestigatorController>();
        if (door == null || phone == null || player == null)
        {
            Debug.LogError("Car clue needs its door, phone and investigator.", this);
            enabled = false;
            return;
        }
        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
            hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (hand == null)
        {
            Debug.LogError("Car clue needs a humanoid left hand to hold the phone.", this);
            enabled = false;
            return;
        }
        AddCarCollision();
        PreparePhone();
    }

    private void PreparePhone()
    {
        // Preserve the position and material authored in the scene.
        GameObject audioObject = new GameObject("Phone notification");
        audioObject.transform.SetParent(phone, false);
        notification = audioObject.AddComponent<AudioSource>();
        notification.playOnAwake = false;
        notification.spatialBlend = 1f;
        notification.rolloffMode = AudioRolloffMode.Linear;
        notification.minDistance = 1f;
        notification.maxDistance = 6f;
        notification.volume = 0.6f;
        notification.loop = true;
        CreateScreenGlow();
        // Two muffled motor bursts with a little rattle, rather than a musical ringtone.
        const int sampleRate = 22050;
        float[] samples = new float[(int)(sampleRate * 1.2f)];
        System.Random random = new System.Random(41);
        for (int i = 0; i < samples.Length; i++)
        {
            float time = i / (float)sampleRate;
            float beat = time % 0.6f;
            float envelope = Mathf.Clamp01(beat / 0.04f) * Mathf.Clamp01((0.42f - beat) / 0.08f);
            float motor = Mathf.Sin(2f * Mathf.PI * 125f * time) * 0.6f + Mathf.Sin(2f * Mathf.PI * 250f * time) * 0.2f;
            samples[i] = envelope * (motor + ((float)random.NextDouble() * 2f - 1f) * 0.08f) * 0.5f;
        }
        notificationClip = AudioClip.Create("Phone vibration", samples.Length, 1, sampleRate, false);
        notificationClip.SetData(samples, 0);
        notification.clip = notificationClip;
    }

    private void CreateScreenGlow()
    {
        MeshFilter filter = phone.GetComponentInChildren<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            Debug.LogError("Phone screen needs the URP Unlit shader.", this);
            return;
        }
        // This phone has a single material. Add a narrow screen surface, not emission on its casing.
        Bounds bounds = filter.sharedMesh.bounds;
        // FBX import can rotate the mesh axes. Find its thin axis instead of assuming Z.
        Vector3 size = bounds.size;
        int thinAxis = size.x < size.y ? (size.x < size.z ? 0 : 2) : (size.y < size.z ? 1 : 2);
        int axisA = (thinAxis + 1) % 3;
        int axisB = (thinAxis + 2) % 3;
        Vector3 normal = Vector3.zero;
        normal[thinAxis] = 1f;
        // The phone rests face-up on the seat. Place the display on its upward-facing surface.
        float sign = Vector3.Dot(filter.transform.TransformDirection(normal), Vector3.up) >= 0f ? 1f : -1f;
        Vector3 center = bounds.center;
        center[thinAxis] += sign * (size[thinAxis] * 0.5f + Mathf.Max(size[thinAxis] * 0.04f, 0.0005f));
        Vector3 horizontal = Vector3.zero;
        Vector3 vertical = Vector3.zero;
        horizontal[axisA] = size[axisA] * 0.39f;
        vertical[axisB] = size[axisB] * 0.39f;
        screenMesh = new Mesh { name = "Phone screen surface" };
        screenMesh.vertices = new[] {
            center - horizontal - vertical,
            center + horizontal - vertical,
            center + horizontal + vertical,
            center - horizontal + vertical };
        screenMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        screenMesh.RecalculateNormals();
        screenMesh.RecalculateBounds();
        screenGlow = new GameObject("Phone screen illumination");
        screenGlow.transform.SetParent(filter.transform, false);
        screenGlow.AddComponent<MeshFilter>().sharedMesh = screenMesh;
        MeshRenderer renderer = screenGlow.AddComponent<MeshRenderer>();
        screenMaterial = new Material(shader);
        screenMaterial.SetFloat("_Cull", 0f);
        screenMaterial.SetColor("_BaseColor", new Color(0.45f, 0.72f, 0.85f, 1));
        renderer.sharedMaterial = screenMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void AddCarCollision()
    {
        // Separate meshes preserve the doorway, unlike one box around the whole car.
        foreach (MeshFilter filter in door.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null)
                continue;
            bool movingPart = IsPart(filter.transform, door.outerDoor) ||
                IsPart(filter.transform, door.interiorPanel) ||
                IsPart(filter.transform, door.windowGlass);
            if (door.mirrorParts != null)
                foreach (Transform mirror in door.mirrorParts)
                    movingPart |= IsPart(filter.transform, mirror);
            if (movingPart)
            {
                BoxCollider collider = filter.gameObject.AddComponent<BoxCollider>();
                collider.center = filter.sharedMesh.bounds.center;
                collider.size = filter.sharedMesh.bounds.size + Vector3.one * 0.01f;
            }
            else
            {
                MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }
        }
    }

    private static bool IsPart(Transform item, Transform part)
    {
        return part != null && (item == part || item.IsChildOf(part));
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool vibrate = door != null && door.IsOpen && !PhoneCollected && !collecting;
        if (notification != null)
        {
            if (vibrate && !notification.isPlaying) notification.Play();
            else if (!vibrate && notification.isPlaying) notification.Stop();
        }
        if (!collecting && !cameraMoving && keyboard != null && keyboard.jKey.wasPressedThisFrame)
            ToggleJournal();
        if (journalOpen)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ToggleJournal();
            return;
        }
        if (cameraMoving) return;
        if (doorView && !collecting && keyboard != null && (keyboard.sKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
        {
            StartCoroutine(ReturnCamera());
            return;
        }
        if (inspecting)
        {
            if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
                FinishInspection();
            return;
        }
        if (collecting || player == null || door == null || door.hingePoint == null)
            return;
        Vector3 chest = player.transform.position + Vector3.up;
        float sideSign = Mathf.Sign(door.transform.InverseTransformPoint(door.hingePoint.position).x);
        Vector3 side = door.transform.right * sideSign;
        Vector3 offset = chest - door.hingePoint.position;
        nearDoor = offset.magnitude <= doorReach && Vector3.Dot(offset, side) > -0.15f;
        canTakePhone = nearDoor && !PhoneCollected && door.IsFullyOpen &&
            phone != null && Vector3.Distance(chest, phone.position) <= phoneReach;
        message = !nearDoor ? null : canTakePhone ? "E - Take phone" :
            door.IsMoving ? "Opening / closing door..." :
            door.IsOpen ? "E - Close door" : "E - Open door";
        if (!nearDoor || door.IsMoving || Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame) return;
        if (canTakePhone) StartCoroutine(TakePhone());
        else
        {
            bool opening = !door.IsOpen;
            door.ToggleDoor();
            if (opening) StartCoroutine(ShowDoor());
            else if (cameraOwned) StartCoroutine(ReturnCamera());
        }
    }

    private IEnumerator TakePhone()
    {
        collecting = true;
        message = "Taking phone...";
        Camera inspectionCamera = Camera.main;
        if (inspectionCamera == null)
        {
            collecting = false;
            message = "Inspection needs a Main Camera.";
            yield break;
        }
        LockMovement();
        CaptureCamera();
        notification.Stop();
        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator != null) animator.SetFloat("Speed", 0f);
        foreach (Collider collider in phone.GetComponentsInChildren<Collider>()) collider.enabled = false;
        foreach (Rigidbody body in phone.GetComponentsInChildren<Rigidbody>())
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
        Vector3 start = phone.position;
        Quaternion rotation = phone.rotation;
        for (float elapsed = 0f; elapsed < 0.6f; elapsed += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / 0.6f);
            phone.position = Vector3.Lerp(start, InspectionPosition(inspectionCamera), t);
            phone.rotation = Quaternion.Slerp(rotation, inspectionCamera.transform.rotation * Quaternion.Euler(inspectionRotation), t);
            yield return null;
        }
        phone.SetParent(inspectionCamera.transform, true);
        phone.rotation = inspectionCamera.transform.rotation * Quaternion.Euler(inspectionRotation);
        phone.position = InspectionPosition(inspectionCamera);
        // Center the rendered model rather than assuming its imported pivot is centered.
        Renderer[] renderers = phone.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            phone.position += InspectionPosition(inspectionCamera) - bounds.center;
        }
        inspecting = true;
        message = "S - Keep phone and return";
    }

    private Vector3 InspectionPosition(Camera camera)
    {
        return camera.transform.TransformPoint(new Vector3(0f, -0.03f, Mathf.Max(0.45f, camera.nearClipPlane + 0.25f)));
    }

    private void FinishInspection()
    {
        inspecting = false;
        phone.SetParent(hand, true);
        phone.localPosition = heldPosition;
        phone.localRotation = Quaternion.Euler(heldRotation);
        PhoneCollected = true;
        RegisterEvidence("E1 - Phone", "Phone recovered from the car. Recording will be available when the video is added.");
        objective = "Examine the lakeshore for the next clue.";
        collecting = false;
        StartCoroutine(ReturnCamera());
        message = null;
        onPhoneCollected.Invoke();
    }

    private void LockMovement()
    {
        if (movementLocked) return;
        restoreMovement = player.enabled;
        movementLocked = true;
        player.enabled = false;
        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator != null) animator.SetFloat("Speed", 0f);
    }

    private void CaptureCamera()
    {
        if (cameraOwned) return;
        viewCamera = Camera.main;
        if (viewCamera == null) return;
        cameraPosition = viewCamera.transform.position;
        cameraRotation = viewCamera.transform.rotation;
        follow = viewCamera.GetComponent<DetectiveCameraFollow>();
        followWasEnabled = follow != null && follow.enabled;
        if (follow != null) follow.enabled = false;
        cameraOwned = true;
    }

    private IEnumerator ShowDoor()
    {
        CaptureCamera();
        if (!cameraOwned) yield break;
        LockMovement();
        cameraMoving = true;
        doorView = true;
        // Wait until the opening panel has cleared the camera's destination.
        while (door != null && door.IsMoving) yield return null;
        float sign = Mathf.Sign(door.transform.InverseTransformPoint(door.hingePoint.position).x);
        Vector3 outside = door.transform.right * sign;
        Vector3 destination = phone.position + outside * cameraOutsideDistance + Vector3.up * 0.55f;
        Quaternion rotation = Quaternion.LookRotation(phone.position - destination, Vector3.up);
        yield return MoveCamera(destination, rotation);
        cameraMoving = false;
    }

    private IEnumerator MoveCamera(Vector3 destination, Quaternion rotation)
    {
        Vector3 start = viewCamera.transform.position;
        Quaternion initial = viewCamera.transform.rotation;
        for (float elapsed = 0; elapsed < Mathf.Max(0.1f, cameraDuration); elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(0.1f, cameraDuration));
            viewCamera.transform.SetPositionAndRotation(Vector3.Lerp(start, destination, t), Quaternion.Slerp(initial, rotation, t));
            yield return null;
        }
        viewCamera.transform.SetPositionAndRotation(destination, rotation);
    }

    private IEnumerator ReturnCamera()
    {
        cameraMoving = true;
        if (cameraOwned && viewCamera != null) yield return MoveCamera(cameraPosition, cameraRotation);
        RestoreCamera();
        RestoreMovement();
        cameraMoving = false;
    }

    private void RestoreCamera()
    {
        if (cameraOwned && viewCamera != null) viewCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        if (cameraOwned && follow != null) follow.enabled = followWasEnabled;
        cameraOwned = doorView = false;
    }

    // Other clue scripts can register their entry here after successful collection.
    public void RegisterEvidence(string id, string description)
    {
        if (string.IsNullOrWhiteSpace(id) || evidence.ContainsKey(id)) return;
        evidence.Add(id, description);
    }

    private void ToggleJournal()
    {
        journalOpen = !journalOpen;
        if (journalOpen)
        {
            LockMovement();
            oldCursorLock = Cursor.lockState;
            oldCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = oldCursorLock;
            Cursor.visible = oldCursorVisible;
            if (!cameraOwned) RestoreMovement();
        }
    }

    private void RestoreMovement()
    {
        if (movementLocked && player != null) player.enabled = restoreMovement;
        movementLocked = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (notification != null) notification.Stop();
        if (journalOpen) ToggleJournal();
        RestoreCamera();
        RestoreMovement();
        if (collecting && phone != null && hand != null)
        {
            phone.SetParent(hand, true);
            phone.localPosition = heldPosition;
            phone.localRotation = Quaternion.Euler(heldRotation);
            PhoneCollected = true;
        }
        collecting = inspecting = false;
        message = null;
    }

    private void OnDestroy()
    {
        if (screenGlow != null) Destroy(screenGlow);
        if (screenMaterial != null) Destroy(screenMaterial);
        if (screenMesh != null) Destroy(screenMesh);
        if (notificationClip != null) Destroy(notificationClip);
        if (notification != null) Destroy(notification.gameObject);
    }

    private static readonly Color Paper = new Color(0.84f, 0.81f, 0.72f);
    private static readonly Color Ink = new Color(0.16f, 0.19f, 0.18f);
    private static readonly Color MutedInk = new Color(0.39f, 0.41f, 0.36f);
    private static readonly Color Accent = new Color(0.72f, 0.55f, 0.30f);

    private void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private GUIStyle TextStyle(int size, Color color, bool bold = false)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.normal.textColor = color;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.wordWrap = true;
        style.padding = new RectOffset(0, 0, 0, 0);
        return style;
    }

    private void KeyHint(float x, float y, string key, string caption)
    {
        Fill(new Rect(x, y, 30, 30), new Color(0.85f, 0.83f, 0.75f));
        GUIStyle keyStyle = TextStyle(17, Ink, true);
        keyStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x, y, 30, 30), key, keyStyle);
        GUI.Label(new Rect(x + 42, y + 5, 260, 28), caption, TextStyle(17, Paper));
    }

    private void OnGUI()
    {
        // A fixed design canvas scales as a unit, keeping the two-page layout readable.
        Matrix4x4 previousMatrix = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2,
            (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        if (journalOpen)
        {
            DrawJournal();
        }
        else
        {
            // Minimal closed-journal badge; the full case details stay inside the notebook.
            Fill(new Rect(1020, 30, 230, 52), new Color(0.05f, 0.075f, 0.07f, 0.88f));
            Fill(new Rect(1020, 30, 3, 52), Accent);
            KeyHint(1034, 41, "J", "JOURNAL  " + evidence.Count + "/4");
            if (!cameraMoving && doorView && !collecting)
            {
                Fill(new Rect(390, 634, 500, 58), new Color(0.04f, 0.055f, 0.05f, 0.92f));
                if (canTakePhone) KeyHint(412, 648, "E", "Take phone");
                else KeyHint(412, 648, "E", "Close door");
                KeyHint(650, 648, "S", "Return to player");
            }
            else if (!string.IsNullOrEmpty(message))
            {
                Fill(new Rect(430, 640, 420, 48), new Color(0.04f, 0.055f, 0.05f, 0.92f));
                GUIStyle prompt = TextStyle(18, Paper);
                prompt.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(440, 649, 400, 30), message, prompt);
            }
        }
        GUI.matrix = previousMatrix;
    }

    private void DrawJournal()
    {
        Fill(new Rect(-1280, -720, 3840, 2160), new Color(0.015f, 0.025f, 0.02f, 0.88f));
        Fill(new Rect(116, 62, 1060, 610), new Color(0, 0, 0, 0.35f));
        Fill(new Rect(104, 50, 1072, 610), new Color(0.10f, 0.15f, 0.13f));
        Fill(new Rect(116, 62, 1048, 586), Paper);
        // Left index page and a recessed book spine.
        Fill(new Rect(116, 62, 330, 586), new Color(0.77f, 0.75f, 0.66f));
        Fill(new Rect(442, 62, 12, 586), new Color(0.32f, 0.34f, 0.28f, 0.35f));
        Fill(new Rect(454, 62, 5, 586), new Color(1, 1, 1, 0.13f));
        GUI.Label(new Rect(146, 92, 260, 24), "WHISPERS IN THE PINES", TextStyle(13, MutedInk, true));
        GUI.Label(new Rect(146, 122, 270, 44), "FIELD JOURNAL", TextStyle(28, Ink, true));
        Fill(new Rect(146, 179, 266, 2), MutedInk);
        GUI.Label(new Rect(146, 198, 260, 25), "EVIDENCE INDEX    /    " + evidence.Count + " OF 4", TextStyle(13, MutedInk, true));
        if (selectedEvidence == null && evidence.Count > 0)
            foreach (string id in evidence.Keys) { selectedEvidence = id; break; }
        int index = 0;
        foreach (var entry in evidence)
        {
            Rect row = new Rect(138, 242 + index * 68, 282, 56);
            bool selected = entry.Key == selectedEvidence;
            if (selected)
            {
                Fill(row, new Color(0.18f, 0.25f, 0.21f));
                Fill(new Rect(row.x, row.y, 3, row.height), Accent);
            }
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) selectedEvidence = entry.Key;
            GUI.Label(new Rect(row.x + 15, row.y + 9, 252, 25), entry.Key, TextStyle(18, selected ? Paper : Ink, true));
            GUI.Label(new Rect(row.x + 15, row.y + 34, 252, 18), "COLLECTED", TextStyle(10, selected ? Paper : MutedInk));
            index++;
        }
        for (int slot = index; slot < 4; slot++)
        {
            float y = 242 + slot * 68;
            Fill(new Rect(146, y + 53, 266, 1), new Color(0.3f, 0.35f, 0.3f, 0.2f));
            GUI.Label(new Rect(153, y + 16, 245, 30), "—  Undiscovered evidence", TextStyle(15, MutedInk));
        }
        GUI.Label(new Rect(146, 596, 270, 24), "DETECTIVE'S PERSONAL RECORD", TextStyle(10, MutedInk));
        GUI.Label(new Rect(496, 92, 540, 25), "CASE NOTES / " + (selectedEvidence == null ? "NO ENTRY" : "RECOVERED EVIDENCE"), TextStyle(12, MutedInk, true));
        GUI.Label(new Rect(496, 132, 590, 48), selectedEvidence ?? "The investigation begins", TextStyle(32, Ink, true));
        Fill(new Rect(496, 198, 608, 1), MutedInk);
        for (int line = 0; line < 7; line++)
            Fill(new Rect(496, 247 + line * 28, 608, 1), new Color(0.35f, 0.4f, 0.35f, 0.13f));
        string content = selectedEvidence != null && evidence.ContainsKey(selectedEvidence)
            ? evidence[selectedEvidence] : "Every detail matters. Examine your surroundings and collect evidence to piece together what happened.";
        journalScroll = GUI.BeginScrollView(new Rect(496, 220, 608, 218), journalScroll, new Rect(0, 0, 575, Mathf.Max(210, TextStyle(19, Ink).CalcHeight(new GUIContent(content), 570))));
        GUI.Label(new Rect(0, 0, 570, Mathf.Max(210, TextStyle(19, Ink).CalcHeight(new GUIContent(content), 570))), content, TextStyle(19, Ink));
        GUI.EndScrollView();
        Fill(new Rect(488, 466, 624, 104), new Color(0.72f, 0.69f, 0.57f, 0.5f));
        Fill(new Rect(488, 466, 3, 104), new Color(0.44f, 0.31f, 0.18f));
        GUI.Label(new Rect(508, 480, 560, 24), "CURRENT LEAD", TextStyle(12, MutedInk, true));
        GUI.Label(new Rect(508, 510, 570, 50), objective, TextStyle(19, Ink));
        GUI.Label(new Rect(496, 601, 340, 22), "WHISPERS / INVESTIGATION ARCHIVE", TextStyle(10, MutedInk));
        Rect close = new Rect(935, 592, 170, 34);
        Fill(close, Ink);
        GUIStyle closeText = TextStyle(13, Paper, true);
        closeText.alignment = TextAnchor.MiddleCenter;
        if (GUI.Button(close, "CLOSE  [J / ESC]", closeText)) ToggleJournal();
    }
}
