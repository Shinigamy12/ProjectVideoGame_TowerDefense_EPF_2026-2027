using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Hache de glace : chaque coup touche tous les ennemis dans un cercle autour de la sorcière.
    // La souris ne sert pas à viser. Sans ennemi dans le cercle, pas de coup : le cooldown n'est pas consommé.
    public class IceAxe : Weapon
    {
        [Header("Zone")]
        [Tooltip("Rayon de la zone de dégâts autour de la sorcière, en cases (avant le bonus de portée)")]
        [SerializeField, Range(0.5f, 10f)] private float _radius = 2.5f;
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;

        [Header("Visuel")]
        [Tooltip("Visuel du coup (facultatif), d'une case de diamètre : il est agrandi au diamètre de la zone")]
        [SerializeField] private GameObject _hitEffect;
        [Tooltip("Durée d'affichage du visuel, en secondes")]
        [SerializeField, Min(0.05f)] private float _hitEffectDuration = 0.25f;

        public float Radius => _radius * (1f + GetBonus(WeaponStat.Range));

        public override bool TryUse(Vector3 aimPoint)
        {
            if (!Attack.IsReady) return false;

            Vector3 center = transform.position;
            center.y = 0f;
            float radius = Radius;

            // La cible se cherche avant TryAttack : sans ennemi, le délai n'est pas consommé (Architecture §7)
            if (!AreaDamage.HasTargetInRadius(center, radius, _targetLayers)) return false;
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
            Gizmos.color = new Color(0.5f, 0.8f, 1f);
            Vector3 center = transform.position;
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
