using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Sapeur (SCRUM-170), à la place d'EnemyAttack sur son prefab. Au contact du mur le plus proche, il explose :
    // le mur visé et les murs des 8 cases voisines sont détruits quels que soient leurs PV, puis le sapeur meurt.
    // Sans mur, il va à la tour et explose sur elle (dégâts : Damage de son type d'ennemi).
    [RequireComponent(typeof(EnemyMovement), typeof(Enemy))]
    public class SapperExplosion : MonoBehaviour
    {
        [Header("Explosion")]
        [Tooltip("Layers des murs détruits par l'explosion")]
        [SerializeField] private LayerMask _wallLayers = 1 << 7;

        [Tooltip("Côté de la zone détruite autour du mur visé, en cases (3 : le mur et ses 8 voisins)")]
        [SerializeField, Range(1, 9)] private int _areaSize = 3;

        private EnemyMovement _movement;
        private Enemy _enemy;
        private HealthComponent _health;
        private TargetingComponent _wallTargeting;
        private IDamageable _tower;
        private bool _hasExploded;

        // Pour les sons et les effets de l'explosion
        public event Action Exploded;

        private void Awake()
        {
            _movement = GetComponent<EnemyMovement>();
            _enemy = GetComponent<Enemy>();
            TryGetComponent(out _health);
            TryGetComponent(out _wallTargeting);
        }

        // La tour, donnée par Enemy.Initialize
        public void SetTower(IDamageable tower)
        {
            _tower = tower;
        }

        private void Update()
        {
            // Un sapeur tué avant d'arriver n'explose pas
            if (_hasExploded || (_health != null && !_health.IsAlive)) return;

            if (_movement.HasReachedWall)
            {
                ExplodeOnWalls();
            }
            else if (_movement.HasReachedTower)
            {
                ExplodeOnTower();
            }
        }

        private void ExplodeOnWalls()
        {
            IDamageable wall = _wallTargeting != null ? _wallTargeting.FindClosestTarget() : null;
            // Mur déjà détruit (par un autre sapeur) : le chemin est recalculé et le sapeur repart vers le mur suivant
            if (wall == null) return;

            // Zone de _areaSize × _areaSize cases centrée sur le mur visé. Marge de 0,1 pour ne pas toucher la rangée suivante
            float halfSize = _areaSize / 2f - 0.1f;
            Vector3 center = wall.transform.position + Vector3.up * 0.5f;
            Collider[] hits = Physics.OverlapBox(center, new Vector3(halfSize, 2f, halfSize), Quaternion.identity, _wallLayers);

            var destroyed = new HashSet<HealthComponent>();
            foreach (Collider hit in hits)
            {
                var wallHealth = hit.GetComponentInParent<HealthComponent>();
                if (wallHealth != null && wallHealth.IsAlive && destroyed.Add(wallHealth))
                {
                    // Des dégâts égaux aux PV restants : le mur meurt par le circuit normal (Died, destruction, case libérée)
                    wallHealth.TakeDamage(wallHealth.CurrentHealth);
                }
            }

            Explode();
        }

        private void ExplodeOnTower()
        {
            if (_tower != null && _tower.IsAlive && _enemy.Data != null)
            {
                _tower.TakeDamage(_enemy.Data.Damage);
            }

            Explode();
        }

        private void Explode()
        {
            _hasExploded = true;
            Exploded?.Invoke();

            // Le sapeur meurt : Enemy le détruit sur Died, et le gestionnaire de vagues le compte comme les autres morts
            if (_health != null)
            {
                _health.TakeDamage(_health.CurrentHealth);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireCube(transform.position, new Vector3(_areaSize, 0.1f, _areaSize));
        }
    }
}
