using System;
using UnityEngine;

namespace _Project.Scripts.Cards.Choice
{
    // Couleur du cadre d'une rareté, réglée dans le prefab CardView (SCRUM-89)
    [Serializable]
    public class CardRarityStyle
    {
        [SerializeField] private CardRarity _rarity;

        [Tooltip("Couleur du cadre")]
        [SerializeField] private Color _color;

        [Tooltip("Dessin de la carte entière pour cette rareté (SCRUM-89). Vide : fond uni et contour de la couleur ci-dessus")]
        [SerializeField] private Sprite _frame;

        public CardRarityStyle(CardRarity rarity, Color color)
        {
            _rarity = rarity;
            _color = color;
        }

        public CardRarity Rarity => _rarity;
        public Color Color => _color;
        public Sprite Frame => _frame;
    }
}
