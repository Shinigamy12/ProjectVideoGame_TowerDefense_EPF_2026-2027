using System.Collections.Generic;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Épée magique : coup en cône devant la sorcière, tourné vers la souris. Touche tous les ennemis du cône.
    // Le coup part même sans ennemi dans le cône.
    public class MagicSword : Weapon
    {
        [Header("Cône")]
        [Tooltip("Longueur du cône, en cases (avant le bonus de portée)")]
        [SerializeField, Range(0.5f, 10f)] private float _range = 2.5f;
        [Tooltip("Ouverture totale du cône, en degrés")]
        [SerializeField, Range(10f, 360f)] private float _angle = 120f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Header("Visuel")]
        [Tooltip("Visuel du coup (facultatif) : cône pointé vers l'avant (+Z), de 0,5 case de rayon. Il est agrandi à la longueur du cône et tourné vers la souris")]
        [SerializeField] private GameObject _hitEffect;
        [Tooltip("Durée d'affichage du visuel, en secondes")]
        [SerializeField, Min(0.05f)] private float _hitEffectDuration = 0.2f;

        // Un ennemi tout contre la sorcière est toujours touché, même s'il est un peu hors de l'angle
        private const float CloseRange = 0.5f;

        private readonly List<IDamageable> _targets = new();
        private Vector3 _lastDirection = Vector3.right;

        public float Range => _range * (1f + GetBonus(WeaponStat.Range));

        public override bool TryUse(Vector3 aimPoint)
        {
            // IsReady vérifie aussi que le jeu n'est pas figé (pause, choix de carte) : TryAttack ne regarde que le délai
            if (!Attack.IsReady) return false;

            Vector3 origin = transform.position;
            origin.y = 0f;
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f) _lastDirection = direction.normalized;

            if (!Attack.TryAttack()) return false;

            float range = Range;
            AreaDamage.FindTargetsInRadius(origin, range, _targetLayers, _targets);
            foreach (IDamageable target in _targets)
            {
                if (IsInCone(origin, target.transform.position)) Attack.DealDamage(target);
            }

            ShowHitEffect(origin, range);
            return true;
        }

        private bool IsInCone(Vector3 origin, Vector3 targetPosition)
        {
            Vector3 toTarget = targetPosition - origin;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < CloseRange * CloseRange) return true;
            return Vector3.Angle(_lastDirection, toTarget) <= _angle * 0.5f;
        }

        private void ShowHitEffect(Vector3 origin, float range)
        {
            if (_hitEffect == null) return;

            Quaternion rotation = Quaternion.LookRotation(_lastDirection) * _hitEffect.transform.rotation;
            GameObject effect = Instantiate(_hitEffect, origin, rotation);
            effect.transform.localScale = _hitEffect.transform.localScale * (range * 2f);
            Destroy(effect, _hitEffectDuration);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.5f);
            Vector3 origin = transform.position;
            origin.y = 0f;
            float range = Range;
            const int segments = 24;
            Vector3 previous = origin;
            for (int i = 0; i <= segments; i++)
            {
                float a = -_angle * 0.5f + _angle * i / segments;
                Vector3 point = origin + Quaternion.Euler(0f, a, 0f) * _lastDirection * range;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(previous, origin);
        }
    }
}
