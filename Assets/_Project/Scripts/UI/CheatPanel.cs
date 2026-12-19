using System;
using System.Collections.Generic;
using System.Linq;
using _Project.Scripts.Cards;
using _Project.Scripts.Cards.Defenses;
using _Project.Scripts.Cards.Weapons;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Weapons;
using UnityEngine;

namespace _Project.Scripts.UI
{
    // Panneau de test de Test_Game (SCRUM-80) : manche, armes, améliorations et défenses en un clic.
    // Dessiné en IMGUI : pas de prefab ni de Canvas, ce n'est qu'un outil de test.
    public class CheatPanel : MonoBehaviour
    {
        [Tooltip("Composant qui implémente IWeaponInventory : le WeaponInventory de la sorcière")]
        [SerializeField] private MonoBehaviour _weaponInventory;

        [SerializeField] private DefenseInventory _defenseInventory;

        [Tooltip("Cartes de défense proposées dans l'onglet Défenses")]
        [SerializeField] private List<BuildingCardData> _defenseCards = new();

        [Tooltip("Carte modèle d'amélioration : donne les noms des armes et leurs stats améliorables")]
        [SerializeField] private WeaponUpgradeCardData _upgradeCard;

        private static readonly string[] Tabs = { "Manche", "Armes", "Amélio", "Défenses" };
        private const float ReferenceHeight = 720f;

        private bool _isOpen;
        private int _tab;
        private int _targetRound = 1;
        private int _upgradeWeaponIndex;
        private int _upgradeStatIndex;
        private Vector2 _scroll;

        private IWeaponInventory WeaponInventory => _weaponInventory as IWeaponInventory;

