using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Déplacement d'un ennemi vers la tour, case par case le long du chemin calculé (SCRUM-41).
    // Sur la racine du prefab de l'ennemi : la vitesse est donnée par Enemy, depuis son type d'ennemi (SCRUM-43).
    public class EnemyMovement : MonoBehaviour
    {
        // Distance (en cases) en dessous de laquelle la case visée est considérée comme atteinte
        private const float ArrivalThreshold = 0.05f;

        // Écartement (SCRUM-196) : vitesse maximale de l'écartement, en cases par seconde
        private const float MaxSeparationSpeed = 8f;

        // Ennemis en jeu, dont chacun garde ses distances. Positions lues directement (pas de requête physique)
        private static readonly List<EnemyMovement> ActiveEnemies = new List<EnemyMovement>();

        // Grille de voisinage de l'écartement (SCRUM-205), reconstruite une fois par image par le premier ennemi traité.
        // Chaque ennemi ne se compare qu'aux ennemis des 9 cellules autour de lui, au lieu de tous les ennemis :
        // à 500 ennemis, quelques milliers de comparaisons par image au lieu de 250 000.
        // Cellule de 2 × le plus grand rayon : deux ennemis qui se chevauchent sont toujours dans des cellules voisines.
        // Listes chaînées dans des tableaux réutilisés : rien n'est alloué à chaque image.
        private static readonly Dictionary<int, int> SeparationCellHeads = new Dictionary<int, int>();
        private static Vector3[] _separationPositions = new Vector3[256];
        private static float[] _separationRadii = new float[256];
        private static int[] _separationNext = new int[256];
        private static float _separationCellSize = 1f;
        private static int _separationGridFrame = -1;

        [Header("Déplacement")]
        [Tooltip("Vitesse, en cases par seconde. Remplacée au démarrage par celle du type d'ennemi (composant Enemy)")]
        [SerializeField, Min(0.1f)] private float _moveSpeed = 1f;

        [Tooltip("Rayon au sol, en cases. Remplacé au démarrage par celui du type d'ennemi (composant Enemy)")]
        [SerializeField, Min(0.05f)] private float _radius = 0.35f;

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
        private Vector3 _targetOrigin;
        private bool _hasTarget;
        private bool _isBlocked;
        private bool _hasReachedTower;
        private bool _hasReachedWall;
        private bool _hasReachedStopPoint;
        private bool _isHeld;
        private int _separationIndex = -1;
        private bool _isMoving;
        private Vector3 _moveDirection;

        public float MoveSpeed => _moveSpeed;
        public float Radius => _radius;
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

        // Déplacement imposé de l'extérieur (tornade, SCRUM-188) : rapproche l'ennemi du point d'au plus maxDistance,
        // sans entrer dans un mur, une zone infranchissable ni la base de la tour, puis le remet sur son chemin.
        // Un ennemi qui attaquait la tour ou un mur l'arrête : il repart depuis sa nouvelle position
        public void PullTowards(Vector3 point, float maxDistance)
        {
            if (_pathfinder == null || maxDistance <= 0f) return;

            Vector3 position = transform.position;
            point.y = position.y;
            Vector3 step = Vector3.MoveTowards(position, point, maxDistance) - position;
            if (step == Vector3.zero) return;

            if (!TryMoveTo(position + step) && !TryMoveTo(position + new Vector3(step.x, 0f, 0f)))
            {
                TryMoveTo(position + new Vector3(0f, 0f, step.z));
            }

            _hasReachedTower = false;
            _hasReachedWall = false;
            _hasReachedStopPoint = false;
            RequestNextWaypoint();
        }

        public void SetRadius(float radius)
        {
            if (radius < 0.05f) return;
            _radius = radius;
        }

        public void SetMoveSpeed(float moveSpeed)
        {
            if (moveSpeed < 0.1f) return;
            _moveSpeed = moveSpeed;
        }

        private void OnEnable()
        {
            ActiveEnemies.Add(this);
            _separationIndex = -1;
            if (_pathfinder != null)
            {
                _pathfinder.PathsUpdated += OnPathsUpdated;
            }
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
            _separationIndex = -1;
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

            // Poussé dans une autre case par ses voisins : repartir de cette case, pour suivre le chemin et ne pas couper
            // un coin de mur (SCRUM-196)
            if (!_pathfinder.IsInSameCell(transform.position, _targetOrigin))
            {
                RequestNextWaypoint();
                if (!_hasTarget) return;
            }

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

            // Case visée atteinte dès que l'ennemi y entre (pas besoin d'en atteindre le centre : dans un groupe, les
            // ennemis visent les mêmes centres et s'en écartent les uns les autres), ou entrée dans une case d'arrivée
            // (au pied de la tour, ou contre un mur quand l'ennemi va vers un mur) (SCRUM-196)
            bool isGoingToWall = _isBlocked || _isGoingToWallsFirst;
            bool hasEnteredGoal = isGoingToWall ? _pathfinder.IsOnWallGoal(newPosition) : _pathfinder.IsOnTowerGoal(newPosition);
            bool hasEnteredTargetCell = _pathfinder.IsInSameCell(newPosition, target);
            if (hasEnteredGoal || hasEnteredTargetCell || (target - newPosition).sqrMagnitude <= ArrivalThreshold * ArrivalThreshold)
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
                _hasReachedWall = IsOnWaypoint(waypoint) || _pathfinder.IsOnWallGoal(transform.position);
                SetTarget(waypoint, !_hasReachedWall);
                return;
            }

            if (_pathfinder.TryGetNextWaypoint(transform.position, out waypoint))
            {
                _isBlocked = false;
                _hasReachedWall = false;

                // Seule une case d'arrivée, au pied de la tour, renvoie son propre centre : l'ennemi y est arrivé (attaque : EnemyAttack)
                _hasReachedTower = IsOnWaypoint(waypoint) || _pathfinder.IsOnTowerGoal(transform.position);
                SetTarget(waypoint, !_hasReachedTower);
                return;
            }

            // Aucun chemin vers la tour : l'ennemi rejoint le mur le plus proche pour le casser (SCRUM-169)
            _isBlocked = true;
            if (_pathfinder.TryGetNextWaypointToWall(transform.position, out waypoint))
            {
                _hasReachedWall = IsOnWaypoint(waypoint) || _pathfinder.IsOnWallGoal(transform.position);
                SetTarget(waypoint, !_hasReachedWall);
                return;
            }

            // Aucun mur atteignable non plus : l'ennemi reste sur place
            _hasReachedWall = false;
            SetTarget(default, false);
        }

        // Écarte l'ennemi de ses voisins trop proches (somme des rayons), même à l'arrêt : en file, les ennemis s'espacent,
        // au pied de la tour ils se répartissent. Chacun fait la moitié du chemin. Le décalage est refusé vers un mur,
        // une zone infranchissable ou la base de la tour (SCRUM-196)
        // Après le déplacement de tous les ennemis (Update), pour partir de leurs positions de cette frame
        private void LateUpdate()
        {
            ApplySeparation();
        }

        private void ApplySeparation()
        {
            float deltaTime = Time.deltaTime;
            if (_pathfinder == null || deltaTime <= 0f) return;

            if (_separationGridFrame != Time.frameCount)
            {
                BuildSeparationGrid();
                _separationGridFrame = Time.frameCount;
            }

            Vector3 position = transform.position;
            Vector3 push = Vector3.zero;
            int cellX = Mathf.FloorToInt(position.x / _separationCellSize);
            int cellZ = Mathf.FloorToInt(position.z / _separationCellSize);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!SeparationCellHeads.TryGetValue(GetSeparationCellKey(cellX + dx, cellZ + dz), out int other)) continue;

                    for (; other != -1; other = _separationNext[other])
                    {
                        if (other == _separationIndex) continue;

                        Vector3 offset = position - _separationPositions[other];
                        offset.y = 0f;
                        float minDistance = _radius + _separationRadii[other];
                        float sqrDistance = offset.sqrMagnitude;
                        if (sqrDistance >= minDistance * minDistance) continue;

                        // Racine carrée seulement pour les paires qui se chevauchent vraiment.
                        // Deux ennemis exactement au même endroit : une direction au hasard pour les séparer
                        float distance = Mathf.Sqrt(sqrDistance);
                        Vector3 direction = distance > 0.001f ? offset / distance : GetFallbackDirection();
                        push += direction * ((minDistance - distance) * 0.5f);
                    }
                }
            }

            if (push == Vector3.zero) return;

            push = Vector3.ClampMagnitude(push, MaxSeparationSpeed * deltaTime);
            if (TryMoveTo(position + push)) return;

            // Bloqué par un obstacle : glisser le long sur un seul axe
            if (!TryMoveTo(position + new Vector3(push.x, 0f, 0f)))
            {
                TryMoveTo(position + new Vector3(0f, 0f, push.z));
            }
        }

        // Positions de l'image (une seule lecture de transform.position par ennemi), rangées par cellule.
        // Un ennemi créé ou écarté plus tard dans la même image n'y est pas : il est pris en compte à l'image suivante
        private static void BuildSeparationGrid()
        {
            int count = ActiveEnemies.Count;
            if (_separationPositions.Length < count)
            {
                int capacity = Mathf.NextPowerOfTwo(count);
                _separationPositions = new Vector3[capacity];
                _separationRadii = new float[capacity];
                _separationNext = new int[capacity];
            }

            float maxRadius = 0.05f;
            for (int i = 0; i < count; i++)
            {
                EnemyMovement enemy = ActiveEnemies[i];
                enemy._separationIndex = i;
                _separationPositions[i] = enemy.transform.position;
                _separationRadii[i] = enemy._radius;
                maxRadius = Mathf.Max(maxRadius, enemy._radius);
            }

            _separationCellSize = 2f * maxRadius;
            SeparationCellHeads.Clear();
            for (int i = 0; i < count; i++)
            {
                int key = GetSeparationCellKey(
                    Mathf.FloorToInt(_separationPositions[i].x / _separationCellSize),
                    Mathf.FloorToInt(_separationPositions[i].z / _separationCellSize));
                _separationNext[i] = SeparationCellHeads.TryGetValue(key, out int head) ? head : -1;
                SeparationCellHeads[key] = i;
            }
        }

        // Le mode Play démarre sans recharger les scripts (Enter Play Mode Options) : les variables statiques
        // survivraient d'une partie à l'autre. On repart de zéro à chaque lancement
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSeparationGrid()
        {
            SeparationCellHeads.Clear();
            _separationGridFrame = -1;
        }

        // Plateau de 92 × 60 cases : les numéros de cellule restent très loin de ±32 000
        private static int GetSeparationCellKey(int cellX, int cellZ)
        {
            return (cellX << 16) ^ (cellZ & 0xFFFF);
        }

        private bool TryMoveTo(Vector3 position)
        {
            if (!_pathfinder.CanStandOn(position)) return false;

            transform.position = position;
            return true;
        }

        private Vector3 GetFallbackDirection()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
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
            _targetOrigin = transform.position;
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
