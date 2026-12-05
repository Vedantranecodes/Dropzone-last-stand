using UnityEngine;

// DROPZONE: LAST STAND - Behaviour and combat stats for an AI bot tier.
[CreateAssetMenu(fileName = "NewBotProfile", menuName = "Dropzone/Bot Profile")]
public class BotProfile : ScriptableObject
{
    [Header("Identity & Vitals")]
    public string displayName = "Regular";
    [Min(1f)] public float maxHealth = 100f;

    [Header("Movement")]
    [Min(0.5f)] public float walkSpeed = 2.4f;
    [Min(1f)] public float runSpeed = 4.6f;

    [Header("Perception")]
    [Min(1f)] public float sightRange = 28f;
    [Range(10f, 180f)] public float sightAngle = 95f;
    [Min(0f)] public float hearingRange = 24f;
    [Min(0f)] public float reactionTime = 0.45f;

    [Header("Combat")]
    [Min(1f)] public float attackRange = 22f;
    [Range(0f, 1f)] public float accuracy = 0.6f;
    [Min(1)] public int burstLength = 4;
    [Min(0.1f)] public float burstPause = 1.0f;
    public WeaponData weaponData;
}
