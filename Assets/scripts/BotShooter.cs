using System;
using UnityEngine;

// DROPZONE: LAST STAND - Handles bot hitscan burst firing, reload pauses, and tracers (no decisions).
public class BotShooter : MonoBehaviour
{
    public event Action OnFired;
    public bool IsReloading => isReloading;
    [Header("Setup")]
    public Transform muzzlePoint;
    public LayerMask hitMask = ~0;

    [Header("Visual Feedback")]
    public float tracerDuration = 0.05f;
    public float tracerWidth = 0.03f;
    public Color tracerColor = new Color(1f, 0.85f, 0.3f, 1f);
    public Material tracerMaterial;
    public Material sparkMaterial;

    WeaponData weaponData;
    BotProfile profile;
    Transform ownerRoot;

    LineRenderer tracerLine;
    ParticleSystem sparkParticles;
    readonly RaycastHit[] hitBuffer = new RaycastHit[8];

    int currentMagazine;
    int burstRemaining;
    float nextShotTime;
    float burstPauseTimer;
    float reloadTimer;
    bool isReloading;
    float tracerTimer;

    void Awake()
    {
        ownerRoot = transform.root;
        SetupTracer();
        SetupHitSpark();
    }

    void Update()
    {
        if (tracerTimer > 0f)
        {
            tracerTimer -= Time.deltaTime;
            if (tracerTimer <= 0f && tracerLine != null)
                tracerLine.enabled = false;
        }
    }

    GameObject spawnedHeldModel;

    public void Configure(BotProfile botProfile)
    {
        profile = botProfile;
        weaponData = botProfile != null ? botProfile.weaponData : null;
        SetupHeldWeaponModel();
        ResetShooter();
    }

    void SetupHeldWeaponModel()
    {
        if (spawnedHeldModel != null)
        {
            Destroy(spawnedHeldModel);
            spawnedHeldModel = null;
        }

        if (weaponData == null || weaponData.heldModelPrefab == null)
            return;

        Animator anim = GetComponentInChildren<Animator>();
        if (anim == null || !anim.isHuman)
            return;

        Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
        if (rightHand == null)
            return;

        Transform socket = rightHand.Find("WeaponSocket");
        if (socket == null)
        {
            GameObject socketGo = new GameObject("WeaponSocket");
            socketGo.transform.SetParent(rightHand, false);
            socket = socketGo.transform;
        }

        spawnedHeldModel = Instantiate(weaponData.heldModelPrefab, socket, false);
        Transform muzzle = spawnedHeldModel.transform.Find("MuzzlePoint");
        if (muzzle != null)
            muzzlePoint = muzzle;
    }

    public void ResetShooter()
    {
        currentMagazine = weaponData != null ? weaponData.magazineSize : 0;
        burstRemaining = profile != null ? profile.burstLength : 3;
        isReloading = false;
        reloadTimer = 0f;
        burstPauseTimer = 0f;
        nextShotTime = 0f;
    }

