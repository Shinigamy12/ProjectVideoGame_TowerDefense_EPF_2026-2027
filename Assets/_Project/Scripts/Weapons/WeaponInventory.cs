using System;
using System.Collections.Generic;
using System.Linq;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Inventaire d'armes de la sorcière (SCRUM-56) : 4 emplacements, la baguette sur le 0, les armes annexes sur 1 à 3.
    // Une arme obtenue n'est jamais retirée ni remplacée.
    public class WeaponInventory : MonoBehaviour, IWeaponInventory
    {
        public const int SlotCount = 4;
        private const int WandSlot = 0;

        [Header("Armes")]
        [Tooltip("Prefab de chaque arme du jeu (racine avec un composant Weapon). La baguette est créée au démarrage")]
        [SerializeField] private List<Weapon> _weaponPrefabs = new();
        [Tooltip("Objet sous lequel les armes sont créées. Vide : cet objet")]
        [SerializeField] private Transform _weaponParent;

        [Header("Test")]
        [Tooltip("Arme ajoutée par le menu « Test : ajouter l'arme choisie »")]
        [SerializeField] private WeaponType _testWeaponType;
        [Tooltip("Stat améliorée de +50 % par le menu « Test : améliorer la stat choisie » (+1 pour les projectiles)")]
        [SerializeField] private WeaponStat _testStat;
        [Tooltip("Variation appliquée par le menu « Test : appliquer la variation choisie » (le choix définitif est ignoré)")]
        [SerializeField] private WandVariation _testVariation;

        private readonly Weapon[] _slots = new Weapon[SlotCount];
        private int _activeSlot = WandSlot;

        public int ActiveSlot => _activeSlot;
        public Weapon ActiveWeapon => _slots[_activeSlot];
        public WandVariation WandVariation { get; private set; } = WandVariation.None;

        // L'emplacement et l'arme créée
        public event Action<int, Weapon> WeaponAdded;
        // Le nouvel emplacement actif et son arme
        public event Action<int, Weapon> ActiveWeaponChanged;

        private void Awake()
        {
            // Dans Awake et non Start : les cartes doivent voir la baguette dès le premier tirage (HasWeapon(MagicWand))
            AddWeapon(WeaponType.MagicWand);
        }

        public Weapon GetWeapon(int slot) => IsValidSlot(slot) ? _slots[slot] : null;

        public bool HasWeapon(WeaponType weapon) => FindWeapon(weapon) != null;

        public bool HasFreeSideSlot() => FindFreeSideSlot() >= 0;

        public void AddWeapon(WeaponType weapon)
        {
            if (HasWeapon(weapon))
            {
                Debug.LogWarning($"[Armes] {weapon} est déjà possédée", this);
                return;
            }

            int slot = weapon == WeaponType.MagicWand ? WandSlot : FindFreeSideSlot();
            if (slot < 0)
            {
                Debug.LogWarning($"[Armes] Plus d'emplacement libre pour {weapon}", this);
                return;
            }

            Weapon prefab = _weaponPrefabs.FirstOrDefault(candidate => candidate != null && candidate.Type == weapon);
            if (prefab == null)
            {
                Debug.LogError($"[Armes] Pas de prefab pour {weapon} dans la liste Weapon Prefabs", this);
                return;
            }

            Transform parent = _weaponParent != null ? _weaponParent : transform;
            Weapon instance = Instantiate(prefab, parent.position, parent.rotation, parent);
            _slots[slot] = instance;
            WeaponAdded?.Invoke(slot, instance);
        }

        public void UpgradeWeapon(WeaponType weapon, WeaponStat stat, float amount)
        {
            Weapon target = FindWeapon(weapon);
            if (target == null)
            {
                Debug.LogWarning($"[Armes] Amélioration de {weapon} ignorée : arme non possédée", this);
                return;
            }
            target.ApplyUpgrade(stat, amount);
        }

        // Renvoie false si l'emplacement est vide ou hors limites : l'arme active ne change pas
        public bool SelectSlot(int slot)
        {
            if (!IsValidSlot(slot) || _slots[slot] == null) return false;
            if (slot == _activeSlot) return true;

            _activeSlot = slot;
            ActiveWeaponChanged?.Invoke(_activeSlot, ActiveWeapon);
            return true;
        }

        // Passe à l'emplacement occupé suivant (direction 1) ou précédent (-1), en bouclant et en sautant les vides
        public void SelectNeighbour(int direction)
        {
            int step = direction >= 0 ? 1 : -1;
            for (int offset = 1; offset < SlotCount; offset++)
            {
                int slot = ((_activeSlot + step * offset) % SlotCount + SlotCount) % SlotCount;
                if (SelectSlot(slot)) return;
            }
        }

        public void SetWandVariation(WandVariation variation)
        {
            if (WandVariation != WandVariation.None)
            {
                Debug.LogWarning($"[Armes] La baguette a déjà la variation {WandVariation} : choix définitif", this);
                return;
            }
            ApplyWandVariation(variation);
        }

        private void ApplyWandVariation(WandVariation variation)
        {
            WandVariation = variation;
            if (FindWeapon(WeaponType.MagicWand) is MagicWand wand) wand.SetVariation(variation);
        }

        private Weapon FindWeapon(WeaponType weapon) =>
            _slots.FirstOrDefault(slotWeapon => slotWeapon != null && slotWeapon.Type == weapon);

        private int FindFreeSideSlot()
        {
            for (int slot = WandSlot + 1; slot < SlotCount; slot++)
            {
                if (_slots[slot] == null) return slot;
            }
            return -1;
        }

        private static bool IsValidSlot(int slot) => slot >= 0 && slot < SlotCount;

        private void OnValidate()
        {
            IEnumerable<WeaponType> duplicates = _weaponPrefabs
                .Where(prefab => prefab != null)
                .GroupBy(prefab => prefab.Type)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key);
            foreach (WeaponType duplicate in duplicates)
            {
                Debug.LogWarning($"[Armes] Plusieurs prefabs pour {duplicate} : seul le premier sera utilisé", this);
            }
        }

        [ContextMenu("Test : ajouter une arme annexe au hasard")]
        private void AddRandomWeaponForTest()
        {
            List<WeaponType> candidates = _weaponPrefabs
                .Where(prefab => prefab != null && !HasWeapon(prefab.Type))
                .Select(prefab => prefab.Type)
                .ToList();
            if (candidates.Count == 0)
            {
                Debug.Log("[Armes] Aucune arme à ajouter : toutes les armes de la liste sont possédées");
                return;
            }
            AddWeapon(candidates[UnityEngine.Random.Range(0, candidates.Count)]);
            LogInventoryForTest();
        }

        [ContextMenu("Test : ajouter l'arme choisie")]
        private void AddChosenWeaponForTest()
        {
            AddWeapon(_testWeaponType);
            LogInventoryForTest();
        }

        [ContextMenu("Test : améliorer la stat choisie de l'arme active")]
        private void UpgradeChosenStatForTest()
        {
            if (ActiveWeapon == null) return;
            float amount = _testStat == WeaponStat.ProjectileCount ? 1f : 0.5f;
            UpgradeWeapon(ActiveWeapon.Type, _testStat, amount);
            Debug.Log($"[Armes] {ActiveWeapon.Type} : bonus {_testStat} = {ActiveWeapon.GetBonus(_testStat)}");
        }

        [ContextMenu("Test : améliorer l'arme active (+10 % dégâts et cadence)")]
        private void UpgradeActiveWeaponForTest()
        {
            if (ActiveWeapon == null) return;
            UpgradeWeapon(ActiveWeapon.Type, WeaponStat.Damage, 0.1f);
            UpgradeWeapon(ActiveWeapon.Type, WeaponStat.AttackSpeed, 0.1f);
            Debug.Log($"[Armes] {ActiveWeapon.Type} : dégâts +{ActiveWeapon.GetBonus(WeaponStat.Damage):P0}, " +
                      $"cadence +{ActiveWeapon.GetBonus(WeaponStat.AttackSpeed):P0}");
        }

        [ContextMenu("Test : appliquer la variation choisie")]
        private void ApplyChosenVariationForTest()
        {
            ApplyWandVariation(_testVariation);
            Debug.Log($"[Armes] Variation de la baguette : {WandVariation}");
        }

        [ContextMenu("Test : arme suivante")]
        private void SelectNextForTest()
        {
            SelectNeighbour(1);
            LogInventoryForTest();
        }

        [ContextMenu("Test : afficher l'inventaire")]
        private void LogInventoryForTest()
        {
            string content = string.Join(", ", _slots.Select((weapon, slot) =>
                $"{slot + 1} = {(weapon != null ? weapon.Type.ToString() : "vide")}"));
            Debug.Log($"[Armes] {content}. Active : {_activeSlot + 1}. Emplacement annexe libre : {HasFreeSideSlot()}");
        }
    }
}
