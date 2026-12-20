using System.Collections.Generic;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Placement;
using _Project.Scripts.Core.Settings;
using UnityEngine;

namespace _Project.Scripts.Cards.Defenses
{
    // Liste des défenses à droite de l'écran : une ligne par type de bâtiment possédé, avec son compteur.
    // Un clic sur une ligne lance le mode construction de la grille ; la carte est retirée une fois le bâtiment posé (SCRUM-125)
    public class DefenseInventoryView : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private DefenseInventory _inventory;
        [SerializeField] private DefenseInventoryEntryView _entryPrefab;

        [Tooltip("Parent des lignes, avec un Vertical Layout Group pour les empiler")]
        [SerializeField] private Transform _entryContainer;

        // Unity n'affiche pas un champ typé interface : on garde un MonoBehaviour, vérifié dans OnValidate
        [Tooltip("Composant qui implémente IBuildingPlacer (BuildingPlacer, sur l'objet de la grille)")]
        [SerializeField] private MonoBehaviour _buildingPlacer;

        [Header("Habillage (facultatif)")]
        [Tooltip("Fond du panneau, caché quand la liste est vide")]
        [SerializeField] private UnityEngine.UI.Graphic _background;

        [Tooltip("Objets cachés quand la liste est vide (titre)")]
        [SerializeField] private GameObject[] _hideWhenEmpty;

        private readonly List<DefenseInventoryEntryView> _entries = new();
        private BuildingCardData _selectedCard;

        private IBuildingPlacer Placer => _buildingPlacer as IBuildingPlacer;

        // Plus rien à poser : la vague part seule (option des paramètres). Vérifié chaque image plutôt que dans PhaseChanged :
        // appeler StartWave pendant cet event enchaînerait deux changements de phase et les autres abonnés recevraient
        // la pose après la vague. Le bouton « Lancer la vague » reste tant qu'il y a des défenses.
        private void Update()
        {
            GameManager gameManager = GameManager.Instance;
            if (!GameSettings.IsAutoStartWaveOn || gameManager == null || gameManager.IsTutorialRunning
                || gameManager.CurrentPhase != GamePhase.PlacementDefense
                || gameManager.IsPaused || gameManager.IsGameplayFrozen
                || _inventory == null || _inventory.Cards.Count > 0 || Placer == null || Placer.IsBuilding)
            {
                return;
            }

            gameManager.StartWave();
        }

        private void OnEnable()
        {
            if (_inventory == null || Placer == null)
            {
                Debug.LogError($"{name} : DefenseInventoryView n'a pas l'inventaire des défenses ou le BuildingPlacer de la scène", this);
                return;
            }
            _inventory.Changed += OnInventoryChanged;
            Placer.DefenseBuilt += OnDefenseBuilt;
            Placer.BuildCancelled += OnBuildCancelled;
            OnInventoryChanged();
        }

        private void OnDisable()
        {
            if (_inventory == null || Placer == null)
            {
                return;
            }
            _inventory.Changed -= OnInventoryChanged;
            Placer.DefenseBuilt -= OnDefenseBuilt;
            Placer.BuildCancelled -= OnBuildCancelled;
        }

        // Tout recréer suffit : il n'y a que quelques types de bâtiments
        private void OnInventoryChanged()
        {
            foreach (DefenseInventoryEntryView entry in _entries)
            {
                entry.Clicked -= OnEntryClicked;
                Destroy(entry.gameObject);
            }
            _entries.Clear();

            foreach (BuildingCardData card in _inventory.Cards)
            {
                DefenseInventoryEntryView entry = Instantiate(_entryPrefab, _entryContainer);
                entry.Setup(card, _inventory.GetCount(card));
                entry.Clicked += OnEntryClicked;
                _entries.Add(entry);
            }

            bool hasEntries = _entries.Count > 0;
            if (_background != null) _background.enabled = hasEntries;
            if (_hideWhenEmpty != null)
            {
                foreach (GameObject hidden in _hideWhenEmpty)
                {
                    if (hidden != null) hidden.SetActive(hasEntries);
                }
            }

            // Garde le cadre de sélection si la liste est reconstruite pendant la pose (ex. murs multiples)
            RefreshSelection();
        }

        // Cliquer une autre ligne pendant une pose change de défense : le placer remplace l'aperçu
        private void OnEntryClicked(DefenseInventoryEntryView entry) => StartBuilding(entry.Card);

        private void StartBuilding(BuildingCardData card)
        {
            _selectedCard = card;
            Placer.StartBuilding(card.BuildingPrefab);
            // Refusé hors de la phase de pose : le placer écrit pourquoi dans la console
            if (!Placer.IsBuilding) _selectedCard = null;
            RefreshSelection();
        }

        private void OnDefenseBuilt(GameObject defense)
        {
            // Pose lancée par quelqu'un d'autre (testeur de la grille) : aucune carte à retirer
            if (_selectedCard == null) return;

            BuildingCardData card = _selectedCard;
            _selectedCard = null;
            _inventory.Remove(card);
            // Il reste des bâtiments de ce type (une carte de murs) : on enchaîne la pose suivante
            if (_inventory.GetCount(card) > 0)
            {
                StartBuilding(card);
            }
            else
            {
                RefreshSelection();
            }
        }

        // Clic droit ou changement de phase : la carte reste dans l'inventaire
        private void OnBuildCancelled()
        {
            _selectedCard = null;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            foreach (DefenseInventoryEntryView entry in _entries)
            {
                entry.SetSelected(_selectedCard != null && entry.Card == _selectedCard);
            }
        }

        private void OnValidate()
        {
            if (_buildingPlacer != null && _buildingPlacer is not IBuildingPlacer)
            {
                Debug.LogWarning($"{name} : {_buildingPlacer.GetType().Name} n'implémente pas IBuildingPlacer", this);
                _buildingPlacer = null;
            }
        }
    }
}
