using System;
using System.Collections;
using System.Collections.Generic;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Health;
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

        [Tooltip("Points d'apparition, un tiré au hasard pour chaque ennemi. Dans la bordure cachée, jamais en bas (côté caméra)")]
        [SerializeField] private Transform[] _spawnPoints;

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

            for (int i = 0; i < group.Count; i++)
            {
                if (i > 0 && group.SpawnInterval > 0f) yield return new WaitForSeconds(group.SpawnInterval);
                Spawn(group.Enemy);
                _pendingSpawns--;
            }
            CheckWaveEnd();
        }

        private void Spawn(EnemyData data)
        {
            if (data == null || data.Prefab == null)
            {
                Debug.LogWarning($"{name} : type d'ennemi ou prefab manquant, ennemi ignoré", this);
                return;
            }

            Enemy enemy = Instantiate(data.Prefab, GetSpawnPosition(), Quaternion.identity);
            enemy.name = $"{data.Prefab.name} ({data.DisplayName})";
            enemy.SetData(data);
            enemy.Initialize(_pathfinder);
            Track(enemy);
        }

        private Vector3 GetSpawnPosition()
        {
            if (_spawnPoints == null || _spawnPoints.Length == 0) return transform.position;
            Transform point = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
            return point != null ? point.position : transform.position;
        }

        // Relais (Architecture §4) : on écoute le Died de chaque ennemi, et les invocations de la nécromancienne
        private void Track(Enemy enemy)
        {
            _aliveEnemies.Add(enemy);
            enemy.Health.Died += OnEnemyDied;
            if (enemy.TryGetComponent(out NecromancerSummoner summoner)) summoner.Summoned += Track;
        }

        private void OnEnemyDied(HealthComponent health)
        {
            health.Died -= OnEnemyDied;
            Enemy enemy = health.GetComponent<Enemy>();
            if (enemy.TryGetComponent(out NecromancerSummoner summoner)) summoner.Summoned -= Track;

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
