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

    private Vector3 followVelocity;
    private float angleVelocity;
    private float followAngle;

    private void Start()
    {
        if (target != null)
            followAngle = target.eulerAngles.y;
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

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref followVelocity,
            followSmoothTime
        );

        Vector3 lookPoint =
            target.position + Vector3.up * lookHeight;

        Vector3 lookDirection = lookPoint - transform.position;

        if (lookDirection.sqrMagnitude > 0.001f)
            transform.rotation =
                Quaternion.LookRotation(lookDirection);
    }
}