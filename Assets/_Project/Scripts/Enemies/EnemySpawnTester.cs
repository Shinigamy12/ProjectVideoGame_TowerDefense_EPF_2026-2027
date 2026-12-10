using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Test du déplacement (SCRUM-41) et des vitesses par type (SCRUM-43) : en mode Play, clic droit sur le composant.
    // Les ennemis apparaissent sur un point d'apparition au hasard (bordure cachée du plateau) et marchent vers la tour.
    public class EnemySpawnTester : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Prefab d'ennemi, avec EnemyMovement sur sa racine (Prefabs/Enemies)")]
        [SerializeField] private EnemyMovement _enemyPrefab;

        [Tooltip("Calcul du chemin, donné à chaque ennemi créé")]
        [SerializeField] private EnemyPathfinder _pathfinder;

        [Tooltip("Points d'apparition, dans la bordure cachée du plateau (pas en bas, côté caméra). Vide : position de cet objet")]
        [SerializeField] private Transform[] _spawnPoints;

        [Header("Types")]
        [Tooltip("Types d'ennemis à faire apparaître (ScriptableObjects/Enemies)")]
        [SerializeField] private EnemyData[] _enemyTypes;

        [Tooltip("Position dans la liste du type utilisé par « Faire apparaître le type choisi »")]
        [SerializeField, Min(0)] private int _selectedIndex;

        private readonly List<EnemyMovement> _spawned = new();

        [ContextMenu("Faire apparaître le type choisi")]
        private void SpawnSelected()
        {
            if (_enemyTypes == null || _selectedIndex >= _enemyTypes.Length)
            {
                Debug.LogWarning($"{name} : type choisi manquant", this);
                return;
            }

            Spawn(_enemyTypes[_selectedIndex], GetRandomSpawnPosition());
        }

        // Tous les types sur le même point : on voit les différences de vitesse sur le même chemin
        [ContextMenu("Faire apparaître un ennemi de chaque type")]
        private void SpawnAllTypes()
        {
            if (_enemyTypes == null) return;

            Vector3 position = GetRandomSpawnPosition();
            foreach (EnemyData data in _enemyTypes)
            {
                Spawn(data, position);
            }
        }

        [ContextMenu("Supprimer les ennemis de test")]
        private void DestroySpawned()
        {
            foreach (EnemyMovement enemy in _spawned)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }
            _spawned.Clear();
        }

        private Vector3 GetRandomSpawnPosition()
        {
            if (_spawnPoints == null || _spawnPoints.Length == 0)
            {
                return transform.position;
            }

            Transform point = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
            return point != null ? point.position : transform.position;
        }

        private void Spawn(EnemyData data, Vector3 position)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"{name} : à lancer en mode Play", this);
                return;
            }

            if (_enemyPrefab == null || _pathfinder == null || data == null)
            {
                Debug.LogWarning($"{name} : prefab, pathfinder ou type d'ennemi manquant", this);
                return;
            }

            EnemyMovement enemy = Instantiate(_enemyPrefab, position, Quaternion.identity);
            enemy.name = $"{_enemyPrefab.name} ({data.DisplayName})";
            enemy.SetData(data);
            enemy.Initialize(_pathfinder);
            _spawned.Add(enemy);

            string state = enemy.IsBlocked ? "aucun chemin vers la tour" : $"{data.MoveSpeed} cases/s";
            Debug.Log($"{enemy.name} apparaît en {position} : {state}", enemy);
        }

        private void OnDrawGizmos()
        {
            if (_spawnPoints == null) return;

            Gizmos.color = Color.magenta;
            foreach (Transform point in _spawnPoints)
            {
                if (point != null)
                {
                    Gizmos.DrawWireSphere(point.position, 0.5f);
                }
            }
        }
    }
}
