using System.Collections.Generic;
using System.Linq;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    // Carte d'amélioration fabriquée au tirage par WeaponUpgradeCardData (SCRUM-127) : une arme, une rareté, 1 à 3 stats.
    // N'existe pas en asset : créée avec ScriptableObject.CreateInstance.
    public class WeaponUpgradeOffer : CardData
    {
        private readonly List<(WeaponStat stat, float amount)> _upgrades = new();
        private string _displayName;
        private string _description;
        private Sprite _icon;

        public WeaponType Weapon { get; private set; }
        private CardRarity _drawnRarity;
        public IReadOnlyList<(WeaponStat stat, float amount)> Upgrades => _upgrades;

        public override CardType Type => CardType.Upgrade;
        public override CardRarity Rarity => _drawnRarity;
        public override string DisplayName => _displayName;
        // Pas de texte écrit à la main : une ligne par stat améliorée
        public override string Description => _description;
        // Sans dessin réglé pour l'arme, l'icône de la carte modèle reste
        public override Sprite Icon => _icon != null ? _icon : base.Icon;

        public void Initialize(WeaponUpgradeStats weapon, RarityUpgradeSettings rarity, IEnumerable<WeaponStat> stats)
        {
            Weapon = weapon.Weapon;
            _icon = weapon.Icon;
            _drawnRarity = rarity.Rarity;
            _upgrades.Clear();
            foreach (WeaponStat stat in stats)
            {
                // Un nombre de projectiles ne se compte pas en pourcentage
                _upgrades.Add((stat, stat == WeaponStat.ProjectileCount ? 1f : rarity.Bonus));
            }

            _displayName = $"{weapon.DisplayName} ({rarity.DisplayName})";
            _description = string.Join("\n", _upgrades.Select(upgrade => FormatUpgrade(upgrade.stat, upgrade.amount)));
            name = $"Offer_{Weapon}_{Rarity}";
        }

        public override void Apply(CardContext context)
        {
            if (context.WeaponInventory == null)
            {
                Debug.LogWarning($"Carte {DisplayName} : pas d'inventaire d'armes dans le contexte", this);
                return;
            }
            foreach ((WeaponStat stat, float amount) in _upgrades)
            {
                context.WeaponInventory.UpgradeWeapon(Weapon, stat, amount);
            }
        }

        private static string FormatUpgrade(WeaponStat stat, float amount)
        {
            if (stat == WeaponStat.ProjectileCount) return $"Projectiles +{amount:0}";
            return $"{GetStatLabel(stat)} +{amount * 100f:0} %";
        }

        private static string GetStatLabel(WeaponStat stat) => stat switch
        {
            WeaponStat.Damage => "Dégâts",
            WeaponStat.AttackSpeed => "Cadence",
            WeaponStat.Range => "Portée",
            WeaponStat.ExplosionRadius => "Rayon",
            WeaponStat.ProjectileSpeed => "Vitesse des projectiles",
            WeaponStat.Width => "Largeur",
            _ => stat.ToString()
        };
    }
}
