using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    [RequireComponent(typeof(Defense), typeof(TargetingComponent), typeof(AttackComponent))]
    public class DefenseShooter : MonoBehaviour
    {
        [Header("Tir")]
        [Tooltip("Projectile tiré à chaque attaque")]
        [SerializeField] private HomingProjectile _projectilePrefab;

        [Tooltip("Point de départ des tirs (objet enfant vide). Vide : centre de la défense")]
        [SerializeField] private Transform _firePoint;

        private Defense _defense;
        private TargetingComponent _targeting;
        private AttackComponent _attack;
        private IDamageable _currentTarget;

        // Cible de cette image (ennemi le plus proche de la tour centrale dans la portée), null s'il n'y en a pas.
        // Cherchée à chaque image, même entre deux tirs : DefenseAim l'utilise pour orienter le fût (SCRUM-95)
        public IDamageable CurrentTarget => _currentTarget;

        private void Awake()
        {
            _defense = GetComponent<Defense>();
            _targeting = GetComponent<TargetingComponent>();
            _attack = GetComponent<AttackComponent>();

            if (_projectilePrefab == null)
            {
                Debug.LogError($"{name} : DefenseShooter n'a pas de projectile", this);
                enabled = false;
            }
        }

        private void Update()
        {
            _currentTarget = FindTarget();
            if (!_attack.IsReady || _currentTarget == null || !_attack.TryAttack())
            {
                return;
            }

            Vector3 origin = _firePoint != null ? _firePoint.position : transform.position;
            HomingProjectile projectile = Instantiate(_projectilePrefab, origin, Quaternion.identity);
            projectile.Launch(_attack, _currentTarget);
        }

        private IDamageable FindTarget()
        {
            Transform centralTower = _defense.CentralTower;
            return centralTower != null
                ? _targeting.FindTargetClosestTo(centralTower.position)
                : _targeting.FindClosestTarget();
        }
    }
}