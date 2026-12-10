using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Attaque de la tour (SCRUM-42, SCRUM-129) : une fois au pied de la tour, l'ennemi l'attaque à chaque fin de délai,
    // tant qu'il est en vie. Chemin bloqué (SCRUM-169) : collé à un mur, il attaque le mur le plus proche, trouvé par
    // son composant Ciblage (layer Wall), jusqu'à le détruire. Dégâts et délai viennent de son type d'ennemi (Enemy).
    [RequireComponent(typeof(AttackComponent), typeof(EnemyMovement))]
    public class EnemyAttack : MonoBehaviour
    {
        private AttackComponent _attack;
        private EnemyMovement _movement;
        private HealthComponent _health;
        private TargetingComponent _wallTargeting;
        private IDamageable _tower;
        private IDamageable _wall;

        // Cible attaquée en ce moment : la tour, un mur, ou null
        public IDamageable CurrentTarget => _movement.HasReachedTower ? _tower : _movement.HasReachedWall ? _wall : null;

        private void Awake()
        {
            _attack = GetComponent<AttackComponent>();
            _movement = GetComponent<EnemyMovement>();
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
            if (_health != null && !_health.IsAlive) return;

            if (_movement.HasReachedWall)
            {
                RefreshWallTarget();
            }

            IDamageable target = CurrentTarget;
            if (target == null || target as Object == null || !target.IsAlive) return;

            // Un ennemi à 0 dégât (sapeur, nécromancienne) n'attaque pas.
            // IsReady est faux quand le jeu est figé (pause, choix des cartes)
            if (_attack.Damage <= 0f || !_attack.IsReady) return;

            if (_attack.TryAttack())
            {
                _attack.DealDamage(target);
            }
        }

        // Le mur visé est cherché quand l'ennemi arrive à son contact, puis à nouveau quand il est détruit
        private void RefreshWallTarget()
        {
            if (_wall != null && _wall as Object != null && _wall.IsAlive) return;

            _wall = _wallTargeting != null ? _wallTargeting.FindClosestTarget() : null;
        }
    }
}
