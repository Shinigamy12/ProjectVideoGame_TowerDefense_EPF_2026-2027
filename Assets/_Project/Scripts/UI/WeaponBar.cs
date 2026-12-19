using System.Text;
using _Project.Scripts.Core.Weapons;
using _Project.Scripts.Weapons;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace _Project.Scripts.UI
{
    public class WeaponBar : MonoBehaviour
    {
        private const string TableName = "UI";
        private const string KeyPrefix = "weapon.";

        [Header("Références")]
        [Tooltip("Inventaire d'armes de la sorcière (objet de la scène) : à glisser dans chaque scène, comme Tower Health")]
        [SerializeField] private WeaponInventory _inventory;

        [Tooltip("Les 4 cases, dans l'ordre des emplacements (la première = la baguette, touche 1)")]
        [SerializeField] private WeaponSlotView[] _slots = new WeaponSlotView[WeaponInventory.SlotCount];

        private void OnEnable()
        {
            if (_inventory == null)
            {
                Debug.LogError($"{name} : WeaponBar n'a pas l'inventaire d'armes de la scène", this);
                return;
            }

            _inventory.WeaponAdded += OnWeaponChanged;
            _inventory.ActiveWeaponChanged += OnWeaponChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (_inventory == null)
            {
                return;
            }

            _inventory.WeaponAdded -= OnWeaponChanged;
            _inventory.ActiveWeaponChanged -= OnWeaponChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void Start()
        {
            if (_inventory != null)
            {
                Refresh();
            }
        }

        // Le cooldown change à chaque image : lu ici plutôt que par un event (SCRUM-80)
        private void Update()
        {
            if (_inventory == null) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;

                Weapon weapon = _inventory.GetWeapon(i);
                _slots[i].ShowCooldown(weapon != null ? weapon.CooldownRemaining : 0f, weapon != null ? weapon.Cooldown : 0f);
            }
        }

        private void OnWeaponChanged(int slot, Weapon weapon)
        {
            Refresh();
        }

        private void OnLocaleChanged(Locale locale)
        {
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null)
                {
                    continue;
                }

                Weapon weapon = _inventory.GetWeapon(i);
                string weaponName = weapon != null ? GetWeaponName(weapon.Type) : string.Empty;
                _slots[i].Show(weaponName, weapon != null && i == _inventory.ActiveSlot, weapon != null ? weapon.Icon : null);
            }
        }

        private static string GetWeaponName(WeaponType type)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(TableName, KeyPrefix + ToKey(type));
        }

        private static string ToKey(WeaponType type)
        {
            var key = new StringBuilder();
            foreach (char letter in type.ToString())
            {
                if (char.IsUpper(letter) && key.Length > 0)
                {
                    key.Append('_');
                }
                key.Append(char.ToLowerInvariant(letter));
            }
            return key.ToString();
        }
    }
}