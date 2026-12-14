using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Test des ennemis (déplacement SCRUM-41, vitesses SCRUM-43, attaque de la tour SCRUM-42) : en mode Play, clic droit sur le composant.
    // Les ennemis apparaissent sur un point d'apparition au hasard (bordure cachée du plateau) et marchent vers la tour.
    public class EnemySpawnTester : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Prefab utilisé pour les types qui n'indiquent pas le leur (champ Prefab de l'EnemyData)")]
        [SerializeField] private Enemy _enemyPrefab;

        [Tooltip("Calcul du chemin, donné à chaque ennemi créé")]
        [SerializeField] private EnemyPathfinder _pathfinder;

        [Tooltip("Points d'apparition, dans la bordure cachée du plateau (pas en bas, côté caméra). Vide : position de cet objet")]
        [SerializeField] private Transform[] _spawnPoints;

        [Header("Types")]
        [Tooltip("Types d'ennemis à faire apparaître (ScriptableObjects/Enemies)")]
        [SerializeField] private EnemyData[] _enemyTypes;

        [Tooltip("Position dans la liste du type utilisé par « Faire apparaître le type choisi »")]
        [SerializeField, Min(0)] private int _selectedIndex;

        [Tooltip("Nombre d'ennemis d'un groupe, tous sur le même point d'apparition (test de l'écart entre ennemis, SCRUM-196 ; " +
                 "test de charge jusqu'à 1000, SCRUM-205)")]
        [SerializeField, Range(2, 1000)] private int _groupSize = 40;

        [Header("Galerie des sprites (SCRUM-92)")]
        [Tooltip("Position du centre de la rangée : devant la tour, côté caméra")]
        [SerializeField] private Vector3 _galleryCenter = new(0f, 0f, -9f);

        [Tooltip("Écart entre deux ennemis de la rangée, en cases")]
        [SerializeField, Range(1f, 10f)] private float _gallerySpacing = 4f;

        private readonly List<Enemy> _spawned = new();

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

        // Un ennemi de chaque type aligné devant la tour, immobile et sans invocation : pour comparer les sprites (SCRUM-92)
        [ContextMenu("Galerie : aligner un ennemi de chaque type (immobiles)")]
        private void SpawnGallery()
        {
            if (_enemyTypes == null || _enemyTypes.Length == 0) return;

            float startX = _galleryCenter.x - (_enemyTypes.Length - 1) * _gallerySpacing / 2f;
            for (int i = 0; i < _enemyTypes.Length; i++)
            {
                Vector3 position = new(startX + i * _gallerySpacing, _galleryCenter.y, _galleryCenter.z);
                Enemy enemy = Spawn(_enemyTypes[i], position);
                if (enemy == null) continue;

                if (enemy.Movement != null)
                {
                    enemy.Movement.SetHeld(true);
                }

                // Sinon les boss invoquent toutes les 10 s et relâchent leur arrêt après l'invocation
                if (enemy.TryGetComponent(out EnemySummoner summoner))
                {
                    summoner.enabled = false;
                }
            }
        }

        // Inflige des dégâts mortels : l'ennemi meurt et disparaît par son Died (SCRUM-128)
        [ContextMenu("Tuer les ennemis de test")]
        private void KillSpawned()
        {
            foreach (Enemy enemy in _spawned)
            {
                if (enemy != null && enemy.Health != null)
                {
                    enemy.Health.TakeDamage(enemy.Health.CurrentHealth);
                }
            }
            _spawned.RemoveAll(enemy => enemy == null);
        }

        [ContextMenu("Faire apparaître un groupe (type choisi)")]
        private void SpawnGroupOfSelected()
        {
            if (_enemyTypes == null || _selectedIndex >= _enemyTypes.Length) return;

            Vector3 position = GetRandomSpawnPosition();
            for (int i = 0; i < _groupSize; i++)
            {
                Spawn(_enemyTypes[_selectedIndex], position, false);
            }
            LogGroup(position);
        }

        [ContextMenu("Faire apparaître un groupe (types au hasard)")]
        private void SpawnGroupOfRandomTypes()
        {
            if (_enemyTypes == null || _enemyTypes.Length == 0) return;

            Vector3 position = GetRandomSpawnPosition();
            for (int i = 0; i < _groupSize; i++)
            {
                Spawn(_enemyTypes[Random.Range(0, _enemyTypes.Length)], position, false);
            }
            LogGroup(position);
        }

        [ContextMenu("Supprimer les ennemis de test")]
        private void DestroySpawned()
        {
            foreach (Enemy enemy in _spawned)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }
            _spawned.Clear();
        }

        // Une seule ligne par groupe : 400 Debug.Log d'un coup fausseraient la mesure au profiler (SCRUM-205)
        private void LogGroup(Vector3 position)
        {
            Debug.Log($"{name} : groupe de {_groupSize} ennemis en {position} ({_spawned.Count} ennemis de test en jeu)", this);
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

        private Enemy Spawn(EnemyData data, Vector3 position, bool isLogged = true)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"{name} : à lancer en mode Play", this);
                return null;
            }

            Enemy prefab = data != null && data.Prefab != null ? data.Prefab : _enemyPrefab;
            if (prefab == null || _pathfinder == null || data == null)
            {
                Debug.LogWarning($"{name} : prefab, pathfinder ou type d'ennemi manquant", this);
                return null;
            }

            Enemy enemy = Instantiate(prefab, position, Quaternion.identity);
            enemy.name = $"{prefab.name} ({data.DisplayName})";
            enemy.SetData(data);
            enemy.Initialize(_pathfinder);
            _spawned.Add(enemy);

            if (isLogged)
            {
                string state = enemy.Movement != null && enemy.Movement.IsBlocked ? "aucun chemin vers la tour" : $"{data.MoveSpeed} cases/s";
                Debug.Log($"{enemy.name} apparaît en {position} : {state}", enemy);
            }
            return enemy;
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
