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

        private void Refresh(float currentHealth)
        {
            if (_bar == null)
            {
                return;
            }

            float maxHealth = _towerHealth.MaxHealth;
            _bar.normalizedValue = maxHealth > 0f ? currentHealth / maxHealth : 0f;

            if (_healthText != null)
            {
                _healthText.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
            }
        }
    }
}