        private void OnGUI()
        {
            // Même taille relative quelle que soit la résolution
            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (GUI.Button(new Rect(10, 90, 80, 26), _isOpen ? "Cheats ×" : "Cheats"))
            {
                _isOpen = !_isOpen;
            }
            if (!_isOpen) return;

            GUILayout.BeginArea(new Rect(10, 120, 330, 420), GUI.skin.box);
            _tab = GUILayout.Toolbar(_tab, Tabs);
            _scroll = GUILayout.BeginScrollView(_scroll);
            switch (_tab)
            {
                case 0: DrawRoundTab(); break;
                case 1: DrawWeaponsTab(); break;
                case 2: DrawUpgradesTab(); break;
                case 3: DrawDefensesTab(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRoundTab()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                GUILayout.Label("Pas de GameManager dans la scène");
                return;
            }

            GUILayout.Label($"Manche : {gameManager.CurrentRound} / {gameManager.MaxRounds}");
            GUILayout.Label($"Phase : {gameManager.CurrentPhase}");

            bool isBlocked = gameManager.IsPaused || gameManager.IsGameplayFrozen || gameManager.IsGameOver;
            GUI.enabled = !isBlocked && gameManager.CurrentPhase != GamePhase.WaveDefense;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Aller à la manche : {_targetRound}", GUILayout.Width(150));
            _targetRound = Mathf.RoundToInt(GUILayout.HorizontalSlider(_targetRound, 1, gameManager.MaxRounds));
            GUILayout.EndHorizontal();
            if (GUILayout.Button($"Aller à la manche {_targetRound}"))
            {
                gameManager.JumpToRound(_targetRound);
            }

            GUI.enabled = !isBlocked;
            if (GUILayout.Button("Phase suivante (F11)"))
            {
                switch (gameManager.CurrentPhase)
                {
                    case GamePhase.DrawCard: gameManager.EndDrawing(); break;
                    case GamePhase.PlacementDefense: gameManager.StartWave(); break;
                    case GamePhase.WaveDefense: gameManager.EndWave(); break;
                }
            }
            GUI.enabled = true;

            if (gameManager.CurrentPhase == GamePhase.WaveDefense)
            {
                GUILayout.Label("Saut de manche : finir la vague d'abord");
            }
        }

        private void DrawWeaponsTab()
        {
            IWeaponInventory inventory = WeaponInventory;
            if (inventory == null)
            {
                GUILayout.Label("Champ Weapon Inventory vide");
                return;
            }

            foreach (WeaponType weapon in Enum.GetValues(typeof(WeaponType)))
            {
                if (weapon == WeaponType.MagicWand) continue;

                bool isOwned = inventory.HasWeapon(weapon);
                GUI.enabled = !isOwned && inventory.HasFreeSideSlot();
                if (GUILayout.Button(GetWeaponName(weapon) + (isOwned ? "  ✓" : "")))
                {
                    inventory.AddWeapon(weapon);
                }
            }
            GUI.enabled = true;

            if (!inventory.HasFreeSideSlot())
            {
                GUILayout.Label("Les 3 emplacements d'arme annexe sont pris");
            }
        }

        private void DrawUpgradesTab()
        {
            IWeaponInventory inventory = WeaponInventory;
            if (inventory == null || _upgradeCard == null)
            {
                GUILayout.Label("Champs Weapon Inventory ou Upgrade Card vides");
                return;
            }

            List<WeaponUpgradeStats> owned = _upgradeCard.Weapons
                .Where(entry => inventory.HasWeapon(entry.Weapon) && entry.Stats.Count > 0)
                .ToList();
            if (owned.Count > 0)
            {
                _upgradeWeaponIndex = DrawSelector("Arme", _upgradeWeaponIndex, owned.Select(entry => GetWeaponName(entry.Weapon)).ToArray());
                WeaponUpgradeStats selected = owned[_upgradeWeaponIndex];
                _upgradeStatIndex = DrawSelector("Stat", _upgradeStatIndex, selected.Stats.Select(GetStatName).ToArray());
                WeaponStat stat = selected.Stats[_upgradeStatIndex];

                GUILayout.BeginHorizontal();
                if (stat == WeaponStat.ProjectileCount)
                {
                    if (GUILayout.Button("+1 projectile")) inventory.UpgradeWeapon(selected.Weapon, stat, 1f);
                }
                else
                {
                    if (GUILayout.Button("+10 %")) inventory.UpgradeWeapon(selected.Weapon, stat, 0.1f);
                    if (GUILayout.Button("+50 %")) inventory.UpgradeWeapon(selected.Weapon, stat, 0.5f);
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("Aucune arme améliorable possédée");
            }

            GUILayout.Space(10);
            GUILayout.Label("Variation de la baguette (définitive) :");
            GUILayout.BeginHorizontal();
            foreach (WandVariation variation in Enum.GetValues(typeof(WandVariation)))
            {
                if (variation == WandVariation.None) continue;
                if (GUILayout.Button(GetVariationName(variation)))
                {
                    inventory.SetWandVariation(variation);
                }
            }
            GUILayout.EndHorizontal();
        }

        private void DrawDefensesTab()
        {
            if (_defenseInventory == null)
            {
                GUILayout.Label("Champ Defense Inventory vide");
                return;
            }

            // Même effet que la vraie carte : 10 murs ou 2 pièges par carte
            var context = new CardContext(WeaponInventory, _defenseInventory);
            foreach (BuildingCardData card in _defenseCards)
            {
                if (card == null) continue;
                if (GUILayout.Button($"+ {card.DisplayName}  ({_defenseInventory.GetCount(card)})"))
                {
                    card.Apply(context);
                }
            }
        }

        // Boutons ◄ ► qui font défiler les options ; renvoie l'index borné
        private static int DrawSelector(string label, int index, string[] options)
        {
            index = Mathf.Clamp(index, 0, options.Length - 1);
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(40));
            if (GUILayout.Button("◄", GUILayout.Width(28))) index = (index - 1 + options.Length) % options.Length;
            GUILayout.Label(options[index], GUILayout.ExpandWidth(true));
            if (GUILayout.Button("►", GUILayout.Width(28))) index = (index + 1) % options.Length;
            GUILayout.EndHorizontal();
            return index;
        }

        private string GetWeaponName(WeaponType weapon)
        {
            WeaponUpgradeStats entry = _upgradeCard != null ? _upgradeCard.Weapons.FirstOrDefault(e => e.Weapon == weapon) : null;
            return entry != null && !string.IsNullOrEmpty(entry.DisplayName) ? entry.DisplayName : weapon.ToString();
        }

        private static string GetStatName(WeaponStat stat) => stat switch
        {
            WeaponStat.Damage => "Dégâts",
            WeaponStat.AttackSpeed => "Cadence",
            WeaponStat.Range => "Portée",
            WeaponStat.Width => "Largeur",
            WeaponStat.ExplosionRadius => "Rayon",
            WeaponStat.ProjectileCount => "Projectiles",
            WeaponStat.ProjectileSpeed => "Vitesse du tir",
            _ => stat.ToString(),
        };

        private static string GetVariationName(WandVariation variation) => variation switch
        {
            WandVariation.Lightning => "Foudre",
            WandVariation.Light => "Lumière",
            WandVariation.Shadow => "Ombre",
            WandVariation.Water => "Eau",
            _ => variation.ToString(),
        };

        private void OnValidate()
        {
            if (_weaponInventory != null && _weaponInventory is not IWeaponInventory)
            {
                Debug.LogWarning($"{name} : {_weaponInventory.GetType().Name} n'implémente pas IWeaponInventory", this);
                _weaponInventory = null;
            }
        }
    }
}
