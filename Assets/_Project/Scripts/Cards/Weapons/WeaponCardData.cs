using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    [CreateAssetMenu(fileName = "Card_Weapon_", menuName = "Cards/Weapon Card")]
    public class WeaponCardData : CardData
    {
        [Header("Arme")]
        [SerializeField] private WeaponType _weaponType;

        public WeaponType WeaponType => _weaponType;

        // Une arme déjà possédée ou des emplacements annexes pleins : la carte ne sort pas.
        // Sans inventaire (scène de test), la carte peut sortir.
        public override CardType Type => CardType.Weapon;

        public override bool CanBeDrawn(CardContext context)
        {
            IWeaponInventory inventory = context.WeaponInventory;
            return inventory == null || (!inventory.HasWeapon(_weaponType) && inventory.HasFreeSideSlot());
        }

        public override void Apply(CardContext context)
        {
            if (context.WeaponInventory == null)
            {
                Debug.LogWarning($"Carte {DisplayName} : pas d'inventaire d'armes dans le contexte", this);
                return;
            }
            context.WeaponInventory.AddWeapon(_weaponType);
        }
    }
}
