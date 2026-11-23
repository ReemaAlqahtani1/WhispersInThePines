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
        else door.ToggleDoor();
    }

    private IEnumerator TakePhone()
    {
        collecting = true;
        message = "Taking phone...";
        bool wasEnabled = player.enabled;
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
            phone.position = Vector3.Lerp(start, hand.TransformPoint(heldPosition), t);
            phone.rotation = Quaternion.Slerp(rotation, hand.rotation * Quaternion.Euler(heldRotation), t);
            yield return null;
        }
        phone.SetParent(hand, true);
        phone.localPosition = heldPosition;
        phone.localRotation = Quaternion.Euler(heldRotation);
        PhoneCollected = true;
        player.enabled = wasEnabled;
        collecting = false;
        onPhoneCollected.Invoke();
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(message)) return;
        GUIStyle style = new GUIStyle(GUI.skin.box)
        { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        GUI.Box(new Rect(Screen.width / 2f - 180f, Screen.height - 100f, 360f, 45f), message, style);
    }
}
