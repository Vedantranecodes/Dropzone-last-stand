using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// DROPZONE: LAST STAND - Reads fire input and forwards it to PlayerInventory.
public class PlayerShooter : MonoBehaviour
{
    [Header("References")]
    public PlayerInventory inventory;

    InputAction mouseFireAction;
    InputAction triggerFireAction;
    EventSystem cachedEventSystem;

    void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();

        // Separate mouse click from gamepad/on-screen trigger so clicking UI sticks does not fire
        mouseFireAction = new InputAction("FireMouse", InputActionType.Button, "<Mouse>/leftButton");
        triggerFireAction = new InputAction("FireTrigger", InputActionType.Button, "<Gamepad>/rightTrigger");
    }

    void Start()
    {
        cachedEventSystem = EventSystem.current;
    }

    void OnEnable()
    {
        mouseFireAction.Enable();
        triggerFireAction.Enable();
    }

    void OnDisable()
    {
        mouseFireAction.Disable();
        triggerFireAction.Disable();
    }

    void Update()
    {
        if (inventory == null) return;

        bool triggerHeld = triggerFireAction.IsPressed();
        bool triggerJustPressed = triggerFireAction.WasPressedThisFrame();

        bool mouseAllowed = false;
        if (mouseFireAction.IsPressed())
        {
            if (cachedEventSystem == null)
                cachedEventSystem = EventSystem.current;

            mouseAllowed = cachedEventSystem == null || !cachedEventSystem.IsPointerOverGameObject();
        }

        if (triggerHeld || mouseAllowed)
        {
            bool isInitialPress = triggerJustPressed || (mouseAllowed && mouseFireAction.WasPressedThisFrame());
            inventory.TryFire(isInitialPress);
        }
    }
}
