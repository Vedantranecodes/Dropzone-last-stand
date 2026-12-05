using System;
using UnityEngine;

// DROPZONE: LAST STAND - Holds 2 weapon slots and per-type ammo reserves (no input).
public class PlayerInventory : MonoBehaviour
{
    public const int SlotCount = 2;

    [Serializable]
    public struct WeaponSlot
    {
        public WeaponData weapon;
        public int currentMagazine;
    }

    [Header("References")]
    public Weapon weaponRunner;
    public HealingInventory healingInventory;

    [Header("Starting Loadout")]
    public WeaponData startingWeapon;
    public int startingLightAmmo = 60;
    public int startingMediumAmmo = 60;
    public int startingShellsAmmo = 15;

    [Header("Ammo Carry Caps")]
    public int maxLightAmmo = 180;
    public int maxMediumAmmo = 150;
    public int maxShellsAmmo = 40;

    readonly WeaponSlot[] slots = new WeaponSlot[SlotCount];
    readonly int[] ammoReserves = new int[3];

    public int ActiveSlotIndex { get; private set; }
    public WeaponData ActiveWeapon => slots[ActiveSlotIndex].weapon;
    public int ActiveMagazine => slots[ActiveSlotIndex].currentMagazine;
    public int ActiveReserve => ActiveWeapon != null ? GetReserveAmmo(ActiveWeapon.ammoType) : 0;
    public bool IsReloading { get; private set; }

    public event Action<int, int> OnAmmoChanged;
    public event Action<WeaponData> OnWeaponChanged;
    public event Action OnReloadStarted;
    public event Action OnReloadFinished;

    float nextFireTime;
    float reloadTimer;

    void Awake()
    {
        if (weaponRunner == null)
            weaponRunner = GetComponent<Weapon>();
        if (healingInventory == null)
            healingInventory = GetComponent<HealingInventory>();

        ammoReserves[(int)AmmoType.Light] = Mathf.Clamp(startingLightAmmo, 0, maxLightAmmo);
        ammoReserves[(int)AmmoType.Medium] = Mathf.Clamp(startingMediumAmmo, 0, maxMediumAmmo);
        ammoReserves[(int)AmmoType.Shells] = Mathf.Clamp(startingShellsAmmo, 0, maxShellsAmmo);

        if (startingWeapon != null)
        {
            slots[0].weapon = startingWeapon;
            slots[0].currentMagazine = startingWeapon.magazineSize;
        }
    }

    void Start()
    {
        NotifyAllChanged();
    }

    void Update()
    {
        if (!IsReloading)
            return;

        reloadTimer -= Time.deltaTime;
        if (reloadTimer <= 0f)
            CompleteReload();
    }

    /// <summary>
    /// Attempts to fire the active weapon (defaults to fresh trigger press).
    /// </summary>
    public bool TryFire()
    {
        return TryFire(true);
    }

    /// <summary>
    /// Attempts to fire the active weapon, respecting fireMode, fireRate, and magazine count.
    /// </summary>
    public bool TryFire(bool isInitialPress)
    {
        WeaponData active = slots[ActiveSlotIndex].weapon;
        if (active == null || weaponRunner == null)
            return false;

        if (isInitialPress)
            healingInventory?.CancelUse();

        if (active.fireMode == FireMode.Semi && !isInitialPress)
            return false;

        if (IsReloading)
            return false;

        if (Time.time < nextFireTime)
            return false;

        if (slots[ActiveSlotIndex].currentMagazine <= 0)
        {
            if (isInitialPress)
                StartReload();
            return false;
        }

        if (!weaponRunner.FireWeapon(active))
            return false;

        slots[ActiveSlotIndex].currentMagazine--;
        float interval = active.fireRate > 0f ? 1f / active.fireRate : 0.1f;
        nextFireTime = Time.time + interval;

        OnAmmoChanged?.Invoke(ActiveMagazine, ActiveReserve);
        return true;
    }

    public void StartReload()
    {
        if (IsReloading)
            return;

        WeaponData active = slots[ActiveSlotIndex].weapon;
        if (active == null)
            return;

        if (slots[ActiveSlotIndex].currentMagazine >= active.magazineSize)
            return;

        if (GetReserveAmmo(active.ammoType) <= 0)
            return;

        IsReloading = true;
        reloadTimer = active.reloadTime;
        OnReloadStarted?.Invoke();
    }

