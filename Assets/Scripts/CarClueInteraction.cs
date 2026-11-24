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
        if (doorView && !collecting && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            StartCoroutine(ReturnCamera());
            return;
        }
        if (inspecting)
        {
            if (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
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
        message = !nearDoor ? null : canTakePhone ? null :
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
        message = "E / Esc - Keep phone and close";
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

    private void OnGUI()
    {
        GUIStyle label = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        GUI.Box(new Rect(18, 18, 310, 95), "");
        GUI.Label(new Rect(32, 28, 285, 28), "J  |  EVIDENCE  " + evidence.Count + " / 4", label);
        GUI.Label(new Rect(32, 58, 285, 50), objective, label);
        if (journalOpen)
        {
            float width = Mathf.Min(600, Screen.width - 40);
            float height = Mathf.Min(520, Screen.height - 60);
            Rect panel = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
            GUI.Box(panel, "");
            GUILayout.BeginArea(new Rect(panel.x + 24, panel.y + 20, width - 48, height - 40));
            GUILayout.Label("INVESTIGATION JOURNAL", label);
            GUILayout.Space(16);
            journalScroll = GUILayout.BeginScrollView(journalScroll);
            if (evidence.Count == 0) GUILayout.Label("No evidence collected yet.", label);
            foreach (var entry in evidence)
            {
                GUILayout.Label(entry.Key, label);
                GUILayout.Label(entry.Value, label);
                GUILayout.Space(22);
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("Close  [J / Esc]", GUILayout.Height(36))) ToggleJournal();
            GUILayout.EndArea();
            return;
        }
        if (doorView && !collecting) GUI.Label(new Rect(Screen.width / 2 - 100, Screen.height - 145, 260, 30), "Esc - Return to player", label);
        if (string.IsNullOrEmpty(message)) return;
        GUIStyle style = new GUIStyle(GUI.skin.box)
        { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(Screen.width / 2f - 180f, Screen.height - 100f, 360f, 45f), message, style);
    }
}