    public void TickBurstFire(Vector3 targetChestPosition, bool hasLineOfSight)
    {
        if (weaponData == null || profile == null)
            return;

        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                isReloading = false;
                currentMagazine = weaponData.magazineSize;
                burstRemaining = profile.burstLength;
            }
            return;
        }

        if (burstPauseTimer > 0f)
        {
            burstPauseTimer -= Time.deltaTime;
            if (burstPauseTimer <= 0f)
                burstRemaining = profile.burstLength;
            return;
        }

        if (!hasLineOfSight || Time.time < nextShotTime)
            return;

        FireOneShot(targetChestPosition);

        currentMagazine--;
        if (currentMagazine <= 0)
        {
            isReloading = true;
            reloadTimer = Mathf.Max(0.8f, weaponData.reloadTime);
            return;
        }

        burstRemaining--;
        if (burstRemaining <= 0)
        {
            burstPauseTimer = profile.burstPause;
            return;
        }

        float fireInterval = weaponData.fireRate > 0f ? 1f / weaponData.fireRate : 0.15f;
        nextShotTime = Time.time + fireInterval;
    }

    void FireOneShot(Vector3 targetChestPosition)
    {
        Vector3 startPoint = muzzlePoint != null
            ? muzzlePoint.position
            : transform.position + Vector3.up * 1.25f + transform.forward * 0.6f;

        Vector3 toTarget = targetChestPosition - startPoint;
        float distance = toTarget.magnitude;
        Vector3 baseDir = distance > 0.001f ? toTarget / distance : transform.forward;

        // Aim error increases with lower accuracy and longer distance
        float maxErrorDegrees = Mathf.Lerp(11f, 0.8f, profile.accuracy) * Mathf.Clamp(distance / 20f, 0.6f, 1.8f);
        Vector2 spread = UnityEngine.Random.insideUnitCircle * maxErrorDegrees;
        Quaternion spreadRot = Quaternion.AngleAxis(spread.x, transform.up) * Quaternion.AngleAxis(spread.y, transform.right);
        Vector3 shotDir = spreadRot * baseDir;

        Vector3 endPoint = startPoint + shotDir * weaponData.range;

        if (TryGetClosestHit(startPoint, shotDir, weaponData.range, out RaycastHit closestHit))
        {
            endPoint = closestHit.point;

            if (closestHit.collider.TryGetComponent(out HitZone hitZone))
            {
                hitZone.ApplyDamage(weaponData.damage);
            }
            else
            {
                IDamageable damageable = closestHit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                    damageable.TakeDamage(weaponData.damage);
            }

            PlayHitSpark(closestHit.point, closestHit.normal);
        }

        ShowTracer(startPoint, endPoint);
        OnFired?.Invoke();
    }

    bool TryGetClosestHit(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit closestHit)
    {
        int hitCount = Physics.RaycastNonAlloc(
            origin,
            direction,
            hitBuffer,
            maxDistance,
            hitMask,
            QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        int closestIndex = -1;

        for (int i = 0; i < hitCount; i++)
        {
            if (hitBuffer[i].collider is CharacterController)
                continue;

            Transform hitTransform = hitBuffer[i].transform;
            if (hitTransform == ownerRoot || hitTransform.IsChildOf(ownerRoot))
                continue;

            if (hitBuffer[i].distance < closestDist)
            {
                closestDist = hitBuffer[i].distance;
                closestIndex = i;
            }
        }

        if (closestIndex >= 0)
        {
            closestHit = hitBuffer[closestIndex];
            return true;
        }

        closestHit = default;
        return false;
    }

    void ShowTracer(Vector3 start, Vector3 end)
    {
        if (tracerLine == null) return;

        tracerLine.SetPosition(0, start);
        tracerLine.SetPosition(1, end);
        tracerLine.enabled = true;
        tracerTimer = tracerDuration;
    }

    void PlayHitSpark(Vector3 point, Vector3 normal)
    {
        if (sparkParticles == null) return;

        Transform sparkTransform = sparkParticles.transform;
        sparkTransform.position = point;
        sparkTransform.rotation = normal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(normal)
            : Quaternion.identity;

        sparkParticles.Emit(6);
    }

    void SetupTracer()
    {
        GameObject tracerGo = new GameObject("BotTracerLine");
        tracerGo.transform.SetParent(transform, false);

        tracerLine = tracerGo.AddComponent<LineRenderer>();
        tracerLine.positionCount = 2;
        tracerLine.useWorldSpace = true;
        tracerLine.startWidth = tracerWidth;
        tracerLine.endWidth = tracerWidth * 0.5f;
        tracerLine.startColor = tracerColor;
        tracerLine.endColor = tracerColor;
        tracerLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracerLine.receiveShadows = false;
        tracerLine.enabled = false;

        if (tracerMaterial != null)
        {
            tracerLine.sharedMaterial = tracerMaterial;
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = tracerColor;
                tracerLine.sharedMaterial = mat;
            }
        }
    }

    void SetupHitSpark()
    {
        GameObject sparkGo = new GameObject("BotHitSparkPool");
        sparkGo.transform.SetParent(transform, false);

        sparkParticles = sparkGo.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = sparkParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 0.16f;
        main.startSpeed = 4.5f;
        main.startSize = 0.08f;
        main.startColor = new Color(1f, 0.75f, 0.2f, 1f);
        main.gravityModifier = 0.4f;
        main.maxParticles = 32;

        ParticleSystem.EmissionModule emission = sparkParticles.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = sparkParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.02f;

        ParticleSystemRenderer psRenderer = sparkGo.GetComponent<ParticleSystemRenderer>();
        if (sparkMaterial != null)
        {
            psRenderer.sharedMaterial = sparkMaterial;
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = new Color(1f, 0.8f, 0.3f, 1f);
                psRenderer.sharedMaterial = mat;
            }
        }
    }
}
