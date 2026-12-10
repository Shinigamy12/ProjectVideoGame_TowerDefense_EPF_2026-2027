using System;
using System.Collections.Generic;
using _Project.Scripts.Grid;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Carte des distances vers la tour (SCRUM-40) : un seul calcul pour tous les ennemis, recalculé quand un mur
    // est posé ou détruit. Chaque ennemi lit son chemin depuis sa position, où qu'il soit sur la grille.
    public class EnemyPathfinder : MonoBehaviour
    {
        private const float DiagonalCost = 1.41421356f;

        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
        };

        [Header("Références")]
        [Tooltip("Grille du plateau : cases franchissables et event OccupancyChanged")]
        [SerializeField] private GridComponent _grid;

        [Tooltip("Tour centrale : destination de tous les chemins")]
        [SerializeField] private Transform _tower;

        // Distance de chaque case à la tour, en cases. Infini : aucun chemin ne mène à la tour depuis cette case
        private float[,] _distances;
        private Vector2Int _towerCell;

        public event Action PathsUpdated;

        private void OnEnable()
        {
            if (_grid != null)
            {
                _grid.OccupancyChanged += OnOccupancyChanged;
            }
        }

        private void OnDisable()
        {
            if (_grid != null)
            {
                _grid.OccupancyChanged -= OnOccupancyChanged;
            }
        }

        // Dans Start et pas dans Awake : la grille remplit ses cases dans son propre Awake
        private void Start()
        {
            RecalculatePaths();
        }

        private void OnOccupancyChanged()
        {
            RecalculatePaths();
        }

        public bool HasPath(Vector3 position)
        {
            return IsReachable(_grid != null ? _grid.WorldToCell(position) : default);
        }

        // Centre de la prochaine case vers la tour. Sur la case de la tour, renvoie son centre
        public bool TryGetNextWaypoint(Vector3 position, out Vector3 waypoint)
        {
            waypoint = default;
            if (_grid == null) return false;

            Vector2Int cell = _grid.WorldToCell(position);
            if (!IsReachable(cell)) return false;

            Vector2Int next = cell == _towerCell ? cell : GetNextCell(cell);
            waypoint = _grid.CellToWorld(next);
            return true;
        }

        // Remplit path avec les centres des cases jusqu'à la tour, case de départ comprise. Vide si aucun chemin
        public bool TryGetPath(Vector3 position, List<Vector3> path)
        {
            path.Clear();
            if (_grid == null) return false;

            Vector2Int cell = _grid.WorldToCell(position);
            if (!IsReachable(cell)) return false;

            path.Add(_grid.CellToWorld(cell));
            int maxSteps = _grid.Width * _grid.Height;
            while (cell != _towerCell && path.Count <= maxSteps)
            {
                cell = GetNextCell(cell);
                path.Add(_grid.CellToWorld(cell));
            }
            return true;
        }

        private bool IsReachable(Vector2Int cell)
        {
            return _distances != null && _grid.IsInside(cell) && !float.IsPositiveInfinity(_distances[cell.x, cell.y]);
        }

        private Vector2Int GetNextCell(Vector2Int cell)
        {
            Vector2Int best = cell;
            float bestDistance = _distances[cell.x, cell.y];
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int neighbour = cell + direction;
                if (!CanMove(cell, direction)) continue;

                float distance = _distances[neighbour.x, neighbour.y] + GetCost(direction);
                if (distance < bestDistance - 0.001f || (best == cell && distance <= bestDistance + 0.001f))
                {
                    best = neighbour;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // Dijkstra lancé depuis la tour sur toute la grille, en 8 directions
        private void RecalculatePaths()
        {
            if (_grid == null || _tower == null)
            {
                Debug.LogError($"{name} : grille ou tour manquante", this);
                return;
            }

            int width = _grid.Width;
            int height = _grid.Height;
            _distances = new float[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    _distances[x, z] = float.PositiveInfinity;
                }
            }

            _towerCell = _grid.WorldToCell(_tower.position);
            if (!_grid.IsWalkable(_towerCell))
            {
                Debug.LogError($"{name} : la case de la tour {_towerCell} n'est pas franchissable, aucun chemin calculé", this);
                PathsUpdated?.Invoke();
                return;
            }

            var queue = new CellQueue();
            _distances[_towerCell.x, _towerCell.y] = 0f;
            queue.Push(_towerCell, 0f);

            while (queue.TryPop(out Vector2Int cell, out float distance))
            {
                // Entrée périmée : la case a été atteinte plus court entre-temps
                if (distance > _distances[cell.x, cell.y]) continue;

                foreach (Vector2Int direction in Directions)
                {
                    if (!CanMove(cell, direction)) continue;

                    Vector2Int neighbour = cell + direction;
                    float newDistance = distance + GetCost(direction);
                    if (newDistance < _distances[neighbour.x, neighbour.y])
                    {
                        _distances[neighbour.x, neighbour.y] = newDistance;
                        queue.Push(neighbour, newDistance);
                    }
                }
            }

            PathsUpdated?.Invoke();
        }

        // Une diagonale n'est permise que si les deux cases qu'elle longe sont franchissables :
        // un ennemi ne passe pas entre deux murs qui se touchent par un coin
        private bool CanMove(Vector2Int from, Vector2Int direction)
        {
            Vector2Int to = from + direction;
            if (!_grid.IsWalkable(to)) return false;
            if (direction.x == 0 || direction.y == 0) return true;

            return _grid.IsWalkable(new Vector2Int(from.x + direction.x, from.y))
                   && _grid.IsWalkable(new Vector2Int(from.x, from.y + direction.y));
        }

        private static float GetCost(Vector2Int direction)
        {
            return direction.x != 0 && direction.y != 0 ? DiagonalCost : 1f;
        }

        // File de priorité minimale (tas binaire) : Unity ne fournit pas PriorityQueue
        private class CellQueue
        {
            private readonly List<(Vector2Int Cell, float Distance)> _heap = new();

            public void Push(Vector2Int cell, float distance)
            {
                _heap.Add((cell, distance));
                int i = _heap.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (_heap[parent].Distance <= _heap[i].Distance) break;
                    (_heap[parent], _heap[i]) = (_heap[i], _heap[parent]);
                    i = parent;
                }
            }

            public bool TryPop(out Vector2Int cell, out float distance)
            {
                if (_heap.Count == 0)
                {
                    cell = default;
                    distance = 0f;
                    return false;
                }

                (cell, distance) = _heap[0];
                int last = _heap.Count - 1;
                _heap[0] = _heap[last];
                _heap.RemoveAt(last);

                int i = 0;
                while (true)
                {
                    int left = 2 * i + 1;
                    if (left >= _heap.Count) break;
                    int smallest = left + 1 < _heap.Count && _heap[left + 1].Distance < _heap[left].Distance ? left + 1 : left;
                    if (_heap[i].Distance <= _heap[smallest].Distance) break;
                    (_heap[i], _heap[smallest]) = (_heap[smallest], _heap[i]);
                    i = smallest;
                }
                return true;
            }
        }
    }
}
