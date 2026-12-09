using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Una burbuja de la columna de diálogo. La posición, el color y la
    /// opacidad los decide BubbleDialoguePresenter; aquí solo se animan.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class DialogueBubble : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private GameObject nameContainer;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text bodyText;

        private RectTransform rect;
        private CanvasGroup group;

        private float fromY, toY, fromAlpha, toAlpha;
        private Color fromColor, toColor;
        private float elapsed, duration;

        public TMP_Text Body => bodyText;
        public RectTransform Rect => rect;
        public float Height => rect.rect.height;
        public bool IsAnimating => elapsed < duration;
        public float TargetY => toY;

        private void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        /// <summary>
        /// Prepara la burbuja para una línea. speakerName vacío = narrador.
        /// </summary>
        public void Setup(string speakerName, float width)
        {
            bool hasSpeaker = !string.IsNullOrWhiteSpace(speakerName);
            if (nameContainer != null) nameContainer.SetActive(hasSpeaker);
            if (nameText != null) nameText.text = hasSpeaker ? speakerName : string.Empty;
            bodyText.fontStyle = hasSpeaker ? FontStyles.Normal : FontStyles.Italic;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        /// <summary>Recalcula el alto según el texto ya asignado.</summary>
        public void RebuildLayout() => LayoutRebuilder.ForceRebuildLayoutImmediate(rect);

        public void SetImmediate(float y, Color color, float alpha)
        {
            fromY = toY = y;
            fromColor = toColor = color;
            fromAlpha = toAlpha = alpha;
            elapsed = duration = 0f;
            Apply(1f);
        }

        public void AnimateTo(float y, Color color, float alpha, float seconds)
        {
            fromY = rect.anchoredPosition.y;
            fromColor = background != null ? background.color : color;
            fromAlpha = group.alpha;
            toY = y;
            toColor = color;
            toAlpha = alpha;
            elapsed = 0f;
            duration = Mathf.Max(0f, seconds);
            if (duration == 0f) Apply(1f);
        }

        private void Update()
        {
            if (!IsAnimating) return;
            elapsed += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(elapsed / duration));
        }

        private void Apply(float t)
        {
            float k = t * t * (3f - 2f * t); // smoothstep
            var p = rect.anchoredPosition;
            p.y = Mathf.LerpUnclamped(fromY, toY, k);
            rect.anchoredPosition = p;
            if (background != null) background.color = Color.LerpUnclamped(fromColor, toColor, k);
            group.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, k);
        }
    }
}
