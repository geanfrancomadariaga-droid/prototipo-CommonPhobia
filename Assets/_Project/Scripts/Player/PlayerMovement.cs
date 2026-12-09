using UnityEngine;
using UnityEngine.InputSystem;

namespace CommonPhobia.Player
{
    /// <summary>
    /// Movimiento lateral del jugador. Lee la acción "Player/Move" de las
    /// Project-wide Actions del Input System y solo usa el eje X. La
    /// velocidad vertical la deja a la física (gravedad y salto).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 3f;
        [SerializeField] private string moveActionPath = "Player/Move";

        private Rigidbody2D body;
        private InputAction moveAction;
        private float horizontalInput;

        /// <summary>
        /// Permite bloquear el control del jugador (p. ej. durante un diálogo).
        /// PlayerJump y PlayerCrouch también lo respetan.
        /// </summary>
        public bool CanMove { get; set; } = true;

        /// <summary>Multiplica la velocidad lateral (p. ej. 0.5 al agacharse).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            moveAction = InputSystem.actions.FindAction(moveActionPath, throwIfNotFound: true);
        }

        private void OnEnable() => moveAction.Enable();

        private void Update()
        {
            horizontalInput = CanMove ? moveAction.ReadValue<Vector2>().x : 0f;
        }

        private void FixedUpdate()
        {
            body.linearVelocity = new Vector2(horizontalInput * moveSpeed * SpeedMultiplier, body.linearVelocity.y);
        }
    }
}
