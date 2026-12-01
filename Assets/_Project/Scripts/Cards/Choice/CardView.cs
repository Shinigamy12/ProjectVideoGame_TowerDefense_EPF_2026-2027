using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Project.Scripts.Cards.Choice
{
    // Affichage d'une carte à l'écran. Un seul prefab pour toutes les cartes : il se remplit avec la CardData reçue.
    // Animations (SCRUM-91) : la carte rejoint en douceur une taille visée (apparition, survol, choix).
    public class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Références")]
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private Image _iconImage;

        [Header("Animation")]
        [Tooltip("Taille de la carte sous la souris")]
        [SerializeField, Range(1f, 1.5f)] private float _hoverScale = 1.1f;

        [Tooltip("Taille de la carte choisie, juste avant la fermeture de l'écran")]
        [SerializeField, Range(1f, 2f)] private float _pickedScale = 1.2f;

        [Tooltip("Vitesse à laquelle la carte rejoint sa taille visée")]
        [SerializeField, Range(1f, 30f)] private float _scaleSpeed = 12f;

        private CardData _card;
        private float _targetScale = 1f;
        private float _appearDelay;
        private bool _isPicked;

        public CardData Card => _card;

        // Seul le fond du prefab reçoit les clics (Raycast Target), le texte et l'icône les laissent passer
        public event Action<CardView> Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(this);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isPicked) _targetScale = _hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isPicked) _targetScale = 1f;
        }

        // appearDelay : la carte reste invisible ce temps-là avant de grandir, pour faire apparaître les cartes l'une après l'autre
        public void Setup(CardData card, float appearDelay = 0f)
        {
            _card = card;
            _nameText.text = card.DisplayName;
            _descriptionText.text = card.Description;
            _iconImage.sprite = card.Icon;
            // Une Image sans sprite affiche un carré blanc : on la cache tant que la carte n'a pas d'icône
            _iconImage.enabled = card.Icon != null;

            transform.localScale = Vector3.zero;
            _appearDelay = appearDelay;
            _targetScale = 1f;
            _isPicked = false;
        }

        // La carte choisie grossit, les autres disparaissent. Le survol est ensuite ignoré
        public void PlayPickAnimation(bool isPicked)
        {
            _isPicked = true;
            _targetScale = isPicked ? _pickedScale : 0f;
        }

        // Temps réel partout : le jeu est figé (timeScale à 0) tant que l'écran de choix est ouvert
        private void Update()
        {
            if (_appearDelay > 0f)
            {
                _appearDelay -= Time.unscaledDeltaTime;
                return;
            }

            // On anime la taille et pas la position : le Layout Group du conteneur replacerait la carte
            float scale = Mathf.Lerp(transform.localScale.x, _targetScale, 1f - Mathf.Exp(-_scaleSpeed * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * scale;
        }
    }
}
