using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// First-person movement controller built on Unity's CharacterController.
/// Handles mouse look, movement relative to facing, sprint and crouch.
/// Jumping and dashing are intentionally NOT included; see the public API
/// section for the hooks other scripts can use.
///
/// Expected hierarchy:
///   Player            (this script + CharacterController, origin at the FEET)
///   └─ CameraPivot    (empty child; this script moves and pitches it)
///      └─ Main Camera
///
/// Input comes from the generated InputSystem_Actions class (Player map).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    #region Inspector

    [Header("References")]
    [Tooltip("Empty child at head height. Rotated for pitch and moved for crouching.")]
    [SerializeField] private Transform cameraPivot;
    [Tooltip("Optional. Found automatically under the pivot if left empty. Used for the sprint FOV kick.")]
    [SerializeField] private Camera playerCamera;

    [Header("Look")]
    [Tooltip("Degrees per pixel of mouse movement.")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
    [Tooltip("Degrees per second at full stick deflection.")]
    [SerializeField, Min(0f)] private float stickSensitivity = 140f;
    [SerializeField, Range(1f, 89f)] private float maxPitch = 85f;
    [SerializeField] private bool invertY = false;
    [Tooltip("Lock and hide the cursor while this component is enabled. Click the game view to re-lock after pressing Esc.")]
    [SerializeField] private bool lockCursor = true;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float walkSpeed = 4.5f;
    [SerializeField, Min(0f)] private float sprintSpeed = 7.5f;
    [SerializeField, Min(0f)] private float crouchSpeed = 2.2f;
    [Tooltip("How quickly you reach target speed (units/sec²). Higher = snappier.")]
    [SerializeField, Min(0f)] private float acceleration = 45f;
    [Tooltip("How quickly you stop when there is no input (units/sec²).")]
    [SerializeField, Min(0f)] private float deceleration = 60f;
    [Tooltip("Multiplier on acceleration/deceleration while airborne (0 = none, 1 = same as ground).")]
    [SerializeField, Range(0f, 1f)] private float airControl = 0.35f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -25f;
    [Tooltip("Small downward push while grounded so the controller stays glued to slopes and steps.")]
    [SerializeField] private float groundedStickVelocity = -2f;
    [SerializeField, Min(0f)] private float terminalVelocity = 50f;

    [Header("Crouch")]
    [SerializeField, Min(0.5f)] private float standingHeight = 1.8f;
    [Tooltip("Must be at least twice the CharacterController radius.")]
    [SerializeField, Min(0.5f)] private float crouchHeight = 1.0f;
    [SerializeField] private float standingEyeHeight = 1.7f;
    [SerializeField] private float crouchEyeHeight = 0.9f;
    [Tooltip("Higher = faster transition.")]
    [SerializeField, Min(0f)] private float crouchSmoothing = 14f;
    [Tooltip("Layers that block standing up. Exclude the Player's own layer so child colliders don't count.")]
    [SerializeField] private LayerMask ceilingMask = ~0;

    [Header("Sprint FOV Kick")]
    [SerializeField] private float sprintFovBoost = 8f;
    [SerializeField, Min(0f)] private float fovSmoothing = 10f;

    #endregion

    #region Public API (hooks for future scripts, e.g. jump and dash)

    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }

    /// <summary>Current horizontal (XZ) velocity in world space.</summary>
    public Vector3 HorizontalVelocity => horizontalVelocity;

    /// <summary>
    /// Gravity in units/sec² (negative = down). Exposed so an optional jump script
    /// can derive it from jump height and time to apex.
    /// </summary>
    public float Gravity
    {
        get => gravity;
        set => gravity = value;
    }

    /// <summary>
    /// Vertical velocity in units/sec. A jump script can set this directly
    /// (e.g. controller.VerticalVelocity = jumpSpeed).
    /// </summary>
    public float VerticalVelocity
    {
        get => verticalVelocity;
        set => verticalVelocity = value;
    }

    #endregion

    #region Private State

    private CharacterController controller;
    private InputSystem_Actions actions;
    private InputSystem_Actions.PlayerActions player;

    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float pitch;

    private bool sprintHeld;
    private bool crouchHeld;

    private float currentHeight;
    private Vector3 pivotBaseLocalPosition;
    private float baseFov = 60f;

    #endregion

    #region Unity Messages

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Created before any early-out so OnEnable/OnDisable are always safe.
        actions = new InputSystem_Actions();
        player = actions.Player;

        if (cameraPivot == null)
        {
            Debug.LogError($"{nameof(FirstPersonController)} on '{name}': assign a Camera Pivot.", this);
            enabled = false;
            return;
        }

        if (playerCamera == null)
            playerCamera = cameraPivot.GetComponentInChildren<Camera>();
        if (playerCamera != null)
            baseFov = playerCamera.fieldOfView;

        pivotBaseLocalPosition = cameraPivot.localPosition;

        currentHeight = standingHeight;
        ApplyHeight();
    }

    private void OnEnable()
    {
        player.Enable();
        Subscribe();

        if (lockCursor)
            SetCursorLocked(true);
    }

    private void OnDisable()
    {
        Unsubscribe();
        player.Disable();

        // Clear held state so nothing sticks if the component is toggled mid-press.
        sprintHeld = false;
        crouchHeld = false;

        if (lockCursor)
            SetCursorLocked(false);
    }

    private void OnDestroy()
    {
        actions?.Dispose();
    }

    private void OnValidate()
    {
        standingHeight = Mathf.Max(standingHeight, 0.5f);
        var cc = GetComponent<CharacterController>();
        float minCrouch = cc != null ? cc.radius * 2f : 0.5f;
        crouchHeight = Mathf.Clamp(crouchHeight, minCrouch, Mathf.Max(minCrouch, standingHeight));
        sprintSpeed = Mathf.Max(sprintSpeed, walkSpeed);
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        HandleCursor();
        HandleLook(dt);
        HandleCrouch(dt);
        HandleMovement(dt);
        HandleFov(dt);
    }

    #endregion

    #region Subscriptions

    // All event wiring lives here. Add or remove subscriptions in these two
    // methods and the matching handlers below; OnEnable/OnDisable call them.

    private void Subscribe()
    {
        player.Sprint.performed += OnSprintPerformed;
        player.Sprint.canceled += OnSprintCanceled;

        player.Crouch.performed += OnCrouchPerformed;
        player.Crouch.canceled += OnCrouchCanceled;
    }

    private void Unsubscribe()
    {
        player.Sprint.performed -= OnSprintPerformed;
        player.Sprint.canceled -= OnSprintCanceled;

        player.Crouch.performed -= OnCrouchPerformed;
        player.Crouch.canceled -= OnCrouchCanceled;
    }

    private void OnSprintPerformed(InputAction.CallbackContext ctx) => sprintHeld = true;
    private void OnSprintCanceled(InputAction.CallbackContext ctx) => sprintHeld = false;

    private void OnCrouchPerformed(InputAction.CallbackContext ctx) => crouchHeld = true;
    private void OnCrouchCanceled(InputAction.CallbackContext ctx) => crouchHeld = false;

    #endregion

    #region Look

    private void HandleLook(float dt)
    {
        // Ignore look while the cursor is free (e.g. after pressing Esc in the editor).
        if (lockCursor && Cursor.lockState != CursorLockMode.Locked)
            return;

        InputAction look = player.Look;
        Vector2 delta = look.ReadValue<Vector2>();
        if (delta == Vector2.zero)
            return;

        // Pointer delta is already "movement this frame", so it must NOT be scaled
        // by deltaTime. Stick input is a rate, so it must be.
        bool fromPointer = look.activeControl != null && look.activeControl.device is Pointer;
        float scale = fromPointer ? mouseSensitivity : stickSensitivity * dt;

        // Yaw rotates the whole body so movement stays relative to facing.
        transform.Rotate(0f, delta.x * scale, 0f, Space.Self);

        // Pitch rotates only the camera pivot, clamped so you can't flip over.
        pitch += delta.y * scale * (invertY ? 1f : -1f);
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    #endregion

    #region Movement

    private void HandleMovement(float dt)
    {
        // Clamp so diagonals (and keyboard composites) never exceed full speed.
        Vector2 input = Vector2.ClampMagnitude(player.Move.ReadValue<Vector2>(), 1f);

        // Crouch wins over sprint; sprinting requires moving at least partly forward.
        IsSprinting = sprintHeld && !IsCrouching && input.y > 0.1f;

        float targetSpeed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
        bool grounded = controller.isGrounded;

        Vector3 wishDirection = transform.right * input.x + transform.forward * input.y;
        Vector3 targetVelocity = wishDirection * targetSpeed;

        float rate = input.sqrMagnitude > 0.0001f ? acceleration : deceleration;
        if (!grounded)
            rate *= airControl;

        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * dt);

        // Gravity
        if (grounded && verticalVelocity < 0f)
            verticalVelocity = groundedStickVelocity;
        verticalVelocity = Mathf.Max(verticalVelocity + gravity * dt, -terminalVelocity);

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        CollisionFlags flags = controller.Move(velocity * dt);

        // Bonk your head: stop any upward motion (matters once jumping exists).
        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
    }

    #endregion

    #region Crouch

    private void HandleCrouch(float dt)
    {
        bool wantsCrouch = crouchHeld;

        // Stay crouched if there isn't room to stand up.
        if (!wantsCrouch && IsCrouching && !HasHeadroom())
            wantsCrouch = true;

        IsCrouching = wantsCrouch;

        float targetHeight = IsCrouching ? crouchHeight : standingHeight;
        currentHeight = Mathf.Lerp(currentHeight, targetHeight, 1f - Mathf.Exp(-crouchSmoothing * dt));
        if (Mathf.Abs(currentHeight - targetHeight) < 0.001f)
            currentHeight = targetHeight;

        ApplyHeight();
    }

    private void ApplyHeight()
    {
        // Origin is at the feet, so the capsule centre is always half the height up.
        controller.height = currentHeight;
        controller.center = new Vector3(0f, currentHeight * 0.5f, 0f);

        float t = Mathf.InverseLerp(crouchHeight, standingHeight, currentHeight);
        Vector3 pos = pivotBaseLocalPosition;
        pos.y = Mathf.Lerp(crouchEyeHeight, standingEyeHeight, t);
        cameraPivot.localPosition = pos;
    }

    private bool HasHeadroom()
    {
        // Sweep a sphere from the top of the current capsule up to standing height.
        // The cast starts inside our own collider, which Unity ignores for casts.
        float radius = controller.radius * 0.95f;
        Vector3 origin = transform.position + Vector3.up * (controller.height - controller.radius);
        float distance = Mathf.Max(0.01f, standingHeight - controller.height + 0.02f);

        return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance,
                                   ceilingMask, QueryTriggerInteraction.Ignore);
    }

    #endregion

    #region Cursor and FOV

    private void HandleCursor()
    {
        if (!lockCursor)
            return;

        // Re-lock with a click after Esc released the cursor.
        if (Cursor.lockState != CursorLockMode.Locked &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            SetCursorLocked(true);
        }
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void HandleFov(float dt)
    {
        if (playerCamera == null)
            return;

        bool atSprintPace = IsSprinting && horizontalVelocity.sqrMagnitude > walkSpeed * walkSpeed;
        float targetFov = baseFov + (atSprintPace ? sprintFovBoost : 0f);
        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovSmoothing * dt));
    }

    #endregion
}
