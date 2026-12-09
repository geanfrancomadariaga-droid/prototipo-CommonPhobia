using System;
using System.Collections.Generic;
using UnityEngine;

namespace CommonPhobia.Dialogue
{
    /// <summary>
    /// Reúne todos los personajes con diálogo y los busca por el nombre que
    /// usa Yarn ("NPC" en "NPC: Hola").
    /// </summary>
    [CreateAssetMenu(menuName = "CommonPhobia/Dialogue/Character Database", fileName = "CharacterDatabase")]
    public class CharacterDatabase : ScriptableObject
    {
        [SerializeField] private List<CharacterData> characters = new();

        private Dictionary<string, CharacterData> byId;

        public IReadOnlyList<CharacterData> Characters => characters;

        /// <summary>Busca un personaje por su id de Yarn. Devuelve null si no existe.</summary>
        public CharacterData Find(string yarnName)
        {
            if (string.IsNullOrWhiteSpace(yarnName)) return null;
            if (byId == null) BuildCache();
            byId.TryGetValue(CharacterData.NormalizeId(yarnName), out var character);
            return character;
        }

        private void OnEnable() => byId = null;
        private void OnValidate() => byId = null;

        private void BuildCache()
        {
            byId = new Dictionary<string, CharacterData>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in characters)
            {
                if (c == null) continue;
                if (string.IsNullOrEmpty(c.Id))
                {
                    Debug.LogWarning($"[CharacterDatabase] {c.name} no tiene id.", c);
                    continue;
                }
                if (!byId.TryAdd(c.Id, c))
                    Debug.LogWarning($"[CharacterDatabase] Id repetido '{c.Id}' en {c.name}.", c);
            }
        }
    }
}
