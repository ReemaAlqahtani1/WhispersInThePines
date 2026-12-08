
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

    [Header("Return-to-car encounter")]
    [SerializeField] private float exitGraceSeconds = 4f;
    [SerializeField] private float distanceBeforeReveal = 8f;
    [SerializeField] private float revealDistanceBehind = 10f;
    [SerializeField] private float escapeChaseSpeed = 4.5f;

    [Header("Cabin Reveal + Stalk (#30)")]
    [Tooltip("When the player leaves the cabin, the enemy appears this far in front of them.")]
    [SerializeField] private float revealAheadDistance = 7f;
    [SerializeField] private float stareSeconds = 2f;
    [Tooltip("Slow follow from the cabin. Player walk speed is 3.")]
    [SerializeField] private float stalkSpeed = 2.8f;
    [Tooltip("Run speed in the final stretch. Player run speed is 6.")]
    [SerializeField] private float finalChaseSpeed = 5.3f;
    [Tooltip("Rubber band: closer than this, the enemy keeps its normal speed.")]
    [SerializeField] private float catchUpStartDistance = 12f;
    [Tooltip("Rubber band: this far behind (or more), the enemy runs at its catch-up speed.")]
    [SerializeField] private float catchUpDistance = 25f;
    [Tooltip("Catch-up speed while following from the cabin. Player run speed is 6.")]
    [SerializeField] private float catchUpSpeedStalk = 7f;
    [Tooltip("Catch-up speed in the final stretch.")]
    [SerializeField] private float catchUpSpeedFinal = 7.5f;
    [Tooltip("Safety net: only if the player gets this far ahead (or it is stuck) does the enemy jump to a spot behind them.")]
    [SerializeField] private float teleportDistance = 60f;
    [Tooltip("How far behind the player it reappears while following from the cabin.")]
    [SerializeField] private float catchUpBehindStalk = 12f;
    [Tooltip("How far behind the player it reappears in the final stretch.")]
    [SerializeField] private float catchUpBehindFinal = 9f;
    [SerializeField] private float catchUpCooldown = 4f;
    private float nextCatchUp;
    [Tooltip("Testing: print the distance to the player every 2 seconds during the escape.")]
    [SerializeField] private bool logEscapeDistance;
    private float nextDistanceLog;

    // Read by MusicManager (#9) to pick the right track.
    public bool IsStaring => staring;
    public bool IsStalking => stalking;
    public bool InEscapeChase => escapeChase;
    private bool staring;
    private bool stalking;
    private float nextRouteCheck;
    private Coroutine revealRoutine;
    [SerializeField] private float finalChasePathLength = 150f;
    [SerializeField] private UnityEvent onReturnToCar;
    [SerializeField] private UnityEvent onEscapeChaseStarted;

    private bool returnArmed;
    private bool waitingToReveal;
    private bool escapeChase;
    private bool encounterStopped;
    private float revealTimer;
    private float nextRevealAttempt;
    private GUIStyle objectiveStyle;
    private EscapeZone escapeZone;
    [SerializeField] private string encounterStatus = "Waiting for cassette";
    private void SetEncounterStatus(string value)
    {
        if (encounterStatus == value) return;
        encounterStatus = value;
        Debug.Log("Escape: " + value, this);
    }

    private void OnEnable() => CabinExitCheckpoint.OnCheckpointSaved += BeginExitGrace;
    private void OnDisable() => CabinExitCheckpoint.OnCheckpointSaved -= BeginExitGrace;

    // Testing: in Play mode, click the ⋮ on Enemy AI → "Test: Start Chase Here".
    // Starts the cabin reveal + chase from wherever the detective is standing.
    [ContextMenu("Test: Start Chase Here")]
    private void TestStartChase()
    {
        if (!Application.isPlaying) return;
        ArmReturnToCar();
        BeginExitGrace();
    }

    public void ArmReturnToCar()
    {
        if (returnArmed) return;
        returnArmed = true;
        SetEncounterStatus("Cassette complete; waiting for exit checkpoint");
        encounterStopped = false;
        gameplayActive = false;
        SetEnemyVisible(false);
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        onReturnToCar?.Invoke();
        if (CabinExitCheckpoint.HasCheckpoint) BeginExitGrace();
    }

    private void BeginExitGrace()
    {
        if (!returnArmed || waitingToReveal || escapeChase || staring) return;
        if (revealRoutine != null) StopCoroutine(revealRoutine);
        revealRoutine = StartCoroutine(RevealOutsideCabin());
    }

    // #30: the enemy appears in front of the player outside the cabin,
    // stares for a moment, then follows slowly. In the final stretch it runs.
    private System.Collections.IEnumerator RevealOutsideCabin()
    {
        yield return null; // let the checkpoint finish moving the player
        if (player == null || agent == null || !agent.enabled) { BeginOldExitGrace(); yield break; }

        Vector3 spotPos;
        if (!TryPointOnRoute(revealAheadDistance, out spotPos) || !agent.Warp(spotPos))
        {
            SetEncounterStatus("Reveal spot not found; using the final-stretch chase only");
            BeginOldExitGrace();
            yield break;
        }

        Vector3 look = player.position - transform.position; look.y = 0f;
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        agent.isStopped = true;
        staring = true;
        hasStarted = true;
        gameplayActive = false;
        SetEnemyVisible(true);
        SetEncounterStatus("Revealed outside the cabin; staring");

        float t = 0f;
        while (t < stareSeconds && !hasCaughtPlayer)
        {
            t += Time.deltaTime;
            Vector3 face = player.position - transform.position; face.y = 0f;
            if (face.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), Time.deltaTime * 4f);
            yield return null;
        }

        // It vanishes for a moment, then comes back behind the player
        // so it follows them instead of blocking the way to the car.
        SetEnemyVisible(false);
        yield return new WaitForSeconds(1.2f);
        Vector3 behind;
        if (TryPointConnectedToPlayer(10f, out behind) || TryPointBehindOnRoute(10f, out behind)) agent.Warp(behind);
        SetEnemyVisible(true);

        staring = false;
        stalking = true;
        escapeChase = true;
        gameplayActive = true;
        SetEncounterStatus("Stalking the player");
        StartChase();
        onEscapeChaseStarted?.Invoke();
        revealRoutine = null;
    }

    // A point on the walkable route from the player towards Nora's car,
    // 'distance' metres along it. Falls back to straight ahead.
    private bool TryPointOnRoute(float distance, out Vector3 point)
    {
        point = Vector3.zero;
        if (escapeZone == null) escapeZone = FindFirstObjectByType<EscapeZone>();
        if (player == null) return false;
        if (escapeZone != null
            && NavMesh.SamplePosition(player.position, out NavMeshHit a, 3f, agent.areaMask)
            && NavMesh.SamplePosition(escapeZone.transform.position, out NavMeshHit b, 6f, agent.areaMask))
        {
            NavMeshPath path = new NavMeshPath();
            if (NavMesh.CalculatePath(a.position, b.position, agent.areaMask, path) && path.corners.Length > 1)
            {
                float left = distance;
                for (int i = 1; i < path.corners.Length; i++)
                {
                    float seg = Vector3.Distance(path.corners[i - 1], path.corners[i]);
                    if (seg >= left)
                    {
                        point = Vector3.Lerp(path.corners[i - 1], path.corners[i], left / seg);
                        return true;
                    }
                    left -= seg;
                }
                point = path.corners[path.corners.Length - 1];
                return true;
            }
        }
        Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        if (NavMesh.SamplePosition(player.position + forward * distance, out NavMeshHit spot, 4f, agent.areaMask)
            && Vector3.Distance(spot.position, player.position) >= 4f)
        {
            point = spot.position;
            return true;
        }
        return false;
    }

    // A point on the route a few metres behind the player (back towards the cabin).
    private bool TryPointBehindOnRoute(float distance, out Vector3 point)
    {
        point = Vector3.zero;
        if (player == null) return false;
        if (CabinExitCheckpoint.HasCheckpoint
            && Vector3.Distance(player.position, CabinExitCheckpoint.SavedPlayerPosition) > distance
            && NavMesh.SamplePosition(player.position, out NavMeshHit a, 3f, agent.areaMask)
            && NavMesh.SamplePosition(CabinExitCheckpoint.SavedPlayerPosition, out NavMeshHit b, 4f, agent.areaMask))
        {
            NavMeshPath path = new NavMeshPath();
            if (NavMesh.CalculatePath(a.position, b.position, agent.areaMask, path) && path.corners.Length > 1)
            {
                float left = distance;
                for (int i = 1; i < path.corners.Length; i++)
                {
                    float seg = Vector3.Distance(path.corners[i - 1], path.corners[i]);
                    if (seg >= left) { point = Vector3.Lerp(path.corners[i - 1], path.corners[i], left / seg); return true; }
                    left -= seg;
                }
            }
        }
        // Fallback: straight behind the player.
        Vector3 back = -Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        if (NavMesh.SamplePosition(player.position + back * distance, out NavMeshHit spot, 4f, agent.areaMask)
            && Vector3.Distance(spot.position, player.position) >= 4f)
        {
            point = spot.position;
            return true;
        }
        return false;
    }

    // If the enemy gets stuck on rocks while following, move it quietly
    // back onto the route behind the player.
    private float stuckTimer;
    private void UnstickIfNeeded()
    {
        if (agent == null || player == null) return;
        float dist = Vector3.Distance(transform.position, player.position);
        bool notMoving = agent.velocity.sqrMagnitude < 0.04f;
        stuckTimer = (notMoving && dist > 4f) ? stuckTimer + Time.deltaTime : 0f;
        if (stuckTimer < 3f) return;
        stuckTimer = 0f;
        Vector3 p;
        if ((TryPointConnectedToPlayer(12f, out p) || TryPointBehindOnRoute(12f, out p)) && agent.Warp(p))
        {
            Debug.Log("Escape: was stuck; moved next to the player's path", this);
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else Debug.Log("Escape: was stuck; no spot found near the player", this);
    }

    // Running away is faster than the enemy, so if the player pulls far ahead
    // it quietly reappears on the route behind them. Keeps the pressure on.
    private void CatchUpIfFar()
    {
        if (agent == null || player == null || Time.time < nextCatchUp) return;
        if (Vector3.Distance(transform.position, player.position) < teleportDistance) return;
        nextCatchUp = Time.time + catchUpCooldown;
        Vector3 p;
        float behind = stalking ? catchUpBehindStalk : catchUpBehindFinal;
        if (!TryPointOnPathToPlayer(behind, out p) && !TryPointConnectedToPlayer(behind, out p)
            && !TryPointBehindOnRoute(behind, out p))
        {
            Debug.Log("Escape: catch-up skipped, no walkable spot behind the player", this);
            return;
        }
        if (!agent.Warp(p))
        {
            Debug.Log("Escape: catch-up skipped, warp failed", this);
            return;
        }
        Debug.Log("Escape: fell behind; reappeared behind the player", this);
        stuckTimer = 0f;
        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    // A walkable point about "distance" metres behind the player that is
    // CONNECTED to the player on the NavMesh (so the enemy can always reach them
    // from there). Tries straight behind first, then fans out to the sides.
    private bool TryPointConnectedToPlayer(float distance, out Vector3 point)
    {
        point = Vector3.zero;
        if (agent == null || player == null) return false;
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit from, 6f, agent.areaMask)) return false;

        Vector3 back = -Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        if (back.sqrMagnitude < 0.01f) back = Vector3.back;
        float[] angles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };
        NavMeshPath path = new NavMeshPath();
        foreach (float angle in angles)
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * back;
            if (!NavMesh.SamplePosition(from.position + dir * distance, out NavMeshHit spot, 5f, agent.areaMask)) continue;
            if (Vector3.Distance(spot.position, from.position) < 4f) continue;
            if (!NavMesh.CalculatePath(from.position, spot.position, agent.areaMask, path)) continue;
            if (path.status != NavMeshPathStatus.PathComplete) continue;
            float len = 0f;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            if (len > distance * 2.5f) continue; // reachable, but only by a long detour
            point = spot.position;
            return true;
        }
        return false;
    }

    // A point on the enemy's own walkable path to the player, "distance" metres
    // before the player. Always on the NavMesh and always on the enemy's side.
    private bool TryPointOnPathToPlayer(float distance, out Vector3 point)
    {
        point = Vector3.zero;
        if (agent == null || player == null) return false;
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit target, 6f, agent.areaMask)) return false;
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit start, 4f, agent.areaMask)) return false;
        NavMeshPath path = new NavMeshPath();
        if (!NavMesh.CalculatePath(start.position, target.position, agent.areaMask, path)) return false;
        if (path.status != NavMeshPathStatus.PathComplete || path.corners.Length < 2) return false;

        float left = distance;
        for (int i = path.corners.Length - 1; i > 0; i--)
        {
            Vector3 a = path.corners[i], b = path.corners[i - 1];
            float seg = Vector3.Distance(a, b);
            if (seg >= left)
            {
                point = Vector3.Lerp(a, b, left / seg);
                return Vector3.Distance(point, player.position) >= 4f;
            }
            left -= seg;
        }
        return false;
    }

    // Reema's original behaviour (appear behind the player near the car).
    private void BeginOldExitGrace()
    {
        if (!returnArmed || waitingToReveal || escapeChase) return;
        waitingToReveal = true;
        SetEncounterStatus("Checkpoint saved; return towards Nora's car");
        revealTimer = 0f;
        nextRevealAttempt = 0f;
    }

    public bool RetryReturnToCar()
    {
        if (!returnArmed) return false;
        encounterStopped = false;
        gameplayActive = false;
        waitingToReveal = false;
        escapeChase = false;
        staring = false;
        stalking = false;
        if (revealRoutine != null) { StopCoroutine(revealRoutine); revealRoutine = null; }
        hasCaughtPlayer = false;
        hasChasedPlayer = false;
        HasEscaped = false;
        hasNoise = false;
        currentState = EnemyState.Patrol;
        attackTimer = 0f;
        SetEnemyVisible(false);
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        if (animator != null) animator.ResetTrigger(attackTrigger);
        BeginExitGrace();
        return true;
    }

    private void UpdateExitGrace()
    {
        if (player == null || agent == null || !agent.enabled) return;
        revealTimer += Time.deltaTime;
        Vector3 travelled = player.position - CabinExitCheckpoint.SavedPlayerPosition;
        travelled.y = 0f;
        if (revealTimer < exitGraceSeconds || travelled.magnitude < distanceBeforeReveal
            || Time.time < nextRevealAttempt) return;

        nextRevealAttempt = Time.time + 1f;
        if (escapeZone == null) escapeZone = FindFirstObjectByType<EscapeZone>();
        if (escapeZone == null)
        {
            SetEncounterStatus("Blocked: EscapeZone is missing");
            return;
        }
        // The actual level is over 300 metres long. Save the pursuit for
        // the final section rather than chasing throughout the entire return.
        Vector3 toCar = escapeZone.transform.position - player.position;
        toCar.y = 0f;
        float remaining = toCar.magnitude;
        // Use path length when available. A missing full route to the car
        // must not silently block a valid local chase on the return trail.
        if (NavMesh.SamplePosition(player.position, out NavMeshHit routeStart, 3f, agent.areaMask)
            && NavMesh.SamplePosition(escapeZone.transform.position, out NavMeshHit routeEnd,
                6f, agent.areaMask))
        {
            NavMeshPath returnPath = new NavMeshPath();
            if (NavMesh.CalculatePath(routeStart.position, routeEnd.position, agent.areaMask, returnPath)
                && returnPath.status == NavMeshPathStatus.PathComplete)
            {
                remaining = 0f;
                Vector3[] corners = returnPath.corners;
                for (int i = 1; i < corners.Length; i++)
                    remaining += Vector3.Distance(corners[i - 1], corners[i]);
            }
        }
        if (remaining > finalChasePathLength)
        {
            SetEncounterStatus("Waiting until the final 150m of the return route");
            return;
        }
        if (remaining < 20f) return;
        Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        Vector3 desired = player.position - forward * revealDistanceBehind;
        // Fail visibly and retry, rather than spawning off the baked walkable area.
        if (!NavMesh.SamplePosition(desired, out NavMeshHit spawn, 4f, agent.areaMask)
            || Vector3.Distance(spawn.position, player.position) < 6f
            || !NavMesh.SamplePosition(player.position, out NavMeshHit target, 3f, agent.areaMask))
        {
            SetEncounterStatus("Blocked: no safe NavMesh spawn behind the player");
            return;
        }
        NavMeshPath path = new NavMeshPath();
        if (!NavMesh.CalculatePath(spawn.position, target.position, agent.areaMask, path)
            || path.status != NavMeshPathStatus.PathComplete)
        {
            SetEncounterStatus("Blocked: spawn has no complete NavMesh path to player");
            return;
        }
        if (!agent.Warp(spawn.position))
        {
            SetEncounterStatus("Blocked: NavMeshAgent could not move to spawn");
            return;
        }
        SetEncounterStatus("Chasing player");

        transform.rotation = Quaternion.LookRotation(forward);
        waitingToReveal = false;
        escapeChase = true;
        stalking = false;
        hasStarted = true;
        gameplayActive = true;
        SetEnemyVisible(true);
        StartChase();
        onEscapeChaseStarted?.Invoke();
    }

    private void OnGUI()
    {
        if (!returnArmed || encounterStopped || hasCaughtPlayer || (!gameplayActive && !waitingToReveal
            && hasStarted)) return;
        if (objectiveStyle == null)
            objectiveStyle = new GUIStyle(GUI.skin.box)
            { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        objectiveStyle.fontSize = Mathf.Clamp(Screen.height / 38, 16, 28);
        if (staring) return;
        string text = !escapeChase ? "Return to Nora's car"
            : stalking ? "Keep moving. Return to Nora's car." : "Run. Reach Nora's car.";
        HudStyle.Banner(text, escapeChase && !stalking);
    }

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

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = true;

        SetEnemyVisible(false);
    }

    private void Update()
    {
        if (waitingToReveal && !hasCaughtPlayer) UpdateExitGrace();
        if (!gameplayActive || hasCaughtPlayer)
            return;

        // If the enemy ever ends up off the walkable area during the
        // escape, put it back on the route behind the player.
        if (escapeChase && agent != null && agent.enabled && !agent.isOnNavMesh)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer > 1.5f)
            {
                stuckTimer = 0f;
                Vector3 p;
                if ((TryPointConnectedToPlayer(12f, out p) || TryPointBehindOnRoute(12f, out p)) && agent.Warp(p))
                    SetEncounterStatus("Was off the NavMesh; moved back onto the route");
            }
            return;
        }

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
        agent.speed = escapeChase ? (stalking ? stalkSpeed : finalChaseSpeed) : chaseSpeed;
    }

    private float RemainingRouteToCar()
    {
        if (escapeZone == null) escapeZone = FindFirstObjectByType<EscapeZone>();
        if (escapeZone == null || player == null) return float.MaxValue;
        Vector3 toCar = escapeZone.transform.position - player.position; toCar.y = 0f;
        float remaining = toCar.magnitude;
        if (NavMesh.SamplePosition(player.position, out NavMeshHit a, 3f, agent.areaMask)
            && NavMesh.SamplePosition(escapeZone.transform.position, out NavMeshHit b, 6f, agent.areaMask))
        {
            NavMeshPath path = new NavMeshPath();
            if (NavMesh.CalculatePath(a.position, b.position, agent.areaMask, path)
                && path.status == NavMeshPathStatus.PathComplete)
            {
                remaining = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                    remaining += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            }
        }
        return remaining;
    }

    private void UpdateChase()
    {
        if (escapeChase && player != null)
        {
            if (stalking && Time.time >= nextRouteCheck)
            {
                nextRouteCheck = Time.time + 1f;
                if (RemainingRouteToCar() <= finalChasePathLength)
                {
                    stalking = false;
                    SetEncounterStatus("Final stretch: running");
                }
            }
            // Rubber band: the further behind it falls, the faster it runs.
            float gap = Vector3.Distance(transform.position, player.position);
            float k = Mathf.InverseLerp(catchUpStartDistance, catchUpDistance, gap);
            agent.speed = stalking ? Mathf.Lerp(stalkSpeed, catchUpSpeedStalk, k)
                                   : Mathf.Lerp(finalChaseSpeed, catchUpSpeedFinal, k);
            UnstickIfNeeded();
            CatchUpIfFar();
            if (logEscapeDistance && Time.time >= nextDistanceLog)
            {
                nextDistanceLog = Time.time + 2f;
                Debug.Log("Escape: distance to player " + Vector3.Distance(transform.position, player.position).ToString("0") + " m", this);
            }
            lastKnownPlayerPosition = player.position;
            if (Vector3.Distance(transform.position, player.position) <= attackRange
                && HasLineOfSight(player.position + Vector3.up))
            {
                StartAttack();
                return;
            }
            agent.isStopped = false;
            agent.SetDestination(player.position);
            return;
        }
        agent.speed = escapeChase ? escapeChaseSpeed : chaseSpeed;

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
        if (escapeChase && player != null)
        {
            StartChase();
            return;
        }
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
        if (!active)
        {
            waitingToReveal = false;
            encounterStopped = true;
        }

        if (!active && agent != null && agent.isOnNavMesh)
            agent.isStopped = true;

        if (active && agent != null && agent.isOnNavMesh && !hasCaughtPlayer)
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
