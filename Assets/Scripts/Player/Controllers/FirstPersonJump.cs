using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Optional jump add-on for FirstPersonController. Put it on the same GameObject
/// as the controller (the Player root).
///
/// - Works entirely through the controller's public API (VerticalVelocity, Gravity, IsGrounded).
/// - The controller has no reference to this script, so removing it changes nothing and
///   pressing Jump simply does nothing.
/// - If the FirstPersonController is missing, this script quietly disables itself.
///
/// Jump height and time to apex define the jump, so gravity is derived from them:
///   jump velocity = 2 * height / timeToApex
///   gravity       = -2 * height / timeToApex²
/// While enabled, this script overrides the controller's Gravity (restored on disable).
/// </summary>
[DisallowMultipleComponent]
public class FirstPersonJump : MonoBehaviour
{
    #region Inspector

    [Header("Jump")]
    [Tooltip("Peak height of a jump, in metres.")]
    [SerializeField, Min(0.05f)] private float jumpHeight = 1.2f;
    [Tooltip("Seconds from leaving the ground to reaching the peak. Lower = snappier jump and faster fall.")]
    [SerializeField, Min(0.05f)] private float timeToApex = 0.35f;

    [Header("Air Jumps")]
    [Tooltip("Allow jumping again while airborne.")]
    [SerializeField] private bool allowAirJumps = false;
    [Tooltip("How many air jumps you get per trip off the ground. Only used if Allow Air Jumps is on.")]
    [SerializeField, Min(1)] private int maxAirJumps = 1;

    #endregion

    #region Derived Values

    private float JumpVelocity => 2f * jumpHeight / timeToApex;
    private float JumpGravity => -2f * jumpHeight / (timeToApex * timeToApex);

    #endregion

    #region Private State

    private FirstPersonController controller;
    private InputSystem_Actions actions;
    private InputSystem_Actions.PlayerActions player;

    private int airJumpsRemaining;
    private float originalGravity;
    private bool gravityApplied;

    #endregion

    #region Unity Messages

    private void OnEnable()
    {
        if (!TryInitialize())
        {
            // No FirstPersonController on this GameObject: do nothing, no errors.
            enabled = false;
            return;
        }

        player.Enable();
        Subscribe();

        originalGravity = controller.Gravity;
        controller.Gravity = JumpGravity;
        gravityApplied = true;
    }

    private void OnDisable()
    {
        if (actions == null)
            return;

        Unsubscribe();
        player.Disable();

        if (gravityApplied && controller != null)
            controller.Gravity = originalGravity;
        gravityApplied = false;
    }

    private void OnDestroy()
    {
        actions?.Dispose();
    }

    private void OnValidate()
    {
        // Live-tune jump feel from the Inspector during Play mode.
        if (Application.isPlaying && gravityApplied && controller != null)
            controller.Gravity = JumpGravity;
    }

    private void Update()
    {
        // Refill air jumps whenever we're standing on something.
        if (controller.IsGrounded)
            airJumpsRemaining = allowAirJumps ? maxAirJumps : 0;
    }

    #endregion

    #region Subscriptions

    // All event wiring lives here. Add or remove subscriptions in these two
    // methods and the matching handlers below; OnEnable/OnDisable call them.

    private void Subscribe()
    {
        player.Jump.performed += OnJumpPerformed;
    }

    private void Unsubscribe()
    {
        player.Jump.performed -= OnJumpPerformed;
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if (controller == null)
            return;

        if (controller.IsGrounded)
        {
            Jump();
        }
        else if (allowAirJumps && airJumpsRemaining > 0)
        {
            airJumpsRemaining--;
            Jump();
        }
    }

    #endregion

    #region Jump

    // Sets (not adds to) vertical velocity so every jump reaches the same height,
    // even an air jump performed while falling quickly.
    private void Jump()
    {
        controller.VerticalVelocity = JumpVelocity;
    }

    private bool TryInitialize()
    {
        if (controller == null)
            controller = GetComponent<FirstPersonController>();
        if (controller == null)
            return false;

        if (actions == null)
        {
            actions = new InputSystem_Actions();
            player = actions.Player;
        }
        return true;
    }

    #endregion
}
