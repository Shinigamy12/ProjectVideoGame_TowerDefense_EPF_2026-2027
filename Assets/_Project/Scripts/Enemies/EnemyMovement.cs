using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Déplacement d'un ennemi vers la tour, case par case le long du chemin calculé (SCRUM-41).
    // Sur la racine du prefab de l'ennemi : la vitesse est donnée par Enemy, depuis son type d'ennemi (SCRUM-43).
    public class EnemyMovement : MonoBehaviour
    {
        // Distance (en cases) en dessous de laquelle la case visée est considérée comme atteinte
        private const float ArrivalThreshold = 0.05f;

        [Header("Déplacement")]
        [Tooltip("Vitesse, en cases par seconde. Remplacée au démarrage par celle du type d'ennemi (composant Enemy)")]
        [SerializeField, Min(0.1f)] private float _moveSpeed = 1f;

        [Header("Références")]
        [Tooltip("Calcul du chemin. Donné par celui qui crée l'ennemi (Initialize) : à remplir à la main seulement pour un ennemi posé dans une scène de test")]
        [SerializeField] private EnemyPathfinder _pathfinder;

        [Tooltip("Sprite Renderer de l'enfant Visual, retourné selon le sens de marche")]
        [SerializeField] private SpriteRenderer _sprite;

        [Tooltip("Coché si le sprite est dessiné tourné vers la gauche (par défaut : vers la droite)")]
        [SerializeField] private bool _isSpriteFacingLeft;

        [Header("Comportement")]
        [Tooltip("Coché : l'ennemi va d'abord vers le mur le plus proche, même si un chemin mène à la tour, et vers la tour " +
                 "seulement s'il n'y a aucun mur atteignable (sapeur, SCRUM-170)")]
        [SerializeField] private bool _isGoingToWallsFirst;

        [Tooltip("Distance à la tour (à vol d'oiseau, en cases) à laquelle l'ennemi s'arrête. 0 : il va jusqu'au pied de la tour. " +
                 "Nécromancienne : 20 (SCRUM-165)")]
        [SerializeField, Min(0f)] private float _stopDistanceFromTower;

        private Vector3 _target;
        private bool _hasTarget;
        private bool _isBlocked;
        private bool _hasReachedTower;
        private bool _hasReachedWall;
        private bool _hasReachedStopPoint;
        private bool _isHeld;
        private bool _isMoving;
        private Vector3 _moveDirection;

        public float MoveSpeed => _moveSpeed;
        // Aucun chemin ne mène à la tour : l'ennemi se dirige vers le mur le plus proche (SCRUM-169)
        public bool IsBlocked => _isBlocked;
        public bool HasReachedTower => _hasReachedTower;
        public bool HasReachedWall => _hasReachedWall;

        // Arrivé à sa distance d'arrêt (Stop Distance From Tower) : il ne bouge plus
        public bool HasReachedStopPoint => _hasReachedStopPoint;
        public bool IsMoving => _isMoving;

        // Direction de marche dans le plan XZ (longueur 1), même à l'arrêt : la dernière direction suivie
        public Vector3 MoveDirection => _moveDirection;

        // Appelé par celui qui crée l'ennemi, juste après l'Instantiate
        public void Initialize(EnemyPathfinder pathfinder)
        {
            if (_pathfinder != null && isActiveAndEnabled)
            {
                _pathfinder.PathsUpdated -= OnPathsUpdated;
            }

            _pathfinder = pathfinder;
            if (_pathfinder != null && isActiveAndEnabled)
            {
                _pathfinder.PathsUpdated += OnPathsUpdated;
            }

            RequestNextWaypoint();
        }

        // Immobilise l'ennemi sans changer son chemin (nécromancienne pendant une invocation)
        public void SetHeld(bool isHeld)
        {
            _isHeld = isHeld;
        }

        public void SetMoveSpeed(float moveSpeed)
        {
            if (moveSpeed < 0.1f) return;
            _moveSpeed = moveSpeed;
        }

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

        private void Start()
        {
            if (_pathfinder == null)
            {
                Debug.LogError($"{name} : EnemyMovement n'a pas d'EnemyPathfinder (Initialize non appelé)", this);
                return;
            }

            if (!_hasTarget && !_isBlocked && !_hasReachedTower)
            {
                RequestNextWaypoint();
            }
        }

        private void Update()
        {
            _isMoving = false;
            if (!_hasTarget || _isHeld) return;

            Vector3 position = transform.position;
            Vector3 target = new Vector3(_target.x, position.y, _target.z);
            Vector3 toTarget = target - position;
            if (toTarget.sqrMagnitude > 0f)
            {
                _moveDirection = toTarget.normalized;
            }

            // Time.deltaTime : l'ennemi est figé pendant la pause et le choix des cartes (Time.timeScale à 0)
            Vector3 newPosition = Vector3.MoveTowards(position, target, _moveSpeed * Time.deltaTime);
            _isMoving = newPosition != position;
            transform.position = newPosition;
            UpdateSpriteFacing();

            if (IsWithinStopDistance())
            {
                _hasReachedStopPoint = true;
                SetTarget(default, false);
                return;
            }

            if ((target - newPosition).sqrMagnitude <= ArrivalThreshold * ArrivalThreshold)
            {
                RequestNextWaypoint();
                if (!_hasTarget)
                {
                    _isMoving = false;
                }
            }
        }

        // Un mur posé ou détruit peut changer le chemin : repartir de la position actuelle
        private void OnPathsUpdated()
        {
            if (_hasReachedTower) return;
            RequestNextWaypoint();
        }

        private void RequestNextWaypoint()
        {
            if (_pathfinder == null || _hasReachedTower) return;

            if (IsWithinStopDistance())
            {
                _hasReachedStopPoint = true;
                _isBlocked = !_pathfinder.HasPath(transform.position);
                SetTarget(default, false);
                return;
            }

            Vector3 waypoint;
            if (_isGoingToWallsFirst && _pathfinder.TryGetNextWaypointToWall(transform.position, out waypoint))
            {
                _isBlocked = !_pathfinder.HasPath(transform.position);
                _hasReachedWall = IsOnWaypoint(waypoint);
                SetTarget(waypoint, !_hasReachedWall);
                return;
            }

            if (_pathfinder.TryGetNextWaypoint(transform.position, out waypoint))
            {
                _isBlocked = false;
                _hasReachedWall = false;

                // Seule une case d'arrivée, au pied de la tour, renvoie son propre centre : l'ennemi y est arrivé (attaque : EnemyAttack)
                _hasReachedTower = IsOnWaypoint(waypoint);
                SetTarget(waypoint, !_hasReachedTower);
                return;
            }

            // Aucun chemin vers la tour : l'ennemi rejoint le mur le plus proche pour le casser (SCRUM-169)
            _isBlocked = true;
            if (_pathfinder.TryGetNextWaypointToWall(transform.position, out waypoint))
            {
                _hasReachedWall = IsOnWaypoint(waypoint);
                SetTarget(waypoint, !_hasReachedWall);
                return;
            }

            // Aucun mur atteignable non plus : l'ennemi reste sur place
            _hasReachedWall = false;
            SetTarget(default, false);
        }

        private bool IsWithinStopDistance()
        {
            if (_stopDistanceFromTower <= 0f || _pathfinder == null || _pathfinder.Tower == null) return false;

            Vector3 offset = _pathfinder.Tower.position - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= _stopDistanceFromTower * _stopDistanceFromTower;
        }

        private bool IsOnWaypoint(Vector3 waypoint)
        {
            Vector3 offset = waypoint - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= ArrivalThreshold * ArrivalThreshold;
        }

        private void SetTarget(Vector3 target, bool hasTarget)
        {
            _target = target;
            _hasTarget = hasTarget;
        }

        private void UpdateSpriteFacing()
        {
            // Pas de changement quand la marche est verticale à l'écran : le sprite garde son dernier sens
            if (_sprite == null || Mathf.Abs(_moveDirection.x) < 0.01f) return;

            bool isGoingLeft = _moveDirection.x < 0f;
            _sprite.flipX = isGoingLeft != _isSpriteFacingLeft;
        }

        private void OnDrawGizmosSelected()
        {
            if (!_hasTarget) return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, _target);
            Gizmos.DrawWireSphere(_target, 0.15f);
        }
    }
}
