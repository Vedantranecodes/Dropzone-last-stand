using UnityEngine;
using UnityEngine.InputSystem;

// DROPZONE: LAST STAND - Third-person player controller
// Walk, look and jump using the new Input System.
// Works with keyboard + mouse in the editor and with on-screen sticks/buttons on a phone.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public float turnSpeed = 12f;

    [Header("Look")]
    public Transform cameraPivot;          // drag the Main Camera here
    public float stickLookSpeed = 120f;    // degrees per second at full stick
    public float mouseSensitivity = 0.1f;  // editor testing only (hold right mouse button)
    public float minPitch = -30f;
    public float maxPitch = 60f;

    [Header("Third-Person Camera")]
    public float cameraDistance = 3.5f;
    public float shoulderHeight = 0.7f;
    public float shoulderOffset = 0.55f;
    public float cameraCollisionRadius = 0.2f;
    public LayerMask cameraCollisionMask = ~0;

    [Header("Recoil")]
    public float recoilRecoverySpeed = 10f;

    CharacterController controller;
    InputAction moveAction;
    InputAction lookAction;
    InputAction jumpAction;
    float verticalVelocity;
    float pitch;
    float yaw;
    float recoilPitchOffset;

    // Pre-allocated buffer for SphereCast so LateUpdate allocates zero GC memory
    readonly RaycastHit[] cameraHits = new RaycastHit[4];

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        yaw = transform.eulerAngles.y;

        if (cameraPivot == null && Camera.main != null)
            cameraPivot = Camera.main.transform;

        // Move: WASD on keyboard, left stick on gamepad / on-screen stick
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        // Look: right stick on gamepad / on-screen stick
        lookAction = new InputAction("Look", InputActionType.Value);
        lookAction.AddBinding("<Gamepad>/rightStick");

        // Jump: Space on keyboard, south button on gamepad / on-screen button
        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
        jumpAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        lookAction.Disable();
        jumpAction.Disable();
    }

    void Update()
    {
        HandleLook();
        HandleMovement();
    }

    void HandleLook()
    {
        Vector2 look = lookAction.ReadValue<Vector2>() * stickLookSpeed * Time.deltaTime;

        // Mouse look for testing in the editor
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
            look += Mouse.current.delta.ReadValue() * mouseSensitivity;

        // Orbit yaw and clamp pitch without rotating the player capsule while idle
        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
    }

    void HandleMovement()
    {
        Vector2 move = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 moveDir = yawRotation * new Vector3(move.x, 0f, move.y);

        // Turn player to face the camera direction while moving
        if (move.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, yawRotation, turnSpeed * Time.deltaTime);

        Vector3 horizontal = moveDir * moveSpeed;

        // Keep the player stuck to the ground when grounded
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        // Jump
        if (jumpAction.WasPressedThisFrame() && controller.isGrounded)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    /// <summary>
    /// Adds vertical camera kick in degrees; smoothly recovers in LateUpdate.
    /// </summary>
    public void AddRecoil(float kickDegrees)
    {
        if (kickDegrees <= 0f) return;
        recoilPitchOffset = Mathf.Min(recoilPitchOffset + kickDegrees, 30f);
    }

    void LateUpdate()
    {
        if (cameraPivot == null) return;

        recoilPitchOffset = Mathf.Lerp(recoilPitchOffset, 0f, recoilRecoverySpeed * Time.deltaTime);
        float effectivePitch = Mathf.Clamp(pitch - recoilPitchOffset, minPitch, maxPitch);

        Quaternion camRotation = Quaternion.Euler(effectivePitch, yaw, 0f);
        Vector3 yawRight = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        Vector3 pivot = transform.position + Vector3.up * shoulderHeight + yawRight * shoulderOffset;
        Vector3 camForward = camRotation * Vector3.forward;

        // SphereCast backward from the shoulder pivot so the camera does not clip through walls
        float targetDistance = cameraDistance;
        int hitCount = Physics.SphereCastNonAlloc(
            pivot,
            cameraCollisionRadius,
            -camForward,
            cameraHits,
            cameraDistance,
            cameraCollisionMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = cameraHits[i].transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;

            if (cameraHits[i].distance < targetDistance)
                targetDistance = Mathf.Max(0.25f, cameraHits[i].distance);
        }

        cameraPivot.SetPositionAndRotation(pivot - camForward * targetDistance, camRotation);
    }
}
