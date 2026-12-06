using System;
using UnityEngine;
using UnityEngine.AI;

// DROPZONE: LAST STAND - Pure visual animator driven solely by existing gameplay state.
public class PlayerAnimator : MonoBehaviour
{
    [Header("References (auto-cached if empty)")]
    public Animator animator;

    [Header("Smoothing")]
    public float dampTime = 0.1f;
    public float upperBodyLayerBlendSpeed = 10f;
    public float fallbackMaxRunSpeed = 5f;
    public float footstepInterval = 0.42f;

    public event Action<Vector3> OnFootstep;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int MoveXHash = Animator.StringToHash("MoveX");
    static readonly int MoveYHash = Animator.StringToHash("MoveY");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
    static readonly int IsReloadingHash = Animator.StringToHash("IsReloading");
    static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    static readonly int WeaponTypeHash = Animator.StringToHash("WeaponType");
    static readonly int FireHash = Animator.StringToHash("Fire");
    static readonly int HitHash = Animator.StringToHash("Hit");

    CharacterController characterController;
    PlayerController playerController;
    PlayerInventory playerInventory;
    PlayerHealth playerHealth;
    Weapon playerWeapon;

    NavMeshAgent navAgent;
    BotBrain botBrain;
    BotShooter botShooter;
    Health genericHealth;

    bool wasDead;
    float upperBodyWeight;
    float footstepTimer;

    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
        playerInventory = GetComponent<PlayerInventory>();
        playerHealth = GetComponent<PlayerHealth>();
        playerWeapon = GetComponent<Weapon>();

        navAgent = GetComponent<NavMeshAgent>();
        botBrain = GetComponent<BotBrain>();
        botShooter = GetComponent<BotShooter>();
        genericHealth = GetComponent<Health>();

        if (animator != null)
            animator.applyRootMotion = false;
    }

    void OnEnable()
    {
        if (playerWeapon != null)
            playerWeapon.OnFired += PlayFire;
        if (playerHealth != null)
            playerHealth.OnDamaged += HandleDamaged;

        if (botShooter != null)
            botShooter.OnFired += PlayFire;
        if (genericHealth != null)
            genericHealth.OnDamaged += HandleDamaged;
    }

    void OnDisable()
    {
        if (playerWeapon != null)
            playerWeapon.OnFired -= PlayFire;
        if (playerHealth != null)
            playerHealth.OnDamaged -= HandleDamaged;

        if (botShooter != null)
            botShooter.OnFired -= PlayFire;
        if (genericHealth != null)
            genericHealth.OnDamaged -= HandleDamaged;
    }

    void Update()
    {
        if (animator == null)
            return;

        bool isDead = GetIsDead();
        if (wasDead && !isDead)
        {
            // Recover cleanly after temporary test respawn
            animator.Rebind();
            animator.Update(0f);
        }
        wasDead = isDead;

        Vector3 velocity = GetWorldVelocity();
        bool isGrounded = GetIsGrounded();

        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 localHoriz = transform.InverseTransformDirection(horizontal);

        float maxRunSpeed = GetMaxRunSpeed();
        float normX = Mathf.Clamp(localHoriz.x / maxRunSpeed, -1f, 1f);
        float normY = Mathf.Clamp(localHoriz.z / maxRunSpeed, -1f, 1f);
        float speedNorm = Mathf.Clamp01(horizontal.magnitude / maxRunSpeed);

        animator.SetFloat(SpeedHash, isDead ? 0f : speedNorm, dampTime, Time.deltaTime);
        animator.SetFloat(MoveXHash, isDead ? 0f : normX, dampTime, Time.deltaTime);
        animator.SetFloat(MoveYHash, isDead ? 0f : normY, dampTime, Time.deltaTime);
        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetFloat(VerticalVelocityHash, velocity.y);
        animator.SetBool(IsReloadingHash, GetIsReloading());
        animator.SetBool(IsDeadHash, isDead);

        int weaponType = GetWeaponType();
        animator.SetInteger(WeaponTypeHash, weaponType);

        // Upper-body aim/fire/reload layer active only when alive and holding a weapon
        if (animator.layerCount > 1)
        {
            float targetWeight = (!isDead && weaponType > 0) ? 1f : 0f;
            upperBodyWeight = Mathf.MoveTowards(upperBodyWeight, targetWeight, upperBodyLayerBlendSpeed * Time.deltaTime);
            animator.SetLayerWeight(1, upperBodyWeight);
        }

        // Footstep event hook while grounded and moving
        if (!isDead && isGrounded && speedNorm > 0.2f)
        {
            footstepTimer -= Time.deltaTime * Mathf.Lerp(0.75f, 1.35f, speedNorm);
            if (footstepTimer <= 0f)
            {
                footstepTimer = footstepInterval;
                TriggerFootstep();
            }
        }
        else
        {
            footstepTimer = 0.1f;
        }
    }

    public void PlayFire()
    {
        if (animator != null)
            animator.SetTrigger(FireHash);
    }

    public void PlayHit()
    {
        if (animator != null)
            animator.SetTrigger(HitHash);
    }

    public void TriggerFootstep()
    {
        OnFootstep?.Invoke(transform.position);
    }

    void HandleDamaged(float amount)
    {
        if (!GetIsDead())
            PlayHit();
    }

    Vector3 GetWorldVelocity()
    {
        if (characterController != null)
            return characterController.velocity;
        if (navAgent != null && navAgent.enabled)
            return navAgent.velocity;
        return Vector3.zero;
    }

    bool GetIsGrounded()
    {
        if (characterController != null)
            return characterController.isGrounded;
        return true;
    }

    float GetMaxRunSpeed()
    {
        if (playerController != null && playerController.moveSpeed > 0.1f)
            return playerController.moveSpeed;
        if (botBrain != null && botBrain.profile != null && botBrain.profile.runSpeed > 0.1f)
            return botBrain.profile.runSpeed;
        return fallbackMaxRunSpeed;
    }

    bool GetIsReloading()
    {
        if (playerInventory != null)
            return playerInventory.IsReloading;
        if (botShooter != null)
            return botShooter.IsReloading;
        return false;
    }

    bool GetIsDead()
    {
        if (playerHealth != null)
            return playerHealth.IsDead;
        if (genericHealth != null)
            return genericHealth.IsDead;
        return false;
    }

    int GetWeaponType()
    {
        if (playerInventory != null)
            return playerInventory.ActiveWeapon != null ? playerInventory.ActiveWeapon.weaponType : 0;
        if (botBrain != null && botBrain.profile != null && botBrain.profile.weaponData != null)
            return botBrain.profile.weaponData.weaponType;
        return 0;
    }
}
