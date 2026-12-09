using UnityEngine;
using UnityEngine.InputSystem;
using Yarn.Unity;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Punto de entrada único para el diálogo. Va junto al DialogueRunner.
    ///
    /// - Avanza las líneas con la acción "Player/Interact" (E), llamando al
    ///   LineAdvancer de Yarn (que debe estar en modo Manual).
    /// - Evita que una misma pulsación de E haga dos cosas:
    ///   la E que abre el diálogo no lo avanza, y la E que lo cierra no lo
    ///   vuelve a abrir.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class DialogueController : MonoBehaviour
    {
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private LineAdvancer lineAdvancer;
        [SerializeField] private string advanceActionPath = "Player/Interact";

        private InputAction advanceAction;

        // Estado del diálogo al final del frame anterior (se actualiza en LateUpdate).
        private bool wasRunningLastFrame;

        public DialogueRunner Runner => dialogueRunner;

        public bool IsRunning => dialogueRunner != null && dialogueRunner.IsDialogueRunning;

        /// <summary>
        /// True si hubo diálogo en algún momento de este frame. Mientras sea
        /// true, la pulsación actual pertenece al diálogo y no debe usarse
        /// para iniciar otro.
        /// </summary>
        public bool IsBusyThisFrame => IsRunning || wasRunningLastFrame;

        private void Awake()
        {
            if (dialogueRunner == null) dialogueRunner = GetComponent<DialogueRunner>();
            if (lineAdvancer == null) lineAdvancer = GetComponentInChildren<LineAdvancer>(true);
            advanceAction = InputSystem.actions.FindAction(advanceActionPath, throwIfNotFound: true);
        }

        private void OnEnable() => advanceAction.Enable();

        private void Update()
        {
            // Solo avanzamos si el diálogo ya estaba abierto antes de este
            // frame: así la E que lo acaba de abrir no salta la primera línea.
            if (!IsRunning || !wasRunningLastFrame || lineAdvancer == null)
                return;

            // WasPressedThisFrame ignora la interaction "Hold" de la acción.
            if (advanceAction.WasPressedThisFrame())
                lineAdvancer.RequestHurryUpContent();
        }

        private void LateUpdate()
        {
            wasRunningLastFrame = IsRunning;
        }
    }
}
