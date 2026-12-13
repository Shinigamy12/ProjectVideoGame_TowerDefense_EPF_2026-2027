using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Weapons;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    public class HomingProjectile : Projectile
    {
        [Header("Guidage")]
        [Tooltip("Distance à laquelle le tir touche sa cible, en unités")]
        [SerializeField, Min(0.05f)] private float _hitDistance = 0.3f;

        [Header("Explosion")]
        [Tooltip("Rayon de l'explosion à l'impact, en cases. 0 : pas d'explosion, seule la cible est touchée")]
        [SerializeField, Min(0f)] private float _explosionRadius;

        [Tooltip("Layers touchés par l'explosion (Enemy)")]
        [SerializeField] private LayerMask _explosionLayers;

        [Tooltip("Visuel de l'explosion (facultatif), d'une case de diamètre : il est agrandi au diamètre de l'explosion")]
        [SerializeField] private GameObject _explosionEffect;

        [Tooltip("Durée d'affichage du visuel de l'explosion, en secondes")]
        [SerializeField, Min(0.05f)] private float _explosionEffectDuration = 0.3f;

        private AttackComponent _attack;
        private IDamageable _target;
        private Vector3 _lastTargetPosition;

        public void Launch(AttackComponent attack, IDamageable target)
        {
            Initialize(attack);
            _attack = attack;
            _target = target;
            _lastTargetPosition = IsTargetValid() ? _target.transform.position : transform.position;
        }

        protected override void Move()
        {
            bool isTargetValid = IsTargetValid();
            if (isTargetValid)
            {
                _lastTargetPosition = _target.transform.position;
            }

            transform.position = Vector3.MoveTowards(transform.position, _lastTargetPosition, Speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, _lastTargetPosition) > _hitDistance)
            {
                return;
            }

            if (_explosionRadius > 0f)
            {
                Explode(_lastTargetPosition);
                return;
            }

            if (isTargetValid)
            {
                HitTarget(_target);
                return;
            }

            Despawn();
        }

        private void Explode(Vector3 center)
        {
            center.y = 0f;
            AreaDamage.DealInRadius(_attack, center, _explosionRadius, _explosionLayers);

            if (_explosionEffect != null)
            {
                GameObject effect = Instantiate(_explosionEffect, center, _explosionEffect.transform.rotation);
                effect.transform.localScale = _explosionEffect.transform.localScale * (_explosionRadius * 2f);
                Destroy(effect, _explosionEffectDuration);
            }

            Despawn();
        }

        private bool IsTargetValid()
        {
            if (_target == null)
            {
                return false;
            }

            if (_target is Object unityObject && unityObject == null)
            {
                return false;
            }

            return _target.IsAlive;
        }
    }
}