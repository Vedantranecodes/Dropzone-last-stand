using UnityEngine;

// DROPZONE: LAST STAND - Trigger pad that deals periodic damage while the player stands on it.
public class DamagePad : MonoBehaviour
{
    public float damagePerSecond = 10f;

    PlayerHealth activeTarget;
    float tickTimer;

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out PlayerHealth health))
        {
            activeTarget = health;
            if (!activeTarget.IsDead)
                activeTarget.TakeDamage(damagePerSecond);
            tickTimer = 1f;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (activeTarget != null && other.gameObject == activeTarget.gameObject)
        {
            activeTarget = null;
        }
    }

    void Update()
    {
        if (activeTarget == null)
            return;

        if (activeTarget.IsDead)
        {
            activeTarget = null;
            return;
        }

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer += 1f;
            activeTarget.TakeDamage(damagePerSecond);
        }
    }
}
