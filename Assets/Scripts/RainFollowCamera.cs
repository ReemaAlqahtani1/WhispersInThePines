using UnityEngine;

public class RainFollowCamera : MonoBehaviour
{
    public Transform targetCamera;
    public float height = 8f;

    void LateUpdate()
    {
        if (targetCamera == null) return;

        transform.position = targetCamera.position + Vector3.up * height;
        transform.rotation = Quaternion.identity;
    }
}