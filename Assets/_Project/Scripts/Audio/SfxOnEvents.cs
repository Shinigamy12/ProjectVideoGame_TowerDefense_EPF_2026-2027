using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Enemies;
using UnityEngine;

namespace _Project.Scripts.Audio
{
    public class SfxOnEvents : MonoBehaviour
    {
        [Tooltip("Joué à chaque attaque de l'AttackComponent de l'objet : tir, coup")]
        [SerializeField] private SoundEffect _attack = new();

        [Tooltip("Joué quand le HealthComponent de l'objet prend des dégâts sans mourir")]
        [SerializeField] private SoundEffect _damage = new();

        [Tooltip("Joué à la mort de l'objet (HealthComponent)")]
        [SerializeField] private SoundEffect _death = new();

        [Tooltip("Joué à l'apparition de l'objet")]
        [SerializeField] private SoundEffect _appear = new();

        [Tooltip("Joué quand l'objet disparaît (fin d'un effet : trou noir, tornade, impact d'un projectile…)")]
        [SerializeField] private SoundEffect _disappear = new();
        
        [Tooltip("Joué quand l'objet invoque des ennemis (EnemySummoner de l'objet : la nécromancienne)")]
        [SerializeField] private SoundEffect _summon = new();

        private AttackComponent _attackComponent;
        private HealthComponent _health;
        private EnemySummoner _summoner;

        private void Awake()
        {
            TryGetComponent(out _attackComponent);
            TryGetComponent(out _health);
            TryGetComponent(out _summoner);
        }

        private void OnEnable()
        {
            if (_attackComponent != null)
            {
                _attackComponent.Attacked += OnAttacked;
            }

            if (_health != null)
            {
                _health.DamageTaken += OnDamageTaken;
                _health.Died += OnDied;
            }
            if (_summoner != null)
            {
                _summoner.Summoned += OnSummoned;
            }
        }

        private void OnDisable()
        {
            if (_attackComponent != null)
            {
                _attackComponent.Attacked -= OnAttacked;
            }

            if (_health != null)
            {
                _health.DamageTaken -= OnDamageTaken;
                _health.Died -= OnDied;
            }
        }

        private void Start()
        {
            SfxPlayer.Play(_appear);
        }

        private void OnDestroy()
        {
            if (enabled && gameObject.scene.isLoaded)
            {
                SfxPlayer.Play(_disappear);
            }
        }

        private void OnAttacked()
        {
            SfxPlayer.Play(_attack);
        }

        private void OnDamageTaken(float damage, float remainingHealth)
        {
            if (remainingHealth > 0f)
            {
                SfxPlayer.Play(_damage);
            }
        }

        private void OnDied(HealthComponent health)
        {
            SfxPlayer.Play(_death);
        }
        
        private void OnSummoned(Enemy enemy)
        {
            SfxPlayer.Play(_summon);
        }
    }
}