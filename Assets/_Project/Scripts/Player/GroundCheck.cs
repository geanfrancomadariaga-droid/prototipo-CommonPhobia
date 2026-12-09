using UnityEngine;

namespace CommonPhobia.Player
{
    /// <summary>
    /// Detecta si el jugador está apoyado en algo de las capas de suelo.
    /// Usa una caja fina justo debajo del collider; es algo más estrecha que
    /// el collider para que las paredes laterales no cuenten como suelo.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class GroundCheck : MonoBehaviour, IGroundedProvider
    {
        [SerializeField] private LayerMask groundLayers;
        [Tooltip("Alto de la caja de detección bajo los pies, en unidades.")]
        [SerializeField, Min(0.01f)] private float checkDepth = 0.05f;
        [Tooltip("Ancho de la caja respecto al collider (menos de 1 evita detectar paredes).")]
        [SerializeField, Range(0.1f, 1f)] private float widthFactor = 0.9f;

        private Collider2D bodyCollider;

        public bool IsGrounded { get; private set; }

        public LayerMask GroundLayers => groundLayers;

        private void Reset()
        {
            groundLayers = LayerMask.GetMask("Ground");
        }

        private void Awake()
        {
            bodyCollider = GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            IsGrounded = Physics2D.OverlapBox(GetCheckCenter(), GetCheckSize(), 0f, groundLayers) != null;
        }

        private Vector2 GetCheckCenter()
        {
            var bounds = bodyCollider.bounds;
            return new Vector2(bounds.center.x, bounds.min.y - checkDepth * 0.5f);
        }

        private Vector2 GetCheckSize()
        {
            return new Vector2(bodyCollider.bounds.size.x * widthFactor, checkDepth);
        }

        private void OnDrawGizmosSelected()
        {
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (bodyCollider == null) return;
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(GetCheckCenter(), GetCheckSize());
        }
    }
}
