using System;
using UnityEngine;

// DROPZONE: LAST STAND - Server-ready weapon ballistics & visual feedback (reads no input).
public class Weapon : MonoBehaviour
{
    public static event Action<Vector3> OnWeaponFired;
    public event Action OnFired;

    const int MaxTracerLines = 8;

    [Header("Setup")]
    public WeaponData weaponData;
    public Transform muzzlePoint;
    public Camera aimCamera;
    public LayerMask hitMask = ~0;

    [Header("Visual Feedback")]
    public float tracerDuration = 0.05f;
    public float tracerWidth = 0.03f;
    public Color tracerColor = new Color(1f, 0.85f, 0.3f, 1f);
    public Material tracerMaterial;
    public Material sparkMaterial;

    readonly LineRenderer[] tracerLines = new LineRenderer[MaxTracerLines];
    ParticleSystem sparkParticles;
    ThirdPersonCamera thirdPersonCamera;
    Transform ownerRoot;
    float nextFireTime;
    float tracerTimer;
    int activeTracerCount;

    // Pre-allocated raycast buffer to avoid per-shot GC allocations on mobile
    readonly RaycastHit[] hitBuffer = new RaycastHit[8];
    static readonly Vector3 ScreenCenter = new Vector3(0.5f, 0.5f, 0f);

    void Awake()
    {
        ownerRoot = transform.root;
        thirdPersonCamera = FindAnyObjectByType<ThirdPersonCamera>();

        if (aimCamera == null && Camera.main != null)
            aimCamera = Camera.main;

        SetupTracers();
        SetupHitSpark();
    }

    void Update()
    {
        if (tracerTimer > 0f)
        {
            tracerTimer -= Time.deltaTime;
            if (tracerTimer <= 0f)
                HideTracers();
        }
    }

    /// <summary>
    /// Legacy single-weapon fire helper; enforces WeaponData.fireRate directly.
    /// </summary>
    public bool Fire()
    {
        if (weaponData == null || Time.time < nextFireTime)
            return false;

        float fireInterval = weaponData.fireRate > 0f ? 1f / weaponData.fireRate : 0.1f;
        nextFireTime = Time.time + fireInterval;
        return FireWeapon(weaponData);
    }

    /// <summary>
    /// Fires one shot using the supplied WeaponData (pellets, spread, damage, tracers, recoil).
    /// Rate-limiting and ammo checks are handled by PlayerInventory.
    /// </summary>
    public bool FireWeapon(WeaponData data)
    {
        if (data == null)
            return false;

        if (aimCamera == null && Camera.main != null)
            aimCamera = Camera.main;
        if (aimCamera == null)
            return false;

        Ray aimRay = aimCamera.ViewportPointToRay(ScreenCenter);
        // Advance ray origin along camera forward to be level with the player (never hits behind player)
        float forwardOffset = Vector3.Dot(ownerRoot.position - aimRay.origin, aimRay.direction);
        if (forwardOffset > 0f)
            aimRay.origin += aimRay.direction * forwardOffset;

        Vector3 startPoint = muzzlePoint != null
            ? muzzlePoint.position
            : ownerRoot.position + Vector3.up * 0.35f + ownerRoot.forward * 0.4f;

        int pellets = Mathf.Max(1, data.pelletCount);
        HideTracers();
        activeTracerCount = Mathf.Min(pellets, MaxTracerLines);

        for (int i = 0; i < pellets; i++)
        {
            Vector3 dir = GetSpreadDirection(aimRay.direction, data.spreadAngle);
            Ray pelletRay = new Ray(aimRay.origin, dir);
            Vector3 endPoint = pelletRay.origin + dir * data.range;

            if (TryGetClosestHit(pelletRay, data.range, out RaycastHit closestHit))
            {
                endPoint = closestHit.point;

                if (closestHit.collider.TryGetComponent(out HitZone hitZone))
                {
                    hitZone.ApplyDamage(data.damage);
                }
                else
                {
                    IDamageable damageable = closestHit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null)
                        damageable.TakeDamage(data.damage);
                }

                PlayHitSpark(closestHit.point, closestHit.normal);
            }

            // Shorten tracer if an obstacle blocks the line from muzzle to hit point
            Vector3 muzzleToEnd = endPoint - startPoint;
            float tracerDist = muzzleToEnd.magnitude;
            if (tracerDist > 0.05f && TryGetClosestHit(new Ray(startPoint, muzzleToEnd / tracerDist), tracerDist - 0.02f, out RaycastHit blockHit))
                endPoint = blockHit.point;

            if (i < activeTracerCount)
                ShowTracerAt(i, startPoint, endPoint);
        }

        tracerTimer = tracerDuration;

        if (thirdPersonCamera == null)
            thirdPersonCamera = FindAnyObjectByType<ThirdPersonCamera>();
        if (thirdPersonCamera != null && data.recoilKick > 0f)
            thirdPersonCamera.AddRecoil(data.recoilKick);

        OnFired?.Invoke();
        OnWeaponFired?.Invoke(transform.position);
        return true;
    }

    Vector3 GetSpreadDirection(Vector3 baseDirection, float spreadAngleDegrees)
    {
        if (spreadAngleDegrees <= 0f)
            return baseDirection;

        Vector2 randomCone = UnityEngine.Random.insideUnitCircle * spreadAngleDegrees;
        Quaternion spreadRot = Quaternion.AngleAxis(randomCone.x, aimCamera.transform.up)
                             * Quaternion.AngleAxis(randomCone.y, aimCamera.transform.right);
        return spreadRot * baseDirection;
    }

    bool TryGetClosestHit(Ray ray, float maxDistance, out RaycastHit closestHit)
    {
        int hitCount = Physics.RaycastNonAlloc(
            ray,
            hitBuffer,
            maxDistance,
            hitMask,
            QueryTriggerInteraction.Ignore);

        float closestDistance = float.MaxValue;
        int closestIndex = -1;

        for (int i = 0; i < hitCount; i++)
        {
            if (hitBuffer[i].collider is CharacterController)
                continue;

            Transform hitTransform = hitBuffer[i].transform;
            if (hitTransform == ownerRoot || hitTransform.IsChildOf(ownerRoot))
                continue;

            if (hitBuffer[i].distance < closestDistance)
            {
                closestDistance = hitBuffer[i].distance;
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

    void ShowTracerAt(int index, Vector3 start, Vector3 end)
    {
        LineRenderer line = tracerLines[index];
        if (line == null) return;

        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.enabled = true;
    }

    void HideTracers()
    {
        for (int i = 0; i < MaxTracerLines; i++)
        {
            if (tracerLines[i] != null && tracerLines[i].enabled)
                tracerLines[i].enabled = false;
        }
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

    void SetupTracers()
    {
        Material sharedMat = tracerMaterial;
        if (sharedMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                sharedMat = new Material(shader);
                sharedMat.color = tracerColor;
            }
        }

        for (int i = 0; i < MaxTracerLines; i++)
        {
            GameObject tracerGo = new GameObject("TracerLine_" + i);
            tracerGo.transform.SetParent(transform, false);

            LineRenderer line = tracerGo.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = tracerWidth;
            line.endWidth = tracerWidth * 0.5f;
            line.startColor = tracerColor;
            line.endColor = tracerColor;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            if (sharedMat != null)
                line.sharedMaterial = sharedMat;

            tracerLines[i] = line;
        }
    }

    void SetupHitSpark()
    {
        GameObject sparkGo = new GameObject("HitSparkPool");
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
        main.maxParticles = 64;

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
