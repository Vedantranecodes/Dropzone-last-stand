using UnityEngine;
using UnityEngine.InputSystem;

// DROPZONE: LAST STAND - Camera-relative third-person player movement & jump (no camera tilting).
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public float turnSpeedDegrees = 720f;

    [Header("Camera Reference")]
    public ThirdPersonCamera thirdPersonCamera;

    CharacterController controller;
    Weapon playerWeapon;
    InputAction moveAction;
    InputAction jumpAction;
    float verticalVelocity;
    float faceCameraTimer;
    bool isAiming;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerWeapon = GetComponent<Weapon>();

        // Move: WASD on keyboard, left stick on gamepad / on-screen stick
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        // Jump: Space on keyboard, south button on gamepad / on-screen button
        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void Start()
    {
        if (thirdPersonCamera == null)
            thirdPersonCamera = FindAnyObjectByType<ThirdPersonCamera>();
    }

    void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();

        if (playerWeapon != null)
            playerWeapon.OnFired += HandleWeaponFired;
    }

    void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();

        if (playerWeapon != null)
            playerWeapon.OnFired -= HandleWeaponFired;
    }

    void Update()
    {
        if (faceCameraTimer > 0f)
            faceCameraTimer -= Time.deltaTime;

        HandleMovement();
    }

    public void SetAiming(bool aiming)
    {
        isAiming = aiming;
    }

    void HandleWeaponFired()
    {
        faceCameraTimer = 0.4f;
    }

    void HandleMovement()
    {
        Vector2 move = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        Quaternion camYaw = GetCameraYawRotation();
        Vector3 moveDir = camYaw * new Vector3(move.x, 0f, move.y);

        // Turn smoothly to face camera yaw while moving, firing, or aiming; hold facing when idle
        if (move.sqrMagnitude > 0.001f || faceCameraTimer > 0f || isAiming)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, camYaw, turnSpeedDegrees * Time.deltaTime);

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

    Quaternion GetCameraYawRotation()
    {
        if (thirdPersonCamera != null)
            return thirdPersonCamera.YawRotation;

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(mainCam.transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.001f)
                return Quaternion.LookRotation(flatForward.normalized);
        }

        return transform.rotation;
    }
}
