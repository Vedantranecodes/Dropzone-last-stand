using UnityEngine;

// DROPZONE: LAST STAND - Data container for body armour vests.
[CreateAssetMenu(fileName = "NewArmourData", menuName = "Dropzone/Armour Data")]
public class ArmourData : ScriptableObject
{
    public string armourName = "Light Vest";
    [Min(1)] public int level = 1;
    [Range(0f, 100f)] public float damageAbsorbPercent = 30f;
    [Min(1f)] public float maxDurability = 80f;
    public GameObject pickupPrefab;
}
