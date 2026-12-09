using CommonPhobia.Interaction;
using CommonPhobia.Player;
using UnityEngine;
using Yarn.Unity;
using Yarn.Unity.Attributes;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Interactable que abre un nodo de Yarn. Bloquea el movimiento del
    /// jugador mientras dura el diálogo y lo restaura al terminar.
    /// </summary>
    public class YarnInteractable : Interactable
    {
        [SerializeField] private DialogueController dialogueController;

        [Tooltip("Proyecto del que sale la lista de nodos. Si el DialogueRunner tiene otro, se cambia al iniciar.")]
        [SerializeField] private YarnProject yarnProject;

        [SerializeField, YarnNode(nameof(yarnProject))] private string startNode;

        private void Awake()
        {
            if (dialogueController == null)
                dialogueController = FindAnyObjectByType<DialogueController>();
        }

        public override void Interact(GameObject interactor)
        {
            if (dialogueController == null || dialogueController.Runner == null)
            {
                Debug.LogError($"[YarnInteractable] {name} no encuentra un DialogueController con DialogueRunner.", this);
                return;
            }

            // Si hay diálogo (o lo hubo en este mismo frame), esta pulsación
            // ya pertenece a él: no reiniciar.
            if (dialogueController.IsBusyThisFrame)
                return;

            if (string.IsNullOrEmpty(startNode))
            {
                Debug.LogError($"[YarnInteractable] {name} no tiene nodo asignado.", this);
                return;
            }

            RunDialogue(interactor);
        }

        private async void RunDialogue(GameObject interactor)
        {
            var runner = dialogueController.Runner;
            var movement = interactor.GetComponent<PlayerMovement>();
            if (movement != null) movement.CanMove = false;

            try
            {
                if (yarnProject != null && runner.YarnProject != yarnProject)
                    runner.SetProject(yarnProject);

                await runner.RunDialogue(startNode);
            }
            finally
            {
                if (movement != null) movement.CanMove = true;
            }
        }
    }
}
