using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Core.Placement;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    /// <summary>
    /// Grille du plateau : sait quelles cases sont constructibles, franchissables au sol et occupées,
    /// et convertit les positions du monde en cases. Centrée sur la position de son objet, 1 case = 1 unité.
    /// </summary>
    public class GridComponent : MonoBehaviour, IPlacementGrid
    {
        [Header("Dimensions")]
        [Tooltip("Nombre de cases sur l'axe X, bordure cachée comprise. Doit être pair pour que la tour soit centrée")]
        [SerializeField, Range(10, 200)] private int _width = 92;

        [Tooltip("Nombre de cases sur l'axe Z, bordure cachée comprise. Doit être pair pour que la tour soit centrée")]
        [SerializeField, Range(10, 200)] private int _height = 60;

        [Tooltip("Nombre de rangées non constructibles tout autour du plateau, hors de l'écran (apparition des ennemis)")]
        [SerializeField, Range(0, 20)] private int _borderSize = 4;

        [Tooltip("Côté de la base de la tour centrale, en cases. Ces cases ne sont pas constructibles")]
        [SerializeField, Range(0, 20)] private int _towerSize = 4;

        [Header("Zones bloquées")]
        [Tooltip("Zones du décor où l'on ne peut pas construire, ou que les ennemis au sol ne peuvent pas traverser")]
        [SerializeField] private List<BlockedZone> _blockedZones = new();

        private bool[,] _buildable;
        private bool[,] _walkable;
        private IGridOccupant[,] _occupants; // null = case libre
        private readonly Dictionary<IGridOccupant, List<Vector2Int>> _occupiedCells = new();
        private readonly Dictionary<HealthComponent, IGridOccupant> _occupantsByHealth = new();

        public int Width => _width;
        public int Height => _height;

        public event Action OccupancyChanged;

        private void Awake()
        {
            _buildable = new bool[_width, _height];
            _walkable = new bool[_width, _height];
            _occupants = new IGridOccupant[_width, _height];

            for (int x = 0; x < _width; x++)
            {
                for (int z = 0; z < _height; z++)
                {
                    _buildable[x, z] = true;
                    _walkable[x, z] = true;
                }
            }

            ApplyBorder();
            ApplyTowerCells();
            ApplyBlockedZones();
        }

        // Appelé par Unity quand une valeur change dans l'inspector
        private void OnValidate()
        {
            // Avec une dimension impaire, le centre tomberait au milieu d'une case et la tour 4 × 4 ne serait plus alignée
            if (_width % 2 != 0)
            {
                _width++;
            }

            if (_height % 2 != 0)
            {
                _height++;
            }
        }

        /// <summary>
        /// Donne la case qui contient une position du monde.
        /// </summary>
        /// <param name="worldPosition">Position dans le monde (seuls X et Z comptent).</param>
        /// <returns>Indices de la case (x = colonne, y = ligne sur l'axe Z). Peut être hors du plateau : vérifier avec IsInside.</returns>
        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector3 localPosition = worldPosition - transform.position;
            int x = Mathf.FloorToInt(localPosition.x) + _width / 2;
            int z = Mathf.FloorToInt(localPosition.z) + _height / 2;
            return new Vector2Int(x, z);
        }

        /// <summary>
        /// L'inverse de WorldToCell : donne le centre d'une case dans le monde.
        /// </summary>
        /// <param name="cell">Case (colonne, ligne).</param>
        /// <returns>Centre de la case dans le monde, à la hauteur de la grille.</returns>
        public Vector3 CellToWorld(Vector2Int cell)
        {
            float x = cell.x - _width / 2 + 0.5f;
            float z = cell.y - _height / 2 + 0.5f;
            return transform.position + new Vector3(x, 0f, z);
        }

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < _width && cell.y >= 0 && cell.y < _height;
        }

        /// <summary>
        /// Indique si on peut construire sur la case : dans le plateau, hors bordure, tour et zones bloquées, et libre.
        /// </summary>
        public bool IsBuildable(Vector2Int cell)
        {
            return IsInside(cell) && _buildable[cell.x, cell.y] && _occupants[cell.x, cell.y] == null;
        }

        /// <summary>
        /// Indique si un ennemi au sol peut traverser la case : dans le plateau, hors zones infranchissables,
        /// et libre ou occupée par une défense qui ne bloque pas (un piège). Les ennemis volants n'utilisent pas cette information.
        /// </summary>
        public bool IsWalkable(Vector2Int cell)
        {
            return IsInside(cell) && _walkable[cell.x, cell.y]
                && (_occupants[cell.x, cell.y] == null || !_occupants[cell.x, cell.y].IsBlockingPath);
        }

        /// <summary>
        /// Version de IsWalkable pour une position du monde, pour les ennemis qui se déplacent de façon fluide.
        /// </summary>
        public bool IsWalkable(Vector3 worldPosition)
        {
            return IsWalkable(WorldToCell(worldPosition));
        }

        /// <summary>
        /// Calcule le coin bas-gauche d'une empreinte pour qu'elle soit centrée sur une case (par exemple la case visée par la souris).
        /// </summary>
        /// <param name="centerCell">Case sur laquelle centrer l'empreinte.</param>
        /// <param name="footprint">Taille de l'empreinte en cases.</param>
        /// <returns>Case du coin bas-gauche de l'empreinte.</returns>
        public Vector2Int GetCenteredAnchor(Vector2Int centerCell, Vector2Int footprint)
        {
            return centerCell - footprint / 2;
        }

        /// <summary>
        /// Donne le centre dans le monde d'une empreinte, pour y placer la défense ou son aperçu.
        /// </summary>
        /// <param name="anchor">Case du coin bas-gauche de l'empreinte.</param>
        /// <param name="footprint">Taille de l'empreinte en cases.</param>
        /// <returns>Centre de l'empreinte dans le monde, à la hauteur de la grille.</returns>
        public Vector3 GetFootprintCenter(Vector2Int anchor, Vector2Int footprint)
        {
            return CellToWorld(anchor) + new Vector3((footprint.x - 1) / 2f, 0f, (footprint.y - 1) / 2f);
        }

        /// <summary>
        /// Indique si une empreinte peut être posée à partir d'un coin : toutes ses cases doivent être constructibles.
        /// </summary>
        /// <param name="anchor">Case du coin bas-gauche de l'empreinte.</param>
        /// <param name="footprint">Taille de l'empreinte en cases (au moins 1 × 1).</param>
        public bool CanPlace(Vector2Int anchor, Vector2Int footprint)
        {
            if (footprint.x < 1 || footprint.y < 1)
            {
                return false;
            }

            for (int x = anchor.x; x < anchor.x + footprint.x; x++)
            {
                for (int z = anchor.y; z < anchor.y + footprint.y; z++)
                {
                    if (!IsBuildable(new Vector2Int(x, z)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Enregistre une défense sur toutes les cases de son empreinte, si la pose est possible.
        /// Si la défense a un HealthComponent, ses cases sont libérées automatiquement à sa mort.
        /// </summary>
        /// <param name="anchor">Case du coin bas-gauche de l'empreinte.</param>
        /// <param name="occupant">La défense à poser. Son empreinte est lue dans Footprint.</param>
        /// <returns>true si la défense a été posée, false si une case est hors du plateau, bloquée ou occupée, ou si elle est déjà posée.</returns>
        public bool TryOccupy(Vector2Int anchor, IGridOccupant occupant)
        {
            if (occupant == null || _occupiedCells.ContainsKey(occupant))
            {
                return false;
            }

            Vector2Int footprint = occupant.Footprint;
            if (!CanPlace(anchor, footprint))
            {
                return false;
            }

            List<Vector2Int> cells = new List<Vector2Int>();
            for (int x = anchor.x; x < anchor.x + footprint.x; x++)
            {
                for (int z = anchor.y; z < anchor.y + footprint.y; z++)
                {
                    _occupants[x, z] = occupant;
                    cells.Add(new Vector2Int(x, z));
                }
            }

            _occupiedCells.Add(occupant, cells);

            if (occupant is Component component && component.TryGetComponent(out HealthComponent health))
            {
                health.Died += OnOccupantDied;
                _occupantsByHealth.Add(health, occupant);
            }

            OccupancyChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Retire une défense de toutes ses cases. Ne fait rien si elle n'est pas posée.
        /// </summary>
        /// <param name="occupant">La défense à retirer.</param>
        public void Free(IGridOccupant occupant)
        {
            if (occupant == null || !_occupiedCells.TryGetValue(occupant, out List<Vector2Int> cells))
            {
                return;
            }

            foreach (Vector2Int cell in cells)
            {
                _occupants[cell.x, cell.y] = null;
            }

            _occupiedCells.Remove(occupant);

            if (occupant is Component component && component.TryGetComponent(out HealthComponent health))
            {
                health.Died -= OnOccupantDied;
                _occupantsByHealth.Remove(health);
            }

            OccupancyChanged?.Invoke();
        }

        private void OnOccupantDied(HealthComponent health)
        {
            if (_occupantsByHealth.TryGetValue(health, out IGridOccupant occupant))
            {
                Free(occupant);
            }
        }

        private void ApplyBorder()
        {
            for (int x = 0; x < _width; x++)
            {
                for (int z = 0; z < _height; z++)
                {
                    bool isInBorder = x < _borderSize || x >= _width - _borderSize
                        || z < _borderSize || z >= _height - _borderSize;
                    if (isInBorder)
                    {
                        _buildable[x, z] = false;
                    }
                }
            }
        }

        private void ApplyTowerCells()
        {
            Vector2Int towerAnchor = GetTowerAnchor();
            for (int x = towerAnchor.x; x < towerAnchor.x + _towerSize; x++)
            {
                for (int z = towerAnchor.y; z < towerAnchor.y + _towerSize; z++)
                {
                    if (IsInside(new Vector2Int(x, z)))
                    {
                        _buildable[x, z] = false;
                    }
                }
            }
        }

        private Vector2Int GetTowerAnchor()
        {
            return new Vector2Int(_width / 2 - _towerSize / 2, _height / 2 - _towerSize / 2);
        }

        private void ApplyBlockedZones()
        {
            foreach (BlockedZone zone in _blockedZones)
            {
                for (int x = zone.Position.x; x < zone.Position.x + zone.Size.x; x++)
                {
                    for (int z = zone.Position.y; z < zone.Position.y + zone.Size.y; z++)
                    {
                        if (!IsInside(new Vector2Int(x, z)))
                        {
                            continue;
                        }

                        _buildable[x, z] = false;
                        if (zone.Type == BlockedZoneType.Impassable)
                        {
                            _walkable[x, z] = false;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Dessine la grille, la bordure, la tour, les zones bloquées et les cases occupées dans la vue Scene (éditeur uniquement).
        /// </summary>
        private void OnDrawGizmos()
        {
            DrawGridLines();
            DrawBorderAndTower();
            DrawBlockedZones();
            DrawOccupiedCells();
        }

        private void DrawGridLines()
        {
            float halfWidth = _width / 2;
            float halfHeight = _height / 2;

            Gizmos.color = Color.grey;
            for (int i = 0; i <= _width; i++)
            {
                float x = i - halfWidth;
                Gizmos.DrawLine(transform.position + new Vector3(x, 0.01f, -halfHeight),
                    transform.position + new Vector3(x, 0.01f, halfHeight));
            }

            for (int i = 0; i <= _height; i++)
            {
                float z = i - halfHeight;
                Gizmos.DrawLine(transform.position + new Vector3(-halfWidth, 0.01f, z),
                    transform.position + new Vector3(halfWidth, 0.01f, z));
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.01f, 0f), new Vector3(_width, 0f, _height));
        }

        private void DrawBorderAndTower()
        {
            // Contour de la zone constructible, à l'intérieur de la bordure cachée
            Gizmos.color = Color.cyan;
            Vector3 innerSize = new Vector3(_width - 2 * _borderSize, 0f, _height - 2 * _borderSize);
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.02f, 0f), innerSize);

            Gizmos.color = new Color(0f, 0.4f, 1f, 0.4f);
            Vector2Int towerFootprint = new Vector2Int(_towerSize, _towerSize);
            Gizmos.DrawCube(GetFootprintCenter(GetTowerAnchor(), towerFootprint) + new Vector3(0f, 0.02f, 0f),
                new Vector3(_towerSize, 0f, _towerSize));
        }

        private void DrawBlockedZones()
        {
            foreach (BlockedZone zone in _blockedZones)
            {
                if (zone.Type == BlockedZoneType.Impassable)
                {
                    Gizmos.color = new Color(1f, 0f, 0f, 0.4f);
                }
                else
                {
                    Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
                }

                Gizmos.DrawCube(GetFootprintCenter(zone.Position, zone.Size) + new Vector3(0f, 0.02f, 0f),
                    new Vector3(zone.Size.x, 0f, zone.Size.y));
            }
        }

        private void DrawOccupiedCells()
        {
            // Les cases occupées n'existent qu'en jeu : en mode édition, Awake n'a pas créé les données
            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
            foreach (List<Vector2Int> cells in _occupiedCells.Values)
            {
                foreach (Vector2Int cell in cells)
                {
                    Gizmos.DrawCube(CellToWorld(cell) + new Vector3(0f, 0.03f, 0f), new Vector3(0.9f, 0f, 0.9f));
                }
            }
        }
    }
}
