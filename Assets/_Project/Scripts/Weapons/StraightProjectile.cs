using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Tir en ligne droite des armes de la sorcière : direction fixe, vitesse constante, à plat (la hauteur ne change pas).
    // L'impact est cherché par un SphereCast entre la position précédente et la nouvelle : un tir rapide ne traverse
    // pas une cible entre deux images. Max Hits > 1 : le tir traverse les ennemis (Desert Eagle).
    // Explosion Radius > 0 : au premier ennemi touché, le tir explose et touche tout ce qui est dans la zone (boule de feu).
    public class StraightProjectile : Projectile
    {
        [Header("Ligne droite")]
        [Tooltip("Layers des cibles touchées (Enemy)")]
        [SerializeField] private LayerMask _targetLayers;
        [Tooltip("Rayon de la zone d'impact autour du tir, en unités")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 0.3f;
        [Tooltip("Nombre de cibles touchées avant de disparaître (1 = s'arrête à la première)")]
        [SerializeField, Min(1)] private int _maxHits = 1;

        [Header("Explosion")]
        [Tooltip("Rayon de l'explosion au premier impact, en cases. 0 = pas d'explosion")]
        [SerializeField, Min(0f)] private float _explosionRadius;
        [Tooltip("Visuel de l'explosion (facultatif), d'une case de diamètre : il est agrandi au diamètre de l'explosion")]
        [SerializeField] private GameObject _explosionEffect;
        [Tooltip("Durée d'affichage du visuel de l'explosion, en secondes")]
        [SerializeField, Min(0.05f)] private float _explosionEffectDuration = 0.3f;

        private readonly HashSet<IDamageable> _alreadyHit = new();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private AttackComponent _shooterAttack;
        private Vector3 _direction;
        private float _speedMultiplier = 1f;
        private int _hitCount;
        private float _explosionRadiusMultiplier = 1f;

        // Tire count tirs en éventail centré sur direction, spreadAngle degrés entre deux voisins.
        // faceDirection : la racine de chaque tir est tournée vers sa direction (visuel couché à plat, vague de la baguette).
        public static void LaunchSpread(StraightProjectile prefab, Vector3 origin, AttackComponent attack, Vector3 direction,
            int count, float spreadAngle, bool faceDirection, float speedMultiplier, float explosionRadiusMultiplier = 1f)
        {
            float firstAngle = -spreadAngle * (count - 1) / 2f;
            for (int i = 0; i < count; i++)
            {
                Vector3 shotDirection = Quaternion.Euler(0f, firstAngle + spreadAngle * i, 0f) * direction;
                Quaternion rotation = faceDirection ? Quaternion.LookRotation(shotDirection) : Quaternion.identity;
                Instantiate(prefab, origin, rotation).Launch(attack, shotDirection, speedMultiplier, explosionRadiusMultiplier);
            }
        }

        // speedMultiplier : 1 + bonus de vitesse du tir (amélioration ProjectileSpeed de l'arme)
        // explosionRadiusMultiplier : 1 + bonus de rayon d'explosion (amélioration ExplosionRadius)
        public void Launch(AttackComponent attack, Vector3 direction, float speedMultiplier = 1f,
            float explosionRadiusMultiplier = 1f)
        {
            _explosionRadiusMultiplier = Mathf.Max(0f, explosionRadiusMultiplier);
            Initialize(attack);
            _shooterAttack = attack;
            direction.y = 0f;
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _speedMultiplier = Mathf.Max(0.1f, speedMultiplier);
            _hitCount = 0;
            _alreadyHit.Clear();
        }

        protected override void Move()
        {
            Vector3 start = transform.position;
            float distance = Speed * _speedMultiplier * Time.deltaTime;
            transform.position = start + _direction * distance;

            int count = Physics.SphereCastNonAlloc(start, _hitRadius, _direction, _hits, distance, _targetLayers,
                QueryTriggerInteraction.Ignore);
            if (count == 0) return;

            // SphereCastNonAlloc ne trie pas : on touche les cibles dans l'ordre où le tir les rencontre
            System.Array.Sort(_hits, 0, count, HitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                var target = _hits[i].collider.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || !_alreadyHit.Add(target)) continue;

                if (_explosionRadius > 0f)
                {
                    Explode(start + _direction * _hits[i].distance);
                    return;
                }

                _hitCount++;
                if (_hitCount >= _maxHits)
                {
                    // Dernière cible : HitTarget inflige les dégâts et fait disparaître le tir
                    HitTarget(target);
                    return;
                }

                if (_shooterAttack != null) _shooterAttack.DealDamage(target);
            }
        }

        private void Explode(Vector3 center)
        {
            center.y = 0f;
            float radius = _explosionRadius * _explosionRadiusMultiplier;
            AreaDamage.DealInRadius(_shooterAttack, center, radius, _targetLayers);

            if (_explosionEffect != null)
            {
                GameObject effect = Instantiate(_explosionEffect, center, _explosionEffect.transform.rotation);
                effect.transform.localScale = _explosionEffect.transform.localScale * (radius * 2f);
                Destroy(effect, _explosionEffectDuration);
            }

            Despawn();
        }

        private class HitDistanceComparer : IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
