using UnityEngine;

namespace CommonPhobia.Interaction
{
    /// <summary>
    /// Algo con lo que el jugador puede interactuar estando dentro de su trigger.
    /// No lee input: el PlayerInteractor decide cuándo llamar a Interact().
    /// Más adelante aquí se arrancará el nodo de Yarn correspondiente.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Interactable : MonoBehaviour
    {
        [SerializeField] private string displayName = "NPC";

        public string DisplayName => displayName;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        public virtual void Interact(GameObject interactor)
        {
            Debug.Log($"[Interactable] {interactor.name} interactúa con {displayName}", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerInteractor interactor))
                interactor.SetCurrent(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerInteractor interactor))
                interactor.ClearCurrent(this);
        }
    }
}
