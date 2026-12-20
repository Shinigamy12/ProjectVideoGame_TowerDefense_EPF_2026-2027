using System.Collections.Generic;
using System.Linq;
using _Project.Scripts.Cards.Draw;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    // Carte modèle (SCRUM-127) : un seul asset dans le pool. Quand elle sort d'un tirage, elle fabrique une
    // WeaponUpgradeOffer : une arme possédée au hasard, une rareté au hasard, et autant de stats que la rareté le permet.
    [CreateAssetMenu(fileName = "Card_Upgrade_", menuName = "Cards/Weapon Upgrade Card")]
    public class WeaponUpgradeCardData : CardData
    {
        [Header("Stats améliorables")]
        [Tooltip("Pour chaque arme, les stats qu'une carte d'amélioration peut augmenter. Une arme absente n'est jamais améliorée")]
        [SerializeField] private List<WeaponUpgradeStats> _weapons = new()
        {
            new(WeaponType.MagicWand, "Baguette magique", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.ProjectileCount, WeaponStat.ProjectileSpeed),
            new(WeaponType.DesertEagle, "Desert Eagle", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.ProjectileCount, WeaponStat.ProjectileSpeed),
            new(WeaponType.MagicStaff, "Bâton magique", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.Width),
            new(WeaponType.MagicBook, "Livre magique", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.ExplosionRadius),
            new(WeaponType.MagicSword, "Épée magique", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.Range),
            new(WeaponType.Tornado, "Tornade", WeaponStat.AttackSpeed, WeaponStat.ExplosionRadius),
            new(WeaponType.IceAxe, "Hache de glace", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.Range),
            new(WeaponType.Fireball, "Boule de feu", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.ExplosionRadius, WeaponStat.ProjectileCount, WeaponStat.ProjectileSpeed),
            new(WeaponType.ElectricMace, "Masse d'arme électrique", WeaponStat.Damage, WeaponStat.AttackSpeed, WeaponStat.ExplosionRadius),
            new(WeaponType.InfinityGauntlet, "Gant de l'infini", WeaponStat.AttackSpeed)
        };

        [Header("Raretés")]
        [SerializeField] private List<RarityUpgradeSettings> _rarities = new()
        {
            new(CardRarity.Common, "Commune", 0.10f, 1, 60f),
            new(CardRarity.Rare, "Rare", 0.15f, 2, 25f),
            new(CardRarity.Epic, "Épique", 0.25f, 2, 12f),
            new(CardRarity.Legendary, "Légendaire", 0.50f, 3, 3f)
        };

        public IReadOnlyList<WeaponUpgradeStats> Weapons => _weapons;
        public IReadOnlyList<RarityUpgradeSettings> Rarities => _rarities;

        // Une arme est améliorable si le joueur la possède (sans inventaire, scène de test : toutes)
        public override CardType Type => CardType.Upgrade;

        public override bool CanBeDrawn(CardContext context) => GetUpgradableWeapons(context).Count > 0 && _rarities.Count > 0;

        // Une amélioration par arme améliorable : plusieurs améliorations peuvent sortir ensemble, chacune pour une arme différente (SCRUM-80)
        public override int GetMaxCopiesPerDraw(CardContext context) => GetUpgradableWeapons(context).Count;

        public override CardData CreateDrawnCard(CardContext context, IReadOnlyList<CardData> alreadyDrawn)
        {
            List<WeaponUpgradeStats> upgradable = GetUpgradableWeapons(context);
            // Les armes déjà améliorées par une autre carte du même tirage sont écartées
            upgradable.RemoveAll(weapon => alreadyDrawn.Any(card => card is WeaponUpgradeOffer offer && offer.Weapon == weapon.Weapon));
            if (upgradable.Count == 0 || _rarities.Count == 0)
            {
                Debug.LogWarning($"{name} : aucune arme à améliorer, la carte modèle est proposée telle quelle", this);
                return this;
            }

            WeaponUpgradeStats weapon = WeightedPicker.PickDistinct(upgradable, _ => 1f, 1)[0];
            RarityUpgradeSettings rarity = WeightedPicker.PickDistinct(_rarities, r => r.Weight, 1)[0];
            // PickDistinct s'arrête quand il n'y a plus de stat : une arme à 2 stats en légendaire en reçoit 2
            List<WeaponStat> stats = WeightedPicker.PickDistinct(weapon.Stats, _ => 1f, rarity.StatCount);

            // shortcut: une instance créée à chaque tirage, jamais détruite (quelques octets) ; à revoir si des milliers de tirages
            var offer = CreateInstance<WeaponUpgradeOffer>();
            offer.Initialize(weapon, rarity, stats);
            return offer;
        }

        // La carte modèle n'est jamais appliquée : c'est la WeaponUpgradeOffer qu'elle fabrique qui l'est
        public override void Apply(CardContext context)
        {
            Debug.LogWarning($"{name} : carte modèle appliquée directement, elle aurait dû être remplacée au tirage", this);
        }

        private List<WeaponUpgradeStats> GetUpgradableWeapons(CardContext context)
        {
            return _weapons
                .Where(weapon => weapon.Stats.Count > 0 && (context.WeaponInventory == null || context.WeaponInventory.HasWeapon(weapon.Weapon)))
                .ToList();
        }
    }
}
