using System;
using _Project.Scripts.Core.Placement;
using UnityEngine;

namespace _Projet.Scripts.Core.Placement
{
    public interface IPlacementGrid
    { 
        int Width { get; } 
        int Height { get; }

        event Action OccupancyChanged;

        Vector2Int WorldToCell(Vector3 worldPosition);
        Vector3 CellToWorld(Vector2Int cell);
        bool IsInside(Vector2Int cell);
        
        bool IsBuildable(Vector2Int cell);
        bool IsWalkable(Vector2Int cell);
        bool IsWalkable(Vector3 worldPosition);
        IGridOccupant GetOccupant(Vector2Int cell);

        Vector2Int GetCenteredAnchor(Vector2Int centerCell, Vector2Int footprint);
        Vector3 GetFootprintCenter(Vector2Int anchor, Vector2Int footprint);
        bool CanPlace(Vector2Int anchor, Vector2Int footprint);
        bool TryOccupy(Vector2Int anchor, IGridOccupant occupant);
        void Free(IGridOccupant occupant);
    }
}

