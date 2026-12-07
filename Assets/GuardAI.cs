using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class GuardAI : MonoBehaviour
{
    public enum State { Patrol, Investigate, Combat, Flank, TakeCover }
    public State currentState = State.Patrol;

    [Header("References")]
    public Transform[] waypoints;
    public Transform eyePoint;      // Empty child at head height (Y = 1.6)
    public Transform muzzlePoint;   // GuardMuzzle at tip of AK47 barrel
    public LineRenderer tracerLine;
    public AudioSource gunAudio;
    public AudioClip gunshotClip;
    public LayerMask obstacleMask;  // Set to "Obstacle"

    [Header("Health & Combat")]
    public float maxHealth = 100f;
    public float currentHealth;
    public float viewDistance = 18f;
    [Range(0f, 180f)] public float viewAngle = 110f;
    public float attackRange = 14f;
    public float fireRate = 0.45f;
    public float bulletDamage = 12f;

    [Header("Movement Speeds")]
    public float patrolSpeed = 2.0f;
    public float alertSpeed = 3.8f;

    private NavMeshAgent agent;
    private Transform player;
    private PlayerHealth playerHealth;
    private int waypointIndex;
    private Vector3 lastKnownPlayerPos;
    private float nextFireTime;
    private float stateTimer;
    private bool isDead;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        currentHealth = maxHealth;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }

        if (tracerLine != null)
            tracerLine.enabled = false;

        ApplyDifficultyScaling();
        GoToNextWaypoint();
    }

    void ApplyDifficultyScaling()
    {
        int diff = MenuController.guardDifficulty; // 0 = Easy, 1 = Normal, 2 = Hard
        if (diff == 0)
        {
            viewDistance *= 0.75f;
            fireRate *= 1.4f;
            bulletDamage *= 0.7f;
        }
        else if (diff == 2)
        {
            viewDistance *= 1.3f;
            viewAngle = 135f;
            fireRate *= 0.7f;
            bulletDamage *= 1.35f;
        }
    }

    void Update()
    {
        if (isDead || player == null) return;

        bool canSee = CanSeePlayer();
        if (canSee)
        {
            lastKnownPlayerPos = player.position;
            if (currentState != State.Combat && currentState != State.Flank && currentState != State.TakeCover)
            {
                SwitchState(currentHealth < maxHealth * 0.35f ? State.TakeCover : State.Combat);
            }
        }

        switch (currentState)
        {
            case State.Patrol:      HandlePatrol(); break;
            case State.Investigate: HandleInvestigate(); break;
            case State.Combat:      HandleCombat(canSee); break;
            case State.Flank:       HandleFlank(canSee); break;
            case State.TakeCover:   HandleTakeCover(canSee); break;
        }
    }

    // --- STATE BEHAVIORS ---

    void HandlePatrol()
    {
        agent.speed = patrolSpeed;
        if (waypoints.Length == 0) return;

        if (!agent.pathPending && agent.remainingDistance <= 0.6f)
        {
            stateTimer += Time.deltaTime;
            if (stateTimer >= 1.5f)
            {
                stateTimer = 0f;
                GoToNextWaypoint();
            }
        }
    }

    void HandleInvestigate()
    {
        agent.speed = alertSpeed;
        if (!agent.pathPending && agent.remainingDistance <= 1.2f)
        {
            stateTimer += Time.deltaTime;
            transform.Rotate(0f, 90f * Time.deltaTime, 0f);
            if (stateTimer >= 3.5f)
            {
                stateTimer = 0f;
                SwitchState(State.Patrol);
                GoToNextWaypoint();
            }
        }
    }

    void HandleCombat(bool canSee)
    {
        agent.speed = alertSpeed;
        float dist = Vector3.Distance(transform.position, player.position);

        if (currentHealth < maxHealth * 0.35f)
        {
            SwitchState(State.TakeCover);
            return;
        }

        if (!canSee)
        {
            stateTimer += Time.deltaTime;
            agent.SetDestination(lastKnownPlayerPos);
            if (stateTimer >= 3.0f)
            {
                stateTimer = 0f;
                SwitchState(State.Investigate);
            }
            return;
        }

        stateTimer = 0f;
        FaceTarget(player.position);

        if (dist > attackRange * 0.85f)
        {
            agent.SetDestination(player.position);
        }
        else
        {
            agent.ResetPath();
            TryShootPlayer();

            if (Random.value < 0.005f)
                StartFlank();
        }
    }

    void StartFlank()
    {
        Vector3 sideDir = (Random.value > 0.5f ? transform.right : -transform.right) * 6f;
        Vector3 flankTarget = player.position + sideDir;
        if (NavMesh.SamplePosition(flankTarget, out NavMeshHit hit, 4f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
            SwitchState(State.Flank);
        }
    }

    void HandleFlank(bool canSee)
    {
        agent.speed = alertSpeed * 1.15f;
        if (canSee && Time.time >= nextFireTime)
            TryShootPlayer();

        if (!agent.pathPending && agent.remainingDistance <= 1.0f)
            SwitchState(State.Combat);
    }

    void HandleTakeCover(bool canSee)
    {
        agent.speed = alertSpeed * 1.2f;
        if (!agent.pathPending && agent.remainingDistance <= 0.8f)
        {
            FaceTarget(lastKnownPlayerPos);
            if (canSee) TryShootPlayer();

            stateTimer += Time.deltaTime;
            if (stateTimer >= 4.0f)
            {
                stateTimer = 0f;
                SwitchState(State.Combat);
            }
        }
    }

    // --- SENSES, COMBAT & DAMAGE ---

    bool CanSeePlayer()
    {
        Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up * 1.0f;
        Vector3 dir = target - origin;
        float dist = dir.magnitude;

        if (dist > viewDistance) return false;
        if (Vector3.Angle(transform.forward, dir.normalized) > viewAngle * 0.5f) return false;
        if (Physics.Raycast(origin, dir.normalized, dist, obstacleMask)) return false;

        return true;
    }

    public void HearNoise(Vector3 noisePosition)
    {
        if (isDead) return;
        if (currentState == State.Patrol || currentState == State.Investigate)
        {
            lastKnownPlayerPos = noisePosition;
            stateTimer = 0f;
            agent.SetDestination(noisePosition);
            SwitchState(State.Investigate);
        }
    }

    void TryShootPlayer()
    {
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireRate;

        Vector3 origin = muzzlePoint != null ? muzzlePoint.position : transform.position + Vector3.up * 1.5f;
        Vector3 spread = Random.insideUnitSphere * 0.35f;
        Vector3 dir = ((player.position + Vector3.up * 1.0f + spread) - origin).normalized;

        Vector3 endPoint = origin + dir * attackRange;
        if (Physics.Raycast(origin, dir, out RaycastHit hit, attackRange))
        {
            endPoint = hit.point;
            if (hit.transform.CompareTag("Player") || hit.transform.GetComponentInParent<PlayerHealth>() != null)
            {
                playerHealth?.TakeDamage(bulletDamage);
            }
        }

        if (gunAudio != null && gunshotClip != null)
            gunAudio.PlayOneShot(gunshotClip);

        if (tracerLine != null)
            StartCoroutine(ShowTracer(origin, endPoint));
    }

    IEnumerator ShowTracer(Vector3 start, Vector3 end)
    {
        tracerLine.enabled = true;
        tracerLine.SetPosition(0, start);
        tracerLine.SetPosition(1, end);
        yield return new WaitForSeconds(0.05f);
        tracerLine.enabled = false;
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;
        currentHealth -= amount;

        if (player != null)
        {
            lastKnownPlayerPos = player.position;
            if (currentState == State.Patrol || currentState == State.Investigate)
                SwitchState(currentHealth < maxHealth * 0.35f ? State.TakeCover : State.Combat);
        }

        if (currentHealth <= 0f)
        {
            isDead = true;
            agent.enabled = false;
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            Destroy(gameObject, 2f);
        }
    }

    void SwitchState(State newState)
    {
        currentState = newState;
        if (newState == State.TakeCover)
        {
            Transform bestCover = FindNearestCover();
            if (bestCover != null) agent.SetDestination(bestCover.position);
        }
    }

    Transform FindNearestCover()
    {
        GameObject[] covers = GameObject.FindGameObjectsWithTag("CoverPoint");
        Transform best = null;
        float closest = Mathf.Infinity;
        foreach (GameObject c in covers)
        {
            float d = Vector3.Distance(transform.position, c.transform.position);
            if (d < closest)
            {
                closest = d;
                best = c.transform;
            }
        }
        return best;
    }

    void GoToNextWaypoint()
    {
        if (waypoints.Length == 0) return;
        agent.SetDestination(waypoints[waypointIndex].position);
        waypointIndex = (waypointIndex + 1) % waypoints.Length;
    }

    void FaceTarget(Vector3 targetPos)
    {
        Vector3 lookDir = (targetPos - transform.position);
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 10f);
    }
}
