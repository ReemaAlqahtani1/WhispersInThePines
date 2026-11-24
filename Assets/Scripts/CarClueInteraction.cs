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
    private AudioSource notification;
    private AudioClip notificationClip;
    private bool notified;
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
        notification.volume = 0.25f;
        // A short original two-tone notification, requiring no external audio asset.
        const int sampleRate = 22050;
        float[] samples = new float[sampleRate / 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = i / (float)sampleRate;
            float beat = time < 0.25f ? time : time - 0.25f;
            float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(beat / 0.2f));
            samples[i] = beat < 0.2f ? Mathf.Sin(2f * Mathf.PI * (time < 0.25f ? 740f : 980f) * time) * envelope * 0.35f : 0f;
        }
        notificationClip = AudioClip.Create("Phone notification", samples.Length, 1, sampleRate, false);
        notificationClip.SetData(samples, 0);
        notification.clip = notificationClip;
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
        if (!notified && !PhoneCollected && Vector3.Distance(chest, phone.position) < 4f)
        {
            notified = true;
            notification.Play();
        }
        canTakePhone = nearDoor && !PhoneCollected && door.IsFullyOpen &&
            phone != null && Vector3.Distance(chest, phone.position) <= phoneReach;
        message = !nearDoor ? null : canTakePhone ? "E - Inspect phone" :
            door.IsMoving ? "Opening / closing door..." :
            door.IsOpen ? "E - Close door" : "E - Open door";
        if (!nearDoor || door.IsMoving || Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame) return;
        if (canTakePhone) StartCoroutine(TakePhone());
        else door.ToggleDoor();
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
        restoreMovement = player.enabled;
        movementLocked = true;
        player.enabled = false;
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
        RestoreMovement();
        collecting = false;
        message = null;
        onPhoneCollected.Invoke();
    }

    private void RestoreMovement()
    {
        if (movementLocked && player != null) player.enabled = restoreMovement;
        movementLocked = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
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
        if (notificationClip != null) Destroy(notificationClip);
        if (notification != null) Destroy(notification.gameObject);
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(message)) return;
        GUIStyle style = new GUIStyle(GUI.skin.box)
        { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(Screen.width / 2f - 180f, Screen.height - 100f, 360f, 45f), message, style);
    }
}
