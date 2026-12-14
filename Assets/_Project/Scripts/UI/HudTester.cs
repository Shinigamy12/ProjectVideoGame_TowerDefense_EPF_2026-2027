using System.Collections.Generic;
using _Project.Scripts.Cards;
using _Project.Scripts.Cards.Defenses;
using UnityEngine;

namespace _Project.Scripts.UI
{
    public class HudTester : MonoBehaviour
    {
        [Tooltip("Inventaire des défenses de la scène")]
        [SerializeField] private DefenseInventory _defenseInventory;

        [Tooltip("Cartes ajoutées par le menu de test")]
        [SerializeField] private List<BuildingCardData> _testCards = new();

        [ContextMenu("Test : ajouter les cartes de défense")]
        private void AddTestCards()
        {
            if (_defenseInventory == null)
            {
                Debug.LogError($"{name} : HudTester n'a pas l'inventaire des défenses", this);
                return;
            }

            foreach (BuildingCardData card in _testCards)
            {
                card.Apply(new CardContext(null, _defenseInventory));
            }
        }
    }
}