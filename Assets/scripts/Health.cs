using System;
using UnityEngine;

// DROPZONE: LAST STAND - Reusable health component implementing IDamageable.
public class Health : MonoBehaviour, IDamageable
{
    [Min(1f)]
    public float maxHealth = 100f;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    public event Action OnDied;
    public event Action<float> OnDamaged;

    void Awake()
    {
        ResetHealth();
    }

    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        IsDead = false;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        OnDamaged?.Invoke(amount);

        if (CurrentHealth <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
    }
}
