
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Search,
        Attack,
        Caught
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Animator animator;
    [SerializeField] private Light playerFlashlight;
    [SerializeField] private Transform eyePoint;
    [SerializeField] private Transform[] patrolPoints;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 15f;
    [SerializeField] private float flashlightOffRange = 8f;
    [SerializeField] private float minimumDetectionRange = 3f;
    [SerializeField] private float viewAngle = 110f;
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float searchSpeed = 2f;
    [SerializeField] private float patrolWaitTime = 2f;

    [Header("Search")]
    [SerializeField] private float searchDuration = 8f;
    [SerializeField] private float searchRadius = 5f;
    [SerializeField] private float searchMoveInterval = 2f;

    [Header("Attack")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDuration = 1f;
    [SerializeField] private string attackTrigger = "Attack";

    [Header("Gameplay")]
    [SerializeField] private bool gameplayActive = false;
    [SerializeField] private UnityEvent onPlayerCaught;

    private NavMeshAgent agent;
    private Renderer[] enemyRenderers;

    private EnemyState currentState = EnemyState.Patrol;

    private int patrolIndex;
    private float waitTimer;
    private float searchTimer;
    private float searchMoveTimer;
    private float attackTimer;

    private Vector3 lastKnownPlayerPosition;
    private Vector3 noisePosition;

    private bool hasNoise;
    private bool hasCaughtPlayer;
    private bool hasStarted;

    private bool hasChasedPlayer;
    public bool HasEscaped { get; private set; }
    public bool IsCaught => hasCaughtPlayer;
    public EnemyState CurrentState => currentState;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (eyePoint == null)
            eyePoint = transform;

        enemyRenderers = GetComponentsInChildren<Renderer>(true);

        if (agent != null)
            agent.speed = patrolSpeed;
    }

    private void Start()
    {
        gameplayActive = false;

        if (agent != null)
            agent.isStopped = true;

        SetEnemyVisible(false);
    }

    private void Update()
    {
        if (!gameplayActive || hasCaughtPlayer)
            return;

        if (agent == null || !agent.isOnNavMesh)
            return;

        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;

            case EnemyState.Chase:
                UpdateChase();
                break;

            case EnemyState.Search:
                UpdateSearch();
                break;

            case EnemyState.Attack:
                UpdateAttack();
                break;
        }
    }

    // ---------------- ENEMY ACTIVATION ----------------

    public void ActivateFromCassette()
    {
        if (hasStarted)
            return;

        if (patrolPoints == null || patrolPoints.Length == 0 ||
            patrolPoints[0] == null)
        {
            Debug.LogError("Patrol Point 1 is not assigned!");
            return;
        }

        if (agent == null || !agent.isOnNavMesh)
        {
            Debug.LogError("Enemy is not on NavMesh!");
            return;
        }

        Transform firstPoint = patrolPoints[0];

        if (!NavMesh.SamplePosition(
            firstPoint.position,
            out NavMeshHit hit,
            2f,
            NavMesh.AllAreas))
        {
            Debug.LogError("Patrol Point 1 is not on NavMesh!");
            return;
        }

        agent.isStopped = true;
        agent.Warp(hit.position);

        transform.rotation = firstPoint.rotation;

        hasStarted = true;
        gameplayActive = true;

        SetEnemyVisible(true);

        ResetEnemy();

        Debug.Log("Enemy appeared at Patrol Point 1!");
    }

    private void SetEnemyVisible(bool visible)
    {
        if (enemyRenderers == null)
            return;

        foreach (Renderer enemyRenderer in enemyRenderers)
        {
            if (enemyRenderer != null)
                enemyRenderer.enabled = visible;
        }
    }

    // ---------------- PATROL ----------------

    private void UpdatePatrol()
    {
        agent.speed = patrolSpeed;

        if (CanSeePlayer())
        {
            StartChase();
            return;
        }

        if (hasNoise)
        {
            InvestigateNoise();
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            waitTimer += Time.deltaTime;

            if (waitTimer >= patrolWaitTime)
            {
                waitTimer = 0f;
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                MoveToPatrolPoint();
            }
        }
    }

    private void MoveToPatrolPoint()
    {
        if (patrolPoints == null ||
            patrolPoints.Length == 0 ||
            patrolPoints[patrolIndex] == null)
            return;

        Transform point = patrolPoints[patrolIndex];

        agent.isStopped = false;
        agent.SetDestination(point.position);
    }

    // ---------------- DETECTION ----------------

    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector3 targetPosition = player.position + Vector3.up;
        Vector3 direction = targetPosition - eyePoint.position;

        float distance = direction.magnitude;

        bool flashlightOn =
            playerFlashlight != null && playerFlashlight.enabled;

        float currentRange = flashlightOn
            ? detectionRange
            : flashlightOffRange;

        if (distance > currentRange &&
            distance > minimumDetectionRange)
            return false;

        float angle = Vector3.Angle(
            transform.forward,
            direction
        );

        if (distance > minimumDetectionRange &&
            angle > viewAngle / 2f)
            return false;

        return HasLineOfSight(targetPosition);
    }

    private bool HasLineOfSight(Vector3 targetPosition)
    {
        Vector3 origin = eyePoint.position;
        Vector3 direction = targetPosition - origin;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction.normalized,
            direction.magnitude,
            obstacleMask,
            QueryTriggerInteraction.Ignore
        );

        System.Array.Sort(hits, (a, b) =>
            a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;

            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
                continue;

            if (player != null &&
                (hitTransform == player ||
                 hitTransform.IsChildOf(player)))
                return true;

            return false;
        }

        return true;
    }

    // ---------------- CHASE ----------------

    private void StartChase()
    {
        hasChasedPlayer = true;
        HasEscaped = false;
        currentState = EnemyState.Chase;

        lastKnownPlayerPosition = player.position;

        agent.isStopped = false;
        agent.speed = chaseSpeed;
    }

    private void UpdateChase()
    {
        agent.speed = chaseSpeed;

        if (player == null)
        {
            StartSearch();
            return;
        }

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = player.position;

            float distance = Vector3.Distance(
                transform.position,
                player.position
            );

            if (distance <= attackRange)
            {
                StartAttack();
                return;
            }

            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            StartSearch();
        }
    }

    // ---------------- SEARCH ----------------

    private void StartSearch()
    {
        currentState = EnemyState.Search;

        searchTimer = 0f;
        searchMoveTimer = 0f;

        agent.speed = searchSpeed;
        agent.isStopped = false;

        agent.SetDestination(lastKnownPlayerPosition);
    }

    private void UpdateSearch()
    {
        if (CanSeePlayer())
        {
            StartChase();
            return;
        }

        agent.speed = searchSpeed;

        searchTimer += Time.deltaTime;
        searchMoveTimer += Time.deltaTime;

        if (searchTimer >= searchDuration)
        {
            HasEscaped = hasChasedPlayer && !hasCaughtPlayer;
            currentState = EnemyState.Patrol;
            hasNoise = false;

            agent.speed = patrolSpeed;
            MoveToPatrolPoint();

            return;
        }

        if (searchMoveTimer >= searchMoveInterval)
        {
            searchMoveTimer = 0f;

            Vector3 randomPosition =
                lastKnownPlayerPosition +
                Random.insideUnitSphere * searchRadius;

            randomPosition.y = lastKnownPlayerPosition.y;

            if (NavMesh.SamplePosition(
                randomPosition,
                out NavMeshHit hit,
                searchRadius,
                NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }
    }

    // ---------------- NOISE ----------------

    public void NotifyNoise(Vector3 position, float hearingRange)
    {
        if (!gameplayActive || hasCaughtPlayer)
            return;

        float distance = Vector3.Distance(
            transform.position,
            position
        );

        if (distance <= hearingRange)
        {
            noisePosition = position;
            hasNoise = true;
        }
    }

    private void InvestigateNoise()
    {
        lastKnownPlayerPosition = noisePosition;

        hasNoise = false;

        StartSearch();
    }

    // ---------------- ATTACK ----------------

    private void StartAttack()
    {
        currentState = EnemyState.Attack;

        attackTimer = 0f;

        agent.isStopped = true;

        if (animator != null)
        {
            animator.ResetTrigger(attackTrigger);
            animator.SetTrigger(attackTrigger);
        }
    }

    private void UpdateAttack()
    {
        attackTimer += Time.deltaTime;

        if (attackTimer >= attackDuration)
        {
            if (player != null &&
                Vector3.Distance(transform.position, player.position)
                <= attackRange &&
                HasLineOfSight(player.position + Vector3.up))
            {
                CatchPlayer();
            }
            else
            {
                StartSearch();
            }
        }
    }

    private void CatchPlayer()
    {
        if (hasCaughtPlayer)
            return;

        hasCaughtPlayer = true;
        currentState = EnemyState.Caught;

        agent.isStopped = true;

        onPlayerCaught?.Invoke();
    }

    // ---------------- GAME FLOW ----------------

    public void SetGameplayActive(bool active)
    {
        gameplayActive = active;

        if (!active && agent != null)
            agent.isStopped = true;

        if (active && agent != null && !hasCaughtPlayer)
            agent.isStopped = false;
    }

    public void ResetEnemy()
    {
        hasChasedPlayer = false;
        HasEscaped = false;
        hasCaughtPlayer = false;
        hasNoise = false;

        currentState = EnemyState.Patrol;

        waitTimer = 0f;
        searchTimer = 0f;
        searchMoveTimer = 0f;
        attackTimer = 0f;

        agent.isStopped = false;
        agent.speed = patrolSpeed;

        if (patrolPoints != null &&
            patrolPoints.Length > 0 &&
            patrolPoints[0] != null)
        {
            patrolIndex = 0;
            MoveToPatrolPoint();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(lastKnownPlayerPosition, searchRadius);
    }
}
