using System;
using UnityEngine;

namespace _Project.Scripts.Cards.Choice
{
    // Bandeau d'un type de carte, réglé dans le prefab CardView (SCRUM-89)
    [Serializable]
    public class CardTypeStyle
    {
        [SerializeField] private CardType _type;

        [Tooltip("Texte du bandeau")]
        [SerializeField] private string _label;

        [Tooltip("Couleur du bandeau")]
        [SerializeField] private Color _color;

        public CardTypeStyle(CardType type, string label, Color color)
        {
            _type = type;
            _label = label;
            _color = color;
        }

        public CardType Type => _type;
        public string Label => _label;
        public Color Color => _color;
    }
}
