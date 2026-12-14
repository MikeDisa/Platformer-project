using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public enum FacingDirection
    {
        left, right
    }

    public enum CharacterState
    {
        idle, walking, jumping, falling, dead, dashing
    }

    [Header("References")]
    public Rigidbody2D body2D;

    [Header("Horizontal")]
    public float maxSpeed = 5f;
    public float accelerationTime = 0.25f;
    public float decelerationTime = 0.15f;

    [Header("Dash")]
    public float dashDistance = 5;
    public float dashDuration = 0.25f;
    public float dashCooldown = 5f;

    [Header("Vertical")]
    public float apexHeight = 3f;
    public float apexTime = 0.5f;
    public float maxJumpHeight = 6f;
    public float jumpChargeTime = 1f;

    [Header("Ground Checking")]
    public Vector2 groundCheckOffset = new(0f, -0.65f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    [Header("Ice")]
    public LayerMask iceCheckMask;
    public float iceFriction = 0.25f;

    public Action OnStateChanged;

    private float acceleration;
    private float deceleration;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;
    private float jumpChargeTimer = 0f;
    private float dashDurationTimer = 0f;
    private float dashCooldownTimer = 0f;
    private float dashVelocity = 0f;

    private Vector2 velocity;

    private bool isGrounded = false;
    private bool isJumping = false;
    private bool isChargingJump = false;
    private bool isDashing = false;
    private bool isOnIce = false;

    private FacingDirection facingDirection = FacingDirection.right;
    public CharacterState CurrentState { get; private set; }

    private Keyboard keyboard;

    void Start()
    {
        body2D.gravityScale = 0;

        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = gravity;

        keyboard = Keyboard.current;

        ChangeState(CharacterState.idle);
    }

    void Update()
    {
        CheckForGround();

        if (CurrentState == CharacterState.dead) return;

        Vector2 playerInput = new();


        if (keyboard.aKey.isPressed)
        {
            playerInput.x += -1;
            facingDirection = FacingDirection.left;
        }

        if (keyboard.dKey.isPressed)
        {
            playerInput.x += 1;
            facingDirection = FacingDirection.right;
        }

        if (keyboard.spaceKey.wasPressedThisFrame && isGrounded)
        {
            isChargingJump = true;
            jumpChargeTimer = 0f;
        }

        if (isChargingJump)
        {
            if (!isGrounded)
            {
                isChargingJump = false;
                jumpChargeTimer = 0f;
            }
            else if (keyboard.spaceKey.wasReleasedThisFrame)
            {
                float chargePercentage = Mathf.Clamp01(jumpChargeTimer / jumpChargeTime);

                float chargedJumpHeight = Mathf.Lerp(apexHeight, maxJumpHeight, chargePercentage);

                jumpVelocity = Mathf.Sqrt(-2f * gravity * chargedJumpHeight);

                isJumping = true;
                isChargingJump = false;
                jumpChargeTimer = 0f;
            }
            else if (keyboard.spaceKey.isPressed)
            {
                jumpChargeTimer += Time.deltaTime;
                jumpChargeTimer = Mathf.Min(jumpChargeTimer, jumpChargeTime);
            }
        }

        DashUpdate();
        MovementUpdate(playerInput);
        UpdateCharacterState();
    }

    private void DashUpdate()
    {
        if (dashCooldownTimer > 0)
        {
            dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);
        }

        if (keyboard.vKey.wasPressedThisFrame && isGrounded && !isDashing && dashCooldownTimer <= 0)
        {
            isDashing = true;

            dashDurationTimer = dashDuration;
            dashCooldownTimer = dashCooldown;

            float direction;

            if (facingDirection == FacingDirection.right)
            {
                direction = 1f;
            }
            else
            {
                direction = -1f;
            }

            dashVelocity = (dashDistance / dashDuration) * direction;
        }
    }

    private void UpdateCharacterState()
    {
        if (!isJumping && isGrounded)
        {
            if (velocity.x != 0) ChangeState(CharacterState.walking);
            else ChangeState(CharacterState.idle);
        }
        if(isJumping && !isGrounded)
        {
            if(velocity.y > 0) ChangeState(CharacterState.falling);
        }
        if (isDashing)
        {
            ChangeState(CharacterState.dashing);
            return;
        }
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (isDashing) return;

        float currentDeceleration = deceleration;

        if (isOnIce)
        {
            currentDeceleration = deceleration * iceFriction;
        }

        if (playerInput.x != 0)
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, currentDeceleration * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (!isGrounded)
        {
            velocity.y += gravity * Time.fixedDeltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);

            if (velocity.y > 0)
                ChangeState(CharacterState.jumping);
            else if (velocity.y < 0)
                ChangeState(CharacterState.falling);
        }
        else
        {
            velocity.y = 0;
        }

        if (isJumping)
        {
            velocity.y = jumpVelocity;
            isJumping = false;
        }

        if (isDashing)
        {
            velocity.x = dashVelocity;

            dashDurationTimer -= Time.fixedDeltaTime;

            body2D.linearVelocity = velocity;

            if (dashDurationTimer <= 0)
            {
                isDashing = false;
                velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
            }

            return;
        }

        body2D.linearVelocity = velocity;
    }

    private void CheckForGround()
    {
        isGrounded = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);

        isOnIce = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            iceCheckMask);
    }

    public bool IsWalking()
    {
        return CurrentState == CharacterState.walking;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public FacingDirection GetFacingDirection()
    {
        return facingDirection;
    }

    private void ChangeState(CharacterState state)
    {
        if (CurrentState == state) return;

        //print(Enum.GetName(typeof(CharacterState), state));
        CurrentState = state;
        OnStateChanged?.Invoke();
    }

    public void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }
}
