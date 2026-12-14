using _Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    public class RoundPhaseHud : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Texte de la manche, par exemple Manche 3 / 20")]
        [SerializeField] private TextMeshProUGUI _roundText;

        [Tooltip("Texte de la phase en cours")]
        [SerializeField] private TextMeshProUGUI _phaseText;

        [Tooltip("Bouton « Lancer la vague », affiché seulement pendant la phase de pose. Ne pas mettre ce script sur le bouton lui-même")]
        [SerializeField] private Button _startWaveButton;

        private GameManager _gameManager;

        private void OnEnable()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager == null)
            {
                Debug.LogError($"{name} : RoundPhaseHud ne trouve pas de GameManager dans la scène", this);
                return;
            }

            _gameManager.RoundStarted += OnRoundStarted;
            _gameManager.PhaseChanged += OnPhaseChanged;
            _gameManager.PauseChanged += OnPauseChanged;

            if (_startWaveButton != null)
            {
                _startWaveButton.onClick.AddListener(OnStartWaveClicked);
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.RoundStarted -= OnRoundStarted;
            _gameManager.PhaseChanged -= OnPhaseChanged;
            _gameManager.PauseChanged -= OnPauseChanged;

            if (_startWaveButton != null)
            {
                _startWaveButton.onClick.RemoveListener(OnStartWaveClicked);
            }

            _gameManager = null;
        }

        private void OnRoundStarted(int round)
        {
            Refresh();
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            Refresh();
        }

        private void OnPauseChanged(bool isPaused)
        {
            Refresh();
        }

        private void OnStartWaveClicked()
        {
            if (_gameManager != null)
            {
                _gameManager.StartWave();
            }
        }

        private void Refresh()
        {
            if (_roundText != null)
            {
                _roundText.text = $"Manche {_gameManager.CurrentRound} / {_gameManager.MaxRounds}";
            }

            if (_phaseText != null)
            {
                _phaseText.text = GetPhaseLabel(_gameManager.CurrentPhase);
            }

            if (_startWaveButton != null)
            {
                _startWaveButton.gameObject.SetActive(_gameManager.CurrentPhase == GamePhase.PlacementDefense);
                _startWaveButton.interactable = !_gameManager.IsPaused;
            }
        }

        private static string GetPhaseLabel(GamePhase phase)
        {
            return phase switch
            {
                GamePhase.DrawCard => "Tirage des cartes",
                GamePhase.PlacementDefense => "Pose des défenses",
                GamePhase.WaveDefense => "Vague en cours",
                GamePhase.Victory => "Victoire !",
                GamePhase.Defeat => "Défaite",
                _ => phase.ToString()
            };
        }
    }
}