using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Déplacement d'un ennemi vers la tour, case par case le long du chemin calculé (SCRUM-41),
    // à la vitesse de son type d'ennemi (SCRUM-43). Sur la racine du prefab de l'ennemi.
    public class EnemyMovement : MonoBehaviour
    {
        // Distance (en cases) en dessous de laquelle la case visée est considérée comme atteinte
        private const float ArrivalThreshold = 0.05f;

        [Header("Données")]
        [Tooltip("Type d'ennemi : la vitesse est lue dans MoveSpeed (ScriptableObjects/Enemies)")]
        [SerializeField] private EnemyData _data;

        [Header("Références")]
        [Tooltip("Calcul du chemin. Donné par celui qui crée l'ennemi (Initialize) : à remplir à la main seulement pour un ennemi posé dans une scène de test")]
        [SerializeField] private EnemyPathfinder _pathfinder;

        [Tooltip("Sprite Renderer de l'enfant Visual, retourné selon le sens de marche")]
        [SerializeField] private SpriteRenderer _sprite;

        [Tooltip("Coché si le sprite est dessiné tourné vers la gauche (par défaut : vers la droite)")]
        [SerializeField] private bool _isSpriteFacingLeft;

        private Vector3 _target;
        private bool _hasTarget;
        private bool _isBlocked;
        private bool _hasReachedTower;
        private bool _isMoving;
        private Vector3 _moveDirection;

        public EnemyData Data => _data;
        public bool IsBlocked => _isBlocked;
        public bool HasReachedTower => _hasReachedTower;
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

        // Change le type d'ennemi (vitesse). À appeler avant que l'ennemi commence à marcher
        public void SetData(EnemyData data)
        {
            if (data == null) return;
            _data = data;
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
            if (_data == null)
            {
                Debug.LogError($"{name} : EnemyMovement n'a pas d'EnemyData", this);
            }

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
            if (_data == null || !_hasTarget) return;

            Vector3 position = transform.position;
            Vector3 target = new Vector3(_target.x, position.y, _target.z);
            Vector3 toTarget = target - position;
            if (toTarget.sqrMagnitude > 0f)
            {
                _moveDirection = toTarget.normalized;
            }

            // Time.deltaTime : l'ennemi est figé pendant la pause et le choix des cartes (Time.timeScale à 0)
            Vector3 newPosition = Vector3.MoveTowards(position, target, _data.MoveSpeed * Time.deltaTime);
            _isMoving = newPosition != position;
            transform.position = newPosition;
            UpdateSpriteFacing();

            if ((target - newPosition).sqrMagnitude <= ArrivalThreshold * ArrivalThreshold)
            {
                RequestNextWaypoint();
                if (_hasReachedTower || _isBlocked)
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

            if (!_pathfinder.TryGetNextWaypoint(transform.position, out Vector3 waypoint))
            {
                // Aucun chemin vers la tour : l'ennemi s'arrête (attaque du mur le plus proche : SCRUM-169)
                _isBlocked = true;
                _hasTarget = false;
                return;
            }

            _isBlocked = false;

            // Seule la case de la tour renvoie son propre centre : l'ennemi y est arrivé (suite : SCRUM-42)
            Vector3 offset = waypoint - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= ArrivalThreshold * ArrivalThreshold)
            {
                _hasReachedTower = true;
                _hasTarget = false;
                return;
            }

            _target = waypoint;
            _hasTarget = true;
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
