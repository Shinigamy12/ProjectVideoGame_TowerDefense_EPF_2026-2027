using UnityEngine;

namespace _Project.Scripts.Core.Placement
{   
    // Implémentée par les défenses posées, lue par la grille et le calcul du chemin
    public interface IGridOccupant
    {
        Vector2Int Footprint { get; }
        bool IsBlockingPath { get; }
    }
}