using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Arme de départ : un tir en ligne droite vers la souris, qui s'arrête au premier ennemi touché.
    // Après le choix d'une variation (SCRUM-193), c'est le mode de cette variation qui tire à sa place.
    public class MagicWand : Weapon
    {
        [Header("Tir")]
        [Tooltip("Prefab du tir (StraightProjectile)")]
        [SerializeField] private StraightProjectile _projectilePrefab;
        [Tooltip("Point de départ du tir. Vide = position de l'arme")]
        [SerializeField] private Transform _firePoint;
        [Tooltip("Angle entre deux tirs voisins quand il y en a plusieurs (amélioration ProjectileCount), en degrés")]
        [SerializeField, Range(0f, 45f)] private float _spreadAngle = 10f;

        private WandVariationMode _activeMode;

        public WandVariation Variation => _activeMode != null ? _activeMode.Variation : WandVariation.None;

        private Vector3 Origin => _firePoint != null ? _firePoint.position : transform.position;

        // Cherche, parmi les composants WandVariationMode de la baguette, celui de cette variation.
        // Les bonus d'amélioration déjà obtenus sont gardés.
        public void SetVariation(WandVariation variation)
        {
            _activeMode = null;
            if (variation != WandVariation.None)
            {
                foreach (WandVariationMode mode in GetComponents<WandVariationMode>())
                {
                    if (mode.Variation != variation) continue;
                    _activeMode = mode;
                    break;
                }
                if (_activeMode == null)
                    Debug.LogError($"[Armes] {name} : aucun composant de variation réglé sur {variation}", this);
            }

            if (_activeMode != null) SetBaseMultipliers(_activeMode.DamageMultiplier, _activeMode.CooldownMultiplier);
            else SetBaseMultipliers(1f, 1f);
        }

        public override void Aim(Vector3 aimPoint)
        {
            if (_activeMode != null) _activeMode.Aim(Attack, this, Origin, aimPoint);
        }

        public override bool TryUse(Vector3 aimPoint)
        {
            if (_activeMode != null) return _activeMode.TryUse(Attack, this, Origin, aimPoint);

            if (_projectilePrefab == null)
            {
                Debug.LogError($"[Armes] {name} : aucun prefab de tir réglé.", this);
                return false;
            }

            Vector3 origin = Origin;
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            // Souris juste sous la sorcière : pas de direction, on ne consomme pas le cooldown
            if (direction.sqrMagnitude < 0.01f) return false;

            if (!Attack.TryAttack()) return false;

            StraightProjectile.LaunchSpread(_projectilePrefab, origin, Attack, direction, ProjectileCount, _spreadAngle,
                false, 1f + GetBonus(WeaponStat.ProjectileSpeed));
            return true;
        }
    }
}
