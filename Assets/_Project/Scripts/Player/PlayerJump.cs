using UnityEngine;
using UnityEngine.InputSystem;

namespace CommonPhobia.Player
{
    /// <summary>
    /// Salto con la acción "Player/Jump".
    /// - Altura variable: si sueltas mientras subes, la velocidad vertical se recorta.
    /// - Coyote time: puedes saltar un momento después de dejar el suelo.
    /// - Jump buffer: una pulsación un poco antes de aterrizar se recuerda.
    /// Respeta PlayerMovement.CanMove y no salta agachado.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(GroundCheck), typeof(PlayerMovement))]
    public class PlayerJump : MonoBehaviour
    {
        [Tooltip("Altura máxima del salto con el botón mantenido, en unidades.")]
        [SerializeField, Min(0f)] private float jumpHeight = 1.5f;
        [Tooltip("Factor por el que se multiplica la velocidad de subida al soltar el botón.")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [Tooltip("Segundos tras dejar el suelo en los que aún se puede saltar.")]
        [SerializeField, Min(0f)] private float coyoteTime = 0.1f;
        [Tooltip("Segundos que se recuerda una pulsación de salto antes de tocar el suelo.")]
        [SerializeField, Min(0f)] private float jumpBufferTime = 0.12f;
        [SerializeField] private string jumpActionPath = "Player/Jump";

        private Rigidbody2D body;
        private GroundCheck groundCheck;
        private PlayerMovement movement;
        private PlayerCrouch crouch;
        private InputAction jumpAction;

        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpPressedTime = float.NegativeInfinity;
        private bool jumpCutApplied;

        public bool IsJumping { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            groundCheck = GetComponent<GroundCheck>();
            movement = GetComponent<PlayerMovement>();
            crouch = GetComponent<PlayerCrouch>();
            jumpAction = InputSystem.actions.FindAction(jumpActionPath, throwIfNotFound: true);
        }

        private void OnEnable() => jumpAction.Enable();

        private void Update()
        {
            if (groundCheck.IsGrounded && body.linearVelocity.y <= 0.01f)
            {
                lastGroundedTime = Time.time;
                IsJumping = false;
            }

            if (!movement.CanMove)
            {
                // Bloqueado (diálogo): olvidar pulsaciones para que no se
                // dispare un salto al cerrar la conversación.
                lastJumpPressedTime = float.NegativeInfinity;
                return;
            }

            if (jumpAction.WasPressedThisFrame())
                lastJumpPressedTime = Time.time;

            bool buffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool inCoyote = Time.time - lastGroundedTime <= coyoteTime;
            bool crouching = crouch != null && crouch.IsCrouching;

            if (buffered && inCoyote && !IsJumping && !crouching)
                Jump();

            if (IsJumping && !jumpCutApplied && !jumpAction.IsPressed() && body.linearVelocity.y > 0f)
            {
                body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * jumpCutMultiplier);
                jumpCutApplied = true;
            }
        }

        private void Jump()
        {
            float gravity = Mathf.Abs(Physics2D.gravity.y * body.gravityScale);
            float jumpVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpVelocity);

            IsJumping = true;
            jumpCutApplied = false;
            lastJumpPressedTime = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
        }
    }
}
