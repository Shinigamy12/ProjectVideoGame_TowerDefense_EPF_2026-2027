using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    [RequireComponent(typeof(Defense), typeof(AttackComponent))]
    public class SpikeTrap : MonoBehaviour
    {
        [Header("Zone")]
        [Tooltip("Layers des cibles blessées par le piège (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Tooltip("Hauteur de la zone de détection au-dessus du sol, en unités")]
        [SerializeField, Min(0.1f)] private float _zoneHeight = 2f;

        private readonly Collider[] _hits = new Collider[32];
        private readonly HashSet<IDamageable> _targets = new();

        private Defense _defense;
        private AttackComponent _attack;

        private void Awake()
        {
            _defense = GetComponent<Defense>();
            _attack = GetComponent<AttackComponent>();
        }

        private void Update()
        {
            if (!_attack.IsReady)
            {
                return;
            }

            FindTargets();
            if (_targets.Count == 0 || !_attack.TryAttack())
            {
                return;
            }

            foreach (IDamageable target in _targets)
            {
                _attack.DealDamage(target);
            }
        }

        private void FindTargets()
        {
            _targets.Clear();

            Vector2Int footprint = _defense.Footprint;
            Vector3 halfExtents = new Vector3(footprint.x / 2f, _zoneHeight / 2f, footprint.y / 2f);
            Vector3 center = transform.position + Vector3.up * halfExtents.y;

            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _hits, Quaternion.identity, _targetLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var target = _hits[i].GetComponentInParent<IDamageable>();
                if (target is { IsAlive: true })
                {
                    _targets.Add(target);
                }
            }
        }
    }
}