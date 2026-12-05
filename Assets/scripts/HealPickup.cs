using UnityEngine;

// DROPZONE: LAST STAND - World healing item pickup.
public class HealPickup : MonoBehaviour
{
    public HealItemData healItemData;
    [Min(1)] public int amount = 1;

    string cachedDisplayName;

    public string DisplayName
    {
        get
        {
            if (cachedDisplayName == null)
                cachedDisplayName = healItemData != null ? healItemData.itemName : "Heal Item";
            return cachedDisplayName;
        }
    }
}
