using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Test du chemin vers la tour (SCRUM-40) : placer l'objet sur le plateau, puis en mode Play, clic droit sur le composant.
    // Le chemin est redessiné à chaque PathsUpdated (mur posé ou détruit) : vert s'il existe, croix rouge sinon.
    public class EnemyPathfinderTester : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Calcul du chemin à tester")]
        [SerializeField] private EnemyPathfinder _pathfinder;

        private readonly List<Vector3> _path = new();
        private bool _isPathChecked;
        private bool _hasPath;

        private void OnEnable()
        {
            if (_pathfinder != null)
            {
                _pathfinder.PathsUpdated += OnPathsUpdated;
            }
        }

        private void OnDisable()
        {
            if (_pathfinder != null)
            {
                _pathfinder.PathsUpdated -= OnPathsUpdated;
            }
        }

        private void OnPathsUpdated()
        {
            RefreshPath();
        }

        [ContextMenu("Calculer le chemin depuis ma position")]
        private void LogPath()
        {
            RefreshPath();
            if (!_hasPath)
            {
                Debug.Log($"{name} : aucun chemin vers la tour depuis {transform.position} (HasPath = {_pathfinder.HasPath(transform.position)})", this);
                return;
            }

            _pathfinder.TryGetNextWaypoint(transform.position, out Vector3 waypoint);
            Debug.Log($"{name} : chemin de {_path.Count} cases vers la tour, prochain point {waypoint}", this);
        }

        private void RefreshPath()
        {
            if (_pathfinder == null) return;

            _hasPath = _pathfinder.TryGetPath(transform.position, _path);
            _isPathChecked = true;
        }

        private void OnDrawGizmos()
        {
            if (!_isPathChecked) return;

            if (!_hasPath)
            {
                Gizmos.color = Color.red;
                Vector3 position = transform.position + Vector3.up * 0.1f;
                Gizmos.DrawLine(position + new Vector3(-0.5f, 0f, -0.5f), position + new Vector3(0.5f, 0f, 0.5f));
                Gizmos.DrawLine(position + new Vector3(-0.5f, 0f, 0.5f), position + new Vector3(0.5f, 0f, -0.5f));
                return;
            }

            Gizmos.color = Color.green;
            for (int i = 1; i < _path.Count; i++)
            {
                Gizmos.DrawLine(_path[i - 1] + Vector3.up * 0.1f, _path[i] + Vector3.up * 0.1f);
            }
        }
    }
}
