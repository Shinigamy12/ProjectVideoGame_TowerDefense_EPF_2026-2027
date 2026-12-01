using System;
using System.Collections;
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

        [Header("Animation (SCRUM-91)")]
        [Tooltip("Délai entre l'apparition de deux cartes, en secondes")]
        [SerializeField, Range(0f, 0.5f)] private float _appearInterval = 0.08f;

        [Tooltip("Durée de l'animation du choix avant la fermeture de l'écran, en secondes")]
        [SerializeField, Range(0f, 1f)] private float _pickDuration = 0.35f;

        private readonly List<CardView> _spawnedViews = new();
        private bool _isPicking;

        public bool IsOpen => _panel.activeSelf;

        public event Action<CardData> CardPicked;

        private void Awake() => _panel.SetActive(false);

        private void OnEnable() => _drawer.CardsDrawn += OnCardsDrawn;

        private void OnDisable() => _drawer.CardsDrawn -= OnCardsDrawn;

        private void OnCardsDrawn(IReadOnlyList<CardData> cards)
        {
            // Un tirage vide afficherait un écran sans issue, puisque le choix est obligatoire
            if (cards.Count == 0) return;

            // shortcut: un tirage lancé pendant l'animation d'un choix annule ce choix, possible seulement avec F9 de test.
            // À revoir si la boucle de jeu (SCRUM-118) peut tirer pendant un choix.
            StopAllCoroutines();
            _isPicking = false;

            ClearCards();
            for (int i = 0; i < cards.Count; i++)
            {
                CardView view = Instantiate(_cardViewPrefab, _cardContainer);
                view.Setup(cards[i], i * _appearInterval);
                view.Clicked += OnCardClicked;
                _spawnedViews.Add(view);
            }
            _panel.SetActive(true);
            GameManager.Instance.SetGameplayFrozen(true);
        }

        private void OnCardClicked(CardView view)
        {
            // Le menu pause peut s'ouvrir pendant un tirage : on ne choisit pas de carte derrière lui.
            // Pendant l'animation du choix, un second clic choisirait une deuxième carte
            if (_isPicking || GameManager.Instance.IsPaused) return;

            StartCoroutine(PickCard(view));
        }

        private IEnumerator PickCard(CardView picked)
        {
            _isPicking = true;
            foreach (CardView view in _spawnedViews)
            {
                view.PlayPickAnimation(view == picked);
            }
            // Temps réel : le jeu est figé (timeScale à 0) pendant le choix
            yield return new WaitForSecondsRealtime(_pickDuration);
            _isPicking = false;

            CardData card = picked.Card;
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
