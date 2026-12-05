using System;
using UnityEngine;

// DROPZONE: LAST STAND - Scans every 0.1s for nearby pickups and collects the nearest item.
public class PlayerPickup : MonoBehaviour
{
    [Header("References")]
    public PlayerInventory inventory;
    public PlayerArmour playerArmour;
    public HealingInventory healingInventory;

    [Header("Scan Settings")]
    public float pickupRadius = 2.5f;
    public float scanInterval = 0.1f;
    public LayerMask pickupMask = ~0;

    public event Action<string> OnPromptChanged;

    readonly Collider[] overlapBuffer = new Collider[16];
    float scanTimer;

    WeaponPickup nearestWeapon;
    AmmoPickup nearestAmmo;
    ArmourPickup nearestArmour;
    HealPickup nearestHeal;
    string currentPrompt = string.Empty;

    void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
        if (playerArmour == null)
            playerArmour = GetComponent<PlayerArmour>();
        if (healingInventory == null)
            healingInventory = GetComponent<HealingInventory>();
    }

    void Update()
    {
        scanTimer += Time.deltaTime;
        if (scanTimer >= scanInterval)
        {
            scanTimer = 0f;
            ScanForPickups();
        }
    }

    /// <summary>
    /// Collects the nearest pickup currently in range.
    /// </summary>
    public void TryPickup()
    {
        if (nearestWeapon != null && nearestWeapon.weaponData != null && inventory != null)
        {
            WeaponData dropped = inventory.AddWeapon(
                nearestWeapon.weaponData,
                nearestWeapon.storedMagazine,
                out int droppedMag);

            Destroy(nearestWeapon.gameObject);
            nearestWeapon = null;

            if (dropped != null && dropped.pickupPrefab != null)
            {
                Vector3 dropPos = transform.position + transform.forward * 1.1f;
                dropPos.y = Mathf.Max(0.25f, transform.position.y - 0.75f);

                GameObject droppedObj = Instantiate(dropped.pickupPrefab, dropPos, Quaternion.identity);
                if (droppedObj.TryGetComponent(out WeaponPickup droppedPickup))
                    droppedPickup.storedMagazine = droppedMag;
            }

            ScanForPickups();
            return;
        }

        if (nearestAmmo != null && nearestAmmo.ammoData != null && inventory != null)
        {
            int added = inventory.AddAmmo(nearestAmmo.ammoData.ammoType, nearestAmmo.ammoData.amount);
            if (added > 0)
            {
                Destroy(nearestAmmo.gameObject);
                nearestAmmo = null;
                ScanForPickups();
            }
            return;
        }

        if (nearestArmour != null && nearestArmour.armourData != null && playerArmour != null)
        {
            bool canEquip = playerArmour.EquippedArmour == null
                         || nearestArmour.armourData.level > playerArmour.EquippedArmour.level;

            if (canEquip)
            {
                playerArmour.Equip(nearestArmour.armourData, nearestArmour.remainingDurability);
                Destroy(nearestArmour.gameObject);
                nearestArmour = null;
                ScanForPickups();
            }
            // Otherwise leave lower/equal-level vest on the ground.
            return;
        }

        if (nearestHeal != null && nearestHeal.healItemData != null && healingInventory != null)
        {
            int added = healingInventory.AddItem(nearestHeal.healItemData, nearestHeal.amount);
            if (added > 0)
            {
                Destroy(nearestHeal.gameObject);
                nearestHeal = null;
                ScanForPickups();
            }
            // If already at carry cap (added == 0), leave on the ground.
        }
    }

    void ScanForPickups()
    {
        nearestWeapon = null;
        nearestAmmo = null;
        nearestArmour = null;
        nearestHeal = null;

        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            pickupRadius,
            overlapBuffer,
            pickupMask,
            QueryTriggerInteraction.Collide);

        float closestDistSqr = float.MaxValue;
        Vector3 origin = transform.position;

        for (int i = 0; i < count; i++)
        {
            Collider col = overlapBuffer[i];
            if (col == null) continue;

            float distSqr = (col.transform.position - origin).sqrMagnitude;
            if (distSqr >= closestDistSqr) continue;

            if (col.TryGetComponent(out WeaponPickup wp) && wp.weaponData != null)
            {
                closestDistSqr = distSqr;
                nearestWeapon = wp;
                nearestAmmo = null;
                nearestArmour = null;
                nearestHeal = null;
            }
            else if (col.TryGetComponent(out AmmoPickup ap) && ap.ammoData != null)
            {
                closestDistSqr = distSqr;
                nearestAmmo = ap;
                nearestWeapon = null;
                nearestArmour = null;
                nearestHeal = null;
            }
            else if (col.TryGetComponent(out ArmourPickup ar) && ar.armourData != null)
            {
                closestDistSqr = distSqr;
                nearestArmour = ar;
                nearestWeapon = null;
                nearestAmmo = null;
                nearestHeal = null;
            }
            else if (col.TryGetComponent(out HealPickup hp) && hp.healItemData != null)
            {
                closestDistSqr = distSqr;
                nearestHeal = hp;
                nearestWeapon = null;
                nearestAmmo = null;
                nearestArmour = null;
            }
        }

        string nextPrompt = string.Empty;
        if (nearestWeapon != null)
            nextPrompt = "Pick up: " + nearestWeapon.DisplayName;
        else if (nearestAmmo != null)
            nextPrompt = "Pick up: " + nearestAmmo.DisplayName;
        else if (nearestArmour != null)
            nextPrompt = "Pick up: " + nearestArmour.DisplayName;
        else if (nearestHeal != null)
            nextPrompt = "Pick up: " + nearestHeal.DisplayName;

        if (nextPrompt != currentPrompt)
        {
            currentPrompt = nextPrompt;
            OnPromptChanged?.Invoke(currentPrompt);
        }
    }
}
