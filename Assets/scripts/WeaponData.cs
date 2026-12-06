using UnityEngine;

// DROPZONE: LAST STAND - Weapon firing behaviour.
public enum FireMode
{
    Auto,
    Semi
}

// DROPZONE: LAST STAND - Data container for weapon stats.
[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Dropzone/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Identity")]
    public string weaponName = "Ranger AR";
    public FireMode fireMode = FireMode.Auto;
    public AmmoType ammoType = AmmoType.Medium;
    [Tooltip("0 = Unarmed, 1 = Rifle/AR, 2 = SMG, 3 = Shotgun")]
    public int weaponType = 1;

    [Header("Combat Stats")]
    [Min(0f)] public float damage = 24f;
    [Tooltip("Shots per second.")]
    [Min(0.1f)] public float fireRate = 8f;
    [Min(1f)] public float range = 100f;
    [Min(1)] public int pelletCount = 1;
    [Tooltip("Random spread cone half-angle in degrees.")]
    [Min(0f)] public float spreadAngle = 1f;
    [Tooltip("Vertical camera kick per shot in degrees.")]
    [Min(0f)] public float recoilKick = 1f;

    [Header("Ammo & Reload")]
    [Min(1)] public int magazineSize = 30;
    [Min(0f)] public float reloadTime = 2f;

    [Header("Prefabs")]
    public GameObject pickupPrefab;
    public GameObject heldModelPrefab;
}
