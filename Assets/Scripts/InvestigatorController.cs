
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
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

    private CharacterController controller;
    private Animator animator;

    private float verticalVelocity;
    private float currentTurn;
    private float turnVelocity;
    private float noiseTimer;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
            animator.applyRootMotion = false;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        float turnInput = 0f;
        float moveInput = 0f;
        bool running = false;

        if (keyboard != null)
        {
            bool forward = keyboard.wKey.isPressed;
            bool backward = keyboard.sKey.isPressed;

            if (keyboard.aKey.isPressed) turnInput -= 1f;
            if (keyboard.dKey.isPressed) turnInput += 1f;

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
                keyboard.leftShiftKey.isPressed &&
                moveInput > 0f;
        }

        bool moving = Mathf.Abs(moveInput) > 0.01f;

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
}
