using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Masse électrique : un coup lourd qui frappe une zone ronde à côté de la sorcière, du côté de la souris.
    // Le coup part même sans ennemi dans la zone.
    public class ElectricMace : Weapon
    {
        [Header("Zone")]
        [Tooltip("Distance entre la sorcière et le centre de la zone, en cases")]
        [SerializeField, Range(0f, 6f)] private float _reach = 2f;
        [Tooltip("Rayon de la zone, en cases (avant le bonus de rayon d'explosion)")]
        [SerializeField, Range(0.5f, 6f)] private float _radius = 1.5f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Header("Visuel")]
        [Tooltip("Visuel du coup (facultatif), d'une case de diamètre : il est agrandi au diamètre de la zone")]
        [SerializeField] private GameObject _hitEffect;
        [Tooltip("Durée d'affichage du visuel, en secondes")]
        [SerializeField, Min(0.05f)] private float _hitEffectDuration = 0.3f;

        // Souris juste sous la sorcière : on garde le dernier côté visé
        private Vector3 _lastDirection = Vector3.right;

        public float Radius => _radius * (1f + GetBonus(WeaponStat.ExplosionRadius));

        public override bool TryUse(Vector3 aimPoint)
        {
            // IsReady vérifie aussi que le jeu n'est pas figé (pause, choix de carte) : TryAttack ne regarde que le délai
            if (!Attack.IsReady) return false;

            Vector3 origin = transform.position;
            origin.y = 0f;
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f) _lastDirection = direction.normalized;

            Vector3 center = origin + _lastDirection * _reach;
            float radius = Radius;

            if (!Attack.TryAttack()) return false;

            AreaDamage.DealInRadius(Attack, center, radius, _targetLayers);
            ShowHitEffect(center, radius);
            return true;
        }

        private void ShowHitEffect(Vector3 center, float radius)
        {
            if (_hitEffect == null) return;

            GameObject effect = Instantiate(_hitEffect, center, _hitEffect.transform.rotation);
            effect.transform.localScale = _hitEffect.transform.localScale * (radius * 2f);
            Destroy(effect, _hitEffectDuration);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.2f);
            Vector3 center = transform.position + _lastDirection * _reach;
            center.y = 0f;
            const int segments = 48;
            float radius = Radius;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                Gizmos.DrawLine(center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius,
                    center + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * radius);
            }
        }
    }
}