    public void CancelReload()
    {
        if (!IsReloading)
            return;

        IsReloading = false;
        reloadTimer = 0f;
        OnReloadFinished?.Invoke();
    }

    public void SwitchToSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SlotCount || slotIndex == ActiveSlotIndex)
            return;

        CancelReload();
        healingInventory?.CancelUse();
        ActiveSlotIndex = slotIndex;
        NotifyAllChanged();
    }

    public void SwitchNext()
    {
        SwitchToSlot((ActiveSlotIndex + 1) % SlotCount);
    }

    /// <summary>
    /// Adds a weapon into an empty slot, or replaces the active slot and returns the dropped WeaponData.
    /// </summary>
    public WeaponData AddWeapon(WeaponData newWeapon)
    {
        return AddWeapon(newWeapon, -1, out _);
    }

    /// <summary>
    /// Adds a weapon with an explicit magazine count (or -1 for full mag), outputting any dropped weapon's mag.
    /// </summary>
    public WeaponData AddWeapon(WeaponData newWeapon, int initialMagazine, out int droppedMagazine)
    {
        droppedMagazine = 0;
        if (newWeapon == null)
            return null;

        int magCount = initialMagazine >= 0
            ? Mathf.Min(initialMagazine, newWeapon.magazineSize)
            : newWeapon.magazineSize;

        // Fill an empty slot first
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i].weapon == null)
            {
                slots[i].weapon = newWeapon;
                slots[i].currentMagazine = magCount;

                // Equip automatically if current slot was empty
                if (slots[ActiveSlotIndex].weapon == null)
                    ActiveSlotIndex = i;

                NotifyAllChanged();
                return null;
            }
        }

        // Both slots full: replace active weapon and return old one to drop
        CancelReload();
        WeaponData oldWeapon = slots[ActiveSlotIndex].weapon;
        droppedMagazine = slots[ActiveSlotIndex].currentMagazine;

        slots[ActiveSlotIndex].weapon = newWeapon;
        slots[ActiveSlotIndex].currentMagazine = magCount;
        NotifyAllChanged();
        return oldWeapon;
    }

    /// <summary>
    /// Adds ammo up to the type cap; returns the amount actually added (0 if already full).
    /// </summary>
    public int AddAmmo(AmmoType ammoType, int amount)
    {
        if (amount <= 0)
            return 0;

        int index = (int)ammoType;
        int cap = GetAmmoCap(ammoType);
        int space = cap - ammoReserves[index];
        if (space <= 0)
            return 0;

        int added = Mathf.Min(space, amount);
        ammoReserves[index] += added;

        if (ActiveWeapon != null && ActiveWeapon.ammoType == ammoType)
            OnAmmoChanged?.Invoke(ActiveMagazine, ActiveReserve);

        return added;
    }

    public int GetReserveAmmo(AmmoType ammoType)
    {
        return ammoReserves[(int)ammoType];
    }

    public int GetAmmoCap(AmmoType ammoType)
    {
        switch (ammoType)
        {
            case AmmoType.Light: return maxLightAmmo;
            case AmmoType.Medium: return maxMediumAmmo;
            case AmmoType.Shells: return maxShellsAmmo;
            default: return 0;
        }
    }

    void CompleteReload()
    {
        IsReloading = false;
        WeaponData active = slots[ActiveSlotIndex].weapon;
        if (active != null)
        {
            int needed = active.magazineSize - slots[ActiveSlotIndex].currentMagazine;
            int index = (int)active.ammoType;
            int toLoad = Mathf.Min(needed, ammoReserves[index]);
            slots[ActiveSlotIndex].currentMagazine += toLoad;
            ammoReserves[index] -= toLoad;
        }

        OnAmmoChanged?.Invoke(ActiveMagazine, ActiveReserve);
        OnReloadFinished?.Invoke();
    }

    void NotifyAllChanged()
    {
        OnWeaponChanged?.Invoke(ActiveWeapon);
        OnAmmoChanged?.Invoke(ActiveMagazine, ActiveReserve);
    }
}
