using UnityEngine;
using UnityEngine.InputSystem;

// DROPZONE: LAST STAND - Reads combat and heal inputs and forwards them to logic scripts.
public class PlayerCombatInput : MonoBehaviour
{
    [Header("References")]
    public PlayerInventory inventory;
    public PlayerPickup playerPickup;
    public HealingInventory healingInventory;
    public PlayerHealth playerHealth;

    [Header("Heal Item Bindings")]
    public HealItemData wrapData;
    public HealItemData fieldKitData;
    public HealItemData traumaKitData;

    InputAction reloadAction;
    InputAction switchNextAction;
    InputAction slot1Action;
    InputAction slot2Action;
    InputAction pickupAction;
    InputAction wrapAction;
    InputAction fieldKitAction;
    InputAction traumaKitAction;

#if UNITY_EDITOR
    InputAction debugDamageAction;
#endif

    void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
        if (playerPickup == null)
            playerPickup = GetComponent<PlayerPickup>();
        if (healingInventory == null)
            healingInventory = GetComponent<HealingInventory>();
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        reloadAction = new InputAction("Reload", InputActionType.Button);
        reloadAction.AddBinding("<Keyboard>/r");
        reloadAction.AddBinding("<Gamepad>/buttonWest");

        switchNextAction = new InputAction("SwitchWeapon", InputActionType.Button);
        switchNextAction.AddBinding("<Keyboard>/q");
        switchNextAction.AddBinding("<Gamepad>/buttonNorth");

        slot1Action = new InputAction("Slot1", InputActionType.Button, "<Keyboard>/1");
        slot2Action = new InputAction("Slot2", InputActionType.Button, "<Keyboard>/2");

        pickupAction = new InputAction("Pickup", InputActionType.Button);
        pickupAction.AddBinding("<Keyboard>/e");
        pickupAction.AddBinding("<Gamepad>/buttonEast");

        wrapAction = new InputAction("UseWrap", InputActionType.Button);
        wrapAction.AddBinding("<Keyboard>/3");
        wrapAction.AddBinding("<Gamepad>/dpad/left");

        fieldKitAction = new InputAction("UseFieldKit", InputActionType.Button);
        fieldKitAction.AddBinding("<Keyboard>/4");
        fieldKitAction.AddBinding("<Gamepad>/dpad/up");

        traumaKitAction = new InputAction("UseTraumaKit", InputActionType.Button);
        traumaKitAction.AddBinding("<Keyboard>/5");
        traumaKitAction.AddBinding("<Gamepad>/dpad/right");

#if UNITY_EDITOR
        debugDamageAction = new InputAction("DebugDamage", InputActionType.Button, "<Keyboard>/k");
#endif
    }

    void OnEnable()
    {
        reloadAction.Enable();
        switchNextAction.Enable();
        slot1Action.Enable();
        slot2Action.Enable();
        pickupAction.Enable();
        wrapAction.Enable();
        fieldKitAction.Enable();
        traumaKitAction.Enable();

#if UNITY_EDITOR
        debugDamageAction.Enable();
#endif
    }

    void OnDisable()
    {
        reloadAction.Disable();
        switchNextAction.Disable();
        slot1Action.Disable();
        slot2Action.Disable();
        pickupAction.Disable();
        wrapAction.Disable();
        fieldKitAction.Disable();
        traumaKitAction.Disable();

#if UNITY_EDITOR
        debugDamageAction.Disable();
#endif
    }

    void Update()
    {
        if (inventory != null)
        {
            if (reloadAction.WasPressedThisFrame())
                inventory.StartReload();

            if (switchNextAction.WasPressedThisFrame())
                inventory.SwitchNext();

            if (slot1Action.WasPressedThisFrame())
                inventory.SwitchToSlot(0);

            if (slot2Action.WasPressedThisFrame())
                inventory.SwitchToSlot(1);
        }

        if (playerPickup != null && pickupAction.WasPressedThisFrame())
            playerPickup.TryPickup();

        if (healingInventory != null)
        {
            if (wrapAction.WasPressedThisFrame() && wrapData != null)
                healingInventory.UseItem(wrapData);

            if (fieldKitAction.WasPressedThisFrame() && fieldKitData != null)
                healingInventory.UseItem(fieldKitData);

            if (traumaKitAction.WasPressedThisFrame() && traumaKitData != null)
                healingInventory.UseItem(traumaKitData);
        }

#if UNITY_EDITOR
        if (debugDamageAction.WasPressedThisFrame() && playerHealth != null)
            playerHealth.TakeDamage(20f);
#endif
    }
}
