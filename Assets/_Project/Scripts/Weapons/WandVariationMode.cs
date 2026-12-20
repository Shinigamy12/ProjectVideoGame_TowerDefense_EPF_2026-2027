using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Façon de tirer de la baguette après le choix d'une variation (SCRUM-193). Les composants de mode sont posés
    // sur le prefab de la baguette ; MagicWand.SetVariation active celui dont la variation correspond.
    // La baguette garde son AttackComponent : cooldown et bonus d'amélioration sont partagés avec le tir de base.
    public abstract class WandVariationMode : MonoBehaviour
    {
        [Header("Variation")]
        [Tooltip("Variation que ce mode réalise")]
        [SerializeField] private WandVariation _variation;
        [Tooltip("Multiplicateur des dégâts de base de la baguette dans ce mode")]
        [SerializeField, Range(0.05f, 5f)] private float _damageMultiplier = 1f;
        [Tooltip("Multiplicateur du cooldown de base de la baguette dans ce mode (0,25 = 4 fois plus rapide)")]
        [SerializeField, Range(0.05f, 10f)] private float _cooldownMultiplier = 1f;
        [Tooltip("Angle entre deux tirs voisins quand la baguette en a plusieurs (amélioration ProjectileCount), en degrés")]
        [SerializeField, Range(0f, 45f)] private float _spreadAngle = 10f;

        public WandVariation Variation => _variation;
        public float DamageMultiplier => _damageMultiplier;
        public float CooldownMultiplier => _cooldownMultiplier;
        protected float SpreadAngle => _spreadAngle;

        // origin : point de tir de la baguette. Même contrat que Weapon.TryUse
        public abstract bool TryUse(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint);

        // Appelée à chaque image tant que l'attaque est maintenue (voir Weapon.Aim)
        public virtual void Aim(AttackComponent attack, Weapon wand, Vector3 origin, Vector3 aimPoint) { }

        protected static Vector3 FlatDirection(Vector3 origin, Vector3 aimPoint)
        {
            Vector3 direction = aimPoint - origin;
            direction.y = 0f;
            return direction;
        }

        // Direction du tir index parmi count, en éventail centré sur direction (même répartition que StraightProjectile.LaunchSpread)
        protected Vector3 SpreadDirection(Vector3 direction, int index, int count)
        {
            float angle = _spreadAngle * (index - (count - 1) / 2f);
            return Quaternion.Euler(0f, angle, 0f) * direction;
        }
    }
}
