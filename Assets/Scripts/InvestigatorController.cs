
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Audio;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(AudioSource))]
public class InvestigatorController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float backwardSpeed = 1.5f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Turning")]
    [SerializeField] private float turnSpeed = 75f;
    [SerializeField] private float turnSmoothTime = 0.15f;

    [Header("Animation")]
    [SerializeField] private float animationDamping = 0.15f;

    [Header("Noise Detection")]
    [SerializeField] private EnemyAI enemy;
    [SerializeField] private float walkingNoiseRange = 5f;
    [SerializeField] private float runningNoiseRange = 12f;
    [SerializeField] private float noiseInterval = 1.2f;

    [Header("Footstep Audio")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    [SerializeField] private float walkStepInterval = 0.55f;
    [SerializeField] private float runStepInterval = 0.35f;
    [Range(0f, 1f)]
    [SerializeField] private float footstepVolume = 1f;

    [Header("Asphalt")]
    [SerializeField] private AudioClip[] asphaltWalk;
    [SerializeField] private AudioClip[] asphaltRun;

    [Header("Gravel / Mud")]
    [SerializeField] private AudioClip[] gravelWalk;
    [SerializeField] private AudioClip[] gravelRun;

    [Header("Grass")]
    [SerializeField] private AudioClip[] grassWalk;
    [SerializeField] private AudioClip[] grassRun;

    [Header("Wood")]
    [SerializeField] private AudioClip[] woodWalk;
    [SerializeField] private AudioClip[] woodRun;

    [Header("Water")]
    [SerializeField] private AudioClip[] waterWalk;
    [SerializeField] private AudioClip[] waterRun;

    [Header("Surface Detection")]
    [SerializeField] private float groundCheckDistance = 1.5f;
    [SerializeField] private LayerMask groundLayers = ~0;

    private CharacterController controller;
    private Animator animator;

    private float verticalVelocity;
    private float currentTurn;
    private float turnVelocity;
    private float noiseTimer;
    private float footstepTimer;

    private AudioClip lastClip;

    private enum SurfaceType
    {
        Asphalt,
        Gravel,
        Grass,
        Wood,
        Water
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
            animator.applyRootMotion = false;

        if (footstepSource == null)
            footstepSource = GetComponent<AudioSource>();

        footstepSource.playOnAwake = false;
        footstepSource.loop = false;

        // Route footsteps through the SFX mixer group
        if (sfxMixerGroup != null)
        {
            footstepSource.outputAudioMixerGroup = sfxMixerGroup;
        }
    }

    private void Update()
    {
        // Paused (Time.timeScale = 0): do nothing. Updating the animator with a
        // zero delta time breaks its blend values and the detective snaps into
        // his default pose (arms raised).
        if (Time.timeScale <= 0f || Time.deltaTime <= 0f)
            return;

        Keyboard keyboard = Keyboard.current;

        float turnInput = 0f;
        float moveInput = 0f;
        bool running = false;

        if (keyboard != null)
        {
            // WASD or the arrow keys.
            bool forward = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            bool backward = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) turnInput -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) turnInput += 1f;

            if (forward || backward)
            {
                moveInput =
                    (forward ? 1f : 0f) -
                    (backward ? 1f : 0f);
            }
            else if (turnInput != 0f)
            {
                moveInput = 1f;
            }

            running =
                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) &&
                moveInput > 0f;
        }

        bool moving = Mathf.Abs(moveInput) > 0.01f;

        // Turning
        if (moving)
        {
            currentTurn = Mathf.SmoothDamp(
                currentTurn,
                turnInput,
                ref turnVelocity,
                Mathf.Max(0.01f, turnSmoothTime)
            );

            transform.Rotate(
                0f,
                currentTurn * turnSpeed * Time.deltaTime,
                0f,
                Space.World
            );
        }
        else
        {
            currentTurn = 0f;
            turnVelocity = 0f;
        }

        // Movement
        float speed = moveInput < 0f
            ? backwardSpeed
            : (running ? runSpeed : walkSpeed);

        Vector3 velocity =
            transform.forward * moveInput * speed;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // Footsteps: forward and backward
        HandleFootsteps(moving, running);

        // Noise Detection
        if (moving && moveInput > 0f && enemy != null)
        {
            noiseTimer += Time.deltaTime;

            if (noiseTimer >= noiseInterval)
            {
                float hearingRange = running
                    ? runningNoiseRange
                    : walkingNoiseRange;

                enemy.NotifyNoise(
                    transform.position,
                    hearingRange
                );

                noiseTimer = 0f;
            }
        }
        else
        {
            noiseTimer = 0f;
        }

        // Animation
        if (animator != null)
        {
            float animationSpeed =
                moving ? (running ? 6f : 3f) : 0f;

            animator.SetFloat(
                "Speed",
                animationSpeed,
                animationDamping,
                Time.deltaTime
            );
        }
    }

    private void HandleFootsteps(bool moving, bool running)
    {
        if (!moving || !controller.isGrounded ||
            footstepSource == null)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;

        float interval = running
            ? runStepInterval
            : walkStepInterval;

        if (footstepTimer >= interval)
        {
            PlayFootstep(running);
            footstepTimer = 0f;
        }
    }

    private void PlayFootstep(bool running)
    {
        SurfaceType surface = DetectSurface();
        AudioClip[] clips = GetFootstepClips(surface, running);

        if (clips == null || clips.Length == 0)
            return;

        AudioClip clip = GetRandomClip(clips);

        if (clip != null)
        {
            footstepSource.PlayOneShot(
                clip,
                footstepVolume
            );
        }
    }

    private AudioClip GetRandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return null;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        if (clips.Length > 1 && clip == lastClip)
        {
            for (int i = 0; i < 5 && clip == lastClip; i++)
                clip = clips[Random.Range(0, clips.Length)];
        }

        lastClip = clip;
        return clip;
    }

    private AudioClip[] GetFootstepClips(
        SurfaceType surface,
        bool running)
    {
        switch (surface)
        {
            case SurfaceType.Asphalt:
                return running ? asphaltRun : asphaltWalk;

            case SurfaceType.Gravel:
                return running ? gravelRun : gravelWalk;

            case SurfaceType.Grass:
                return running ? grassRun : grassWalk;

            case SurfaceType.Wood:
                return running ? woodRun : woodWalk;

            case SurfaceType.Water:
                return running ? waterRun : waterWalk;

            default:
                return running ? gravelRun : gravelWalk;
        }
    }

    private SurfaceType DetectSurface()
    {
        Vector3 origin =
            transform.position + Vector3.up * 0.1f;

        float rayDistance =
            controller.height * 0.5f + groundCheckDistance;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            rayDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        if (hits.Length == 0)
            return SurfaceType.Gravel;

        RaycastHit nearestHit = default;
        bool foundHit = false;

        // Give the wood floor detector priority
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == controller ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            if (HasSurfaceTag(hit.collider.transform, "Wood"))
                return SurfaceType.Wood;
        }

        // Find the nearest valid surface
        float nearestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == controller ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestHit = hit;
                foundHit = true;
            }
        }

        if (!foundHit)
            return SurfaceType.Gravel;

        Transform current = nearestHit.collider.transform;

        if (HasSurfaceTag(current, "Asphalt"))
            return SurfaceType.Asphalt;

        if (HasSurfaceTag(current, "Mud"))
            return SurfaceType.Gravel;

        if (HasSurfaceTag(current, "Water"))
            return SurfaceType.Water;

        if (HasSurfaceTag(current, "Wood"))
            return SurfaceType.Wood;

        if (nearestHit.collider is TerrainCollider terrainCollider)
        {
            return DetectTerrainSurface(
                terrainCollider,
                nearestHit.point
            );
        }

        return SurfaceType.Gravel;
    }

    private bool HasSurfaceTag(Transform target, string tagName)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag(tagName))
                return true;

            current = current.parent;
        }

        return false;
    }

    private SurfaceType DetectTerrainSurface(
        TerrainCollider terrainCollider,
        Vector3 worldPosition)
    {
        TerrainData data = terrainCollider.terrainData;

        if (data == null || data.terrainLayers.Length == 0)
            return SurfaceType.Grass;

        Vector3 localPosition =
            worldPosition - terrainCollider.transform.position;

        Vector3 normalized = new Vector3(
            localPosition.x / data.size.x,
            0f,
            localPosition.z / data.size.z
        );

        int x = Mathf.Clamp(
            Mathf.RoundToInt(normalized.x * (data.alphamapWidth - 1)),
            0,
            data.alphamapWidth - 1
        );

        int y = Mathf.Clamp(
            Mathf.RoundToInt(normalized.z * (data.alphamapHeight - 1)),
            0,
            data.alphamapHeight - 1
        );

        float[,,] maps = data.GetAlphamaps(x, y, 1, 1);

        int strongestLayer = 0;
        float strongestWeight = 0f;

        for (int i = 0; i < data.terrainLayers.Length; i++)
        {
            if (maps[0, 0, i] > strongestWeight)
            {
                strongestWeight = maps[0, 0, i];
                strongestLayer = i;
            }
        }

        string layerName =
            data.terrainLayers[strongestLayer].name.ToLower();

        // Check soil and pebbles before grass
        if (layerName.Contains("soil") ||
            layerName.Contains("pebble"))
            return SurfaceType.Gravel;

        if (layerName.Contains("grass") ||
            layerName.Contains("heather"))
            return SurfaceType.Grass;

        return SurfaceType.Grass;
    }
}
