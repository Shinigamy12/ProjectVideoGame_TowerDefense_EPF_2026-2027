using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Project.Scripts.Cards.Defenses
{
    // Une ligne de la liste des défenses : icône, nom et nombre de cartes possédées.
    // Un clic sur la ligne lance la pose de ce bâtiment (SCRUM-125)
    public class DefenseInventoryEntryView : MonoBehaviour, IPointerClickHandler
    {
        [Header("Références")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _countText;

        private BuildingCardData _card;

        public BuildingCardData Card => _card;

        // Seul le fond de la ligne reçoit les clics (Raycast Target), le texte et l'icône les laissent passer
        public event Action<DefenseInventoryEntryView> Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(this);

        public void Setup(BuildingCardData card, int count)
        {
            _card = card;
            _nameText.text = card.DisplayName;
            _countText.text = $"×{count}";
            _iconImage.sprite = card.Icon;
            // Une Image sans sprite affiche un carré blanc : on la cache tant que la carte n'a pas d'icône
            _iconImage.enabled = card.Icon != null;
        }
    }
}
