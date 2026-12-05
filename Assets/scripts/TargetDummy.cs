using UnityEngine;

// DROPZONE: LAST STAND - Target dummy that flashes red on hit and respawns after 3 seconds.
[RequireComponent(typeof(Health))]
public class TargetDummy : MonoBehaviour
{
    [Header("Feedback & Respawn")]
    public Color hitFlashColor = Color.red;
    public float flashDuration = 0.12f;
    public float respawnDelay = 3f;

    Health health;
    Renderer dummyRenderer;
    Collider dummyCollider;
    MaterialPropertyBlock propertyBlock;
    Color baseColor = Color.white;
    int colorPropertyId;

    float flashTimer;
    float respawnTimer;
    bool isRespawning;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    void Awake()
    {
        health = GetComponent<Health>();
        dummyRenderer = GetComponentInChildren<Renderer>();
        dummyCollider = GetComponentInChildren<Collider>();
        propertyBlock = new MaterialPropertyBlock();

        if (dummyRenderer != null && dummyRenderer.sharedMaterial != null)
        {
            Material mat = dummyRenderer.sharedMaterial;
            if (mat.HasProperty(BaseColorId))
            {
                colorPropertyId = BaseColorId;
                baseColor = mat.GetColor(BaseColorId);
            }
            else
            {
                colorPropertyId = ColorId;
                baseColor = mat.HasProperty(ColorId) ? mat.GetColor(ColorId) : Color.white;
            }
        }
    }

    void OnEnable()
    {
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
    }

    void OnDisable()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
                SetColor(baseColor);
        }

        if (isRespawning)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
                Respawn();
        }
    }

    void HandleDamaged(float amount)
    {
        if (isRespawning) return;

        flashTimer = flashDuration;
        SetColor(hitFlashColor);
    }

    void HandleDied()
    {
        isRespawning = true;
        respawnTimer = respawnDelay;
        flashTimer = 0f;
        SetColor(baseColor);
        SetVisibleAndSolid(false);
    }

    void Respawn()
    {
        isRespawning = false;
        health.ResetHealth();
        SetColor(baseColor);
        SetVisibleAndSolid(true);
    }

    void SetVisibleAndSolid(bool active)
    {
        if (dummyRenderer != null)
            dummyRenderer.enabled = active;
        if (dummyCollider != null)
            dummyCollider.enabled = active;
    }

    void SetColor(Color color)
    {
        if (dummyRenderer == null || colorPropertyId == 0) return;

        dummyRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(colorPropertyId, color);
        dummyRenderer.SetPropertyBlock(propertyBlock);
    }
}
