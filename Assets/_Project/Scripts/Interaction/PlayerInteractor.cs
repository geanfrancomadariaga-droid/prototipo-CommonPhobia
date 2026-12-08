using UnityEngine;
using UnityEngine.InputSystem;

namespace CommonPhobia.Interaction
{
    /// <summary>
    /// Va en el jugador. Recuerda el Interactable cercano y lo activa al pulsar
    /// la acción "Player/Interact" (E en las Project-wide Actions).
    /// Centralizar el input aquí evita que cada NPC lea el teclado por su cuenta.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private string interactActionPath = "Player/Interact";

        private InputAction interactAction;
        private Interactable current;

        public Interactable Current => current;

        private void Awake()
        {
            interactAction = InputSystem.actions.FindAction(interactActionPath, throwIfNotFound: true);
        }

        private void OnEnable() => interactAction.Enable();

        private void Update()
        {
            // WasPressedThisFrame ignora las interactions (la acción trae "Hold"
            // por defecto), así una pulsación corta de E basta.
            if (current != null && interactAction.WasPressedThisFrame())
                current.Interact(gameObject);
        }

        internal void SetCurrent(Interactable interactable)
        {
            current = interactable;
            Debug.Log($"[PlayerInteractor] Cerca de {interactable.DisplayName}. Pulsa E.", interactable);
        }

        internal void ClearCurrent(Interactable interactable)
        {
            if (current == interactable)
                current = null;
        }
    }
}
