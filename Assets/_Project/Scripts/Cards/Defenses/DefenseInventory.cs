using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Cards.Defenses
{
    // Cartes de bâtiment possédées : une carte = un bâtiment à poser (2 cartes canon = 2 canons)
    public class DefenseInventory : MonoBehaviour
    {
        private readonly Dictionary<BuildingCardData, int> _counts = new();
        // Bâtiments obtenus depuis le début de la partie, posés compris : une défense posée ne se vend ni ne se perd
        // (seuls les murs ont des PV, et ils ne sont pas limités)
        private readonly Dictionary<BuildingCardData, int> _obtainedCounts = new();
        // Ordre d'obtention : la liste affichée ne change pas d'ordre à chaque ajout
        private readonly List<BuildingCardData> _cards = new();

        public IReadOnlyList<BuildingCardData> Cards => _cards;

        public event Action Changed;

        public int GetCount(BuildingCardData card)
        {
            return card != null && _counts.TryGetValue(card, out int count) ? count : 0;
        }

        public int GetObtainedCount(BuildingCardData card)
        {
            return card != null && _obtainedCounts.TryGetValue(card, out int count) ? count : 0;
        }

        public void Add(BuildingCardData card)
        {
            if (card == null) return;

            _obtainedCounts[card] = GetObtainedCount(card) + 1;

            if (_counts.TryGetValue(card, out int count))
            {
                _counts[card] = count + 1;
            }
            else
            {
                _counts[card] = 1;
                _cards.Add(card);
            }
            Changed?.Invoke();
        }

        // Renvoie false si la carte n'est pas dans l'inventaire
        public bool Remove(BuildingCardData card)
        {
            if (card == null || !_counts.TryGetValue(card, out int count)) return false;

            if (count > 1)
            {
                _counts[card] = count - 1;
            }
            else
            {
                _counts.Remove(card);
                _cards.Remove(card);
            }
            Changed?.Invoke();
            return true;
        }

        [ContextMenu("Test : retirer une carte de chaque type")]
        private void RemoveOneOfEach()
        {
            // Copie : Remove peut retirer un type de _cards pendant le parcours
            foreach (BuildingCardData card in _cards.ToArray())
            {
                Remove(card);
            }
        }
    }
}
