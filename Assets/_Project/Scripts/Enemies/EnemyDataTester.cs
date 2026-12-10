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
    }
}
