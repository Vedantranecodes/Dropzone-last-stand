using System;
using UnityEngine;

// DROPZONE: LAST STAND - Authoritative-style player health (reads no input directly).
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Min(1f)]
    public float maxHealth = 100f;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action<float> OnDamaged;
    public event Action OnDied;

    [Header("References (auto-cached if empty)")]
    public PlayerArmour playerArmour;

    PlayerController playerController;
    PlayerShooter playerShooter;
    PlayerPickup playerPickup;
    PlayerCombatInput combatInput;
    CharacterController characterController;
    HealingInventory healingInventory;

    #region Temporary Test Respawn
    [Header("Temporary Test Respawn")]
    public float respawnDelay = 3f;
    Vector3 spawnPosition;
    Quaternion spawnRotation;
    float respawnTimer;
    #endregion

    void Awake()
    {
        if (playerArmour == null)
            playerArmour = GetComponent<PlayerArmour>();

        playerController = GetComponent<PlayerController>();
        playerShooter = GetComponent<PlayerShooter>();
        playerPickup = GetComponent<PlayerPickup>();
        combatInput = GetComponent<PlayerCombatInput>();
        characterController = GetComponent<CharacterController>();
        healingInventory = GetComponent<HealingInventory>();

        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        ResetHealth();
    }

    void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    void Update()
    {
        #region Temporary Test Respawn
        if (IsDead)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
                RespawnAtStart();
        }
        #endregion
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        float healthDamage = playerArmour != null ? playerArmour.AbsorbDamage(amount) : amount;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - healthDamage);
        OnDamaged?.Invoke(healthDamage);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
            Die();
    }

    /// <summary>
    /// Restores up to 'amount' health without ever exceeding 'healCap' or 'maxHealth'.
    /// </summary>
    public void Heal(float amount, float healCap)
    {
        if (IsDead || amount <= 0f)
            return;

        float effectiveCap = Mathf.Min(healCap, maxHealth);
        if (CurrentHealth >= effectiveCap)
            return;

        CurrentHealth = Mathf.Min(effectiveCap, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        IsDead = false;
        CurrentHealth = maxHealth;
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    void Die()
    {
        IsDead = true;
        healingInventory?.CancelUse();

        #region Temporary Test Respawn
        SetGameplayEnabled(false);
        respawnTimer = respawnDelay;
        #endregion

        OnDied?.Invoke();
    }

    #region Temporary Test Respawn
    void RespawnAtStart()
    {
        if (characterController != null)
            characterController.enabled = false;

        transform.SetPositionAndRotation(spawnPosition, spawnRotation);

        if (characterController != null)
            characterController.enabled = true;

        playerArmour?.ClearArmour();
        ResetHealth();
        SetGameplayEnabled(true);
    }

    void SetGameplayEnabled(bool enabledState)
    {
        if (playerController != null) playerController.enabled = enabledState;
        if (playerShooter != null) playerShooter.enabled = enabledState;
        if (playerPickup != null) playerPickup.enabled = enabledState;
        if (combatInput != null) combatInput.enabled = enabledState;
    }
    #endregion
}
