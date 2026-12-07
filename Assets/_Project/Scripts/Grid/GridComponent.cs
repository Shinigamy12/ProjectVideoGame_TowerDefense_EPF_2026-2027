using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Health;
using UnityEngine;
using _Project.Scripts.Core.Placement;
using _Project.Scripts.Core.Placement;

namespace _Project.Scripts.Grid
{
    public class GridComponent : MonoBehaviour, IPlacementGrid
    {
        [Header("Dimensions")]
        [Tooltip("Nombre de cases sur l'axe X, bordure cachée comprise")]
        [SerializeField, Range(10,200)] private int _width = 92;
        
        [Tooltip("Nombre de cases sur l'axe Z, bordure cachée comprise")]
        [SerializeField, Range(10, 200)] private int _height = 60;
        
        [Tooltip("Nombre de rangées non constructibles tout autour du plateau, hors de l'écran (apparition des ennemis)")]
        [SerializeField, Range(0, 20)] private int _borderSize = 4;

        [Tooltip("Côté de la base de la tour centrale, en cases. Ces cases ne sont pas constructibles")]
        [SerializeField, Range(0, 20)] private int _towerSize = 4;
        
        [Header("Zones bloquées")]
        [Tooltip("Zones du décor où l'on ne peut pas construire, ou que " +
                 "les ennemis au sol ne peuvent pas traverser")]
        [SerializeField] private List<BlockedZone> _blockedZones = new();
        
        private bool[,] _buildable;
        private bool[,] _walkable;
        private IGridOccupant[,] _occupants; //Null = case libre
        private readonly Dictionary<IGridOccupant, List<Vector2Int>> _occupiedCells = new();
        private readonly Dictionary<HealthComponent, IGridOccupant> _occupantsByHealth = new();

        public int Width => _width;
        public int Height => _height;

        public event Action OccupancyChanged;

        /// <summary>
        /// Au démarrage du script, remplis les variables _buildable et _walkable de true et laisse
        /// _occupants remplie de Null. 
        /// </summary>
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

        private void OnValidate()
        {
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
        /// Dessine la grille et les zones bloquées dans la vue Scene
        /// (éditeur uniquement).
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
            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
            foreach (List<Vector2Int> cells in _occupiedCells.Values)
            {
                foreach (Vector2Int cell in cells)
                {
                    Gizmos.DrawCube(CellToWorld(cell) + new Vector3(0f, 0.03f, 0f), new Vector3(0.9f, 0f, 0.9f));
                }
            }
        }

        /// <summary>
        /// Donne la cellule en fonction d'une coordonnée dans le monde.
        /// </summary>
        /// <param name="worldPosition">Position en x,y,z dans le monde</param>
        /// <returns>La position de la céllule dans les tableaux en 2D</returns>
        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector3 localPosition = worldPosition - transform.position;
            int x = Mathf.FloorToInt(localPosition.x) + _width / 2;
            int z = Mathf.FloorToInt(localPosition.z) + _height / 2;
            return new Vector2Int(x, z);
        }

        /// <summary>
        /// L'inverse de WordToCell, donne la position d'une céllule
        /// en position dans le monde.
        /// </summary>
        /// <param name="cell">Case (colonne, ligne)</param>
        /// <returns>Centre de la case dans le monde</returns>
        public Vector3 CellToWorld(Vector2Int cell)
        {
            float x = cell.x - _width / 2 + 0.5f;
            float z = cell.y - _height / 2 + 0.5f;
            return transform.position + new Vector3(x, 0f, z);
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
                    for (int z = zone.Position.y; z < zone.Size.y + zone.Position.y; z++)
                    {
                        Vector2Int cell = new Vector2Int(x, z);
                        if (!IsInside(cell))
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
        

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < _width && cell.y >= 0 && cell.y < _height;
        }

        public bool IsBuildable(Vector2Int cell)
        {
            return IsInside(cell) && _buildable[cell.x, cell.y] && 
                   _occupants[cell.x, cell.y] == null;
        }

        public bool IsWalkable(Vector2Int cell)
        {
            return IsInside(cell) && _walkable[cell.x, cell.y] && 
                   (_occupants[cell.x, cell.y] == null || 
                    !_occupants[cell.x, cell.y].IsBlockingPath);
        }
        public bool IsWalkable(Vector3 worldPosition)
        {
            return IsWalkable(WorldToCell(worldPosition));
        }
        
        public IGridOccupant GetOccupant(Vector2Int cell)
        {
            return IsInside(cell) ? _occupants[cell.x, cell.y] : null;
        }

        public Vector2Int GetCenteredAnchor(Vector2Int centerCell, Vector2Int footprint)
        {
            return centerCell - footprint / 2;
        }

        public Vector3 GetFootprintCenter(Vector2Int anchor, Vector2Int footprint)
        {
            return CellToWorld(anchor) + new Vector3((footprint.x - 1) / 2f, 0f, (footprint.y - 1) / 2f);
        }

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
        
        [ContextMenu("Tester les conversions")]
        private void TestConversions()
        {
            Debug.Log(WorldToCell(new Vector3(0.3f, 0f, 0.3f)));
            Debug.Log(WorldToCell(new Vector3(-46f, 0f, -30f)));
            Debug.Log(CellToWorld(new Vector2Int(46, 30)));
            Debug.Log(IsInside(new Vector2Int(0,0)));
            Debug.Log(IsInside(new Vector2Int(91,59)));
            Debug.Log(IsInside(new Vector2Int(92,0)));
            Debug.Log(IsInside(new Vector2Int(-1,59)));
        }
        
        [ContextMenu("Tester les zones")]
        private void TestZones()
        {
            Vector2Int cell = new Vector2Int(11, 11);
            Debug.Log($"Case {cell} : constructible = {IsBuildable(cell)}, franchissable = {IsWalkable(cell)}");
        }
        
        
        
    }
}
