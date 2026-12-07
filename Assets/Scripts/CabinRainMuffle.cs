using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CabinRainMuffle : MonoBehaviour
{
    public Transform detective;
    public AudioLowPassFilter rainFilter;

    public float outsideFrequency = 22000f;
    public float insideFrequency = 1200f;

    private BoxCollider zone;

    void Awake()
    {
        zone = GetComponent<BoxCollider>();
    }

    void Update()
    {
        if (detective == null || rainFilter == null) return;

        // نفحص نقطة فوق قدمي المحقق لتجنب حدود الأرض.
        Vector3 point = zone.transform.InverseTransformPoint(
            detective.position + Vector3.up
        ) - zone.center;

        Vector3 half = zone.size * 0.5f;

        bool inside =
            Mathf.Abs(point.x) <= half.x &&
            Mathf.Abs(point.y) <= half.y &&
            Mathf.Abs(point.z) <= half.z;

        float target = inside ? insideFrequency : outsideFrequency;

        rainFilter.cutoffFrequency = Mathf.MoveTowards(
            rainFilter.cutoffFrequency,
            target,
            30000f * Time.deltaTime
        );
    }

    void OnDisable()
    {
        if (rainFilter != null)
            rainFilter.cutoffFrequency = outsideFrequency;
    }
}