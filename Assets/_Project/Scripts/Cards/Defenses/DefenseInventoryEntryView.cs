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

        [Header("Sélection")]
        [Tooltip("Fond de la ligne, teinté quand la défense est en cours de pose. Facultatif")]
        [SerializeField] private Image _background;

        [Tooltip("Cadre doré affiché quand la défense est en cours de pose (Sprites/UI_SlotActive, Ignore Layout coché). Facultatif")]
        [SerializeField] private GameObject _activeFrame;

        [Tooltip("Couleur du fond quand la défense est sélectionnée pour la pose")]
        [SerializeField] private Color _activeColor = new Color(1f, 0.97f, 0.86f, 1f);

        [Tooltip("Couleur du fond au repos")]
        [SerializeField] private Color _idleColor = Color.white;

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
            SetSelected(false);
        }

        public void SetSelected(bool isSelected)
        {
            if (_background != null)
            {
                _background.color = isSelected ? _activeColor : _idleColor;
            }

            if (_activeFrame != null)
            {
                _activeFrame.SetActive(isSelected);
            }
        }
    }
}
