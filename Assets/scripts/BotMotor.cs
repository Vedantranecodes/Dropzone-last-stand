using UnityEngine;
using UnityEngine.AI;

// DROPZONE: LAST STAND - Controls NavMeshAgent movement and path throttling (no decisions).
[RequireComponent(typeof(NavMeshAgent))]
public class BotMotor : MonoBehaviour
{
    [Header("Pathfinding")]
    public float pathRecalculateInterval = 0.25f;

    NavMeshAgent agent;
    NavMeshPath reusablePath;
    float nextPathTime;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        reusablePath = new NavMeshPath();
    }

    public void MoveTo(Vector3 destination, float speed)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        agent.speed = speed;
        agent.isStopped = false;

        if (Time.time < nextPathTime)
            return;

        nextPathTime = Time.time + pathRecalculateInterval;
        if (agent.CalculatePath(destination, reusablePath) && reusablePath.status != NavMeshPathStatus.PathInvalid)
            agent.SetPath(reusablePath);
    }

    public void Stop()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        agent.isStopped = true;
        agent.ResetPath();
    }

    public void FacePosition(Vector3 targetPosition, float turnSpeed)
    {
        Vector3 dir = targetPosition - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
            return;

        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
    }

    public bool HasReachedDestination(float tolerance = 0.75f)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return true;

        if (agent.pathPending)
            return false;

        if (!agent.hasPath)
            return true;

        return agent.remainingDistance <= Mathf.Max(tolerance, agent.stoppingDistance);
    }

    public bool SampleRandomPatrolPoint(Vector3 center, float radius, out Vector3 result)
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 randomCircle = Random.insideUnitCircle * radius;
                Vector3 candidate = center + new Vector3(randomCircle.x, 0f, randomCircle.y);

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 4f, agent.areaMask))
                {
                    if (agent.CalculatePath(hit.position, reusablePath) && reusablePath.status == NavMeshPathStatus.PathComplete)
                    {
                        result = hit.position;
                        return true;
                    }
                }
            }
        }

        result = center;
        return false;
    }

    public void DisableMotor()
    {
        if (agent == null) return;

        if (agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;

        agent.enabled = false;
    }
}
