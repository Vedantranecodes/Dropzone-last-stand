using UnityEngine;

// DROPZONE: LAST STAND - World ammo pickup item.
public class AmmoPickup : MonoBehaviour
{
    public AmmoPickupData ammoData;

    string cachedDisplayName;

    public string DisplayName
    {
        get
        {
            if (cachedDisplayName == null)
                cachedDisplayName = ammoData != null ? $"{ammoData.amount} {ammoData.ammoType} Ammo" : "Ammo";
            return cachedDisplayName;
        }
    }
}
