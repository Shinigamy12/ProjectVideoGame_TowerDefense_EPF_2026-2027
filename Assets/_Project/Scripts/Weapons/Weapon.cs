using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Base commune de toutes les armes de la sorcière. Chaque arme a son propre AttackComponent,
    // donc son propre cooldown : une arme qui n'est pas active continue de recharger.
    [RequireComponent(typeof(AttackComponent))]
    public abstract class Weapon : MonoBehaviour
    {
        [Header("Arme")]
        [Tooltip("Type de l'arme : sert à la retrouver quand une carte la donne ou l'améliore")]
        [SerializeField] private WeaponType _type;

        [Header("Visuel")]
        [Tooltip("Dessin de l'arme (SCRUM-105) : tenue en main par la sorcière et icône de la barre d'armes. Pointée vers la droite, pivot sur la poignée")]
        [SerializeField] private Sprite _icon;

        private readonly Dictionary<WeaponStat, float> _bonuses = new();
        private AttackComponent _attack;
        private float _baseDamage;
        private float _baseCooldown;
        private float _damageMultiplier = 1f;
        private float _cooldownMultiplier = 1f;

        public WeaponType Type => _type;
        public Sprite Icon => _icon;
        public bool IsReady => _attack.IsReady;
        public float Cooldown => _attack.Cooldown;
        public float CooldownRemaining => _attack.CooldownRemaining;
        protected AttackComponent Attack => _attack;
        // Chaque amélioration ProjectileCount ajoute un tir, pour les armes qui tirent en éventail
        public int ProjectileCount => 1 + Mathf.RoundToInt(GetBonus(WeaponStat.ProjectileCount));

        protected virtual void Awake()
        {
            _attack = GetComponent<AttackComponent>();
            _baseDamage = _attack.Damage;
            _baseCooldown = _attack.Cooldown;
        }

        // Utilise l'arme vers un point du sol. Renvoie false si l'arme n'a pas pu servir (cooldown, pas de cible…).
        public abstract bool TryUse(Vector3 aimPoint);

        // Appelée à chaque image tant que l'attaque est maintenue, même pendant le cooldown,
        // pour les armes dont le visuel suit la souris en continu (rayon de la baguette de lumière)
        public virtual void Aim(Vector3 aimPoint) { }

        // amount : 0.1 = +10 %, ou 1 pour le nombre de projectiles. Les bonus d'une même stat s'additionnent.
        public void ApplyUpgrade(WeaponStat stat, float amount)
        {
            _bonuses[stat] = GetBonus(stat) + amount;
            ApplyStat(stat);
        }

        public float GetBonus(WeaponStat stat) => _bonuses.TryGetValue(stat, out float bonus) ? bonus : 0f;

        // Change les dégâts et le cooldown de base (variation de la baguette, SCRUM-193).
        // Les bonus d'amélioration déjà obtenus s'appliquent toujours par-dessus.
        protected void SetBaseMultipliers(float damageMultiplier, float cooldownMultiplier)
        {
            _damageMultiplier = Mathf.Max(0f, damageMultiplier);
            _cooldownMultiplier = Mathf.Max(0.01f, cooldownMultiplier);
            ApplyStat(WeaponStat.Damage);
            ApplyStat(WeaponStat.AttackSpeed);
        }

        // Les stats propres à une arme (portée, rayon, projectiles…) sont lues par la sous-classe :
        // la surcharger pour réagir tout de suite à une amélioration.
        protected virtual void ApplyStat(WeaponStat stat)
        {
            switch (stat)
            {
                // Les bonus s'appliquent à la base : 10 de base et deux bonus de 10 % donnent 12, pas 12,1
                case WeaponStat.Damage:
                    _attack.SetDamage(_baseDamage * _damageMultiplier * (1f + GetBonus(stat)));
                    break;
                // +10 % de cadence = 10 % d'attaques en plus par seconde, donc un délai divisé par 1,1
                case WeaponStat.AttackSpeed:
                    _attack.SetCooldown(_baseCooldown * _cooldownMultiplier / (1f + GetBonus(stat)));
                    break;
            }
        }
    }
}
