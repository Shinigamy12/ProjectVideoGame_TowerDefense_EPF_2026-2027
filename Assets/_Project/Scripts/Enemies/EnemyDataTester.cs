using System.Collections.Generic;
using _Project.Scripts.Core.Combat;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Test des types d'ennemis (SCRUM-137) : clic droit sur le composant dans l'inspector.
    public class EnemyDataTester : MonoBehaviour
    {
        [Header("Données")]
        [Tooltip("Types d'ennemis à tester (ScriptableObjects/Enemies)")]
        [SerializeField] private EnemyData[] _enemyTypes;

        [Tooltip("Position dans la liste du type appliqué à la cible")]
        [SerializeField, Min(0)] private int _selectedIndex;

        [Header("Cible")]
        [Tooltip("Composant PV de l'ennemi de test")]
        [SerializeField] private HealthComponent _health;

        [Tooltip("Composant Attaque de l'ennemi de test (facultatif)")]
        [SerializeField] private AttackComponent _attack;

        [ContextMenu("Afficher les types d'ennemis")]
        private void LogEnemyTypes()
        {
            if (_enemyTypes == null || _enemyTypes.Length == 0)
            {
                Debug.LogWarning($"{name} : aucun type d'ennemi dans la liste", this);
                return;
            }

            foreach (EnemyData data in _enemyTypes)
            {
                if (data == null)
                {
                    Debug.LogWarning($"{name} : case vide dans la liste des types", this);
                    continue;
                }

                string attack = data.CanAttack ? $"{data.Damage} dégâts toutes les {data.Cooldown} s" : "n'attaque pas";
                Debug.Log($"{data.DisplayName} ({data.name}) : {data.MaxHealth} PV, {data.MoveSpeed} cases/s, {attack}", data);
            }
        }

        // En mode Play seulement : SetMaxHealth en mode édition modifierait l'objet de la scène sans Undo
        [ContextMenu("Appliquer le type choisi à la cible")]
        private void ApplySelectedType()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"{name} : à lancer en mode Play", this);
                return;
            }

            if (_enemyTypes == null || _selectedIndex >= _enemyTypes.Length || _enemyTypes[_selectedIndex] == null || _health == null)
            {
                Debug.LogWarning($"{name} : type choisi ou composant PV manquant", this);
                return;
            }

            EnemyData data = _enemyTypes[_selectedIndex];
            _health.SetMaxHealth(data.MaxHealth);
            if (_attack != null)
            {
                _attack.SetDamage(data.Damage);
                _attack.SetCooldown(data.Cooldown);
            }

            string attack = _attack != null ? $", attaque {_attack.Damage} dégâts / {_attack.Cooldown} s" : "";
            Debug.Log($"{_health.name} devient {data.DisplayName} : {_health.CurrentHealth}/{_health.MaxHealth} PV{attack}", this);
        }

#if UNITY_EDITOR
        private const string EnemiesFolder = "Assets/_Project/ScriptableObjects/Enemies";

        // Valeurs de départ d'Architecture §12 (SCRUM-114). Elles ne servent qu'à créer les assets manquants :
        // un asset existant n'est jamais écrasé, l'équilibrage (SCRUM-80) se fait directement dans les assets.
        // Cooldown sans effet pour les ennemis qui n'attaquent pas (dégâts à 0).
        private static readonly (string FileName, string DisplayName, float MoveSpeed, float MaxHealth, float Cooldown, float Damage)[] StartingTypes =
        {
            ("Goblin", "Gobelin", 3f, 25f, 1f, 5f),
            ("Snake", "Serpent", 4f, 25f, 1f, 5f),
            ("Blob", "Blob", 1.5f, 120f, 2f, 10f),
            ("Skeleton", "Squelette", 1.5f, 180f, 2f, 25f),
            ("Spider", "Araignée", 4f, 60f, 1f, 15f),
            ("Sapper", "Sapeur", 4f, 10f, 1f, 0f),
            ("GiantSpider", "Araignée géante", 4f, 300f, 1f, 15f),
            ("Troll", "Troll", 1.5f, 600f, 2f, 50f),
            ("Necromancer", "Nécromancienne", 2.5f, 3000f, 1f, 0f),
            ("WitchEx", "Ex de la sorcière", 1.5f, 6000f, 4f, 150f),
        };

        // Crée dans ScriptableObjects/Enemies les types de §12 qui n'existent pas encore, puis remplit la liste du testeur
        [ContextMenu("Créer les types manquants (Architecture §12)")]
        private void CreateMissingTypes()
        {
            if (!UnityEditor.AssetDatabase.IsValidFolder(EnemiesFolder))
            {
                UnityEditor.AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Enemies");
            }

            UnityEditor.Undo.RecordObject(this, "Créer les types d'ennemis");
            var types = new List<EnemyData>();
            int createdCount = 0;

            foreach (var type in StartingTypes)
            {
                string path = $"{EnemiesFolder}/Enemy_{type.FileName}.asset";
                var data = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<EnemyData>();
                    UnityEditor.AssetDatabase.CreateAsset(data, path);

                    var serialized = new UnityEditor.SerializedObject(data);
                    serialized.FindProperty("_displayName").stringValue = type.DisplayName;
                    serialized.FindProperty("_moveSpeed").floatValue = type.MoveSpeed;
                    serialized.FindProperty("_maxHealth").floatValue = type.MaxHealth;
                    serialized.FindProperty("_cooldown").floatValue = type.Cooldown;
                    serialized.FindProperty("_damage").floatValue = type.Damage;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    createdCount++;
                }

                types.Add(data);
            }

            UnityEditor.AssetDatabase.SaveAssets();
            _enemyTypes = types.ToArray();
            Debug.Log($"Types d'ennemis : {createdCount} créés, {types.Count - createdCount} déjà présents (non modifiés)", this);
        }
#endif
    }
}
