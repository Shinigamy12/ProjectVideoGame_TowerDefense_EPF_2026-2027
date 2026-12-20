using System.Collections.Generic;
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

        [Tooltip("Rareté affichée par la couleur du cadre de la carte (SCRUM-89). Ne change pas les chances de tirage : c'est le poids")]
        [SerializeField] private CardRarity _rarity = CardRarity.Common;

        [Header("Tirage")]
        [Tooltip("Chance relative d'être tirée parmi les cartes du même type (le type est tiré avant, à chances égales) : une carte de poids 2 sort deux fois plus souvent qu'une carte de poids 1")]
        [SerializeField, Range(0.1f, 10f)] private float _weight = 1f;

        [Tooltip("Première manche où la carte peut sortir d'un tirage (1 = dès le début). Exemple : la tour laser à partir de la manche 10 (SCRUM-80)")]
        [SerializeField, Range(1, 20)] private int _minRound = 1;

        // virtual : une carte générée au tirage construit son nom et son texte elle-même (WeaponUpgradeOffer)
        public virtual string DisplayName => _displayName;
        public virtual string Description => _description;
        // virtual : une amélioration montre le dessin de l'arme améliorée (WeaponUpgradeOffer)
        public virtual Sprite Icon => _icon;
        public float Weight => _weight;
        public int MinRound => _minRound;
        // virtual : une amélioration tire sa rareté au hasard (WeaponUpgradeOffer)
        public virtual CardRarity Rarity => _rarity;
        public abstract CardType Type { get; }

        public abstract void Apply(CardContext context);

        // La carte peut-elle sortir d'un tirage dans l'état actuel du jeu ? Chaque type de carte décide (SCRUM-126)
        public virtual bool CanBeDrawn(CardContext context) => true;

        // Carte vraiment proposée au joueur quand celle-ci sort d'un tirage : elle-même,
        // sauf pour une carte modèle qui fabrique une carte au hasard (WeaponUpgradeCardData, SCRUM-127)
        // alreadyDrawn : cartes déjà fabriquées pour ce tirage (deux améliorations d'un même tirage visent deux armes différentes, SCRUM-80)
        public virtual CardData CreateDrawnCard(CardContext context, IReadOnlyList<CardData> alreadyDrawn) => this;

        // Nombre de fois où la carte peut sortir dans un même tirage (1 : jamais deux fois la même carte, SCRUM-80)
        public virtual int GetMaxCopiesPerDraw(CardContext context) => 1;
    }
}
