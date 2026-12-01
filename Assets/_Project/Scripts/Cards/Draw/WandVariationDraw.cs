using System.Collections.Generic;
using _Project.Scripts.Cards.Choice;
using _Project.Scripts.Cards.Weapons;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Draw
{
    // Tirage spécial des variations de la baguette (SCRUM-182) : compte les améliorations de la baguette choisies
    // et propose les variations dès que le seuil est atteint. Une seule fois par partie, le choix est définitif.
    public class WandVariationDraw : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private CardDrawer _drawer;
        [SerializeField] private CardChoiceScreen _choiceScreen;

        [Header("Cartes")]
        [Tooltip("Les cartes de variation proposées ensemble au joueur")]
        [SerializeField] private List<WandVariationCardData> _variationCards = new();

        [Header("Réglages")]
        [Tooltip("Nombre de cartes d'amélioration de la baguette à choisir avant le tirage des variations")]
        [SerializeField, Range(1, 20)] private int _upgradesNeeded = 5;

        private int _wandUpgradeCount;
        private bool _hasOffered;

        public int WandUpgradeCount => _wandUpgradeCount;
        public bool HasOffered => _hasOffered;

        private void OnEnable() => _choiceScreen.CardPicked += OnCardPicked;
        private void OnDisable() => _choiceScreen.CardPicked -= OnCardPicked;

        private void OnCardPicked(CardData card)
        {
            // Une carte compte pour 1, quel que soit son nombre de stats
            if (card is not WeaponUpgradeOffer offer || offer.Weapon != WeaponType.MagicWand) return;

            _wandUpgradeCount++;
            if (_wandUpgradeCount >= _upgradesNeeded)
            {
                OfferVariations();
            }
        }

        // CardPicked part après la fermeture de l'écran : il peut se rouvrir tout de suite avec les variations
        private void OfferVariations()
        {
            if (_hasOffered) return;
            _hasOffered = true;
            _drawer.Offer(_variationCards);
        }

        [ContextMenu("Test : ouvrir le tirage des variations")]
        private void TestOfferVariations()
        {
            _hasOffered = false;
            OfferVariations();
        }
    }
}
