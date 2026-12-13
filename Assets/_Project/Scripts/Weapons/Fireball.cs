using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Boule de feu vers la souris : elle explose au premier ennemi touché (Explosion Radius du prefab de tir)
    // et inflige ses dégâts à tous les ennemis de la zone. Si elle ne touche rien, elle part au loin et disparaît.
    public class Fireball : Weapon
    {
        [Header("Tir")]
        [Tooltip("Prefab de la boule de feu (StraightProjectile avec Explosion Radius > 0)")]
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
            if (direction.sqrMagnitude < 0.01f) return false;

            if (!Attack.TryAttack()) return false;

            StraightProjectile projectile = Instantiate(_projectilePrefab, origin, Quaternion.identity);
            projectile.Launch(Attack, direction,
                1f + GetBonus(WeaponStat.ProjectileSpeed),
                1f + GetBonus(WeaponStat.ExplosionRadius));
            return true;
        }
    }
}
