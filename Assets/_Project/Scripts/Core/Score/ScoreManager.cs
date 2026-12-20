using System;
using UnityEngine;

namespace _Project.Scripts.Core.Score
{
    [DefaultExecutionOrder(-90)]
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [Header("Score de passage")]
        [Tooltip("Points d'une vague gagnée, multipliés par le numéro de la manche")]
        [SerializeField, Min(0)] private int _pointsPerRound = 100;

        [Header("Bonus de temps")]
        [Tooltip("Bonus maximal d'une vague, d'autant plus proche que la vague est finie vite")]
        [SerializeField, Min(0)] private int _maxTimeBonus = 100;

        [Tooltip("Durée de vague, en secondes, à partir de laquelle le bonus vaut 0")]
        [SerializeField, Min(1f)] private float _referenceWaveDuration = 60f;

        [Header("Sauvegarde")]
        [Tooltip("Décoché : le score de la partie n'entre pas dans les meilleurs scores (tutoriel)")]
        [SerializeField] private bool _saveHighscore = true;

        private GameManager _gameManager;
        private GamePhase _previousPhase;
        private int _waveRound;
        private float _waveDuration;
        private float _runTime;
        private int _score;
        private bool _isSaved;

        public int Score => _score;
        // Durée de la partie en secondes, en temps du jeu : figée pendant la pause, le choix des cartes et après la fin
        public float RunTime => _runTime;
        public int Highscore => Mathf.Max(ScoreSave.Highscore, _score);

        public event Action<int> ScoreChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager == null)
            {
                Debug.LogError($"{name} : ScoreManager ne trouve pas de GameManager dans la scène", this);
                return;
            }

            _previousPhase = _gameManager.CurrentPhase;
            _gameManager.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.PhaseChanged -= OnPhaseChanged;
                _gameManager = null;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_gameManager == null)
            {
                return;
            }

            if (_gameManager.CurrentPhase == GamePhase.WaveDefense)
            {
                _waveDuration += Time.deltaTime;
            }
            if (!_gameManager.IsGameOver)
            {
                _runTime += Time.deltaTime;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.WaveDefense)
            {
                _waveRound = _gameManager.CurrentRound;
                _waveDuration = 0f;
            }
            else if (_previousPhase == GamePhase.WaveDefense && phase != GamePhase.Defeat
                && (phase != GamePhase.Victory || _gameManager.IsLastWaveWon))
            {
                AddWaveScore();
            }

            if (phase == GamePhase.Victory || phase == GamePhase.Defeat)
            {
                SaveScore();
            }

            _previousPhase = phase;
        }

        private void AddWaveScore()
        {
            int roundScore = _pointsPerRound * _waveRound;
            float speed = 1f - Mathf.Clamp01(_waveDuration / _referenceWaveDuration);
            int timeBonus = Mathf.RoundToInt(_maxTimeBonus * speed);

            _score += roundScore + timeBonus;
            ScoreChanged?.Invoke(_score);
        }

        private void SaveScore()
        {
            if (_isSaved)
            {
                return;
            }

            _isSaved = true;
            if (_saveHighscore && _score > 0)
            {
                ScoreSave.Submit(_score);
            }
        }

        [ContextMenu("Test : afficher les meilleurs scores")]
        private void LogBestScores()
        {
            Debug.Log($"[Score] Meilleurs scores : {string.Join(", ", ScoreSave.GetBestScores())}", this);
        }

        [ContextMenu("Test : effacer les meilleurs scores")]
        private void ClearBestScores()
        {
            ScoreSave.Clear();
            ScoreChanged?.Invoke(_score);
        }
    }
}