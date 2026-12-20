using System;
using System.Collections;
using System.Collections.Generic;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Grid;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _Project.Scripts.Enemies
{
    // Gestionnaire de vagues (SCRUM-79) : fait apparaître la vague de la manche en cours pendant WaveDefense,
    // compte les ennemis en vie (invocations comprises) et termine la vague quand il n'en reste plus
    public class WaveManager : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private EnemyPathfinder _pathfinder;

        [SerializeField] private GridComponent _grid;

        [Header("Apparition")]
        [Tooltip("Largeur, en cases, de la bande du bord du plateau où les groupes apparaissent (dans la bordure cachée)")]
        [SerializeField, Range(1, 4)] private int _spawnBandWidth = 2;

        [Tooltip("Rayon, en cases, autour du point tiré pour le groupe dans lequel apparaissent ses ennemis")]
        [SerializeField, Range(0f, 5f)] private float _groupSpread = 1.5f;

        [Header("Vagues")]
        [Tooltip("Une vague par manche : l'élément 0 est la manche 1. Les manches au-delà de la liste reprennent la dernière vague")]
        [SerializeField] private WaveData[] _waves;

        private readonly List<Enemy> _aliveEnemies = new();
        private int _pendingSpawns;
        private bool _isWaveRunning;

        public bool IsWaveRunning => _isWaveRunning;
        public int AliveCount => _aliveEnemies.Count;

        public event Action<Enemy> EnemyKilled;
        public event Action WaveCleared;

        private void OnEnable() => GameManager.Instance.PhaseChanged += OnPhaseChanged;

        private void OnDisable()
        {
            if (GameManager.Instance != null) GameManager.Instance.PhaseChanged -= OnPhaseChanged;
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            StopAllCoroutines();
            _pendingSpawns = 0;
            _isWaveRunning = phase == GamePhase.WaveDefense;
            // Hors vague (F11, défaite) : plus d'apparition, les ennemis déjà là restent
            if (!_isWaveRunning) return;

            WaveData wave = GetWave(GameManager.Instance.CurrentRound);
            // Une image plus tard : terminer une vague vide tout de suite changerait de phase pendant ce même PhaseChanged
            StartCoroutine(RunWave(wave));
        }

        private WaveData GetWave(int round)
        {
            if (_waves == null || _waves.Length == 0) return null;
            if (round > _waves.Length)
            {
                Debug.LogWarning($"{name} : pas de vague pour la manche {round}, la dernière de la liste est reprise", this);
            }
            return _waves[Mathf.Clamp(round, 1, _waves.Length) - 1];
        }

        private IEnumerator RunWave(WaveData wave)
        {
            yield return null;

            if (wave == null)
            {
                Debug.LogWarning($"{name} : aucune vague réglée, la vague se termine sans ennemi", this);
            }
            else
            {
                _pendingSpawns = wave.TotalEnemyCount;
                foreach (WaveGroup group in wave.Groups)
                {
                    StartCoroutine(SpawnGroup(group));
                }
            }
            CheckWaveEnd();
        }

        // WaitForSeconds suit le temps du jeu : la pause et le choix des cartes figent les apparitions
        private IEnumerator SpawnGroup(WaveGroup group)
        {
            if (group.StartDelay > 0f) yield return new WaitForSeconds(group.StartDelay);

            // Groupé : un seul endroit du bord pour tout le groupe. Sinon, un endroit par ennemi
            Vector3 origin = group.IsGrouped ? GetRandomEdgePosition() : default;
            for (int i = 0; i < group.Count; i++)
            {
                if (i > 0 && group.SpawnInterval > 0f) yield return new WaitForSeconds(group.SpawnInterval);
                Spawn(group.Enemy, group.IsGrouped ? GetPositionAround(origin) : GetRandomEdgePosition());
                _pendingSpawns--;
            }
            CheckWaveEnd();
        }

        private void Spawn(EnemyData data, Vector3 position)
        {
            if (data == null || data.Prefab == null)
            {
                Debug.LogWarning($"{name} : type d'ennemi ou prefab manquant, ennemi ignoré", this);
                return;
            }

            Enemy enemy = Instantiate(data.Prefab, position, Quaternion.identity);
            enemy.name = $"{data.Prefab.name} ({data.DisplayName})";
            enemy.SetData(data);
            enemy.Initialize(_pathfinder);
            Track(enemy);
        }

        private const int MaxSpawnTries = 30;

        // Case au hasard dans la bande du bord, sur les quatre côtés, d'où un chemin mène à la tour ou à un mur
        private Vector3 GetRandomEdgePosition()
        {
            if (_grid == null || _pathfinder == null) return transform.position;

            int width = _grid.Width, height = _grid.Height;
            int band = Mathf.Min(_spawnBandWidth, width / 2, height / 2);
            for (int i = 0; i < MaxSpawnTries; i++)
            {
                // Côté tiré au prorata de sa longueur : chaque case du pourtour a la même chance
                int along = Random.Range(0, 2 * (width + height));
                // Côté sud (caméra) : dernière rangée seulement, sinon les sprites dépassent en bas de l'écran (Conventions §10)
                int depth = along < width ? 0 : Random.Range(0, band);
                Vector2Int cell = along < width ? new Vector2Int(along, depth)
                    : along < 2 * width ? new Vector2Int(along - width, height - 1 - depth)
                    : along < 2 * width + height ? new Vector2Int(depth, along - 2 * width)
                    : new Vector2Int(width - 1 - depth, along - 2 * width - height);

                Vector3 position = _grid.CellToWorld(cell);
                if (CanSpawnAt(position)) return position;
            }
            Debug.LogWarning($"{name} : aucune case du bord ne mène à la tour ni à un mur, apparition sur le WaveManager", this);
            return transform.position;
        }

        // Tour entièrement murée : aucun chemin vers elle, les ennemis apparaissent quand même au bord et vont casser un mur
        private bool CanSpawnAt(Vector3 position)
        {
            return _pathfinder.HasPath(position) || _pathfinder.HasPathToWall(position);
        }

        private Vector3 GetPositionAround(Vector3 origin)
        {
            bool isSouth = _grid != null && _grid.WorldToCell(origin).y == 0;
            for (int i = 0; i < MaxSpawnTries; i++)
            {
                Vector2 offset = Random.insideUnitCircle * _groupSpread;
                // Au sud, le groupe s'étale le long du bord sans remonter vers l'écran
                Vector3 position = origin + new Vector3(offset.x, 0f, isSouth ? 0f : offset.y);
                if (_pathfinder != null && CanSpawnAt(position)) return position;
            }
            return origin;
        }

        // Relais (docs/architecture/Core.md, events) : on écoute le Died de chaque ennemi, et les invocations des boss (EnemySummoner)
        private void Track(Enemy enemy)
        {
            _aliveEnemies.Add(enemy);
            enemy.Health.Died += OnEnemyDied;
            if (enemy.TryGetComponent(out EnemySummoner summoner)) summoner.Summoned += Track;
        }

        private void OnEnemyDied(HealthComponent health)
        {
            health.Died -= OnEnemyDied;
            Enemy enemy = health.GetComponent<Enemy>();
            if (enemy.TryGetComponent(out EnemySummoner summoner)) summoner.Summoned -= Track;

            _aliveEnemies.Remove(enemy);
            EnemyKilled?.Invoke(enemy);
            CheckWaveEnd();
        }

        private void CheckWaveEnd()
        {
            if (!_isWaveRunning || _pendingSpawns > 0 || _aliveEnemies.Count > 0) return;

            _isWaveRunning = false;
            WaveCleared?.Invoke();
            GameManager.Instance.EndWave();
        }

        [ContextMenu("Afficher la progression")]
        private void LogProgression()
        {
            if (_waves == null) return;
            var lines = new System.Text.StringBuilder("[Vagues] Progression (sans les invocations des boss)");
            for (int i = 0; i < _waves.Length; i++)
            {
                WaveData wave = _waves[i];
                if (wave == null) { lines.Append($"\n  Manche {i + 1} : (aucune vague)"); continue; }
                float health = 0f, lastSpawn = 0f;
                foreach (WaveGroup group in wave.Groups)
                {
                    if (group.Enemy != null) health += group.Count * group.Enemy.MaxHealth;
                    lastSpawn = Mathf.Max(lastSpawn, group.LastSpawnTime);
                }
                lines.Append($"\n  Manche {i + 1} ({wave.name}) : {wave.TotalEnemyCount} ennemis, {health:0} PV, dernière apparition à {lastSpawn:0} s");
            }
            Debug.Log(lines.ToString(), this);
        }

        [ContextMenu("Test : tuer les ennemis en vie")]
        private void KillAliveEnemies()
        {
            // Copie : chaque mort retire l'ennemi de la liste
            foreach (Enemy enemy in _aliveEnemies.ToArray())
            {
                enemy.Health.TakeDamage(enemy.Health.CurrentHealth);
            }
        }
    }
}
