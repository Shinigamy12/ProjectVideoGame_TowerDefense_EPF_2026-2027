using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards
{
    [CreateAssetMenu(fileName = "Card_Weapon_", menuName = "Cards/Weapon Card")]
    public class WeaponCardData : CardData
    {
        [Header("Arme")]
        [SerializeField] private WeaponType _weaponType;

        public WeaponType WeaponType => _weaponType;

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
