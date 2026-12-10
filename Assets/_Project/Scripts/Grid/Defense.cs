using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Core.Placement;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    public class Defense : MonoBehaviour, IGridOccupant
    {
        [Header("Données")]
        [Tooltip("Type de bâtiment : empreinte, blocage, PV et tir (ScriptableObjects/Buildings)")]
        [SerializeField] private BuildingData _data;

        private HealthComponent _health;

        private Transform _centralTower;

        public Transform CentralTower => _centralTower;

        public BuildingData Data => _data;
        public Vector2Int Footprint => _data != null ? _data.Footprint : Vector2Int.one;
        public bool IsBlockingPath => _data != null && _data.IsBlockingPath;

        public void SetCentralTower(Transform centralTower)
        {
            _centralTower = centralTower;
        }
        
        private void Awake()
        {
            if (_data == null)
            {
                Debug.LogError($"{name} : Defense n'a pas de BuildingData", this);
                return;
            }
            ApplyData();
            TryGetComponent(out _health);
        }

        private void ApplyData()
        {
            if (_data.HasHealth && TryGetComponent(out HealthComponent health))
            {
                health.SetMaxHealth(_data.MaxHealth);
            }

            if (TryGetComponent(out AttackComponent attack))
            {
                attack.SetDamage(_data.Damage);
                attack.SetCooldown(_data.Cooldown);
            }

            if (_data.Range > 0f && TryGetComponent(out TargetingComponent targeting))
            {
                targeting.SetRange(_data.Range);
            }
        }
        
        private void OnEnable()
        {
            if (_health != null)
            {
                _health.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Died -= OnDied;
            }
        }

        private void OnDied(HealthComponent health)
        {
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Vector2Int footprint = Footprint;
            Gizmos.color = IsBlockingPath ? Color.red : Color.green;
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.05f, 0f), new Vector3(footprint.x, 0f, footprint.y));
        }
    }
}