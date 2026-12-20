using _Project.Scripts.Core.Health;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    public class TowerHealthBar : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("HealthComponent de la tour centrale (objet Tower de la scène)")]
        [SerializeField] private HealthComponent _towerHealth;

        [Tooltip("Jauge des PV")]
        [SerializeField] private Slider _bar;

        [Tooltip("Texte des PV, par exemple 75 / 100. Vide : pas de texte")]
        [SerializeField] private TextMeshProUGUI _healthText;

        [Tooltip("Image du remplissage, colorée selon les PV. Facultatif")]
        [SerializeField] private Image _fill;

        [Tooltip("Couleur du remplissage selon la part des PV restants (à gauche : tour presque détruite, à droite : PV au maximum)")]
        [SerializeField] private Gradient _fillColors = DefaultFillColors();

        private void Awake()
        {
            if (_towerHealth == null || _bar == null)
            {
                Debug.LogError($"{name} : TowerHealthBar n'a pas la tour ou la jauge", this);
            }
        }

        private void OnEnable()
        {
            if (_towerHealth != null)
            {
                _towerHealth.DamageTaken += OnDamageTaken;
            }
        }

        private void OnDisable()
        {
            if (_towerHealth != null)
            {
                _towerHealth.DamageTaken -= OnDamageTaken;
            }
        }

        private void Start()
        {
            if (_towerHealth != null)
            {
                Refresh(_towerHealth.CurrentHealth);
            }
        }

        private void OnDamageTaken(float damage, float remainingHealth)
        {
            Refresh(remainingHealth);
        }

        private static Gradient DefaultFillColors()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.85f, 0.20f, 0.15f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.60f, 0.20f), 0.5f),
                    new GradientColorKey(new Color(0.45f, 0.78f, 0.30f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        private void Refresh(float currentHealth)
        {
            if (_bar == null)
            {
                return;
            }

            float maxHealth = _towerHealth.MaxHealth;
            float ratio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
            _bar.normalizedValue = ratio;

            if (_fill != null)
            {
                _fill.color = _fillColors.Evaluate(ratio);
            }

            if (_healthText != null)
            {
                _healthText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
            }
        }
    }
}