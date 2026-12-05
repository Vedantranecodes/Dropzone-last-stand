using UnityEngine;

// DROPZONE: LAST STAND - World body armour pickup item.
public class ArmourPickup : MonoBehaviour
{
    public ArmourData armourData;
    [HideInInspector] public float remainingDurability = -1f;

    string cachedDisplayName;

    public string DisplayName
    {
        get
        {
            if (cachedDisplayName == null)
                cachedDisplayName = armourData != null ? $"{armourData.armourName} (Lv.{armourData.level})" : "Armour";
            return cachedDisplayName;
        }
    }
}
