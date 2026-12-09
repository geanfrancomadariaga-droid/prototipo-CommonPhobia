using System.Collections;
using UnityEngine;

namespace CommonPhobia.UI
{
    /// <summary>
    /// Fundido a negro de pantalla completa. Va en una Image negra dentro del
    /// TransitionCanvas. Usa tiempo sin escalar para funcionar aunque el juego
    /// esté en pausa.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        private CanvasGroup group;

        public bool IsFading { get; private set; }

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        /// <summary>Lleva la opacidad a <paramref name="target"/> (0 transparente, 1 negro).</summary>
        public IEnumerator FadeTo(float target, float duration)
        {
            IsFading = true;
            float start = group.alpha;

            if (duration > 0f)
            {
                for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
                {
                    group.alpha = Mathf.Lerp(start, target, t / duration);
                    yield return null;
                }
            }

            group.alpha = target;
            // Mientras está en negro, bloquea clics a la UI de debajo.
            group.blocksRaycasts = target > 0.5f;
            IsFading = false;
        }
    }
}
