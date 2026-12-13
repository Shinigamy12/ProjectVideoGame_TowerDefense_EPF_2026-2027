using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Placement;
using _Project.Scripts.Grid;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Carte des distances vers la tour (SCRUM-40) : un seul calcul pour tous les ennemis, recalculé quand un mur
    // est posé ou détruit. Chaque ennemi lit son chemin depuis sa position, où qu'il soit sur la grille.
    // Destination : les cases qui bordent la base de la tour, pour que les ennemis s'arrêtent à son pied (SCRUM-42).
    // Seconde carte vers les murs : quand aucun chemin ne mène à la tour, les ennemis rejoignent le mur le plus proche (SCRUM-169).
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

        [Tooltip("Tour centrale : destination de tous les chemins. Sa base est lue dans son Collider")]
        [SerializeField] private Transform _tower;

        // Distance de chaque case à la tour, en cases. Infini : aucun chemin ne mène à la tour depuis cette case
        private float[,] _distances;
        private bool[,] _isGoal;
        private bool[,] _isTowerBase;
        private float[,] _wallDistances;
        private bool[,] _isWallGoal;

        public Transform Tower => _tower;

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
            return _grid != null && IsReachable(_distances, _grid.WorldToCell(position));
        }

        // Centre de la prochaine case vers la tour. Sur une case d'arrivée (au pied de la tour), renvoie son centre
        public bool TryGetNextWaypoint(Vector3 position, out Vector3 waypoint)
        {
            return TryGetNextWaypoint(_distances, _isGoal, position, out waypoint);
        }

        // Vrai si un mur peut être atteint à pied depuis cette position (SCRUM-169)
        public bool HasPathToWall(Vector3 position)
        {
            return _grid != null && IsReachable(_wallDistances, _grid.WorldToCell(position));
        }

        // Centre de la prochaine case vers le mur le plus proche. Sur une case collée à un mur, renvoie son centre
        public bool TryGetNextWaypointToWall(Vector3 position, out Vector3 waypoint)
        {
            return TryGetNextWaypoint(_wallDistances, _isWallGoal, position, out waypoint);
        }

        // Vrai sur une case d'arrivée, au pied de la tour
        public bool IsOnTowerGoal(Vector3 position)
        {
            return IsOnCell(_isGoal, position);
        }

        // Vrai sur une case collée à un mur
        public bool IsOnWallGoal(Vector3 position)
        {
            return IsOnCell(_isWallGoal, position);
        }

        // Un ennemi peut-il se tenir ici ? Case franchissable (ni mur ni zone infranchissable) et hors de la base de la tour.
        // Sert à l'écartement entre ennemis (SCRUM-196)
        public bool CanStandOn(Vector3 position)
        {
            if (_grid == null) return false;

            Vector2Int cell = _grid.WorldToCell(position);
            return _grid.IsWalkable(cell) && (_isTowerBase == null || !_isTowerBase[cell.x, cell.y]);
        }

        // Vrai si les deux positions sont dans la même case
        public bool IsInSameCell(Vector3 a, Vector3 b)
        {
            return _grid != null && _grid.WorldToCell(a) == _grid.WorldToCell(b);
        }

        private bool IsOnCell(bool[,] cells, Vector3 position)
        {
            if (_grid == null || cells == null) return false;

            Vector2Int cell = _grid.WorldToCell(position);
            return _grid.IsInside(cell) && cells[cell.x, cell.y];
        }

        // Remplit path avec les centres des cases jusqu'à la tour, case de départ comprise. Vide si aucun chemin
        public bool TryGetPath(Vector3 position, List<Vector3> path)
        {
            path.Clear();
            if (_grid == null) return false;

            Vector2Int cell = _grid.WorldToCell(position);
            if (!IsReachable(_distances, cell)) return false;

            path.Add(_grid.CellToWorld(cell));
            int maxSteps = _grid.Width * _grid.Height;
            while (!_isGoal[cell.x, cell.y] && path.Count <= maxSteps)
            {
                cell = GetNextCell(_distances, cell);
                path.Add(_grid.CellToWorld(cell));
            }
            return true;
        }

        private bool TryGetNextWaypoint(float[,] distances, bool[,] isGoal, Vector3 position, out Vector3 waypoint)
        {
            waypoint = default;
            if (_grid == null) return false;

            Vector2Int cell = _grid.WorldToCell(position);
            if (!IsReachable(distances, cell)) return false;

            Vector2Int next = isGoal[cell.x, cell.y] ? cell : GetNextCell(distances, cell);
            waypoint = _grid.CellToWorld(next);
            return true;
        }

        private bool IsReachable(float[,] distances, Vector2Int cell)
        {
            return distances != null && _grid.IsInside(cell) && !float.IsPositiveInfinity(distances[cell.x, cell.y]);
        }

        private Vector2Int GetNextCell(float[,] distances, Vector2Int cell)
        {
            Vector2Int best = cell;
            float bestDistance = distances[cell.x, cell.y];
            foreach (Vector2Int direction in Directions)
            {
                Vector2Int neighbour = cell + direction;
                if (!CanMove(cell, direction)) continue;

                float distance = distances[neighbour.x, neighbour.y] + GetCost(direction);
                if (distance < bestDistance - 0.001f || (best == cell && distance <= bestDistance + 0.001f))
                {
                    best = neighbour;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void RecalculatePaths()
        {
            if (_grid == null || _tower == null)
            {
                Debug.LogError($"{name} : grille ou tour manquante", this);
                return;
            }

            _isGoal = FindGoalCells();
            _distances = ComputeDistances(_isGoal);
            _isWallGoal = FindWallGoalCells();
            _wallDistances = ComputeDistances(_isWallGoal);
            PathsUpdated?.Invoke();
        }

        // Dijkstra lancé depuis toutes les cases de destination sur toute la grille, en 8 directions
        private float[,] ComputeDistances(bool[,] isGoal)
        {
            int width = _grid.Width;
            int height = _grid.Height;
            var distances = new float[width, height];
            var queue = new CellQueue();
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    distances[x, z] = isGoal[x, z] ? 0f : float.PositiveInfinity;
                    if (isGoal[x, z])
                    {
                        queue.Push(new Vector2Int(x, z), 0f);
                    }
                }
            }

            while (queue.TryPop(out Vector2Int cell, out float distance))
            {
                // Entrée périmée : la case a été atteinte plus court entre-temps
                if (distance > distances[cell.x, cell.y]) continue;

                foreach (Vector2Int direction in Directions)
                {
                    if (!CanMove(cell, direction)) continue;

                    Vector2Int neighbour = cell + direction;
                    float newDistance = distance + GetCost(direction);
                    if (newDistance < distances[neighbour.x, neighbour.y])
                    {
                        distances[neighbour.x, neighbour.y] = newDistance;
                        queue.Push(neighbour, newDistance);
                    }
                }
            }
            return distances;
        }

        // Cases collées à un mur : franchissables, et voisines (8 directions) d'une case dont l'occupant bloque le chemin
        private bool[,] FindWallGoalCells()
        {
            int width = _grid.Width;
            int height = _grid.Height;
            var isGoal = new bool[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    var cell = new Vector2Int(x, z);
                    if (!_grid.IsWalkable(cell)) continue;

                    foreach (Vector2Int direction in Directions)
                    {
                        IGridOccupant occupant = _grid.GetOccupant(cell + direction);
                        if (occupant != null && occupant.IsBlockingPath)
                        {
                            isGoal[x, z] = true;
                            break;
                        }
                    }
                }
            }
            return isGoal;
        }

        // Cases d'arrivée : franchissables, hors de la base de la tour, et voisines (8 directions) d'une case de la base.
        // La base est l'emprise au sol du Collider de la tour ; sans Collider, la case de la tour elle-même
        private bool[,] FindGoalCells()
        {
            int width = _grid.Width;
            int height = _grid.Height;
            var isGoal = new bool[width, height];
            _isTowerBase = new bool[width, height];

            if (!_tower.TryGetComponent(out Collider towerCollider))
            {
                Debug.LogWarning($"{name} : la tour n'a pas de Collider, les ennemis visent sa case centrale", this);
                Vector2Int towerCell = _grid.WorldToCell(_tower.position);
                if (_grid.IsInside(towerCell))
                {
                    isGoal[towerCell.x, towerCell.y] = true;
                }
                return isGoal;
            }

            Bounds bounds = towerCollider.bounds;
            bool[,] isBase = _isTowerBase;
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    Vector3 center = _grid.CellToWorld(new Vector2Int(x, z));
                    isBase[x, z] = center.x > bounds.min.x && center.x < bounds.max.x
                                   && center.z > bounds.min.z && center.z < bounds.max.z;
                }
            }

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < height; z++)
                {
                    var cell = new Vector2Int(x, z);
                    if (isBase[x, z] || !_grid.IsWalkable(cell)) continue;

                    foreach (Vector2Int direction in Directions)
                    {
                        Vector2Int neighbour = cell + direction;
                        if (_grid.IsInside(neighbour) && isBase[neighbour.x, neighbour.y])
                        {
                            isGoal[x, z] = true;
                            break;
                        }
                    }
                }
            }
            return isGoal;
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
