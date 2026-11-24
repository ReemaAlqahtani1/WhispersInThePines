using UnityEngine;

public class CarDoor : MonoBehaviour
{
    [Header("Door parts")]
    public Transform outerDoor;
    public Transform interiorPanel;
    public Transform windowGlass;

    [Header("Hinge marker - place at the front edge of the door")]
    public Transform hingePoint;

    [Header("Left mirror parts - housing and glass")]
    public Transform[] mirrorParts;

    [Header("Opening settings")]
    public float openAngle = 65f;
    public float speed = 100f;

    public bool IsOpen => isOpen;
    public bool IsMoving => hinge != null && Mathf.Abs(currentAngle - (isOpen ? openAngle : 0f)) > 0.5f;
    public bool IsFullyOpen => hinge != null && isOpen && !IsMoving;

    [Header("Door audio")]
    public AudioClip openDoorSound;
    public AudioClip closeDoorSound;
    [Range(0f, 1f)] public float doorVolume = 0.8f;
    private AudioSource doorAudio;

    private Transform hinge;
    private bool isOpen;
    private float currentAngle;

    private void Start()
    {
        if (outerDoor == null || hingePoint == null)
        {
            Debug.LogError(
                "CarDoor: Assign Outer Door and Hinge Point.",
                this
            );

            enabled = false;
            return;
        }

        // Create the rotation point at the marker's position.
        hinge = new GameObject("RuntimeDoorHinge").transform;
        hinge.SetParent(transform, false);
        hinge.position = hingePoint.position;
        hinge.localRotation = Quaternion.identity;
        doorAudio = hinge.gameObject.AddComponent<AudioSource>();
        doorAudio.playOnAwake = false;
        doorAudio.loop = false;
        doorAudio.spatialBlend = 1f;
        doorAudio.rolloffMode = AudioRolloffMode.Logarithmic;
        doorAudio.minDistance = 1.5f;
        doorAudio.maxDistance = 15f;
        doorAudio.dopplerLevel = 0f;

        // Keep each part in its original position when parenting.
        AttachPart(outerDoor);
        AttachPart(interiorPanel);
        AttachPart(windowGlass);

        if (mirrorParts != null)
        {
            foreach (Transform part in mirrorParts)
            {
                AttachPart(part);
            }
        }
    }

    private void AttachPart(Transform part)
    {
        if (part == null)
            return;

        // Prevent accidentally parenting the whole car to its hinge.
        if (part == transform || hinge.IsChildOf(part))
        {
            Debug.LogWarning(
                "CarDoor: Assign individual door parts, not the car root.",
                this
            );

            return;
        }

        part.SetParent(hinge, true);
    }

    private void Update()
    {
        if (hinge == null)
            return;

        float targetAngle = isOpen ? openAngle : 0f;

        currentAngle = Mathf.MoveTowards(
            currentAngle,
            targetAngle,
            Mathf.Max(0f, speed) * Time.deltaTime
        );

        // Rotate around the car's local vertical axis.
        hinge.localRotation =
            Quaternion.AngleAxis(currentAngle, Vector3.up);
    }

    public void ToggleDoor()
    {
        if (hinge == null || IsMoving)
            return;

        isOpen = !isOpen;
        AudioClip clip = isOpen ? openDoorSound : closeDoorSound;
        if (doorAudio != null && clip != null)
        {
            doorAudio.Stop();
            doorAudio.PlayOneShot(clip, doorVolume);
        }
    }

    [ContextMenu("Toggle Door")]
    private void TestDoor()
    {
        if (Application.isPlaying)
            ToggleDoor();
    }

    private void OnDrawGizmosSelected()
    {
        if (hingePoint == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(hingePoint.position, 0.05f);

        Gizmos.DrawLine(
            hingePoint.position - transform.up * 0.4f,
            hingePoint.position + transform.up * 0.4f
        );
    }
}