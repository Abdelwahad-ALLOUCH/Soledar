using UnityEngine;

/// <summary>
/// Movement-driven sound for the player: footsteps, jump, land and dash.
///
/// GameAudio attaches this component at runtime after a gameplay scene loads,
/// so no scene or prefab serialization changes are needed. It reads the public
/// movement state from PlayerMovement and the Rigidbody2D velocity, which keeps
/// the audio timing tied to what the player is actually doing.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement))]
public sealed class PlayerAudio : MonoBehaviour
{
    private PlayerMovement movement;
    private Rigidbody2D body;

    private bool wasGrounded;
    private bool wasDashing;
    private float previousVerticalSpeed;
    private float stepTimer;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody2D>();

        if (movement != null)
        {
            wasGrounded = movement.IsGroundedNow;
            wasDashing = movement.IsDashing;
        }
    }

    private void Update()
    {
        if (movement == null || body == null) return;

        if (movement.Health != null && movement.Health.IsDead)
        {
            wasGrounded = false;
            wasDashing = false;
            previousVerticalSpeed = 0f;
            stepTimer = 0f;
            return;
        }

        bool grounded = movement.IsGroundedNow;
        bool dashing = movement.IsDashing;
        Vector2 velocity = body.linearVelocity;
        float horizontalSpeed = Mathf.Abs(velocity.x);

        if (!wasGrounded && grounded && previousVerticalSpeed < -2.5f && !dashing)
            GameAudio.PlaySfx(AudioId.Land, 0.65f, UnityEngine.Random.Range(0.96f, 1.04f));

        if (wasGrounded && !grounded && velocity.y > 0.5f && !dashing)
            GameAudio.PlaySfx(AudioId.Jump, 0.6f, UnityEngine.Random.Range(0.96f, 1.04f));

        if (!wasDashing && dashing)
            GameAudio.PlaySfx(AudioId.Dash, 0.65f, UnityEngine.Random.Range(0.96f, 1.04f));

        if (grounded && !dashing && !movement.MovementLocked && horizontalSpeed > 0.25f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                GameAudio.PlayFootstep();

                float topSpeed = Mathf.Max(0.26f, movement.moveSpeed);
                float speed01 = Mathf.InverseLerp(0.25f, topSpeed, horizontalSpeed);
                stepTimer = Mathf.Lerp(0.38f, 0.24f, speed01);
            }
        }
        else
        {
            stepTimer = 0f;
        }

        wasGrounded = grounded;
        wasDashing = dashing;
        previousVerticalSpeed = velocity.y;
    }
}
