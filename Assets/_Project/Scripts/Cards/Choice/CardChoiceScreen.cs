using System;
using System.Collections.Generic;
using _Project.Scripts.Cards.Defenses;
using _Project.Scripts.Cards.Draw;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Choice
{
    // Écran de choix : affiche les cartes de chaque tirage par-dessus le jeu, le joueur doit en prendre une.
    // Le jeu est figé tant que l'écran est ouvert (cooldowns, ennemis, sorcière), sans passer par la pause.
    // Applique l'effet de la carte choisie (SCRUM-124). N'appelle pas EndDrawing : c'est la boucle de jeu qui sait combien de tirages il reste.
    public class CardChoiceScreen : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private CardDrawer _drawer;
        [SerializeField] private CardView _cardViewPrefab;

        [Tooltip("Fond plein écran qui bloque les clics vers le jeu. Doit être un enfant : s'il portait ce script, le cacher le désabonnerait du tirage")]
        [SerializeField] private GameObject _panel;

        [Tooltip("Parent des cartes affichées, avec un Horizontal Layout Group pour les aligner")]
        [SerializeField] private Transform _cardContainer;

        [Header("Cibles des effets")]
        [SerializeField] private DefenseInventory _defenseInventory;

        // Unity n'affiche pas un champ typé interface : on garde un MonoBehaviour, vérifié dans OnValidate
        [Tooltip("Composant qui implémente IWeaponInventory (inventaire d'armes, ou WeaponInventoryTester pour tester)")]
        [SerializeField] private MonoBehaviour _weaponInventory;

        private readonly List<CardView> _spawnedViews = new();

        public bool IsOpen => _panel.activeSelf;

        public event Action<CardData> CardPicked;

        private void Awake() => _panel.SetActive(false);

        private void OnEnable() => _drawer.CardsDrawn += OnCardsDrawn;

        private void OnDisable() => _drawer.CardsDrawn -= OnCardsDrawn;

        private void OnCardsDrawn(IReadOnlyList<CardData> cards)
        {
            // Un tirage vide afficherait un écran sans issue, puisque le choix est obligatoire
            if (cards.Count == 0) return;

            ClearCards();
            foreach (CardData card in cards)
            {
                CardView view = Instantiate(_cardViewPrefab, _cardContainer);
                view.Setup(card);
                view.Clicked += OnCardClicked;
                _spawnedViews.Add(view);
            }
            _panel.SetActive(true);
            GameManager.Instance.SetGameplayFrozen(true);
        }

        private void OnCardClicked(CardView view)
        {
            // Le menu pause peut s'ouvrir pendant un tirage : on ne choisit pas de carte derrière lui
            if (GameManager.Instance.IsPaused) return;

            CardData card = view.Card;
            ClearCards();
            _panel.SetActive(false);
            GameManager.Instance.SetGameplayFrozen(false);
            card.Apply(new CardContext(_weaponInventory as IWeaponInventory, _defenseInventory));
            // Après la fermeture : un abonné peut relancer un tirage tout de suite (tirage d'armes puis de défenses)
            CardPicked?.Invoke(card);
        }

        private void OnValidate()
        {
            if (_weaponInventory != null && _weaponInventory is not IWeaponInventory)
            {
                Debug.LogWarning($"{name} : {_weaponInventory.GetType().Name} n'implémente pas IWeaponInventory", this);
                _weaponInventory = null;
            }
        }

        private void ClearCards()
        {
            foreach (CardView view in _spawnedViews)
            {
                view.Clicked -= OnCardClicked;
                Destroy(view.gameObject);
            }
            _spawnedViews.Clear();
        }
    }
}
