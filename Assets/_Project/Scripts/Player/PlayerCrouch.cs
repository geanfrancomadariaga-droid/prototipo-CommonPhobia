using UnityEngine;
using UnityEngine.InputSystem;

namespace CommonPhobia.Player
{
    /// <summary>
    /// Agacharse manteniendo la acción "Player/Crouch".
    /// Reduce el collider (desde los pies), baja la velocidad y no deja
    /// levantarse si hay techo encima. Respeta PlayerMovement.CanMove.
    /// El escalado del visual es un placeholder hasta tener animaciones.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(PlayerMovement), typeof(GroundCheck))]
    public class PlayerCrouch : MonoBehaviour
    {
        [Tooltip("Hijo con el SpriteRenderer; se escala en Y como placeholder.")]
        [SerializeField] private Transform visual;
        [Tooltip("Alto del collider agachado respecto al de pie.")]
        [SerializeField, Range(0.1f, 1f)] private float crouchHeightFactor = 0.5f;
        [Tooltip("Multiplicador de velocidad lateral agachado.")]
        [SerializeField, Range(0f, 1f)] private float crouchSpeedMultiplier = 0.5f;
        [Tooltip("Capas que cuentan como techo al intentar levantarse.")]
        [SerializeField] private LayerMask ceilingLayers;
        [SerializeField] private string crouchActionPath = "Player/Crouch";

        private BoxCollider2D box;
        private Rigidbody2D body;
        private PlayerMovement movement;
        private GroundCheck groundCheck;
        private InputAction crouchAction;

        private Vector2 standSize;
        private Vector2 standOffset;
        private Vector3 visualStandScale;

        public bool IsCrouching { get; private set; }

        private void Reset()
        {
            ceilingLayers = LayerMask.GetMask("Ground");
            var child = transform.Find("Visual");
            if (child != null) visual = child;
        }

        private void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            body = GetComponent<Rigidbody2D>();
            movement = GetComponent<PlayerMovement>();
            groundCheck = GetComponent<GroundCheck>();
            crouchAction = InputSystem.actions.FindAction(crouchActionPath, throwIfNotFound: true);

            standSize = box.size;
            standOffset = box.offset;
            if (visual != null) visualStandScale = visual.localScale;
        }

        private void OnEnable() => crouchAction.Enable();

        private void Update()
        {
            // Bloqueado (diálogo): se mantiene el estado actual.
            if (!movement.CanMove)
                return;

            bool wantsCrouch = crouchAction.IsPressed();

            if (wantsCrouch && !IsCrouching && groundCheck.IsGrounded)
                SetCrouching(true);
            else if (!wantsCrouch && IsCrouching && HasRoomToStand())
                SetCrouching(false);
        }

        private void SetCrouching(bool crouching)
        {
            IsCrouching = crouching;

            if (crouching)
            {
                float height = standSize.y * crouchHeightFactor;
                box.size = new Vector2(standSize.x, height);
                // Mantener la base del collider en los pies.
                box.offset = new Vector2(standOffset.x, standOffset.y - (standSize.y - height) * 0.5f);
            }
            else
            {
                box.size = standSize;
                box.offset = standOffset;
            }

            movement.SpeedMultiplier = crouching ? crouchSpeedMultiplier : 1f;

            if (visual != null)
                visual.localScale = crouching
                    ? new Vector3(visualStandScale.x, visualStandScale.y * crouchHeightFactor, visualStandScale.z)
                    : visualStandScale;
        }

        /// <summary>Comprueba la franja que ocuparía el collider al ponerse de pie.</summary>
        private bool HasRoomToStand()
        {
            GetStandUpArea(out var center, out var size);
            return Physics2D.OverlapBox(center, size, 0f, ceilingLayers) == null;
        }

        private void GetStandUpArea(out Vector2 center, out Vector2 size)
        {
            Vector2 origin = body != null ? body.position : (Vector2)transform.position;
            float crouchHeight = standSize.y * crouchHeightFactor;
            float standBottom = standOffset.y - standSize.y * 0.5f;
            float freeHeight = standSize.y - crouchHeight;

            // Un poco más estrecha y baja para no tocar paredes ni el propio borde.
            size = new Vector2(standSize.x * 0.9f, Mathf.Max(0.01f, freeHeight - 0.02f));
            center = origin + new Vector2(standOffset.x, standBottom + crouchHeight + freeHeight * 0.5f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !IsCrouching) return;
            GetStandUpArea(out var center, out var size);
            Gizmos.color = HasRoomToStand() ? Color.cyan : Color.magenta;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
