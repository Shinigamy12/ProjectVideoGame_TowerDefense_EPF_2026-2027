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

        [Tooltip("Cadran sombre posé sur l'icône (Image Filled Radial 360), vidé à mesure que l'arme se recharge (SCRUM-80). Facultatif")]
        [SerializeField] private Image _cooldownFill;

        [Tooltip("Secondes restantes avant que l'arme soit prête, au centre du cadran. Facultatif")]
        [SerializeField] private TextMeshProUGUI _cooldownText;

        [Tooltip("Contour (composant Outline de l'icône) activé quand l'arme est prête. Facultatif")]
        [SerializeField] private Behaviour _readyOutline;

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

        // remaining = 0 : arme prête. duration = 0 : case vide, rien n'est affiché
        public void ShowCooldown(float remaining, float duration)
        {
            bool isCharging = remaining > 0f && duration > 0f;

            if (_cooldownFill != null)
            {
                _cooldownFill.enabled = isCharging;
                // Plafonné : un cooldown raccourci en pleine recharge (amélioration) peut laisser plus que la durée
                _cooldownFill.fillAmount = isCharging ? Mathf.Clamp01(remaining / duration) : 0f;
            }

            if (_cooldownText != null)
            {
                _cooldownText.enabled = isCharging;
                if (isCharging)
                {
                    _cooldownText.text = remaining >= 10f ? Mathf.CeilToInt(remaining).ToString() : remaining.ToString("0.0");
                }
            }

            if (_readyOutline != null)
            {
                _readyOutline.enabled = !isCharging && duration > 0f;
            }
        }
    }
}