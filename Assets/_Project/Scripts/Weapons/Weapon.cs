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

        private readonly Dictionary<WeaponStat, float> _bonuses = new();
        private AttackComponent _attack;
        private float _baseDamage;
        private float _baseCooldown;

        public WeaponType Type => _type;
        public bool IsReady => _attack.IsReady;
        protected AttackComponent Attack => _attack;

        protected virtual void Awake()
        {
            _attack = GetComponent<AttackComponent>();
            _baseDamage = _attack.Damage;
            _baseCooldown = _attack.Cooldown;
        }

        // Utilise l'arme vers un point du sol. Renvoie false si l'arme n'a pas pu servir (cooldown, pas de cible…).
        public abstract bool TryUse(Vector3 aimPoint);

        // amount : 0.1 = +10 %, ou 1 pour le nombre de projectiles. Les bonus d'une même stat s'additionnent.
        public void ApplyUpgrade(WeaponStat stat, float amount)
        {
            _bonuses[stat] = GetBonus(stat) + amount;
            ApplyStat(stat);
        }

        public float GetBonus(WeaponStat stat) => _bonuses.TryGetValue(stat, out float bonus) ? bonus : 0f;

        // Les stats propres à une arme (portée, rayon, projectiles…) sont lues par la sous-classe :
        // la surcharger pour réagir tout de suite à une amélioration.
        protected virtual void ApplyStat(WeaponStat stat)
        {
            switch (stat)
            {
                // Les bonus s'appliquent à la base : 10 de base et deux bonus de 10 % donnent 12, pas 12,1
                case WeaponStat.Damage:
                    _attack.SetDamage(_baseDamage * (1f + GetBonus(stat)));
                    break;
                // +10 % de cadence = 10 % d'attaques en plus par seconde, donc un délai divisé par 1,1
                case WeaponStat.AttackSpeed:
                    _attack.SetCooldown(_baseCooldown / (1f + GetBonus(stat)));
                    break;
            }
        }
    }
}
