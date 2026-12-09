using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Yarn.Unity;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Presentador de diálogo con burbujas apiladas y retratos a los lados.
    ///
    /// - Cada línea crea una burbuja abajo de la columna y empuja las
    ///   anteriores hacia arriba. La última es blanca y opaca; las anteriores
    ///   pasan a gris y se desvanecen. Las que pasan del máximo se reciclan.
    /// - El texto sale con la máquina de escribir de Yarn. El LineAdvancer se
    ///   registra solo en esa máquina (en su Start), así que la primera E
    ///   completa la línea y la segunda avanza, igual que con el LinePresenter.
    /// - La etiqueta opcional #expr:nombre cambia la expresión del retrato.
    ///   Las líneas sin personaje (narrador) apagan los dos retratos.
    /// </summary>
    public class BubbleDialoguePresenter : DialoguePresenterBase
    {
        private const string ExpressionTagPrefix = "expr:";

        [Header("Personajes")]
        [SerializeField] private CharacterDatabase characters;
        [Tooltip("Personaje presente en todas las conversaciones: su retrato aparece (en gris) desde el inicio.")]
        [SerializeField] private CharacterData protagonist;

        [Header("Referencias")]
        [SerializeField] private CanvasGroup rootGroup;
        [SerializeField] private RectTransform bubbleColumn;
        [SerializeField] private DialogueBubble bubblePrefab;
        [SerializeField] private PortraitSlot leftPortrait;
        [SerializeField] private PortraitSlot rightPortrait;

        [Header("Burbujas")]
        [SerializeField, Min(1)] private int maxVisibleBubbles = 4;
        [SerializeField, Min(0f)] private float bubbleSpacing = 16f;
        [SerializeField, Min(0f)] private float pushDuration = 0.18f;
        [Tooltip("Distancia desde la que entra la burbuja nueva por debajo.")]
        [SerializeField] private float enterOffset = 24f;
        [SerializeField] private Color currentBubbleColor = Color.white;
        [SerializeField] private Color previousBubbleColor = new(0.62f, 0.62f, 0.65f, 1f);
        [Tooltip("Opacidad de la burbuja anterior a la actual.")]
        [SerializeField, Range(0f, 1f)] private float previousBubbleAlpha = 0.8f;
        [Tooltip("Opacidad que pierde cada burbuja más antigua.")]
        [SerializeField, Range(0f, 1f)] private float alphaFalloffPerBubble = 0.22f;

        [Header("Máquina de escribir")]
        [SerializeField, Min(0)] private int lettersPerSecond = 45;
        [Tooltip("Manejadores de marcado extra. El LineAdvancer se añade solo; no hace falta ponerlo aquí.")]
        [SerializeField] private List<ActionMarkupHandler> eventHandlers = new();

        [Header("Boca")]
        [Tooltip("Segundos entre boca cerrada y abierta mientras se escribe la línea.")]
        [SerializeField, Min(0.01f)] private float mouthFrameDuration = 0.12f;

        [Header("Fundido")]
        [SerializeField, Min(0f)] private float fadeInDuration = 0.25f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.2f;

        // Índice 0 = la burbuja más nueva (la de abajo).
        private readonly List<DialogueBubble> visible = new();
        private readonly List<DialogueBubble> leaving = new();
        private readonly Stack<DialogueBubble> pool = new();

        private LetterTypewriter typewriter;

        private void Awake()
        {
            // Se crea en Awake para que el LineAdvancer, en su Start, se
            // registre en ella y sepa cuándo la línea terminó de escribirse.
            var handlers = new List<IActionMarkupHandler> { new PauseEventProcessor() };
            handlers.AddRange(eventHandlers);
            typewriter = new LetterTypewriter
            {
                ActionMarkupHandlers = handlers,
                CharactersPerSecond = lettersPerSecond,
            };
            Typewriter = typewriter;

            if (rootGroup != null)
            {
                rootGroup.alpha = 0f;
                rootGroup.interactable = false;
                rootGroup.blocksRaycasts = false;
            }
        }

        public override async YarnTask OnDialogueStartedAsync(CancellationToken token)
        {
            ClearBubbles();
            leftPortrait.HideImmediate();
            rightPortrait.HideImmediate();
            if (protagonist != null)
                SlotFor(protagonist).Show(protagonist, protagonist.GetExpression(null), speaking: false);

            if (rootGroup != null)
                await Effects.FadeAlphaAsync(rootGroup, 0f, 1f, fadeInDuration, token).SuppressCancellationThrow();
        }

        public override async YarnTask OnDialogueCompleteAsync(CancellationToken token)
        {
            if (rootGroup != null)
                await Effects.FadeAlphaAsync(rootGroup, rootGroup.alpha, 0f, fadeOutDuration, token).SuppressCancellationThrow();

            ClearBubbles();
            leftPortrait.HideImmediate();
            rightPortrait.HideImmediate();
        }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            var character = characters != null ? characters.Find(line.CharacterName) : null;
            if (character == null && !string.IsNullOrWhiteSpace(line.CharacterName))
                Debug.LogWarning($"[BubbleDialoguePresenter] '{line.CharacterName}' no está en la CharacterDatabase.", this);

            var speakingSlot = UpdatePortraits(character, GetExpression(line));

            var text = line.TextWithoutCharacterName;
            string speaker = character != null ? character.DisplayName : line.CharacterName;

            var bubble = GetBubble();
            bubble.Setup(speaker, bubbleColumn.rect.width);
            typewriter.TextElement = bubble.Body;
            typewriter.PrepareForContent(text);
            bubble.RebuildLayout();
            PushBubbles(bubble);

            // La boca se mueve solo mientras se escribe; al completarse la
            // línea (sola o con la E) vuelve a quedar cerrada.
            if (speakingSlot != null) speakingSlot.StartTalking(mouthFrameDuration);
            try
            {
                await typewriter.RunTypewriter(text, token.HurryUpToken).SuppressCancellationThrow();
            }
            finally
            {
                if (speakingSlot != null) speakingSlot.StopTalking();
            }
            await YarnTask.WaitUntilCanceled(token.NextContentToken).SuppressCancellationThrow();

            // No se llama a ContentDidDismiss: pondría maxVisibleCharacters a 0
            // y borraría el texto de la burbuja, que debe seguir en la columna.
            typewriter.ContentWillDismiss();
        }

        // ---------- Retratos ----------

        private static string GetExpression(LocalizedLine line)
        {
            foreach (var tag in line.Metadata)
            {
                if (tag.StartsWith(ExpressionTagPrefix, System.StringComparison.OrdinalIgnoreCase))
                    return tag.Substring(ExpressionTagPrefix.Length).Trim();
            }
            return null;
        }

        private PortraitSlot SlotFor(CharacterData c) =>
            c.Side == CharacterData.PortraitSide.Left ? leftPortrait : rightPortrait;

        /// <summary>Actualiza los retratos y devuelve el del que habla (null si es el narrador).</summary>
        private PortraitSlot UpdatePortraits(CharacterData speaker, string expression)
        {
            if (speaker == null)
            {
                // Narrador: los dos retratos se apagan.
                leftPortrait.SetSpeaking(false);
                rightPortrait.SetSpeaking(false);
                return null;
            }

            var slot = SlotFor(speaker);
            var other = slot == leftPortrait ? rightPortrait : leftPortrait;
            slot.Show(speaker, speaker.GetExpression(expression), speaking: true);
            other.SetSpeaking(false);
            other.StopTalking();
            return slot;
        }

        // ---------- Burbujas ----------

        private DialogueBubble GetBubble()
        {
            var bubble = pool.Count > 0 ? pool.Pop() : Instantiate(bubblePrefab, bubbleColumn);
            bubble.gameObject.SetActive(true);
            bubble.transform.SetAsLastSibling();
            return bubble;
        }

        private void PushBubbles(DialogueBubble newest)
        {
            float shift = newest.Height + bubbleSpacing;

            // La nueva entra desde un poco más abajo, transparente.
            newest.SetImmediate(-enterOffset, currentBubbleColor, 0f);
            newest.AnimateTo(0f, currentBubbleColor, 1f, pushDuration);

            // Las anteriores suben, se vuelven grises y se desvanecen.
            for (int i = 0; i < visible.Count; i++)
            {
                float alpha = Mathf.Clamp01(previousBubbleAlpha - alphaFalloffPerBubble * i);
                visible[i].AnimateTo(visible[i].TargetY + shift, previousBubbleColor, alpha, pushDuration);
            }
            visible.Insert(0, newest);

            // Las que sobran salen hacia arriba desvaneciéndose y se reciclan.
            while (visible.Count > maxVisibleBubbles)
            {
                var old = visible[^1];
                visible.RemoveAt(visible.Count - 1);
                old.AnimateTo(old.TargetY, previousBubbleColor, 0f, pushDuration);
                leaving.Add(old);
            }
        }

        private void LateUpdate()
        {
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                if (leaving[i].IsAnimating) continue;
                Recycle(leaving[i]);
                leaving.RemoveAt(i);
            }
        }

        private void ClearBubbles()
        {
            foreach (var b in visible) Recycle(b);
            foreach (var b in leaving) Recycle(b);
            visible.Clear();
            leaving.Clear();
        }

        private void Recycle(DialogueBubble bubble)
        {
            bubble.Body.text = string.Empty;
            bubble.gameObject.SetActive(false);
            pool.Push(bubble);
        }
    }
}
