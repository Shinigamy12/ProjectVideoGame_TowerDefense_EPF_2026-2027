using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Cards.Defenses
{
    // Liste des défenses à droite de l'écran : une ligne par type de bâtiment possédé, avec son compteur
    public class DefenseInventoryView : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private DefenseInventory _inventory;
        [SerializeField] private DefenseInventoryEntryView _entryPrefab;

        [Tooltip("Parent des lignes, avec un Vertical Layout Group pour les empiler")]
        [SerializeField] private Transform _entryContainer;

        private readonly List<DefenseInventoryEntryView> _entries = new();

        private void OnEnable()
        {
            _inventory.Changed += OnInventoryChanged;
            OnInventoryChanged();
        }

        private void OnDisable() => _inventory.Changed -= OnInventoryChanged;

        // Tout recréer suffit : il n'y a que quelques types de bâtiments
        private void OnInventoryChanged()
        {
            foreach (DefenseInventoryEntryView entry in _entries)
            {
                Destroy(entry.gameObject);
            }
            _entries.Clear();

            foreach (BuildingCardData card in _inventory.Cards)
            {
                DefenseInventoryEntryView entry = Instantiate(_entryPrefab, _entryContainer);
                entry.Setup(card, _inventory.GetCount(card));
                _entries.Add(entry);
            }
        }
    }
}
