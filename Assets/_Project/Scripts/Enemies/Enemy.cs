using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Racine de chaque ennemi : porte son type (EnemyData) et l'applique aux autres composants de l'objet,
    // comme Defense pour les bâtiments. Détruit l'ennemi à sa mort (SCRUM-128), après son animation de mort s'il en a une (SCRUM-197).
    public class Enemy : MonoBehaviour
    {
        [Header("Données")]
        [Tooltip("Type d'ennemi : PV, vitesse, dégâts et délai entre deux attaques (ScriptableObjects/Enemies)")]
        [SerializeField] private EnemyData _data;

        private HealthComponent _health;
        private EnemyMovement _movement;
        private EnemyAttack _attack;
        private SapperExplosion _sapperExplosion;
        private EnemySummoner _summoner;
        private EnemyAnimator _animator;

        public EnemyData Data => _data;
        public HealthComponent Health => _health;
        public EnemyMovement Movement => _movement;

        private void Awake()
        {
            TryGetComponent(out _health);
            TryGetComponent(out _movement);
            TryGetComponent(out _attack);
            TryGetComponent(out _sapperExplosion);
            TryGetComponent(out _summoner);
            TryGetComponent(out _animator);

            if (_data == null)
            {
                Debug.LogError($"{name} : Enemy n'a pas d'EnemyData", this);
                return;
            }
            ApplyData();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.Died += OnDied;
            }

            if (_animator != null)
            {
                _animator.DeathFinished += OnDeathFinished;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Died -= OnDied;
            }

            if (_animator != null)
            {
                _animator.DeathFinished -= OnDeathFinished;
            }
        }

        // Change le type d'ennemi. À appeler juste après l'Instantiate, avant Initialize
        public void SetData(EnemyData data)
        {
            if (data == null) return;
            _data = data;
            ApplyData();
        }

        // Appelé par celui qui crée l'ennemi (gestionnaire de vagues), juste après l'Instantiate
        public void Initialize(EnemyPathfinder pathfinder)
        {
            if (pathfinder == null)
            {
                Debug.LogError($"{name} : Initialize sans EnemyPathfinder", this);
                return;
            }

            if (pathfinder.Tower != null && pathfinder.Tower.TryGetComponent(out IDamageable tower))
            {
                if (_attack != null)
                {
                    _attack.SetTower(tower);
                }

                if (_sapperExplosion != null)
                {
                    _sapperExplosion.SetTower(tower);
                }
            }

            if (_movement != null)
            {
                _movement.Initialize(pathfinder);
            }

            if (_summoner != null)
            {
                _summoner.Initialize(pathfinder);
            }
        }

        private void ApplyData()
        {
            if (_health != null)
            {
                _health.SetMaxHealth(_data.MaxHealth);
            }

            if (_movement != null)
            {
                _movement.SetMoveSpeed(_data.MoveSpeed);
                _movement.SetRadius(_data.Radius);
            }

            if (TryGetComponent(out AttackComponent attack))
            {
                attack.SetDamage(_data.Damage);
                attack.SetCooldown(_data.Cooldown);
            }
        }

        // Le gestionnaire de vagues, abonné au même Died, compte l'ennemi tué tout de suite, même si son corps reste
        // affiché le temps de l'animation de mort. L'attaque, les invocations, le sapeur, le ciblage et les projectiles
        // ignorent déjà une cible morte (IsAlive) : seul le déplacement est à couper.
        private void OnDied(HealthComponent health)
        {
            if (_movement != null)
            {
                _movement.enabled = false;
            }

            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.PlayDeath();
                return;
            }
            Destroy(gameObject);
        }

        private void OnDeathFinished()
        {
            Destroy(gameObject);
        }
    }
}
