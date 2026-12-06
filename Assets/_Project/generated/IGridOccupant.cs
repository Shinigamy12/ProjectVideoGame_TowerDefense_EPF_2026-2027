using UnityEngine;

namespace _Project.Scripts.Core.Placement
{
    // Implémentée par les défenses posées, lue par la grille et le calcul du chemin
    public interface IGridOccupant
    {
        // Place occupée au sol, en cases (x = largeur sur l'axe X, y = profondeur sur l'axe Z). Se mesure à la base, pas au sprite
        Vector2Int Footprint { get; }

        bool IsBlockingPath { get; }
    }
}
