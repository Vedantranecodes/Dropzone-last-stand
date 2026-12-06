using UnityEngine;

// DROPZONE: LAST STAND - Body hit zone collider that multiplies damage and forwards to Health.
public class HitZone : MonoBehaviour
{
    [Min(0.1f)]
    public float damageMultiplier = 1f;

    IDamageable ownerDamageable;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ConfigureLayerCollisions()
    {
        int hitZoneLayer = LayerMask.NameToLayer("HitZone");
        if (hitZoneLayer < 0) return;

        // Prevent CharacterController / Default colliders from physically colliding with HitZones
        Physics.IgnoreLayerCollision(0, hitZoneLayer, true);
        Physics.IgnoreLayerCollision(hitZoneLayer, hitZoneLayer, true);
    }

    void Awake()
    {
        ownerDamageable = GetComponentInParent<IDamageable>();
    }

    public void ApplyDamage(float baseDamage)
    {
        if (ownerDamageable == null || baseDamage <= 0f)
            return;

        ownerDamageable.TakeDamage(baseDamage * damageMultiplier);
    }
}
