using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Composition d'une vague : quels ennemis, combien, à quel rythme (SCRUM-140).
    // Ne fait rien apparaître : c'est le gestionnaire de vagues (SCRUM-79) qui lit ces données.
    [CreateAssetMenu(fileName = "Wave_", menuName = "Enemies/Wave Data")]
    public class WaveData : ScriptableObject
    {
        [Tooltip("Groupes d'ennemis de la vague. Ils démarrent chacun à leur Start Delay et peuvent se chevaucher")]
        [SerializeField] private List<WaveGroup> _groups = new();

        public IReadOnlyList<WaveGroup> Groups => _groups;

        // Ennemis prévus par la vague, sans compter ceux qui sont invoqués pendant la vague
        public int TotalEnemyCount => _groups.Sum(group => group.Count);

        private void OnValidate()
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                if (_groups[i] != null && _groups[i].Enemy == null)
                {
                    Debug.LogWarning($"{name} : le groupe {i} n'a pas de type d'ennemi", this);
                }
            }
        }

        [ContextMenu("Afficher la composition")]
        private void LogComposition()
        {
            string lines = string.Join("\n", _groups.Select((group, i) =>
                $"  Groupe {i} : {group.Count} × {(group.Enemy != null ? group.Enemy.name : "(aucun type)")}, " +
                $"à partir de {group.StartDelay} s, " +
                (group.SpawnInterval > 0f ? $"un toutes les {group.SpawnInterval} s, dernier à {group.LastSpawnTime} s" : "tous ensemble")));
            float lastSpawn = _groups.Count > 0 ? _groups.Max(group => group.LastSpawnTime) : 0f;
            Debug.Log($"[Vague] {name} : {TotalEnemyCount} ennemis, dernière apparition à {lastSpawn} s\n{lines}", this);
        }
    }
}
