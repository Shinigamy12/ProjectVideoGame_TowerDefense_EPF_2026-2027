using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    public class HomingProjectile : Projectile
    {
        [Header("Guidage")]
        [Tooltip("Distance à laquelle le tir touche sa cible, en unités")]
        [SerializeField, Min(0.05f)] private float _hitDistance = 0.3f;

        private IDamageable _target;
        private Vector3 _lastTargetPosition;

        public void Launch(AttackComponent attack, IDamageable target)
        {
            Initialize(attack);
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

            if (isTargetValid)
            {
                HitTarget(_target);
                return;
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