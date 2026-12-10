using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Attaque de la tour (SCRUM-42, SCRUM-129) : une fois au pied de la tour, l'ennemi l'attaque à chaque fin de délai,
    // tant qu'il est en vie. Dégâts et délai viennent de son type d'ennemi, appliqués par Enemy à l'AttackComponent.
    [RequireComponent(typeof(AttackComponent), typeof(EnemyMovement))]
    public class EnemyAttack : MonoBehaviour
    {
        private AttackComponent _attack;
        private EnemyMovement _movement;
        private HealthComponent _health;
        private IDamageable _target;

        public IDamageable Target => _target;

        private void Awake()
        {
            _attack = GetComponent<AttackComponent>();
            _movement = GetComponent<EnemyMovement>();
            TryGetComponent(out _health);
        }

        // La tour, donnée par Enemy.Initialize. Les murs viendront avec SCRUM-169
        public void SetTarget(IDamageable target)
        {
            _target = target;
        }

        private void Update()
        {
            if (_target == null || !_target.IsAlive || !_movement.HasReachedTower) return;
            if (_health != null && !_health.IsAlive) return;

            // Un ennemi à 0 dégât (sapeur, nécromancienne) n'attaque pas.
            // IsReady est faux quand le jeu est figé (pause, choix des cartes)
            if (_attack.Damage <= 0f || !_attack.IsReady) return;

            if (_attack.TryAttack())
            {
                _attack.DealDamage(_target);
            }
        }
    }
}
