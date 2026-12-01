using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Debug.DrawRay(transform.position, Vector3.down * 1f, Color.red);

    public enum FacingDirection
    {
        left, right
    }

    public enum CharacterState
    {
        idle, walking, jumping, dead
    }

    [Header("References")]
    public Rigidbody2D body2D;

    [Header("Horizontal")]
    public float maxSpeed = 5f;
    public float accelerationTime = 0.25f;
    public float decelerationTime = 0.15f;

    [Header("Vertical")]
    public float apexHeight = 3f;
    public float apexTime = 0.5f;
    public float coyoteTime = 0.15f;

    [Header("Ground Checking")]
    public Vector2 groundCheckOffset = new(0f, -0.65f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    public Action OnStateChanged;

    private float acceleration;
    private float deceleration;
    private Vector2 velocity;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;
    private float coyoteTimeCounter;

    private FacingDirection facingDirection = FacingDirection.right;
    public CharacterState CurrentState { get; private set; } = CharacterState.idle;

    private bool isGrounded = false;
    private bool isJumping = false;

    private Keyboard keyboard;

    void Start()
    {
        body2D.gravityScale = 0;

        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = -2 * jumpVelocity;

        keyboard = Keyboard.current;
    }

    void Update()
    {
        CheckForGround();

        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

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

        if(isGrounded && playerInput.x != 0 && CurrentState!= CharacterState.walking)
        {
            ChangeState(CharacterState.walking);
        }
        else if (isGrounded && CurrentState != CharacterState.idle)
        {
            ChangeState(CharacterState.idle);
        }
        else if(CurrentState != CharacterState.jumping)
        {
            ChangeState(CharacterState.jumping);
        }

        if (keyboard.spaceKey.wasPressedThisFrame && (isGrounded|| coyoteTimeCounter > 0f))
        {
            isJumping = true;
            coyoteTimeCounter = 0f;
        }

        MovementUpdate(playerInput);
        Debug.Log("Calculated velocity: " + velocity.x);
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, deceleration * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (!isGrounded)
        {
            velocity.y += gravity * Time.fixedDeltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
        }
        else
        {
            velocity.y = 0;
        }

        if (isJumping)
        {
            isJumping = false;
            velocity.y = jumpVelocity;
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
    }

    public bool IsWalking()
    {
        return velocity.x != 0;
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
        CurrentState = state;
        OnStateChanged?.Invoke();
    }

    public void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }
    
}
