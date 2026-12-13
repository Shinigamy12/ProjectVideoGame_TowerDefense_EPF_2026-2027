using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Core.Tower
{
    // Image de la tour centrale selon ses PV (SCRUM-98) : intacte, abîmée, en ruine, puis détruite à 0 PV.
    // Sur la racine du prefab Tower, à côté de CentralTower et du HealthComponent.
    [RequireComponent(typeof(HealthComponent))]
    public class TowerDamageVisual : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Sprite Renderer de l'enfant Visual")]
        [SerializeField] private SpriteRenderer _sprite;

        [Header("Images")]
        [Tooltip("Tour intacte (Sprites/Tower)")]
        [SerializeField] private Sprite _intactSprite;

        [Tooltip("Tour abîmée (Sprites/Tower_Damaged)")]
        [SerializeField] private Sprite _damagedSprite;

        [Tooltip("Tour en ruine (Sprites/Tower_Ruined)")]
        [SerializeField] private Sprite _ruinedSprite;

        [Tooltip("Tour détruite, à 0 PV : affichée à la défaite (Sprites/Tower_Destroyed)")]
        [SerializeField] private Sprite _destroyedSprite;

        [Header("Seuils")]
        [Tooltip("Part des PV max (0 à 1) sous laquelle la tour est abîmée")]
        [SerializeField, Range(0f, 1f)] private float _damagedThreshold = 0.66f;

        [Tooltip("Part des PV max (0 à 1) sous laquelle la tour est en ruine")]
        [SerializeField, Range(0f, 1f)] private float _ruinedThreshold = 0.33f;

        private HealthComponent _health;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();

            if (_sprite == null)
            {
                Debug.LogError($"{name} : TowerDamageVisual n'a pas de Sprite Renderer", this);
            }
        }

        private void OnEnable() => _health.DamageTaken += OnDamageTaken;
        private void OnDisable() => _health.DamageTaken -= OnDamageTaken;

        // SetMaxHealth (début de partie) remet les PV au maximum sans event : on lit l'état au démarrage
        private void Start()
        {
            UpdateSprite(_health.CurrentHealth);
        }

        private void OnDamageTaken(float damage, float remainingHealth)
        {
            UpdateSprite(remainingHealth);
        }

        private void UpdateSprite(float currentHealth)
        {
            if (_sprite == null) return;

            float ratio = _health.MaxHealth > 0f ? currentHealth / _health.MaxHealth : 0f;
            Sprite sprite = currentHealth <= 0f ? _destroyedSprite
                : ratio < _ruinedThreshold ? _ruinedSprite
                : ratio < _damagedThreshold ? _damagedSprite
                : _intactSprite;

            if (sprite != null && _sprite.sprite != sprite)
            {
                _sprite.sprite = sprite;
            }
        }

        // Test : en mode Play, clic droit sur le composant. 1er clic : 65 % des PV (abîmée), 2e : 30 % (en ruine), 3e : détruite (défaite)
        [ContextMenu("Test : retirer 35 % des PV")]
        private void TestRemoveDamage()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"{name} : à lancer en mode Play", this);
                return;
            }

            _health.TakeDamage(_health.MaxHealth * 0.35f);
            Debug.Log($"{name} : PV {_health.CurrentHealth}/{_health.MaxHealth}", this);
        }
    }
}
