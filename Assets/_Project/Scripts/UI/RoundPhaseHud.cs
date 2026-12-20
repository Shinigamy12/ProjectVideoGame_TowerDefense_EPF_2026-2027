using _Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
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

        [Tooltip("Texte du bouton « Lancer la vague ». Facultatif")]
        [SerializeField] private TextMeshProUGUI _startWaveLabel;

        [Header("Icône de la phase (facultatif)")]
        [SerializeField] private Image _phaseIcon;
        [SerializeField] private Sprite _drawIcon;
        [SerializeField] private Sprite _placementIcon;
        [Tooltip("Aussi affichée à la victoire et à la défaite")]
        [SerializeField] private Sprite _waveIcon;

        private const string Table = "UI";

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
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

            if (_startWaveButton != null)
            {
                _startWaveButton.onClick.AddListener(OnStartWaveClicked);
            }

            Refresh();
        }

        private void OnDisable()
        {
            // Au déchargement de la scène, le GameManager peut être détruit avant ce HUD : « == null » serait vrai
            // et SelectedLocaleChanged (qui survit à la scène) garderait ce HUD détruit abonné.
            if (ReferenceEquals(_gameManager, null))
            {
                return;
            }

            _gameManager.RoundStarted -= OnRoundStarted;
            _gameManager.PhaseChanged -= OnPhaseChanged;
            _gameManager.PauseChanged -= OnPauseChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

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

        private void OnLocaleChanged(Locale locale)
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
                _roundText.text = Localize("hud.round", _gameManager.CurrentRound, _gameManager.MaxRounds);
            }

            if (_phaseText != null)
            {
                _phaseText.text = Localize(GetPhaseKey(_gameManager.CurrentPhase));
            }

            if (_phaseIcon != null)
            {
                Sprite icon = GetPhaseIcon(_gameManager.CurrentPhase);
                _phaseIcon.sprite = icon;
                _phaseIcon.enabled = icon != null;
            }

            if (_startWaveLabel != null)
            {
                _startWaveLabel.text = Localize("hud.start_wave");
            }

            if (_startWaveButton != null)
            {
                _startWaveButton.gameObject.SetActive(_gameManager.CurrentPhase == GamePhase.PlacementDefense);
                _startWaveButton.interactable = !_gameManager.IsPaused;
            }
        }

        private static string GetPhaseKey(GamePhase phase)
        {
            return phase switch
            {
                GamePhase.DrawCard => "hud.phase.draw",
                GamePhase.PlacementDefense => "hud.phase.placement",
                GamePhase.WaveDefense => "hud.phase.wave",
                GamePhase.Victory => "hud.phase.victory",
                GamePhase.Defeat => "hud.phase.defeat",
                _ => phase.ToString()
            };
        }

        private Sprite GetPhaseIcon(GamePhase phase)
        {
            return phase switch
            {
                GamePhase.DrawCard => _drawIcon,
                GamePhase.PlacementDefense => _placementIcon,
                _ => _waveIcon
            };
        }

        private static string Localize(string key, params object[] arguments)
        {
            string value = LocalizationSettings.StringDatabase.GetLocalizedString(Table, key, arguments);
            return string.IsNullOrEmpty(value) ? key : value;
        }
    }
}