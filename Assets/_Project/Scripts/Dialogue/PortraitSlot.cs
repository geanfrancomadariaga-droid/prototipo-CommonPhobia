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

        private CharacterData.Expression expression;
        private bool talking, mouthOpen;
        private float mouthTimer, mouthFrameDuration = 0.12f;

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

        /// <summary>
        /// Muestra un personaje con una expresión. speaking decide color o gris;
        /// la boca se anima aparte con StartTalking/StopTalking.
        /// </summary>
        public void Show(CharacterData character, CharacterData.Expression expression, bool speaking)
        {
            StopTalking();
            this.expression = expression;
            if (expression.sprite != null) image.sprite = expression.sprite;
            Character = character;
            targetAlpha = 1f;
            SetSpeaking(speaking);
        }

        /// <summary>
        /// Alterna boca cerrada y abierta cada frameDuration segundos. Si la
        /// expresión no tiene versión hablando, el retrato se queda quieto.
        /// </summary>
        public void StartTalking(float frameDuration)
        {
            mouthFrameDuration = Mathf.Max(0.01f, frameDuration);
            talking = expression.CanTalk;
            mouthOpen = false;
            mouthTimer = 0f;
        }

        /// <summary>Deja de animar la boca y la deja cerrada.</summary>
        public void StopTalking()
        {
            talking = false;
            mouthOpen = false;
            if (expression.sprite != null) image.sprite = expression.sprite;
        }

        public bool IsTalking => talking;

        public void SetSpeaking(bool speaking)
        {
            targetGrayscale = speaking ? 0f : inactiveGrayscale;
            targetBrightness = speaking ? 1f : inactiveBrightness;
        }

        public void HideImmediate()
        {
            StopTalking();
            expression = default;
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

            if (talking)
            {
                mouthTimer += Time.unscaledDeltaTime;
                if (mouthTimer >= mouthFrameDuration)
                {
                    // % y no -=: tras un tirón de frame se alterna una sola
                    // vez, en lugar de cambiar en cada frame hasta ponerse al día.
                    mouthTimer %= mouthFrameDuration;
                    mouthOpen = !mouthOpen;
                    image.sprite = mouthOpen ? expression.talkingSprite : expression.sprite;
                }
            }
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
