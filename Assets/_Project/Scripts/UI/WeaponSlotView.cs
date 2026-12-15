using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    public class WeaponSlotView : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Fond de la case, coloré selon que l'arme est en main ou non")]
        [SerializeField] private Image _background;

        [Tooltip("Nom de l'arme")]
        [SerializeField] private TextMeshProUGUI _nameText;

        [Tooltip("Icône de l'arme (Weapon.Icon, SCRUM-105), cachée pour une case vide. Facultatif")]
        [SerializeField] private Image _iconImage;

        [Header("Couleurs")]
        [Tooltip("Fond quand l'arme de cette case est en main")]
        [SerializeField] private Color _activeColor = new Color(0.55f, 0.35f, 0.85f, 1f);

        [Tooltip("Fond sinon (case vide comprise)")]
        [SerializeField] private Color _idleColor = new Color(0f, 0f, 0f, 0.5f);

        public void Show(string weaponName, bool isActive, Sprite icon = null)
        {
            if (_iconImage != null)
            {
                _iconImage.sprite = icon;
                _iconImage.enabled = icon != null;
            }

            if (_nameText != null)
            {
                _nameText.text = weaponName;
            }

            if (_background != null)
            {
                _background.color = isActive ? _activeColor : _idleColor;
            }
        }
    }
}