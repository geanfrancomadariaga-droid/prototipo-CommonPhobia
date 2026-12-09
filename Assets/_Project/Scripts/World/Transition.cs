using System.Collections;
using CommonPhobia.Player;
using CommonPhobia.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CommonPhobia.World
{
    /// <summary>
    /// Zona de paso (escalera, puerta...). Si el jugador está dentro, en el
    /// suelo y con control, al pulsar arriba (eje Y positivo de Player/Move):
    /// bloquea CanMove, funde a negro, lo mueve al destino, cambia los límites
    /// de la cámara, funde de vuelta y devuelve CanMove.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Transition : MonoBehaviour
    {
        [Header("Destino")]
        [Tooltip("Dónde aparece el jugador (sus pies).")]
        [SerializeField] private Transform destination;
        [Tooltip("Collider de límites de cámara del cuarto de destino.")]
        [SerializeField] private Collider2D destinationCameraBounds;

        // PUNTO DE EXTENSIÓN (destino en otra escena), sin implementar todavía.
        // Cuando haga falta: añadir aquí algo como
        //     [SerializeField] private string destinationScene;
        //     [SerializeField] private string destinationSpawnId;
        // y sobrescribir/ampliar MoveToDestination para que, si destinationScene
        // no está vacío, cargue la escena (SceneManager.LoadSceneAsync) con la
        // pantalla ya en negro, busque el punto de aparición por id y sus
        // límites de cámara, y continúe desde ahí. El jugador, la cámara y el
        // TransitionCanvas tendrían que sobrevivir a la carga (DontDestroyOnLoad
        // o escena persistente); el resto de Run() no necesita cambios.

        [Header("Referencias (si están vacías se buscan en la escena)")]
        [SerializeField] private ScreenFader fader;
        [SerializeField] private CinemachineConfiner2D cameraConfiner;

        [Header("Tiempos (segundos)")]
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.25f;
        [SerializeField, Min(0f)] private float holdDuration = 0.1f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.25f;

        [Header("Entrada")]
        [SerializeField, Range(0.1f, 1f)] private float upThreshold = 0.5f;
        [SerializeField] private string moveActionPath = "Player/Move";

        private static bool anyTransitionRunning;

        private InputAction moveAction;
        private PlayerMovement playerInside;
        private bool waitForUpRelease;

        /// <summary>True mientras cualquier transición está en curso.</summary>
        public static bool IsAnyTransitionRunning => anyTransitionRunning;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Awake()
        {
            moveAction = InputSystem.actions.FindAction(moveActionPath, throwIfNotFound: true);
            if (fader == null) fader = FindAnyObjectByType<ScreenFader>();
            if (cameraConfiner == null) cameraConfiner = FindAnyObjectByType<CinemachineConfiner2D>();
        }

        private void OnEnable() => moveAction.Enable();

        private void OnDisable()
        {
            playerInside = null;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!TryGetPlayer(other, out var player)) return;
            playerInside = player;
            // Si entra ya pulsando arriba (p. ej. al llegar por otra escalera),
            // exigir que suelte antes de poder usar esta.
            waitForUpRelease = IsUpHeld();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (TryGetPlayer(other, out var player) && player == playerInside)
                playerInside = null;
        }

        private void Update()
        {
            if (playerInside == null || anyTransitionRunning) return;

            if (!IsUpHeld())
            {
                waitForUpRelease = false;
                return;
            }

            if (waitForUpRelease || !CanStart(playerInside)) return;

            StartCoroutine(Run(playerInside));
        }

        private bool CanStart(PlayerMovement player)
        {
            if (destination == null)
            {
                Debug.LogWarning($"[Transition] {name} no tiene destino.", this);
                waitForUpRelease = true;
                return false;
            }

            // CanMove es false durante un diálogo (y durante otra transición).
            return player.CanMove && IsGrounded(player);
        }

        private IEnumerator Run(PlayerMovement player)
        {
            anyTransitionRunning = true;
            player.CanMove = false;

            try
            {
                if (fader != null) yield return fader.FadeTo(1f, fadeOutDuration);

                yield return MoveToDestination(player);

                if (holdDuration > 0f) yield return new WaitForSecondsRealtime(holdDuration);
                if (fader != null) yield return fader.FadeTo(0f, fadeInDuration);
            }
            finally
            {
                player.CanMove = true;
                anyTransitionRunning = false;
            }
        }

        /// <summary>
        /// Mueve al jugador y la cámara al destino. Es el paso que cambiará
        /// cuando el destino pueda estar en otra escena (ver comentario arriba).
        /// </summary>
        protected virtual IEnumerator MoveToDestination(PlayerMovement player)
        {
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 target = destination.position;

            if (body != null)
            {
                body.position = target;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = new Vector3(target.x, target.y, player.transform.position.z);
            Physics2D.SyncTransforms();

            if (cameraConfiner != null && destinationCameraBounds != null)
            {
                cameraConfiner.BoundingShape2D = destinationCameraBounds;
                cameraConfiner.InvalidateBoundingShapeCache();

                // Con la pantalla en negro, que la cámara salte al nuevo
                // encuadre en vez de desplazarse con amortiguación.
                if (cameraConfiner.TryGetComponent(out CinemachineVirtualCameraBase vcam))
                    vcam.PreviousStateIsValid = false;
            }

            // Un frame para que física y cámara se asienten antes del fundido de vuelta.
            yield return null;
        }

        private bool IsUpHeld() => moveAction.ReadValue<Vector2>().y > upThreshold;

        private bool IsGrounded(PlayerMovement player)
        {
            if (player.TryGetComponent(out IGroundedProvider grounded))
                return grounded.IsGrounded;

            // Sin detector de suelo no se puede saber si está en el aire:
            // no se permite la transición y se avisa de la configuración.
            Debug.LogWarning($"[Transition] {player.name} no tiene un IGroundedProvider (p. ej. GroundCheck).", this);
            waitForUpRelease = true;
            return false;
        }

        private static bool TryGetPlayer(Collider2D other, out PlayerMovement player)
        {
            player = null;
            var body = other.attachedRigidbody;
            return body != null && body.TryGetComponent(out player);
        }
    }
}
