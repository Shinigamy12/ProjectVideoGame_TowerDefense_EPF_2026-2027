using System;
using System.Collections.Generic;
using _Project.Scripts.Core.Health;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Nécromancienne (SCRUM-165) : dès son apparition, elle invoque des squelettes autour d'elle à intervalle régulier.
    // Elle s'arrête un peu avant et un peu après chaque invocation. Le gestionnaire de vagues compte les ennemis
    // invoqués avec Summoned, puis leur Died : la vague se termine quand il ne reste plus personne.
    [RequireComponent(typeof(EnemyMovement))]
    public class NecromancerSummoner : MonoBehaviour
    {
        [Header("Invocation")]
        [Tooltip("Type d'ennemi invoqué (ScriptableObjects/Enemies/Enemy_Skeleton). Son champ Prefab doit être rempli")]
        [SerializeField] private EnemyData _summonedType;

        [Tooltip("Délai entre deux invocations, en secondes (la première a lieu ce délai après l'apparition)")]
        [SerializeField, Min(1f)] private float _interval = 10f;

        [Tooltip("Nombre minimum d'ennemis invoqués à chaque fois")]
        [SerializeField, Min(1)] private int _minCount = 5;

        [Tooltip("Nombre maximum d'ennemis invoqués à chaque fois")]
        [SerializeField, Min(1)] private int _maxCount = 10;

        [Tooltip("Rayon autour de la nécromancienne où les ennemis apparaissent, en cases")]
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
            if (_pathfinder == null || _summonedType == null || (_health != null && !_health.IsAlive)) return;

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
            int count = UnityEngine.Random.Range(_minCount, Mathf.Max(_minCount, _maxCount) + 1);
            if (_maxAlive > 0)
            {
                count = Mathf.Min(count, _maxAlive - AliveCount);
            }

            for (int i = 0; i < count; i++)
            {
                Enemy prefab = _summonedType.Prefab;
                if (prefab == null)
                {
                    Debug.LogError($"{name} : le type invoqué {_summonedType.name} n'a pas de prefab", this);
                    return;
                }

                Enemy enemy = Instantiate(prefab, FindSummonPosition(), Quaternion.identity);
                enemy.SetData(_summonedType);
                enemy.Initialize(_pathfinder);
                _alive.Add(enemy);
                Summoned?.Invoke(enemy);
            }
        }

        // Une position au hasard dans le rayon, sur une case d'où l'on peut rejoindre la tour ou un mur ;
        // sinon la position de la nécromancienne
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
