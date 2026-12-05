using System;
using UnityEngine;

// DROPZONE: LAST STAND - AI decision state machine (no input, no singletons, server-ready).
[RequireComponent(typeof(Health), typeof(BotMotor), typeof(BotShooter))]
public class BotBrain : MonoBehaviour
{
    public enum BotState
    {
        Patrol,
        Investigate,
        Chase,
        Attack,
        Dead
    }

    [Header("Profile & Target")]
    public BotProfile profile;
    public Transform targetTransform;
    public LayerMask sightObstacleMask = ~0;

    [Header("Perception & Timing")]
    public float thinkInterval = 0.2f;
    public float patrolRadius = 25f;
    public float lostSightTimeout = 4f;
    public float eyeHeight = 1.6f;
    public float turnSpeed = 10f;

    [Header("Loot Drop")]
    public GameObject[] dropLootPrefabs;

    public BotState CurrentState { get; private set; } = BotState.Patrol;
    public event Action<BotBrain> OnBotDied;

    Health health;
    BotMotor motor;
    BotShooter shooter;
    Collider[] cachedColliders;
    PlayerHealth targetHealth;

    readonly RaycastHit[] losHitBuffer = new RaycastHit[8];

    Vector3 spawnPoint;
    Vector3 patrolDestination;
    Vector3 investigatePosition;
    Vector3 lastKnownPosition;

    float thinkTimer;
    float patrolWaitTimer;
    bool hasPatrolDestination;
    float reactionTimer;
    float lostSightTimer;
    float investigateWaitTimer;

    bool isTipping;
    float tipTimer;
    Quaternion tipStartRot;
    Quaternion tipEndRot;
    float cleanupTimer;

    void Awake()
    {
        health = GetComponent<Health>();
        motor = GetComponent<BotMotor>();
        shooter = GetComponent<BotShooter>();
        cachedColliders = GetComponentsInChildren<Collider>();
        spawnPoint = transform.position;

        // Random start offset so bots do not all think on the same frame
        thinkTimer = UnityEngine.Random.Range(0f, thinkInterval);
    }

    void OnEnable()
    {
        Weapon.OnWeaponFired += HandleWeaponFired;
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
    }

