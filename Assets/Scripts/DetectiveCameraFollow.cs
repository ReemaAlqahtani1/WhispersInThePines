using UnityEngine;

public class DetectiveCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Header("Camera Position")]
    [SerializeField] private float distance = 4f;
    [SerializeField] private float height = 2.2f;
    [SerializeField] private float lookHeight = 1.4f;

    [Header("Smoothing")]
    [SerializeField] private float followSmoothTime = 0.2f;
    [SerializeField] private float turnSmoothTime = 0.35f;

    [Header("Collision")]
    [Tooltip("Layers the camera should not pass through (rocks, terrain, buildings).")]
    [SerializeField] private LayerMask collisionLayers = ~0;
    [Tooltip("Thickness of the camera when checking for walls.")]
    [SerializeField] private float collisionRadius = 0.25f;
    [Tooltip("Extra gap kept between the camera and the wall it hit.")]
    [SerializeField] private float collisionPadding = 0.2f;
    [Tooltip("Closest the camera may get to the Detective.")]
    [SerializeField] private float minDistance = 0.8f;

    private Vector3 followVelocity;
    private float angleVelocity;
    private float followAngle;

    // Smoothed camera position before collision is applied.
    // Kept separate so the collision push-in does not disturb the smoothing.
    private Vector3 smoothedPosition;

    private void Start()
    {
        if (target != null)
            followAngle = target.eulerAngles.y;

        smoothedPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        followAngle = Mathf.SmoothDampAngle(
            followAngle,
            target.eulerAngles.y,
            ref angleVelocity,
            turnSmoothTime
        );

        Vector3 behind =
            Quaternion.Euler(0f, followAngle, 0f)
            * Vector3.back;

        Vector3 desiredPosition =
            target.position
            + behind * distance
            + Vector3.up * height;

        smoothedPosition = Vector3.SmoothDamp(
            smoothedPosition,
            desiredPosition,
            ref followVelocity,
            followSmoothTime
        );

        Vector3 lookPoint =
            target.position + Vector3.up * lookHeight;

        // Pull the camera in front of any rock / cliff / wall
        // that sits between the Detective and the camera.
        transform.position = ResolveCollision(lookPoint, smoothedPosition);

        Vector3 lookDirection = lookPoint - transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
            transform.rotation =
                Quaternion.LookRotation(lookDirection);
    }

    private Vector3 ResolveCollision(Vector3 pivot, Vector3 wantedPosition)
    {
        Vector3 toCamera = wantedPosition - pivot;
        float wantedDistance = toCamera.magnitude;

        if (wantedDistance < 0.001f)
            return wantedPosition;

        Vector3 direction = toCamera / wantedDistance;

        RaycastHit[] hits = Physics.SphereCastAll(
            pivot,
            collisionRadius,
            direction,
            wantedDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore
        );

        float closest = wantedDistance;

        foreach (RaycastHit hit in hits)
        {
            // Ignore the Detective's own colliders (CharacterController, flashlight, etc.).
            if (hit.transform.IsChildOf(target.root))
                continue;

            // Ignore colliders the cast started inside of.
            if (hit.distance <= 0f)
                continue;

            if (hit.distance < closest)
                closest = hit.distance;
        }

        if (closest >= wantedDistance)
            return wantedPosition;

        float safeDistance = Mathf.Max(closest - collisionPadding, minDistance);
        return pivot + direction * safeDistance;
    }
}