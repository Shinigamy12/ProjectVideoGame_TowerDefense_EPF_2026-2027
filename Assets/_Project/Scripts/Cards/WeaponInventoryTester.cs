using System.Collections.Generic;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Cards
{
    // Faux inventaire d'armes pour tester les cartes en attendant celui de Valentine : écrit chaque effet dans la console
    public class WeaponInventoryTester : MonoBehaviour, IWeaponInventory
    {
        private readonly HashSet<WeaponType> _weapons = new();

        public bool HasWeapon(WeaponType weapon) => _weapons.Contains(weapon);

        public void AddWeapon(WeaponType weapon)
        {
            _weapons.Add(weapon);
            Debug.Log($"[Armes] Arme obtenue : {weapon}. Armes possédées : {string.Join(", ", _weapons)}");
        }

        public void UpgradeWeapon(WeaponType weapon, WeaponStat stat, float amount)
        {
            Debug.Log($"[Armes] Amélioration de {weapon} : {stat} +{amount}");
        }
    }
}
