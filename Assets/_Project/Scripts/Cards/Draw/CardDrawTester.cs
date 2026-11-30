using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Cards.Draw
{
    // Temporaire (SCRUM-35) : lance un tirage avec une touche en attendant la boucle de jeu, et affiche les cartes tirées
    public class CardDrawTester : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private CardDrawer _drawer;
        [SerializeField] private InputActionReference _drawAction;

        [Tooltip("Facultatif : sans prefab ni parent, les cartes tirées sont seulement écrites dans la console")]
        [SerializeField] private CardView _cardViewPrefab;

        [Tooltip("Parent des cartes affichées : un objet d'un Canvas, avec un Horizontal Layout Group pour les aligner")]
        [SerializeField] private Transform _container;

        [Tooltip("Facultatif : écran de choix (SCRUM-29) dont la carte choisie est écrite dans la console")]
        [SerializeField] private CardChoiceScreen _choiceScreen;

        [Tooltip("Facultatif : inventaire (SCRUM-30) qui reçoit les cartes de bâtiment choisies, en attendant l'effet des cartes (SCRUM-124)")]
        [SerializeField] private DefenseInventory _defenseInventory;

        [Header("Test")]
        [Tooltip("Coché : le tirage ne propose que des cartes d'arme, comme en début de partie")]
        [SerializeField] private bool _isWeaponsOnly;

        [Tooltip("Nombre de tirages simulés par le test statistique")]
        [SerializeField, Range(100, 100000)] private int _simulationCount = 10000;

        private readonly List<CardView> _spawnedViews = new();

        private void OnEnable()
        {
            _drawer.CardsDrawn += OnCardsDrawn;
            _drawAction.action.performed += OnDrawPerformed;
            if (_choiceScreen != null) _choiceScreen.CardPicked += OnCardPicked;
        }

        private void OnDisable()
        {
            _drawer.CardsDrawn -= OnCardsDrawn;
            _drawAction.action.performed -= OnDrawPerformed;
            if (_choiceScreen != null) _choiceScreen.CardPicked -= OnCardPicked;
        }

        private void OnCardPicked(CardData card)
        {
            Debug.Log($"[Tirage] Carte choisie : {card.DisplayName}");
            if (_defenseInventory != null && card is BuildingCardData buildingCard)
            {
                _defenseInventory.Add(buildingCard);
            }
        }

        private void OnDrawPerformed(InputAction.CallbackContext context) => DrawCards();

        [ContextMenu("Test : lancer un tirage")]
        private void DrawCards()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("À lancer en mode Play", this);
                return;
            }

            if (_isWeaponsOnly)
            {
                _drawer.Draw<WeaponCardData>();
            }
            else
            {
                _drawer.Draw();
            }
        }

        private void OnCardsDrawn(IReadOnlyList<CardData> cards)
        {
            Debug.Log($"[Tirage] {string.Join(", ", cards.Select(card => card.DisplayName))}");

            ClearCards();
            if (_cardViewPrefab == null || _container == null) return;

            foreach (CardData card in cards)
            {
                CardView view = Instantiate(_cardViewPrefab, _container);
                view.Setup(card);
                _spawnedViews.Add(view);
            }
        }

        // Vérifie les poids sur un grand nombre de tirages. Une carte peut sortir au plus une fois par tirage :
        // avec peu de cartes dans la liste, les écarts entre poids sont donc moins visibles que les poids eux-mêmes.
        [ContextMenu("Test : statistiques sur de nombreux tirages")]
        private void RunSimulation()
        {
            var counts = new Dictionary<CardData, int>();
            for (int i = 0; i < _simulationCount; i++)
            {
                List<CardData> drawn = _isWeaponsOnly
                    ? _drawer.PickCards<WeaponCardData>().Cast<CardData>().ToList()
                    : _drawer.PickCards<CardData>();

                foreach (CardData card in drawn)
                {
                    counts.TryGetValue(card, out int count);
                    counts[card] = count + 1;
                }
            }

            IEnumerable<string> lines = counts
                .OrderByDescending(pair => pair.Value)
                .Select(pair => $"{pair.Key.DisplayName} (poids {pair.Key.Weight}) : présente dans {100f * pair.Value / _simulationCount:F1} % des tirages");
            Debug.Log($"[Tirage] Statistiques sur {_simulationCount} tirages\n{string.Join("\n", lines)}");
        }

        private void ClearCards()
        {
            foreach (CardView view in _spawnedViews)
            {
                Destroy(view.gameObject);
            }
            _spawnedViews.Clear();
        }
    }
}
