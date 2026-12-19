using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    // Stats qu'une arme peut améliorer, réglées dans la carte modèle WeaponUpgradeCardData (SCRUM-127)
    [Serializable]
    public class WeaponUpgradeStats
    {
        [SerializeField] private WeaponType _weapon;

        [Tooltip("Nom de l'arme affiché sur la carte d'amélioration")]
        [SerializeField] private string _displayName;

        [Tooltip("Dessin de l'arme affiché sur la carte d'amélioration (vide : icône de la carte modèle)")]
        [SerializeField] private Sprite _icon;

        [SerializeField] private List<WeaponStat> _stats = new();

        public WeaponUpgradeStats(WeaponType weapon, string displayName, params WeaponStat[] stats)
        {
            _weapon = weapon;
            _displayName = displayName;
            _stats = new List<WeaponStat>(stats);
        }

        public WeaponType Weapon => _weapon;
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public IReadOnlyList<WeaponStat> Stats => _stats;
    }
}
