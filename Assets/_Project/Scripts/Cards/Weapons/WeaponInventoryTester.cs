using System.Collections.Generic;
using System.Linq;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards.Weapons
{
    // Faux inventaire d'armes pour tester les cartes en attendant celui de Valentine : écrit chaque effet dans la console
    public class WeaponInventoryTester : MonoBehaviour, IWeaponInventory
    {
        private const int SideSlotCount = 3;

        // La baguette est l'arme de départ : possédée dès le début, sur son propre emplacement
        private readonly HashSet<WeaponType> _weapons = new() { WeaponType.MagicWand };

        public bool HasWeapon(WeaponType weapon) => _weapons.Contains(weapon);

        public bool HasFreeSideSlot() => _weapons.Count(weapon => weapon != WeaponType.MagicWand) < SideSlotCount;

        public void AddWeapon(WeaponType weapon)
        {
            _weapons.Add(weapon);
            Debug.Log($"[Armes] Arme obtenue : {weapon}. Armes possédées : {string.Join(", ", _weapons)}");
        }

        public void UpgradeWeapon(WeaponType weapon, WeaponStat stat, float amount)
        {
            Debug.Log($"[Armes] Amélioration de {weapon} : {stat} +{amount}");
        }

        public void SetWandVariation(WandVariation variation)
        {
            Debug.Log($"[Armes] Variation de la baguette : {variation}");
        }
    }
}
