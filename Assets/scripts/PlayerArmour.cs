using System;
using UnityEngine;

// DROPZONE: LAST STAND - Manages equipped body armour and damage absorption (no input).
public class PlayerArmour : MonoBehaviour
{
    public ArmourData EquippedArmour { get; private set; }
    public float CurrentDurability { get; private set; }
    public float MaxDurability => EquippedArmour != null ? EquippedArmour.maxDurability : 0f;

    public event Action<ArmourData, float, float> OnArmourChanged;

    /// <summary>
    /// Absorbs a percentage of incoming damage up to remaining durability.
    /// Returns the damage that passes through to PlayerHealth.
    /// </summary>
    public float AbsorbDamage(float incomingDamage)
    {
        if (EquippedArmour == null || CurrentDurability <= 0f || incomingDamage <= 0f)
            return incomingDamage;

        float absorbRatio = Mathf.Clamp01(EquippedArmour.damageAbsorbPercent * 0.01f);
        float absorbed = Mathf.Min(incomingDamage * absorbRatio, CurrentDurability);
        CurrentDurability -= absorbed;

        float remainingDamage = incomingDamage - absorbed;

        if (CurrentDurability <= 0.001f)
        {
            EquippedArmour = null;
            CurrentDurability = 0f;
        }

        OnArmourChanged?.Invoke(EquippedArmour, CurrentDurability, MaxDurability);
        return remainingDamage;
    }

    /// <summary>
    /// Equips a new vest at full durability, dropping any existing vest that still has durability.
    /// </summary>
    public void Equip(ArmourData newArmour)
    {
        Equip(newArmour, -1f);
    }

    /// <summary>
    /// Equips a new vest with an explicit durability (-1 for full), dropping the old vest if intact.
    /// </summary>
    public void Equip(ArmourData newArmour, float durability)
    {
        if (newArmour == null)
            return;

        if (EquippedArmour != null && CurrentDurability > 0.001f && EquippedArmour.pickupPrefab != null)
        {
            Vector3 dropPos = transform.position + transform.forward * 1.1f;
            dropPos.y = Mathf.Max(0.25f, transform.position.y - 0.75f);

            GameObject droppedObj = Instantiate(EquippedArmour.pickupPrefab, dropPos, Quaternion.identity);
            if (droppedObj.TryGetComponent(out ArmourPickup droppedPickup))
                droppedPickup.remainingDurability = CurrentDurability;
        }

        EquippedArmour = newArmour;
        CurrentDurability = durability > 0f
            ? Mathf.Min(durability, newArmour.maxDurability)
            : newArmour.maxDurability;

        OnArmourChanged?.Invoke(EquippedArmour, CurrentDurability, MaxDurability);
    }

    public void ClearArmour()
    {
        if (EquippedArmour == null && CurrentDurability <= 0f)
            return;

        EquippedArmour = null;
        CurrentDurability = 0f;
        OnArmourChanged?.Invoke(null, 0f, 0f);
    }
}
