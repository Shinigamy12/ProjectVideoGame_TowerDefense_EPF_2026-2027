using System;
using UnityEngine;

namespace _Project.Scripts.Core.Placement
{
    // Implémentée par la grille du plateau (GridComponent). Utilisée par le mode construction, la liste des défenses et le calcul du chemin.
    // Une case est désignée par ses indices : x = colonne (axe X), y = ligne (axe Z). Une empreinte est désignée par la case de son coin bas-gauche.
    public interface IPlacementGrid
    {
        int Width { get; }
        int Height { get; }

        // Déclenché quand une défense est posée ou retirée : le calcul du chemin peut se mettre à jour
        event Action OccupancyChanged;

        Vector2Int WorldToCell(Vector3 worldPosition);
        Vector3 CellToWorld(Vector2Int cell);
        bool IsInside(Vector2Int cell);

        bool IsBuildable(Vector2Int cell);
        bool IsWalkable(Vector2Int cell);
        bool IsWalkable(Vector3 worldPosition);

        Vector2Int GetCenteredAnchor(Vector2Int centerCell, Vector2Int footprint);
        Vector3 GetFootprintCenter(Vector2Int anchor, Vector2Int footprint);
        bool CanPlace(Vector2Int anchor, Vector2Int footprint);
        bool TryOccupy(Vector2Int anchor, IGridOccupant occupant);
        void Free(IGridOccupant occupant);
    }
}
