using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Balle en ligne droite qui traverse les ennemis (Max Hits du prefab de tir).
    // Chaque amélioration ProjectileCount ajoute une balle : les balles partent en éventail, centrées sur la souris.
    public class DesertEagle : Weapon
    {
        [Header("Tir")]
        [Tooltip("Prefab de la balle (StraightProjectile, Max Hits > 1 pour traverser)")]
        [SerializeField] private StraightProjectile _projectilePrefab;
        [Tooltip("Point de départ des balles. Vide = position de l'arme")]
        [SerializeField] private Transform _firePoint;
        [Tooltip("Angle entre deux balles voisines quand il y en a plusieurs, en degrés")]
        [SerializeField, Range(0f, 45f)] private float _spreadAngle = 10f;

        public int ProjectileCount => 1 + Mathf.RoundToInt(GetBonus(WeaponStat.ProjectileCount));

        public override bool TryUse(Vector3 aimPoint)
        {
            if (_projectilePrefab == null)
            {
                Debug.LogError($"[Armes] {name} : aucun prefab de tir réglé.", this);
                return false;
            }

            Vector3 origin = _firePoint != null ? _firePoint.position : transform.position;
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return false;

            if (!Attack.TryAttack()) return false;

            int count = ProjectileCount;
            float speedMultiplier = 1f + GetBonus(WeaponStat.ProjectileSpeed);
            float firstAngle = -_spreadAngle * (count - 1) / 2f;
            for (int i = 0; i < count; i++)
            {
                Vector3 shotDirection = Quaternion.Euler(0f, firstAngle + _spreadAngle * i, 0f) * direction;
                StraightProjectile projectile = Instantiate(_projectilePrefab, origin, Quaternion.identity);
                projectile.Launch(Attack, shotDirection, speedMultiplier);
            }
            return true;
        }
    }
}
