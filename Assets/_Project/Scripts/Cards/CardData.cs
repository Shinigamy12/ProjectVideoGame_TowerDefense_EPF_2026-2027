using UnityEngine;

namespace _Project.Scripts.Cards
{
    public abstract class CardData : ScriptableObject
    {
        [Header("Affichage")]
        [Tooltip("Nom affiché sur la carte")]
        [SerializeField] private string _displayName;

        [Tooltip("Texte affiché sous le nom, qui explique l'effet de la carte")]
        [SerializeField, TextArea(2, 4)] private string _description;

        [SerializeField] private Sprite _icon;

        [Header("Tirage")]
        [Tooltip("Chance relative d'être tirée : une carte de poids 2 sort deux fois plus souvent qu'une carte de poids 1")]
        [SerializeField, Range(0.1f, 10f)] private float _weight = 1f;

        // virtual : une carte générée au tirage construit son nom et son texte elle-même (WeaponUpgradeOffer)
        public virtual string DisplayName => _displayName;
        public virtual string Description => _description;
        public Sprite Icon => _icon;
        public float Weight => _weight;

        public abstract void Apply(CardContext context);

        // La carte peut-elle sortir d'un tirage dans l'état actuel du jeu ? Chaque type de carte décide (SCRUM-126)
        public virtual bool CanBeDrawn(CardContext context) => true;

        // Carte vraiment proposée au joueur quand celle-ci sort d'un tirage : elle-même,
        // sauf pour une carte modèle qui fabrique une carte au hasard (WeaponUpgradeCardData, SCRUM-127)
        public virtual CardData CreateDrawnCard(CardContext context) => this;
    }
}
