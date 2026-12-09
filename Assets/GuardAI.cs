using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class GuardAI : MonoBehaviour
{
    public enum GuardState { Patrol, Investigate, Combat, Flank, TakeCover }
    public GuardState currentState = GuardState.Patrol;

    [Header("Health & Scoring")]
    public float maxHealth = 100f;
    public int scoreValue = 100;
    private float currentHealth;

    [Header("Patrol & Movement")]
    public Transform[] waypoints;
    public float patrolSpeed = 2.0f;
    public float chaseSpeed = 3.8f;
    public float waypointWaitTime = 2.0f;

    [Header("Detection & Combat")]
    public Transform eyePoint;
    public float sightRange = 18f;
    public float fieldOfView = 110f;
    public float hearingRange = 10f;
    public float attackRange = 14f;
    public float fireRate = 0.65f;
    public float damage = 12f;
    [Range(0f, 1f)] public float hitAccuracy = 0.65f;
    public LayerMask obstructionMask;

    [Header("Cover & Flanking")]
    public Transform[] coverPoints;
    public float flankDistance = 5f;

    [Header("Audio & VFX")]
    public AudioClip gunshotClip;
    public AudioClip[] footstepClips;
    public float patrolStepInterval = 0.55f;
    public float chaseStepInterval = 0.35f;
    public Transform muzzlePoint;
    public GameObject muzzleFlashPrefab;
    public GameObject eliminationVFXPrefab;

    private NavMeshAgent agent;
    private Animator anim;
    private AudioSource audioSource;
    private Transform player;

    private int currentWaypointIndex = 0;
    private float waitTimer = 0f;
    private float fireTimer = 0f;
    private float stateTimer = 0f;
    private float stepTimer = 0f;
    private Vector3 lastKnownPlayerPos;
    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;

        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        if (waypoints != null && waypoints.Length > 0)
        {
            agent.speed = patrolSpeed;
            agent.SetDestination(waypoints[0].position);
        }
    }

    void Update()
    {
        if (isDead || player == null) return;

        float currentSpeed = (agent.isStopped || agent.velocity.magnitude < 0.15f) ? 0f : agent.velocity.magnitude;

        if (anim != null)
            anim.SetFloat("Speed", currentSpeed);

        HandleFootstepAudio(currentSpeed);

        bool canSeePlayer = CanSeePlayer();

        if (canSeePlayer)
        {
            lastKnownPlayerPos = player.position;
            if (currentState != GuardState.Combat && currentState != GuardState.Flank && currentState != GuardState.TakeCover)
            {
                SwitchState(GuardState.Combat);
            }
        }

        switch (currentState)
        {
            case GuardState.Patrol:
                HandlePatrol();
                break;
            case GuardState.Investigate:
                HandleInvestigate();
                break;
            case GuardState.Combat:
                HandleCombat(canSeePlayer);
                break;
            case GuardState.Flank:
                HandleFlank();
                break;
            case GuardState.TakeCover:
                HandleTakeCover();
                break;
        }
    }

    void HandleFootstepAudio(float speed)
    {
        if (speed <= 0.2f || footstepClips == null || footstepClips.Length == 0 || audioSource == null)
        {
            stepTimer = 0f;
            return;
        }

        float interval = speed > (patrolSpeed + 0.5f) ? chaseStepInterval : patrolStepInterval;
        stepTimer += Time.deltaTime;

        if (stepTimer >= interval)
        {
            stepTimer = 0f;
            AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
            audioSource.PlayOneShot(clip, 0.35f);
        }
    }

    void SwitchState(GuardState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        agent.isStopped = false;

        switch (newState)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                if (waypoints != null && waypoints.Length > 0)
                    agent.SetDestination(waypoints[currentWaypointIndex].position);
                break;
            case GuardState.Investigate:
                agent.speed = chaseSpeed;
                agent.SetDestination(lastKnownPlayerPos);
                break;
            case GuardState.Combat:
                agent.speed = chaseSpeed;
                break;
            case GuardState.Flank:
                agent.speed = chaseSpeed;
                Vector3 flankDir = (Random.value > 0.5f ? transform.right : -transform.right) * flankDistance;
                if (NavMesh.SamplePosition(player.position + flankDir, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);
                break;
            case GuardState.TakeCover:
                agent.speed = chaseSpeed;
                Transform bestCover = GetNearestCover();
                if (bestCover != null)
                    agent.SetDestination(bestCover.position);
                break;
        }
    }

    void HandlePatrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            agent.isStopped = true;
            waitTimer += Time.deltaTime;
            if (waitTimer >= waypointWaitTime)
            {
                waitTimer = 0f;
                agent.isStopped = false;
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }
    }

    void HandleInvestigate()
    {
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            agent.isStopped = true;
            stateTimer += Time.deltaTime;
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);

            if (stateTimer >= 4.0f)
                SwitchState(GuardState.Patrol);
        }
    }

    void HandleCombat(bool canSeePlayer)
    {
        if (!canSeePlayer)
        {
            SwitchState(GuardState.Investigate);
            return;
        }

        float dist = Vector3.Distance(transform.position, player.position);
        Vector3 lookDir = (player.position - transform.position).normalized;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 10f);

        if (dist > attackRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            agent.isStopped = true;
            fireTimer += Time.deltaTime;
            if (fireTimer >= fireRate)
            {
                fireTimer = 0f;
                ShootAtPlayer();
            }

            stateTimer += Time.deltaTime;
            if (stateTimer >= 3.5f)
            {
                SwitchState(Random.value > 0.5f ? GuardState.Flank : GuardState.TakeCover);
            }
        }
    }

    void HandleFlank()
    {
        stateTimer += Time.deltaTime;
        if ((!agent.pathPending && agent.remainingDistance <= 0.5f) || stateTimer >= 4.0f)
            SwitchState(GuardState.Combat);
    }

    void HandleTakeCover()
    {
        stateTimer += Time.deltaTime;
        if ((!agent.pathPending && agent.remainingDistance <= 0.5f) || stateTimer >= 3.0f)
            SwitchState(GuardState.Combat);
    }

    bool CanSeePlayer()
    {
        Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up * 0.5f;
        Vector3 dir = target - origin;
        float dist = dir.magnitude;

        if (dist > sightRange) return false;
        if (Vector3.Angle(transform.forward, dir.normalized) > fieldOfView * 0.5f) return false;
        if (Physics.Raycast(origin, dir.normalized, dist, obstructionMask)) return false;

        return true;
    }

    void ShootAtPlayer()
    {
        if (audioSource != null && gunshotClip != null)
            audioSource.PlayOneShot(gunshotClip);

        Vector3 baseOrigin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.4f;
        Vector3 origin = baseOrigin + transform.forward * 0.75f;

        if (muzzleFlashPrefab != null)
        {
            Vector3 flashPos = muzzlePoint != null ? muzzlePoint.position : origin;
            Quaternion flashRot = muzzlePoint != null ? muzzlePoint.rotation : transform.rotation;
            Instantiate(muzzleFlashPrefab, flashPos, flashRot);
        }

        Vector3 targetCenter = player.position;
        Vector3 dir = (targetCenter - origin).normalized;

        if (Random.value > hitAccuracy)
            return;

        if (Physics.SphereCast(origin, 0.25f, dir, out RaycastHit hit, attackRange + 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.root.CompareTag("Player"))
            {
                hit.transform.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            }
        }
    }

    Transform GetNearestCover()
    {
        if (coverPoints == null || coverPoints.Length == 0) return null;
        Transform nearest = null;
        float minDist = Mathf.Infinity;

        foreach (Transform cp in coverPoints)
        {
            if (cp == null) continue;
            float d = Vector3.Distance(transform.position, cp.position);
            if (d < minDist)
            {
                minDist = d;
                nearest = cp;
            }
        }
        return nearest;
    }

    public void HearNoise(Vector3 noisePosition)
    {
        if (isDead) return;
        if (Vector3.Distance(transform.position, noisePosition) <= hearingRange && currentState == GuardState.Patrol)
        {
            lastKnownPlayerPos = noisePosition;
            SwitchState(GuardState.Investigate);
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;

        if (currentHealth > 0f && player != null && currentState == GuardState.Patrol)
        {
            lastKnownPlayerPos = player.position;
            SwitchState(GuardState.Combat);
        }

        if (currentHealth <= 0f)
        {
            isDead = true;
            agent.isStopped = true;
            agent.enabled = false;

            if (eliminationVFXPrefab != null)
                Instantiate(eliminationVFXPrefab, transform.position + Vector3.up * 1.0f, Quaternion.identity);

            if (ScoreManager.Instance != null)
                ScoreManager.Instance.AddScore(scoreValue);

            gameObject.SetActive(false);
        }
    }

    public void OnFootstep(AnimationEvent animationEvent)
    {
        // Kept empty to prevent AnimationEvent errors if clips trigger OnFootstep
    }
}
