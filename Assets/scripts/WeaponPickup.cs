using UnityEngine;

// DROPZONE: LAST STAND - World weapon pickup item.
public class WeaponPickup : MonoBehaviour
{
    public WeaponData weaponData;
    [HideInInspector] public int storedMagazine = -1;

    public string DisplayName => weaponData != null ? weaponData.weaponName : "Weapon";
}
