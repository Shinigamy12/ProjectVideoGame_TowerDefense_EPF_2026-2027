using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Invocation des boss (nécromancienne SCRUM-165, ex de la sorcière SCRUM-194) : dès l'apparition, le boss invoque
    // des ennemis autour de lui à intervalle régulier, un ou plusieurs groupes de types différents à chaque fois.
    // Il s'arrête un peu avant et un peu après chaque invocation. Le gestionnaire de vagues compte les ennemis
    // invoqués avec Summoned, puis leur Died : la vague se termine quand il ne reste plus personne.
    [RequireComponent(typeof(EnemyMovement))]
    public class EnemySummoner : MonoBehaviour
    {
        [Header("Invocation")]
        [Tooltip("Ennemis invoqués à chaque fois : un groupe par type (nécromancienne : 5 à 10 squelettes ; ex de la sorcière : 5 trolls et 10 araignées)")]
        [SerializeField] private List<SummonGroup> _groups = new();

        [Tooltip("Délai entre deux invocations, en secondes (la première a lieu ce délai après l'apparition)")]
        [SerializeField, Min(1f)] private float _interval = 10f;

        [Tooltip("Rayon autour du boss où les ennemis apparaissent, en cases")]
        [SerializeField, Min(0.5f)] private float _radius = 2.5f;

        [Tooltip("Plafond d'ennemis invoqués vivants en même temps. 0 : pas de plafond")]
        [SerializeField, Min(0)] private int _maxAlive;

        [Header("Arrêt pendant l'invocation")]
        [Tooltip("Temps d'arrêt avant chaque invocation, en secondes")]
        [SerializeField, Min(0f)] private float _pauseBefore = 0.75f;

        [Tooltip("Temps d'arrêt après chaque invocation, en secondes")]
        [SerializeField, Min(0f)] private float _pauseAfter = 0.75f;

        private EnemyMovement _movement;
        private HealthComponent _health;
        private EnemyPathfinder _pathfinder;
        private readonly List<Enemy> _alive = new();
        private float _timer;
        private float _pauseAfterLeft;

        public event Action<Enemy> Summoned;

        public IReadOnlyList<SummonGroup> Groups => _groups;

        public int AliveCount
        {
            get
            {
                _alive.RemoveAll(enemy => enemy == null || enemy.Health == null || !enemy.Health.IsAlive);
                return _alive.Count;
            }
        }

        private void Awake()
        {
            _movement = GetComponent<EnemyMovement>();
            TryGetComponent(out _health);
        }

        // Donné par Enemy.Initialize : les ennemis invoqués reçoivent le même calcul du chemin
        public void Initialize(EnemyPathfinder pathfinder)
        {
            _pathfinder = pathfinder;
        }

        private void Update()
        {
            if (_pathfinder == null || _groups.Count == 0 || (_health != null && !_health.IsAlive)) return;

            // Time.deltaTime : le délai est figé pendant la pause et le choix des cartes
            if (_pauseAfterLeft > 0f)
            {
                _pauseAfterLeft -= Time.deltaTime;
            }
            else
            {
                _timer += Time.deltaTime;
                if (_timer >= _interval)
                {
                    _timer = 0f;
                    Summon();
                    _pauseAfterLeft = _pauseAfter;
                }
            }

            bool isCasting = _pauseAfterLeft > 0f || _interval - _timer <= _pauseBefore;
            _movement.SetHeld(isCasting);
        }

        private void Summon()
        {
            // Plafond commun à tous les groupes : les premiers groupes de la liste passent en priorité
            int room = _maxAlive > 0 ? _maxAlive - AliveCount : int.MaxValue;
            foreach (SummonGroup group in _groups)
            {
                if (group == null || group.Type == null) continue;

                Enemy prefab = group.Type.Prefab;
                if (prefab == null)
                {
                    Debug.LogError($"{name} : le type invoqué {group.Type.name} n'a pas de prefab", this);
                    continue;
                }

                int count = Mathf.Min(UnityEngine.Random.Range(group.MinCount, group.MaxCount + 1), room);
                for (int i = 0; i < count; i++)
                {
                    Enemy enemy = Instantiate(prefab, FindSummonPosition(), Quaternion.identity);
                    enemy.SetData(group.Type);
                    enemy.Initialize(_pathfinder);
                    _alive.Add(enemy);
                    Summoned?.Invoke(enemy);
                }
                room -= count;
            }
        }

        // Une position au hasard dans le rayon, sur une case d'où l'on peut rejoindre la tour ou un mur ;
        // sinon la position du boss
        private Vector3 FindSummonPosition()
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * _radius;
                Vector3 position = transform.position + new Vector3(offset.x, 0f, offset.y);
                if (_pathfinder.HasPath(position) || _pathfinder.HasPathToWall(position))
                {
                    return position;
                }
            }
            return transform.position;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
