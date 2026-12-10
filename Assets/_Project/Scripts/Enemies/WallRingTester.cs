using System.Collections.Generic;
using _Project.Scripts.Core.Placement;
using _Project.Scripts.Grid;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Test du chemin bloqué (SCRUM-169) : en mode Play, clic droit sur le composant pour encercler la tour de murs,
    // puis faire apparaître des ennemis (EnemySpawner) : ils cassent le mur le plus proche et passent par l'ouverture.
    public class WallRingTester : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Grille du plateau : les murs y sont enregistrés comme avec le mode construction")]
        [SerializeField] private GridComponent _grid;

        [Tooltip("Tour centrale : l'anneau est posé autour de son Collider")]
        [SerializeField] private Transform _tower;

        [Tooltip("Prefab du mur (Prefabs/Defenses/Defense_Wall)")]
        [SerializeField] private GameObject _wallPrefab;

        [Header("Réglages")]
        [Tooltip("Nombre de cases libres entre la base de la tour et l'anneau de murs")]
        [SerializeField, Range(0, 10)] private int _gap = 1;

        private readonly List<GameObject> _walls = new();

        [ContextMenu("Encercler la tour de murs")]
        private void BuildRing()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"{name} : à lancer en mode Play", this);
                return;
            }

            if (_grid == null || _tower == null || _wallPrefab == null || !_tower.TryGetComponent(out Collider towerCollider))
            {
                Debug.LogWarning($"{name} : grille, tour (avec Collider) ou prefab du mur manquant", this);
                return;
            }

            Bounds bounds = towerCollider.bounds;
            Vector2Int min = _grid.WorldToCell(new Vector3(bounds.min.x + 0.5f, 0f, bounds.min.z + 0.5f));
            Vector2Int max = _grid.WorldToCell(new Vector3(bounds.max.x - 0.5f, 0f, bounds.max.z - 0.5f));
            int x0 = min.x - _gap - 1, x1 = max.x + _gap + 1;
            int z0 = min.y - _gap - 1, z1 = max.y + _gap + 1;

            int placed = 0;
            for (int x = x0; x <= x1; x++)
            {
                for (int z = z0; z <= z1; z++)
                {
                    bool isOnRing = x == x0 || x == x1 || z == z0 || z == z1;
                    if (isOnRing && TryPlaceWall(new Vector2Int(x, z)))
                    {
                        placed++;
                    }
                }
            }
            Debug.Log($"{name} : {placed} murs posés autour de la tour", this);
        }

        [ContextMenu("Retirer les murs de test")]
        private void RemoveWalls()
        {
            foreach (GameObject wall in _walls)
            {
                if (wall == null) continue;

                _grid.Free(wall.GetComponent<IGridOccupant>());
                Destroy(wall);
            }
            _walls.Clear();
        }

        private bool TryPlaceWall(Vector2Int cell)
        {
            if (!_grid.CanPlace(cell, Vector2Int.one)) return false;

            GameObject wall = Instantiate(_wallPrefab, _grid.GetFootprintCenter(cell, Vector2Int.one), Quaternion.identity);
            if (!_grid.TryOccupy(cell, wall.GetComponent<IGridOccupant>()))
            {
                Destroy(wall);
                return false;
            }

            _walls.Add(wall);
            return true;
        }
    }
}
