using System;
using UnityEngine;

namespace _Project.Scripts.Core
{
    // Exécuté avant les autres scripts : GameManager.Instance existe déjà quand ils s'abonnent à ses events dans OnEnable
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Réglages")]
        [Tooltip("Nombre de manches à tenir pour gagner")]
        [SerializeField, Range(1, 20)] private int _maxRounds = 20;

        [Header("Test")]
        [Tooltip("Manche visée par le menu de test « Aller à la manche choisie »")]
        [SerializeField, Range(1, 20)] private int _testTargetRound = 1;

        private GamePhase _currentPhase;
        private int _currentRound;
        private bool _isPaused;
        private bool _isGameplayFrozen;
        private bool _isTutorialFrozen;

        public GamePhase CurrentPhase => _currentPhase;
        public int CurrentRound => _currentRound;
        public int MaxRounds => _maxRounds;
        public bool IsPaused => _isPaused;
        public bool IsGameplayFrozen => _isGameplayFrozen || _isTutorialFrozen;
        // Faux pour une victoire immédiate (triche) : la vague en cours ne rapporte pas de points
        public bool IsLastWaveWon { get; private set; }
        // Le tutoriel guide le joueur pas à pas : la vague ne part pas seule quand l'inventaire est vide
        public bool IsTutorialRunning { get; private set; }
        public bool IsGameOver => _currentPhase == GamePhase.Victory || _currentPhase == GamePhase.Defeat;

        public event Action<GamePhase> PhaseChanged;
        public event Action<int> RoundStarted;
        public event Action<bool> PauseChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            _currentPhase = GamePhase.DrawCard;
            _currentRound = 1;
            _isPaused = false;
        }

        private void Start()
        {
            // Lancé dans Start et pas dans Awake : à ce moment, tous les scripts de la scène sont abonnés aux events
            RoundStarted?.Invoke(_currentRound);
            ChangePhase(GamePhase.DrawCard);
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;

            // Time.timeScale est global : sans ça, quitter la scène pendant une pause figerait aussi le menu
            Time.timeScale = 1f;
        }

        [ContextMenu("Tirages terminés")]
        public void EndDrawing()
        {
            if (_currentPhase != GamePhase.DrawCard)
            {
                return;
            }

            ChangePhase(GamePhase.PlacementDefense);
        }

        [ContextMenu("Lancer la vague")]
        public void StartWave()
        {
            if (_currentPhase != GamePhase.PlacementDefense)
            {
                return;
            }

            ChangePhase(GamePhase.WaveDefense);
        }

        [ContextMenu("Vague terminée")]
        public void EndWave()
        {
            if (_currentPhase != GamePhase.WaveDefense)
            {
                return;
            }

            if (_currentRound >= _maxRounds)
            {
                IsLastWaveWon = true;
                TriggerVictory();
                return;
            }

            _currentRound++;
            RoundStarted?.Invoke(_currentRound);
            ChangePhase(GamePhase.DrawCard);
        }
        
        // Raccourci de test : saute au tirage d'une manche sans jouer les vagues d'avant (SCRUM-141)
        public void JumpToRound(int round)
        {
            if (round < 1 || round > _maxRounds || _currentPhase == GamePhase.WaveDefense
                || IsGameOver || _isPaused || _isGameplayFrozen)
            {
                Debug.LogWarning($"[GameManager] Saut à la manche {round} refusé (phase {_currentPhase})");
                return;
            }

            _currentRound = round;
            RoundStarted?.Invoke(_currentRound);
            ChangePhase(GamePhase.DrawCard);
        }

        [ContextMenu("Test : aller à la manche choisie")]
        private void JumpToTestTargetRound() => JumpToRound(_testTargetRound);

        [ContextMenu("Victoire immédiate")]
        public void TriggerVictory()
        {
            if (IsGameOver)
            {
                return;
            }
            
            ChangePhase(GamePhase.Victory);
        }

        // Appelée par CentralTower quand les PV de la tour tombent à 0
        [ContextMenu("Tour détruite")]
        public void TriggerDefeat()
        {
            if (IsGameOver)
            {
                return;
            }

            ChangePhase(GamePhase.Defeat);
        }

        [ContextMenu("Pause / reprise")]
        public void TogglePause()
        {
            SetPaused(!_isPaused);
        }

        public void SetPaused(bool isPaused)
        {
            if (IsGameOver || _isPaused == isPaused)
            {
                return;
            }

            _isPaused = isPaused;
            UpdateTimeScale();
            PauseChanged?.Invoke(_isPaused);
        }

        // Fige le jeu sans être une pause (choix de carte) : pas de PauseChanged, donc pas de menu pause ni de son coupé.
        // Les deux se cumulent : reprendre après une pause pendant un tirage laisse le jeu figé.
        public void SetGameplayFrozen(bool isFrozen)
        {
            _isGameplayFrozen = isFrozen;
            UpdateTimeScale();
        }

        // Gel des messages du tutoriel, séparé de celui du choix des cartes : fermer un message pendant un tirage
        // ne dégèle pas le jeu tant que l'écran des cartes est ouvert, et inversement.
        public void SetTutorialFrozen(bool isFrozen)
        {
            _isTutorialFrozen = isFrozen;
            UpdateTimeScale();
        }

        public void SetTutorialRunning(bool isRunning) => IsTutorialRunning = isRunning;

        // Seul endroit qui écrit Time.timeScale : la pause, le gel et la fin de partie ne s'annulent pas entre eux
        private void UpdateTimeScale()
        {
            Time.timeScale = _isPaused || IsGameplayFrozen || IsGameOver ? 0f : 1f;
        }

        private void ChangePhase(GamePhase newPhase)
        {
            _currentPhase = newPhase;
            Debug.Log($"[GameManager] Manche {_currentRound}/{_maxRounds} : phase {newPhase}");
            UpdateTimeScale();
            PhaseChanged?.Invoke(newPhase);
        }
    }
}
