using UnityEngine;

// Part of #14: cabin lights flicker more as the player gets closer to the cassette.
// Put it on any light (window glow, lamp inside). Works on several lights at once.
public class CabinLightFlicker : MonoBehaviour
{
    [SerializeField] private Light[] lights;          // leave empty to use the Light on this object
    [SerializeField] private Transform player;
    [SerializeField] private Transform cassette;

    [Header("Distance")]
    [SerializeField] private float startDistance = 25f; // flicker starts here
    [SerializeField] private float maxDistance = 3f;    // strongest flicker here

    [Header("Flicker")]
    [SerializeField, Range(0f, 1f)] private float maxDropChance = 0.25f; // chance per frame of a dip at full strength
    [SerializeField, Range(0f, 1f)] private float minBrightness = 0.05f; // how dark a dip gets

    private float[] baseIntensity;
    private bool stopped;

    private void Awake()
    {
        if (lights == null || lights.Length == 0)
            lights = GetComponents<Light>();

        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            baseIntensity[i] = lights[i].intensity;
    }

    private void Update()
    {
        if (stopped || player == null || cassette == null) return;

        float d = Vector3.Distance(player.position, cassette.position);
        float strength = Mathf.InverseLerp(startDistance, maxDistance, d); // 0 far, 1 close

        bool dip = Random.value < strength * maxDropChance;
        float wobble = 1f - strength * 0.15f * Mathf.PerlinNoise(Time.time * 8f, 0f);

        for (int i = 0; i < lights.Length; i++)
        {
            float target = dip ? baseIntensity[i] * Random.Range(minBrightness, 0.4f)
                               : baseIntensity[i] * wobble;
            lights[i].intensity = target;
        }
    }

    // Call this when the cassette finishes, if the flicker should stop (e.g. before the vision).
    public void StopFlicker()
    {
        stopped = true;
        for (int i = 0; i < lights.Length; i++)
            lights[i].intensity = baseIntensity[i];
    }
}