    void Start()
    {
        ApplyProfile(profile);

        if (targetTransform == null)
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
            {
                targetTransform = player.transform;
                targetHealth = player;
            }
        }
        else
        {
            targetHealth = targetTransform.GetComponent<PlayerHealth>();
        }
    }

    void OnDisable()
    {
        Weapon.OnWeaponFired -= HandleWeaponFired;
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    public void Initialize(BotProfile newProfile, Transform target)
    {
        profile = newProfile;
        targetTransform = target;
        targetHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
        spawnPoint = transform.position;
        ApplyProfile(profile);
    }

    void ApplyProfile(BotProfile botProfile)
    {
        if (botProfile == null) return;

        health.maxHealth = botProfile.maxHealth;
        health.ResetHealth();
        shooter.Configure(botProfile);
    }

    void Update()
    {
        if (CurrentState == BotState.Dead)
        {
            UpdateDeathVisuals();
            return;
        }

        if (profile == null)
            return;

        if (CurrentState == BotState.Attack && targetTransform != null)
        {
            motor.FacePosition(targetTransform.position, turnSpeed);
            bool hasLos = HasClearLineOfSight(GetTargetChestPosition());
            shooter.TickBurstFire(GetTargetChestPosition(), hasLos);
        }

        thinkTimer -= Time.deltaTime;
        if (thinkTimer <= 0f)
        {
            thinkTimer += thinkInterval;
            Think();
        }
    }

    void Think()
    {
        bool targetAlive = targetTransform != null && (targetHealth == null || !targetHealth.IsDead);
        float distToTarget = float.MaxValue;
        bool canSeeTarget = targetAlive && CheckSight(out distToTarget);

        switch (CurrentState)
        {
            case BotState.Patrol:
                ThinkPatrol(canSeeTarget);
                break;

            case BotState.Investigate:
                ThinkInvestigate(canSeeTarget);
                break;

            case BotState.Chase:
                ThinkChase(targetAlive, canSeeTarget, distToTarget);
                break;

            case BotState.Attack:
                ThinkAttack(targetAlive, canSeeTarget, distToTarget);
                break;
        }
    }

    void ThinkPatrol(bool canSeeTarget)
    {
        if (canSeeTarget)
        {
            reactionTimer += thinkInterval;
            if (reactionTimer >= profile.reactionTime)
            {
                EnterChase();
                return;
            }
        }
        else
        {
            reactionTimer = 0f;
        }

        if (!hasPatrolDestination)
        {
            if (patrolWaitTimer > 0f)
            {
                patrolWaitTimer -= thinkInterval;
                return;
            }

            if (motor.SampleRandomPatrolPoint(spawnPoint, patrolRadius, out patrolDestination))
            {
                hasPatrolDestination = true;
                motor.MoveTo(patrolDestination, profile.walkSpeed);
            }
        }
        else
        {
            motor.MoveTo(patrolDestination, profile.walkSpeed);
            if (motor.HasReachedDestination())
            {
                hasPatrolDestination = false;
                patrolWaitTimer = UnityEngine.Random.Range(1f, 3f);
                motor.Stop();
            }
        }
    }

    void ThinkInvestigate(bool canSeeTarget)
    {
        if (canSeeTarget)
        {
            reactionTimer += thinkInterval;
            if (reactionTimer >= profile.reactionTime)
            {
                EnterChase();
                return;
            }
        }
        else
        {
            reactionTimer = 0f;
        }

        motor.MoveTo(investigatePosition, profile.walkSpeed);
        if (motor.HasReachedDestination(1.0f))
        {
            motor.Stop();
            investigateWaitTimer -= thinkInterval;
            if (investigateWaitTimer <= 0f)
            {
                CurrentState = BotState.Patrol;
                hasPatrolDestination = false;
                patrolWaitTimer = 0.5f;
            }
        }
    }

    void ThinkChase(bool targetAlive, bool canSeeTarget, float distToTarget)
    {
        if (!targetAlive)
        {
            CurrentState = BotState.Patrol;
            hasPatrolDestination = false;
            return;
        }

        if (canSeeTarget)
        {
            lastKnownPosition = targetTransform.position;
            lostSightTimer = 0f;

            if (distToTarget <= profile.attackRange)
            {
                CurrentState = BotState.Attack;
                motor.Stop();
                return;
            }
        }
        else
        {
            lostSightTimer += thinkInterval;
            if (lostSightTimer >= lostSightTimeout)
            {
                EnterInvestigate(lastKnownPosition);
                return;
            }
        }

        motor.MoveTo(lastKnownPosition, profile.runSpeed);
    }

    void ThinkAttack(bool targetAlive, bool canSeeTarget, float distToTarget)
    {
        if (!targetAlive)
        {
            CurrentState = BotState.Patrol;
            hasPatrolDestination = false;
            return;
        }

        if (canSeeTarget)
        {
            lastKnownPosition = targetTransform.position;
            lostSightTimer = 0f;

            if (distToTarget > profile.attackRange * 1.15f)
                CurrentState = BotState.Chase;
        }
        else
        {
            lostSightTimer += thinkInterval;
            CurrentState = BotState.Chase;
        }
    }

    void EnterChase()
    {
        CurrentState = BotState.Chase;
        reactionTimer = 0f;
        lostSightTimer = 0f;
        hasPatrolDestination = false;
        if (targetTransform != null)
            lastKnownPosition = targetTransform.position;
    }

    void EnterInvestigate(Vector3 position)
    {
        CurrentState = BotState.Investigate;
        investigatePosition = position;
        investigateWaitTimer = 2f;
        reactionTimer = 0f;
        hasPatrolDestination = false;
    }

    bool CheckSight(out float distance)
    {
        distance = float.MaxValue;
        if (targetTransform == null)
            return false;

        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
        Vector3 targetChest = GetTargetChestPosition();
        Vector3 toTarget = targetChest - eyePos;
        distance = toTarget.magnitude;

        if (distance > profile.sightRange)
            return false;

        Vector3 flatDir = toTarget;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude > 0.001f)
        {
            float angle = Vector3.Angle(transform.forward, flatDir);
            if (angle > profile.sightAngle * 0.5f)
                return false;
        }

        return HasClearLineOfSight(targetChest);
    }

    bool HasClearLineOfSight(Vector3 targetChest)
    {
        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
        Vector3 dir = targetChest - eyePos;
        float dist = dir.magnitude;
        if (dist <= 0.01f) return true;

        int hits = Physics.RaycastNonAlloc(
            eyePos,
            dir / dist,
            losHitBuffer,
            dist,
            sightObstacleMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits; i++)
        {
            Transform hitT = losHitBuffer[i].transform;
            if (hitT == transform || hitT.IsChildOf(transform))
                continue;
            if (targetTransform != null && (hitT == targetTransform || hitT.IsChildOf(targetTransform)))
                continue;

            // Hit an obstacle before reaching target
            return false;
        }

        return true;
    }

    Vector3 GetTargetChestPosition()
    {
        // Player root is at capsule center (~1m height)
        return targetTransform.position + Vector3.up * 0.1f;
    }

    void HandleWeaponFired(Vector3 shotPosition)
    {
        if (CurrentState == BotState.Dead || profile == null)
            return;

        if (CurrentState == BotState.Chase || CurrentState == BotState.Attack)
            return;

        float rangeSqr = profile.hearingRange * profile.hearingRange;
        if ((shotPosition - transform.position).sqrMagnitude <= rangeSqr)
            EnterInvestigate(shotPosition);
    }

    void HandleDamaged(float amount)
    {
        if (CurrentState == BotState.Dead || targetTransform == null)
            return;

        if (CurrentState == BotState.Patrol || CurrentState == BotState.Investigate)
        {
            lastKnownPosition = targetTransform.position;
            EnterChase();
        }
    }

    void HandleDied()
    {
        if (CurrentState == BotState.Dead)
            return;

        CurrentState = BotState.Dead;
        motor.DisableMotor();

        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null)
                cachedColliders[i].enabled = false;
        }

        isTipping = true;
        tipTimer = 0f;
        tipStartRot = transform.rotation;
        tipEndRot = transform.rotation * Quaternion.Euler(90f, 0f, 0f);
        cleanupTimer = 5f;

        DropRandomLoot();
        OnBotDied?.Invoke(this);
    }

    void UpdateDeathVisuals()
    {
        if (isTipping)
        {
            tipTimer += Time.deltaTime;
            float t = Mathf.Clamp01(tipTimer / 0.3f);
            transform.rotation = Quaternion.Slerp(tipStartRot, tipEndRot, t);
            if (t >= 1f)
                isTipping = false;
        }

        cleanupTimer -= Time.deltaTime;
        if (cleanupTimer <= 0f)
            Destroy(gameObject);
    }

    void DropRandomLoot()
    {
        if (dropLootPrefabs == null || dropLootPrefabs.Length == 0)
            return;

        int index = UnityEngine.Random.Range(0, dropLootPrefabs.Length);
        GameObject lootPrefab = dropLootPrefabs[index];
        if (lootPrefab == null)
            return;

        Vector3 dropPos = new Vector3(transform.position.x, 0.3f, transform.position.z);
        Instantiate(lootPrefab, dropPos, Quaternion.identity);
    }

    void OnDrawGizmosSelected()
    {
        if (profile == null)
            return;

        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;

        // Hearing range (yellow)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, profile.hearingRange);

        // Sight range & cone edges (cyan)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(eyePos, profile.sightRange);

        float halfAngle = profile.sightAngle * 0.5f;
        Vector3 leftDir = Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;
        Gizmos.DrawLine(eyePos, eyePos + leftDir * profile.sightRange);
        Gizmos.DrawLine(eyePos, eyePos + rightDir * profile.sightRange);

        // Attack range (red)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, profile.attackRange);
    }
}
