using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Arme de départ : un tir en ligne droite vers la souris, qui s'arrête au premier ennemi touché.
    public class MagicWand : Weapon
    {
        [Header("Tir")]
        [Tooltip("Prefab du tir (StraightProjectile)")]
        [SerializeField] private StraightProjectile _projectilePrefab;
        [Tooltip("Point de départ du tir. Vide = position de l'arme")]
        [SerializeField] private Transform _firePoint;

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
            // Souris juste sous la sorcière : pas de direction, on ne consomme pas le cooldown
            if (direction.sqrMagnitude < 0.01f) return false;

            if (!Attack.TryAttack()) return false;

            StraightProjectile projectile = Instantiate(_projectilePrefab, origin, Quaternion.identity);
            projectile.Launch(Attack, direction, 1f + GetBonus(WeaponStat.ProjectileSpeed));
            return true;
        }
    }
}
