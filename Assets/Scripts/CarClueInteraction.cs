using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Video;
using UnityEngine.InputSystem;
using UnityEngine.Audio;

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
    private VideoPlayer recordingPlayer;
    private AudioSource recordingAudioSource;
    private GameObject recordingAudioObject;
    private bool recordingVisible;
    private bool recordingWatched;
    private float recordingStarted;
    private string recordingError;

    private void PlayRecording()
    {
        if (recordingPlayer == null)
        {
            recordingPlayer = gameObject.AddComponent<VideoPlayer>();
            recordingPlayer.playOnAwake = false;
            recordingPlayer.isLooping = false;
            recordingPlayer.renderMode = VideoRenderMode.APIOnly;
            recordingPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            recordingAudioObject = new GameObject("Phone Recording Audio");
            recordingAudioObject.transform.SetParent(transform, false);
            recordingAudioSource = recordingAudioObject.AddComponent<AudioSource>();
            recordingAudioSource.playOnAwake = false;
            recordingAudioSource.loop = false;
            recordingAudioSource.spatialBlend = 0f;
            recordingAudioSource.volume = 1f;
            recordingAudioSource.outputAudioMixerGroup = sfxMixerGroup;
            recordingPlayer.controlledAudioTrackCount = 1;
            recordingPlayer.EnableAudioTrack(0, true);
            recordingPlayer.SetTargetAudioSource(0, recordingAudioSource);
            recordingPlayer.url = System.IO.Path.Combine(Application.streamingAssetsPath, "PhoneRecording.mp4");
            recordingPlayer.prepareCompleted += OnRecordingPrepared;
            recordingPlayer.loopPointReached += OnRecordingFinished;
            recordingPlayer.errorReceived += OnRecordingError;
        }
        recordingVisible = true;
        recordingError = null;
        recordingStarted = Time.realtimeSinceStartup;
        recordingPlayer.Stop();
        recordingPlayer.Prepare();
    }

    private void OnRecordingPrepared(VideoPlayer source)
    {
        if (recordingVisible) source.Play();
    }

    private void OnRecordingFinished(VideoPlayer source)
    {
        CloseRecording();
    }

    // The phone clue counts once the recording has played (or been skipped):
    // the journal keeps the lakeshore hint either way.
    private void MarkRecordingSeen()
    {
        if (recordingWatched) return;
        recordingWatched = true;
        RegisterEvidence("E1 - Phone", "A phone recovered from the abandoned car.");
        const string log1 = "11:31 PM. Her phone shows repeated visits to the lake. Always around 11:40 PM. No sign of who she was meeting.";
        evidence["E1 - Phone"] = log1 + "\n\nThe recording shows the lakeshore and a distinctive rock. Search that area for the next clue.";
        ShowLog(log1);
        if (!evidence.ContainsKey("E2 - Lakeshore note")) objective = "Follow the stone path to the lakeshore.";
    }

    private void OnRecordingError(VideoPlayer source, string error)
    {
        recordingError = "Recording could not play. Press S or Esc to return.";
        Debug.LogWarning("Phone recording: " + error, this);
    }

    private void CloseRecording()
    {
        recordingVisible = false;
        if (recordingPlayer != null) recordingPlayer.Stop();
        // Picked up from the car: the recording plays straight away, and the
        // phone goes to the detective's hand when it ends or is skipped.
        if (inspecting) FinishInspection();
    }

    private CursorLockMode oldCursorLock;
    private bool oldCursorVisible;
    private GameObject screenGlow;
    private Material screenMaterial;
    private Mesh screenMesh;

    private readonly System.Collections.Generic.Dictionary<string, string> evidence = new System.Collections.Generic.Dictionary<string, string>();
    private string objective = "Investigate the car.";
    private Vector2 journalScroll;
    [Header("Audio Mixer")]
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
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
    private string logText;
    private float logUntil;
    private void ShowLog(string text) { logText = text; logUntil = Time.time + 7f; }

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
        notification.outputAudioMixerGroup = sfxMixerGroup;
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
        // In a build, URP/Unlit may be stripped if no material in the scene uses it.
        // Sprites/Default is always included in builds, so fall back to it.
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogWarning("Phone screen: no unlit shader found; skipping the screen glow.", this);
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
        Color screenColor = new Color(0.45f, 0.72f, 0.85f, 1);
        if (screenMaterial.HasProperty("_BaseColor")) screenMaterial.SetColor("_BaseColor", screenColor);
        if (screenMaterial.HasProperty("_Color")) screenMaterial.SetColor("_Color", screenColor);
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
            Vector3 lossy = filter.transform.lossyScale;
            bool mirrored = lossy.x < 0f || lossy.y < 0f || lossy.z < 0f;
            if (movingPart && mirrored)
            {
                // BoxCollider does not support negative scale; a convex MeshCollider does.
                MeshCollider collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = true;
            }
            else if (movingPart)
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

    public bool InteractionBusy => collecting || inspecting || cameraMoving || cameraOwned || journalOpen || recordingVisible;
    public void CollectLakeNote(string text)
    {
        const string log2 = "11:58 PM. A handwritten note near the water. She was trying to stop. No one else seems to be here.";
        RegisterEvidence("E2 - Lakeshore note", log2 + "\n\n\"" + text + "\"");
        ShowLog(log2);
        objective = "Follow the trail to the cabin. Find the recording.";
    }

    private void Update()
    {
        if (LakeNoteInteraction.IsInspecting) return;
        Keyboard keyboard = Keyboard.current;
        if (recordingVisible)
        {
            if (keyboard != null && (keyboard.sKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) CloseRecording();
            if (recordingPlayer != null && !recordingPlayer.isPrepared && Time.realtimeSinceStartup - recordingStarted > 15f)
                recordingError = "Recording is unavailable. Press S or Esc to return.";
            return;
        }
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
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame) PlayRecording();
            else if (keyboard != null && (keyboard.sKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) FinishInspection();
            return;
        }
        if (collecting || player == null || door == null || door.hingePoint == null)
            return;
        Vector3 chest = player.transform.position + Vector3.up;
        float sideSign = Mathf.Sign(door.transform.InverseTransformPoint(door.hingePoint.position).x);
        Vector3 side = door.transform.right * sideSign;
        Vector3 offset = chest - door.hingePoint.position;
        nearDoor = offset.magnitude <= doorReach && Vector3.Dot(offset, side) > -0.15f;
        canTakePhone = doorView && nearDoor && !PhoneCollected && door.IsFullyOpen && phone != null;
        bool lookInside = door.IsOpen && !PhoneCollected;
        message = !nearDoor || doorView || door.IsMoving ? null :
            lookInside ? "E - Look inside" :
            door.IsOpen ? "E - Close door" : "E - Open door";
        if (!nearDoor || door.IsMoving || Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame) return;
        if (doorView)
        {
            if (canTakePhone) StartCoroutine(TakePhone());
            return;
        }
        else
        {
            if (lookInside) { StartCoroutine(ShowDoor()); return; }
            bool opening = !door.IsOpen;
            if (opening) StartCoroutine(StepOutOfDoorSwing());
            door.ToggleDoor();
            if (opening) StartCoroutine(ShowDoor());
            else if (cameraOwned) StartCoroutine(ReturnCamera());
        }
    }

    // The door swings out around its hinge. If the detective is standing where
    // it will swing, he takes a short step back first, so the door never passes
    // through him.
    private IEnumerator StepOutOfDoorSwing()
    {
        if (player == null || door == null || door.hingePoint == null) yield break;
        CharacterController body = player.GetComponent<CharacterController>();
        if (body == null) yield break;

        Vector3 hinge = door.hingePoint.position;
        float doorLength = 1.1f;
        if (door.outerDoor != null)
            foreach (Renderer r in door.outerDoor.GetComponentsInChildren<Renderer>())
            {
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, hinge.y, (i / 2) % 2 == 0 ? b.min.z : b.max.z);
                    doorLength = Mathf.Max(doorLength, Vector3.Distance(corner, hinge));
                }
            }
        float clear = doorLength + body.radius + 0.25f;

        Vector3 flat = player.transform.position - hinge; flat.y = 0f;
        float dist = flat.magnitude;
        if (dist >= clear) yield break;
        Vector3 away = dist > 0.05f ? flat / dist : -player.transform.forward;
        Vector3 step = away * (clear - dist);

        Vector3 moved = Vector3.zero;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            Vector3 target = step * Mathf.SmoothStep(0f, 1f, t / 0.3f);
            body.Move(target - moved);
            moved = target;
            yield return null;
        }
        body.Move(step - moved);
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
        message = null;
        PlayRecording();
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
        MarkRecordingSeen();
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

    public bool HasEvidence(string id) => evidence.ContainsKey(id);
    // Read by MusicManager: music goes quiet while the phone recording plays.
    public bool RecordingPlaying => recordingVisible;
    public bool HasAllEvidence => evidence.ContainsKey("E1 - Phone")
        && evidence.ContainsKey("E2 - Lakeshore note")
        && evidence.ContainsKey("E3 - Cassette");

    public void CollectCassetteEvidence(string transcript)
    {
        const string log3 = "12:20 AM. She wanted to come here. That's what I don't understand. I can hear something outside the cabin.";
        RegisterEvidence("E3 - Cassette", log3 + "\n\n" + transcript);
        ShowLog(log3);
        objective = HasAllEvidence ? "All three clues recovered. Stay alert." : "Find the remaining clues.";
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
        CloseRecording();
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
        if (recordingPlayer != null)
        {
            recordingPlayer.prepareCompleted -= OnRecordingPrepared;
            recordingPlayer.loopPointReached -= OnRecordingFinished;
            recordingPlayer.errorReceived -= OnRecordingError;
            Destroy(recordingPlayer);
        }
        if (screenGlow != null) Destroy(screenGlow);
        if (screenMaterial != null) Destroy(screenMaterial);
        if (screenMesh != null) Destroy(screenMesh);
        if (notificationClip != null) Destroy(notificationClip);
        if (notification != null) Destroy(notification.gameObject);
        if (recordingAudioObject != null) Destroy(recordingAudioObject);
    }

    private string selectedEvidence;
    private static readonly Color JournalInk = new Color(.16f, .20f, .19f);
    private static readonly Color JournalPaper = new Color(.88f, .85f, .76f);

    private void JournalFill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private GUIStyle JournalText(int size, Color color, bool bold = false)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.wordWrap = true;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.normal.textColor = color;
        style.padding = new RectOffset(0, 0, 0, 0);
        return style;
    }

    private void OnGUI()
    {
        // Hide the journal HUD while the intro video is playing.
        if (IntroSequence.IsPlaying) return;

        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        try
        {
            GUI.color = Color.white;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2,
                (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            if (recordingVisible)
            {
                JournalFill(new Rect(-4000, -4000, 9280, 8720), Color.black);
                if (recordingPlayer != null && recordingPlayer.texture != null && recordingError == null)
                    GUI.DrawTexture(new Rect(40, 24, 1200, 640), recordingPlayer.texture, ScaleMode.ScaleToFit);
                else GUI.Label(new Rect(320, 330, 700, 80), recordingError ?? "Loading recording...", JournalText(22, Color.white));
                HudStyle.Prompt(0f, "S", "Skip");
                return;
            }
            if (journalOpen)
            {
                DrawInvestigationJournal();
                return;
            }
            HudStyle.Objective("CASE JOURNAL  ·  " + evidence.Count + " / 3", objective);
            HudStyle.Hint("J   Journal          F   Flashlight          Esc   Menu");
            if (!string.IsNullOrEmpty(logText) && Time.time < logUntil)
                HudStyle.Log(logText, "Journal updated  ·  J");
            if (doorView && !collecting && !cameraMoving)
            {
                if (canTakePhone) HudStyle.Prompt(0f, "E", "Take phone", "S", "Back");
                else HudStyle.Prompt(0f, "S", "Back");
            }
            if (!string.IsNullOrEmpty(message))
                HudStyle.PromptFromText(message);
        }
        finally { GUI.matrix = previousMatrix; GUI.color = previousColor; }
    }

    private void DrawInvestigationJournal()
    {
        JournalFill(new Rect(-4000, -4000, 9280, 8720), new Color(.015f, .025f, .023f, .94f));
        GUI.Label(new Rect(76, 28, 800, 24), "WHISPERS IN THE PINES  /  INVESTIGATION", JournalText(14, new Color(.72f, .66f, .51f), true));
        JournalFill(new Rect(68, 78, 1152, 574), new Color(0, 0, 0, .5f));
        JournalFill(new Rect(60, 70, 1152, 574), new Color(.12f, .17f, .15f));
        JournalFill(new Rect(376, 82, 824, 550), JournalPaper);
        // Layered page edges, ruled paper and stitched spine give the journal a physical shape.
        JournalFill(new Rect(74, 82, 300, 550), new Color(.83f, .80f, .70f));
        for (int y = 188; y < 610; y += 29)
        {
            JournalFill(new Rect(92, y, 250, 1), new Color(.25f, .36f, .40f, .16f));
            JournalFill(new Rect(410, y, 750, 1), new Color(.25f, .36f, .40f, .13f));
        }
        for (int x = 0; x < 22; x++)
            JournalFill(new Rect(365 + x, 82, 1, 550), new Color(.20f, .16f, .10f, .28f * (1f - Mathf.Abs(x - 11) / 11f)));
        for (int y = 114; y < 610; y += 52)
        {
            JournalFill(new Rect(359, y, 30, 5), new Color(.20f, .19f, .16f));
            JournalFill(new Rect(360, y, 28, 2), new Color(.65f, .62f, .53f));
        }
        for (int y = 0; y < 4; y++)
            JournalFill(new Rect(78 + y * 2, 635 + y * 2, 1116 - y * 4, 1), new Color(.62f, .59f, .50f));
        GUI.Label(new Rect(1094, 604, 70, 20), "01 / 03", JournalText(12, JournalInk));
        GUI.Label(new Rect(86, 101, 270, 42), "CASE NOTES", JournalText(29, JournalInk, true));
        GUI.Label(new Rect(88, 151, 260, 35), evidence.Count + " OF 3 EVIDENCE ITEMS RECOVERED", JournalText(12, new Color(.36f, .38f, .32f), true));
        if (selectedEvidence == null || !evidence.ContainsKey(selectedEvidence))
            foreach (var item in new System.Collections.Generic.SortedDictionary<string, string>(evidence)) { selectedEvidence = item.Key; break; }
        int index = 0;
        foreach (var item in new System.Collections.Generic.SortedDictionary<string, string>(evidence))
        {
            Rect row = new Rect(82, 204 + index * 75, 276, 62);
            bool selected = selectedEvidence == item.Key;
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { selectedEvidence = item.Key; journalScroll = Vector2.zero; }
            if (selected) JournalFill(row, new Color(.68f, .65f, .52f, .65f));
            JournalFill(new Rect(82, row.y, selected ? 3 : 1, 62), new Color(.72f, .59f, .35f));
            GUI.Label(new Rect(96, row.y + 8, 240, 16), "EVIDENCE  /  " + (index + 1).ToString("00"), JournalText(11, new Color(.40f, .32f, .20f), true));
            GUI.Label(new Rect(96, row.y + 27, 240, 32), item.Key, JournalText(17, JournalInk, true));
            index++;
            if (index >= 3) break;
        }
        for (int i = index; i < 3; i++)
        {
            GUI.Label(new Rect(96, 215 + i * 75, 230, 20), "—  UNDISCOVERED", JournalText(13, new Color(.44f, .43f, .38f)));
            JournalFill(new Rect(96, 258 + i * 75, 236, 1), new Color(.25f, .31f, .27f));
        }
        GUI.Label(new Rect(418, 106, 700, 20), "FIELD JOURNAL     /     EVIDENCE RECORD", JournalText(12, JournalInk, true));
        JournalFill(new Rect(418, 140, 736, 1), new Color(.55f, .55f, .48f));
        string title = selectedEvidence ?? "The investigation begins";
        GUI.Label(new Rect(418, 164, 730, 80), title, JournalText(32, JournalInk, true));
        GUI.Label(new Rect(418, 248, 700, 20), selectedEvidence == null ? "NO EVIDENCE RECOVERED" : "RECOVERED  •  INVESTIGATOR'S NOTES", JournalText(12, new Color(.38f, .40f, .34f), true));
        string detail = selectedEvidence == null
            ? "Every detail matters. Explore the scene and inspect objects to add evidence to this journal."
            : evidence[selectedEvidence];
        GUIStyle body = JournalText(21, JournalInk);
        float textHeight = Mathf.Max(140, body.CalcHeight(new GUIContent(detail), 690));
        journalScroll = GUI.BeginScrollView(new Rect(418, 286, 736, 174), journalScroll, new Rect(0, 0, 690, textHeight));
        GUI.Label(new Rect(0, 0, 690, textHeight), detail, body);
        GUI.EndScrollView();
        JournalFill(new Rect(418, 492, 736, 100), new Color(.80f, .78f, .68f));
        JournalFill(new Rect(418, 492, 3, 100), new Color(.37f, .43f, .33f));
        GUI.Label(new Rect(436, 505, 680, 20), "CURRENT LEAD", JournalText(12, JournalInk, true));
        GUI.Label(new Rect(436, 535, 680, 50), objective, JournalText(22, JournalInk, true));
        if (selectedEvidence == "E1 - Phone" && GUI.Button(new Rect(790, 450, 350, 32), "PLAY PHONE RECORDING")) PlayRecording();
        GUI.Label(new Rect(80, 670, 850, 22), "Select an evidence entry to review your findings.", JournalText(14, new Color(.65f, .70f, .65f)));
        if (GUI.Button(new Rect(1010, 663, 190, 34), "CLOSE  [ J / Esc ]")) ToggleJournal();
    }
}