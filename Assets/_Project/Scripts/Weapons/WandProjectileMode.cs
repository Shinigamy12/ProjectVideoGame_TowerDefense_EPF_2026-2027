using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Variation de la baguette qui tire en ligne droite vers la souris avec son propre tir (SCRUM-193) :
    // foudre (éclair rapide et faible) et eau (vague large qui traverse les ennemis).
    // Ce qui les distingue est réglé dans le prefab du tir (vitesse, Hit Radius, Max Hits) et les multiplicateurs.
    public class WandProjectileMode : WandVariationMode
    {
        [Header("Tir")]
        [Tooltip("Prefab du tir de cette variation (StraightProjectile)")]
        [SerializeField] private StraightProjectile _projectilePrefab;
        [Tooltip("Coché : le tir part au ras du sol (Y = 0) et sa racine est tournée vers la direction du tir. Pour un visuel couché à plat, dessiné pointé vers le haut de l'image (vague). Décoché : tir à la hauteur du point de tir, orienté par ProjectileFacing (éclair)")]
        [SerializeField] private bool _isFlatOnGround;

        public override bool TryUse(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint)
        {
            if (_projectilePrefab == null)
            {
                Debug.LogError($"[Armes] {name} : aucun prefab de tir pour la variation {Variation}.", this);
                return false;
            }
            if (!attack.IsReady) return false;

            Vector3 direction = FlatDirection(origin, aimPoint);
            // Souris juste sous la sorcière : pas de direction, on ne consomme pas le cooldown (comme la baguette)
            if (direction.sqrMagnitude < 0.01f) return false;

            if (!attack.TryAttack()) return false;

            Quaternion rotation = Quaternion.identity;
            if (_isFlatOnGround)
            {
                origin.y = 0f;
                rotation = Quaternion.LookRotation(direction);
            }
            StraightProjectile projectile = Instantiate(_projectilePrefab, origin, rotation);
            projectile.Launch(attack, direction, 1f + wand.GetBonus(WeaponStat.ProjectileSpeed));
            return true;
        }
    }
}
