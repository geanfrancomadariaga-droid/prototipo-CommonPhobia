using UnityEngine;
using UnityEngine.UI;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Un retrato a un lado de la pantalla. Usa una copia propia del material
    /// de escala de grises para animar entre color (habla) y gris (escucha).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class PortraitSlot : MonoBehaviour
    {
        private static readonly int GrayscaleId = Shader.PropertyToID("_Grayscale");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        [SerializeField] private float transitionDuration = 0.2f;
        [SerializeField, Range(0f, 1f)] private float inactiveGrayscale = 1f;
        [SerializeField, Range(0f, 1f)] private float inactiveBrightness = 0.6f;

        private Image image;
        private Material material;

        private float grayscale, brightness = 1f, alpha;
        private float targetGrayscale, targetBrightness = 1f, targetAlpha;

        public CharacterData Character { get; private set; }

        private void Awake()
        {
            image = GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;

            var source = image.material;
            if (source != null && source.HasProperty(GrayscaleId))
            {
                material = new Material(source) { name = source.name + " (Instancia)" };
                image.material = material;
            }
            else
            {
                Debug.LogWarning("[PortraitSlot] El Image no tiene el material de escala de grises; solo se oscurecerá.", this);
            }
            HideImmediate();
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        /// <summary>Muestra un personaje con una expresión, hablando o escuchando.</summary>
        public void Show(CharacterData character, Sprite sprite, bool speaking)
        {
            if (sprite != null) image.sprite = sprite;
            Character = character;
            targetAlpha = 1f;
            SetSpeaking(speaking);
        }

        public void SetSpeaking(bool speaking)
        {
            targetGrayscale = speaking ? 0f : inactiveGrayscale;
            targetBrightness = speaking ? 1f : inactiveBrightness;
        }

        public void HideImmediate()
        {
            Character = null;
            grayscale = targetGrayscale = inactiveGrayscale;
            brightness = targetBrightness = inactiveBrightness;
            alpha = targetAlpha = 0f;
            Apply();
        }

        private void Update()
        {
            float step = transitionDuration > 0f ? Time.unscaledDeltaTime / transitionDuration : 1f;
            grayscale = Mathf.MoveTowards(grayscale, targetGrayscale, step);
            brightness = Mathf.MoveTowards(brightness, targetBrightness, step);
            alpha = Mathf.MoveTowards(alpha, targetAlpha, step);
            Apply();
        }

        private void Apply()
        {
            if (material != null)
            {
                material.SetFloat(GrayscaleId, grayscale);
                material.SetFloat(BrightnessId, brightness);
                image.color = new Color(1f, 1f, 1f, alpha);
            }
            else
            {
                image.color = new Color(brightness, brightness, brightness, alpha);
            }
            image.enabled = alpha > 0f;
        }
    }
}
