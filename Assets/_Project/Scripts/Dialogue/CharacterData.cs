using System;
using System.Collections.Generic;
using UnityEngine;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Datos de un personaje que habla en los diálogos: cómo se llama en Yarn,
    /// qué nombre se muestra, en qué lado va su retrato y sus expresiones.
    /// </summary>
    [CreateAssetMenu(menuName = "CommonPhobia/Dialogue/Character", fileName = "Character_")]
    public class CharacterData : ScriptableObject
    {
        public enum PortraitSide { Left, Right }

        [Serializable]
        public struct Expression
        {
            public string name;
            [Tooltip("Retrato con la boca cerrada.")]
            public Sprite sprite;
            [Tooltip("Opcional. Misma expresión con la boca abierta; se alterna con 'sprite' mientras el personaje habla.")]
            public Sprite talkingSprite;

            public bool CanTalk => sprite != null && talkingSprite != null;
        }

        [Tooltip("Nombre tal como se escribe en Yarn antes de los dos puntos. " +
                 "Para 'NPC: Hola' el id es NPC (los dos puntos finales se ignoran).")]
        [SerializeField] private string id;

        [Tooltip("Nombre que se muestra en la burbuja. Si está vacío se usa el id.")]
        [SerializeField] private string displayName;

        [SerializeField] private PortraitSide side = PortraitSide.Right;

        [SerializeField] private List<Expression> expressions = new();

        [Tooltip("Expresión que se usa cuando la línea no lleva #expr:nombre.")]
        [SerializeField] private string defaultExpression = "neutral";

        public string Id => NormalizeId(id);
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? Id : displayName;
        public PortraitSide Side => side;
        public string DefaultExpression => defaultExpression;

        /// <summary>
        /// Devuelve la expresión pedida. Si no existe (o no se pide ninguna)
        /// usa la expresión por defecto, y si tampoco existe, la primera de la
        /// lista.
        /// </summary>
        public Expression GetExpression(string expression)
        {
            if (!string.IsNullOrWhiteSpace(expression))
            {
                if (TryGetExpression(expression, out var found)) return found;
                Debug.LogWarning($"[CharacterData] {name} no tiene la expresión '{expression}'. Se usa '{defaultExpression}'.", this);
            }

            if (TryGetExpression(defaultExpression, out var fallback)) return fallback;
            return expressions.Count > 0 ? expressions[0] : default;
        }

        public bool TryGetExpression(string expression, out Expression result)
        {
            foreach (var e in expressions)
            {
                if (e.sprite != null && string.Equals(e.name, expression, StringComparison.OrdinalIgnoreCase))
                {
                    result = e;
                    return true;
                }
            }
            result = default;
            return false;
        }

        public static string NormalizeId(string value) =>
            string.IsNullOrEmpty(value) ? string.Empty : value.Trim().TrimEnd(':').Trim();
    }
}
