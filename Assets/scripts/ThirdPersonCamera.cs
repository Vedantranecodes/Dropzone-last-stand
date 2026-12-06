using UnityEngine;
using UnityEngine.InputSystem;

// DROPZONE: LAST STAND - Independent third-person orbit camera rig (no Cinemachine).
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Targets")]
    public Transform target;
    public Transform cameraTransform;

    [Header("Framing")]
    public float distance = 3.5f;
    public float shoulderOffset = 0.5f;
    public float minPitch = -30f;
    public float maxPitch = 60f;
    public float positionSmoothTime = 0.05f;

    [Header("Look Sensitivity")]
    public float stickLookSpeed = 120f;
    public float mouseSensitivity = 0.1f;

    [Header("Collision")]
    public float collisionRadius = 0.25f;
    public float collisionPullSpeed = 25f;
    public float collisionEaseOutSpeed = 8f;
    public LayerMask collisionMask = ~0;

    [Header("Recoil")]
    public float recoilRecoverySpeed = 10f;

    public float Yaw => yaw;
    public Quaternion YawRotation => Quaternion.Euler(0f, yaw, 0f);

    InputAction lookAction;
    Transform ownerRoot;
    float yaw;
    float pitch = 10f;
    float recoilPitchOffset;

    Vector3 smoothedTargetPos;
    Vector3 targetVelocity;
    float currentCollisionRatio = 1f;

    readonly RaycastHit[] collisionHits = new RaycastHit[8];

    void Awake()
    {
        lookAction = new InputAction("Look", InputActionType.Value);
        lookAction.AddBinding("<Gamepad>/rightStick");

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (target != null)
        {
            ownerRoot = target.root;
            yaw = ownerRoot.eulerAngles.y;
            smoothedTargetPos = target.position;
        }
        else
        {
            smoothedTargetPos = transform.position;
        }
    }

    void OnEnable()
    {
        lookAction.Enable();
    }

    void OnDisable()
    {
        lookAction.Disable();
    }

    void Start()
    {
        if (target != null)
        {
            ownerRoot = target.root;
            yaw = ownerRoot.eulerAngles.y;
            smoothedTargetPos = target.position;
            SnapToTarget();
        }
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        ownerRoot = target.root;
        yaw = ownerRoot.eulerAngles.y;
        smoothedTargetPos = target.position;
        Quaternion rigRotation = Quaternion.Euler(Mathf.Clamp(pitch, minPitch, maxPitch), yaw, 0f);
        Vector3 desiredWorldPos = smoothedTargetPos + rigRotation * new Vector3(shoulderOffset, 0f, -distance);
        currentCollisionRatio = ComputeCollisionRatio(smoothedTargetPos, desiredWorldPos);

        transform.SetPositionAndRotation(
            Vector3.Lerp(smoothedTargetPos, desiredWorldPos, currentCollisionRatio),
            rigRotation);

        if (cameraTransform != null && cameraTransform.parent == transform)
        {
            cameraTransform.localPosition = Vector3.zero;
            cameraTransform.localRotation = Quaternion.identity;
        }
    }

    public void AddRecoil(float kickDegrees)
    {
        if (kickDegrees <= 0f) return;
        recoilPitchOffset = Mathf.Min(recoilPitchOffset + kickDegrees, 30f);
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        if (ownerRoot == null)
            ownerRoot = target.root;

        ReadLookInput();
        UpdateCameraTransform();
    }

    void ReadLookInput()
    {
        Vector2 look = lookAction.ReadValue<Vector2>() * stickLookSpeed * Time.deltaTime;

        // Editor testing: hold right mouse button to look around
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
            look += Mouse.current.delta.ReadValue() * mouseSensitivity;

        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
    }

    void UpdateCameraTransform()
    {
        recoilPitchOffset = Mathf.Lerp(recoilPitchOffset, 0f, recoilRecoverySpeed * Time.deltaTime);
        float effectivePitch = Mathf.Clamp(pitch - recoilPitchOffset, minPitch, maxPitch);
        Quaternion rigRotation = Quaternion.Euler(effectivePitch, yaw, 0f);

        smoothedTargetPos = Vector3.SmoothDamp(smoothedTargetPos, target.position, ref targetVelocity, positionSmoothTime);
        Vector3 desiredWorldPos = smoothedTargetPos + rigRotation * new Vector3(shoulderOffset, 0f, -distance);

        float targetRatio = ComputeCollisionRatio(smoothedTargetPos, desiredWorldPos);
        float blendSpeed = targetRatio < currentCollisionRatio ? collisionPullSpeed : collisionEaseOutSpeed;
        currentCollisionRatio = Mathf.Lerp(currentCollisionRatio, targetRatio, blendSpeed * Time.deltaTime);

        transform.SetPositionAndRotation(
            Vector3.Lerp(smoothedTargetPos, desiredWorldPos, currentCollisionRatio),
            rigRotation);

        if (cameraTransform != null && cameraTransform.parent == transform)
        {
            cameraTransform.localPosition = Vector3.zero;
            cameraTransform.localRotation = Quaternion.identity;
        }
    }

    float ComputeCollisionRatio(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float maxDist = dir.magnitude;
        if (maxDist <= 0.001f)
            return 1f;

        int hitCount = Physics.SphereCastNonAlloc(
            from,
            collisionRadius,
            dir / maxDist,
            collisionHits,
            maxDist,
            collisionMask,
            QueryTriggerInteraction.Ignore);

        float closestDist = maxDist;
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitT = collisionHits[i].transform;
            if (ownerRoot != null && (hitT == ownerRoot || hitT.IsChildOf(ownerRoot)))
                continue;

            if (collisionHits[i].distance < closestDist)
                closestDist = collisionHits[i].distance;
        }

        if (closestDist >= maxDist)
            return 1f;

        return Mathf.Clamp((closestDist - 0.05f) / maxDist, 0.15f, 1f);
    }
}
