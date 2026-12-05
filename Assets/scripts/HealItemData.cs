using UnityEngine;

// DROPZONE: LAST STAND - Data container for consumable healing items.
[CreateAssetMenu(fileName = "NewHealItemData", menuName = "Dropzone/Heal Item Data")]
public class HealItemData : ScriptableObject
{
    public string itemName = "Wrap";
    [Min(0.1f)] public float useTime = 3f;
    [Min(1f)] public float healAmount = 15f;
    [Min(1f)] public float healCap = 75f;
    [Min(1)] public int maxCarry = 10;
    public GameObject pickupPrefab;
}
