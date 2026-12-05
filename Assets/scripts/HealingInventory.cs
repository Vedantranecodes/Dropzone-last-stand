using System;
using System.Collections.Generic;
using UnityEngine;

// DROPZONE: LAST STAND - Manages healing item counts and timed heal usage (no input).
public class HealingInventory : MonoBehaviour
{
    [Serializable]
    struct HealSlot
    {
        public HealItemData item;
        public int count;
    }

    [Header("References")]
    public PlayerHealth playerHealth;

    readonly List<HealSlot> slots = new List<HealSlot>(4);

    public bool IsUsing { get; private set; }
    public float UseProgress => (IsUsing && activeDuration > 0f) ? Mathf.Clamp01(1f - (useTimer / activeDuration)) : 0f;

    public event Action<HealItemData, int> OnItemCountChanged;
    public event Action<float> OnUseStarted;
    public event Action OnUseCancelled;
    public event Action OnUseFinished;

    HealItemData activeItem;
    float useTimer;
    float activeDuration;

    void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();
    }

    void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnDamaged += HandlePlayerDamaged;
    }

    void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnDamaged -= HandlePlayerDamaged;
    }

    void Update()
    {
        if (!IsUsing)
            return;

        if (playerHealth == null || playerHealth.IsDead)
        {
            CancelUse();
            return;
        }

        useTimer -= Time.deltaTime;
        if (useTimer <= 0f)
            FinishUse();
    }

    public int GetCount(HealItemData item)
    {
        int index = FindSlotIndex(item);
        return index >= 0 ? slots[index].count : 0;
    }

    /// <summary>
    /// Adds up to 'amount' items without exceeding item.maxCarry. Returns amount actually added.
    /// </summary>
    public int AddItem(HealItemData item, int amount = 1)
    {
        if (item == null || amount <= 0)
            return 0;

        int index = FindSlotIndex(item);
        if (index < 0)
        {
            slots.Add(new HealSlot { item = item, count = 0 });
            index = slots.Count - 1;
        }

        HealSlot slot = slots[index];
        int space = item.maxCarry - slot.count;
        if (space <= 0)
            return 0;

        int added = Mathf.Min(space, amount);
        slot.count += added;
        slots[index] = slot;

        OnItemCountChanged?.Invoke(item, slot.count);
        return added;
    }

    public bool CanUseItem(HealItemData item)
    {
        if (item == null || playerHealth == null || playerHealth.IsDead)
            return false;

        if (GetCount(item) <= 0)
            return false;

        float cap = Mathf.Min(item.healCap, playerHealth.maxHealth);
        return playerHealth.CurrentHealth < cap;
    }

    public bool UseItem(HealItemData item)
    {
        if (item == null)
            return false;

        // Pressing the same heal button again cancels the active use
        if (IsUsing && activeItem == item)
        {
            CancelUse();
            return false;
        }

        if (IsUsing)
            CancelUse();

        if (!CanUseItem(item))
            return false;

        IsUsing = true;
        activeItem = item;
        activeDuration = item.useTime;
        useTimer = item.useTime;
        OnUseStarted?.Invoke(activeDuration);
        return true;
    }

    public void CancelUse()
    {
        if (!IsUsing)
            return;

        IsUsing = false;
        activeItem = null;
        useTimer = 0f;
        activeDuration = 0f;
        OnUseCancelled?.Invoke();
    }

    void FinishUse()
    {
        HealItemData finishedItem = activeItem;
        IsUsing = false;
        activeItem = null;
        useTimer = 0f;
        activeDuration = 0f;

        if (finishedItem != null)
        {
            int index = FindSlotIndex(finishedItem);
            if (index >= 0 && slots[index].count > 0)
            {
                HealSlot slot = slots[index];
                slot.count--;
                slots[index] = slot;
                OnItemCountChanged?.Invoke(finishedItem, slot.count);

                if (playerHealth != null)
                    playerHealth.Heal(finishedItem.healAmount, finishedItem.healCap);
            }
        }

        OnUseFinished?.Invoke();
    }

    void HandlePlayerDamaged(float amount)
    {
        CancelUse();
    }

    int FindSlotIndex(HealItemData item)
    {
        if (item == null) return -1;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].item == item)
                return i;
        }
        return -1;
    }
}
