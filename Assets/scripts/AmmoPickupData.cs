using UnityEngine;

// DROPZONE: LAST STAND - Data container for world ammo pickups.
[CreateAssetMenu(fileName = "NewAmmoPickupData", menuName = "Dropzone/Ammo Pickup Data")]
public class AmmoPickupData : ScriptableObject
{
    public AmmoType ammoType = AmmoType.Medium;
    [Min(1)] public int amount = 30;
}
