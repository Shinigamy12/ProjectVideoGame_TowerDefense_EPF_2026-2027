using System;
using System.Collections;
using System.Collections.Generic;
using _Project.Scripts.Cards.Defenses;
using _Project.Scripts.Cards.Draw;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        [Header("Relance (SCRUM-167)")]
        [Tooltip("Nombre de relances pour toute la partie")]
        [SerializeField, Range(0, 20)] private int _rerollsPerGame = 3;

        [Tooltip("Bouton « Relancer », enfant du panneau")]
        [SerializeField] private Button _rerollButton;
        [SerializeField] private TextMeshProUGUI _rerollText;

        [Tooltip("Durée de la disparition des cartes avant l'arrivée des nouvelles, en secondes")]
        [SerializeField, Range(0f, 1f)] private float _rerollDuration = 0.25f;

        private readonly List<CardView> _spawnedViews = new();
        private bool _isAnimating;
        private int _rerollsLeft;

        public bool IsOpen => _panel.activeSelf;
        public int RerollsLeft => _rerollsLeft;

        public event Action<CardData> CardPicked;

        private void Awake()
        {
            _panel.SetActive(false);
            _rerollsLeft = _rerollsPerGame;
        }

        private void OnEnable()
        {
            _drawer.CardsDrawn += OnCardsDrawn;
            _rerollButton.onClick.AddListener(OnRerollClicked);
        }

        private void OnDisable()
        {
            _drawer.CardsDrawn -= OnCardsDrawn;
            _rerollButton.onClick.RemoveListener(OnRerollClicked);
        }

        private void OnRerollClicked()
        {
            if (_isAnimating || GameManager.Instance.IsPaused || _rerollsLeft <= 0 || !_drawer.CanReroll) return;

            _rerollsLeft--;
            StartCoroutine(RerollCards());
        }

        // Les cartes affichées disparaissent, puis les nouvelles apparaissent avec l'animation habituelle
        private IEnumerator RerollCards()
        {
            _isAnimating = true;
            _rerollButton.interactable = false;
            foreach (CardView view in _spawnedViews)
            {
                view.PlayPickAnimation(false);
            }
            yield return new WaitForSecondsRealtime(_rerollDuration);
            // Le nouveau tirage repasse par CardsDrawn : l'écran se reconstruit et remet le bouton à jour
            _drawer.Reroll();
        }

        private void RefreshRerollButton()
        {
            // Caché pour le tirage des variations, grisé quand le stock est vide
            _rerollButton.gameObject.SetActive(_drawer.CanReroll);
            _rerollButton.interactable = _rerollsLeft > 0;
            _rerollText.text = $"Relancer ({_rerollsLeft})";
        }

        private void OnCardsDrawn(IReadOnlyList<CardData> cards)
        {
            // Un tirage vide afficherait un écran sans issue, puisque le choix est obligatoire
            if (cards.Count == 0) return;

            // shortcut: un tirage lancé pendant l'animation d'un choix annule ce choix, possible seulement avec F9 de test.
            // À revoir si la boucle de jeu (SCRUM-118) peut tirer pendant un choix.
            StopAllCoroutines();
            _isAnimating = false;

            ClearCards();
            for (int i = 0; i < cards.Count; i++)
            {
                CardView view = Instantiate(_cardViewPrefab, _cardContainer);
                view.Setup(cards[i], i * _appearInterval);
                view.Clicked += OnCardClicked;
                _spawnedViews.Add(view);
            }
            RefreshRerollButton();
            _panel.SetActive(true);
            GameManager.Instance.SetGameplayFrozen(true);
        }

        private void OnCardClicked(CardView view)
        {
            // Le menu pause peut s'ouvrir pendant un tirage : on ne choisit pas de carte derrière lui.
            // Pendant une animation, un clic choisirait une deuxième carte (choix) ou une carte qui disparaît (relance)
            if (_isAnimating || GameManager.Instance.IsPaused) return;

            StartCoroutine(PickCard(view));
        }

        private IEnumerator PickCard(CardView picked)
        {
            _isAnimating = true;
            foreach (CardView view in _spawnedViews)
            {
                view.PlayPickAnimation(view == picked);
            }
            // Temps réel : le jeu est figé (timeScale à 0) pendant le choix
            yield return new WaitForSecondsRealtime(_pickDuration);
            _isAnimating = false;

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
