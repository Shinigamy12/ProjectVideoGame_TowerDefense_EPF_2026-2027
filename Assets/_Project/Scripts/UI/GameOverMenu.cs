using _Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    // Écran de fin de partie minimal (SCRUM-80) : « Victoire » ou « Défaite », Rejouer et Menu principal,
    // pour ne plus rester bloqué sur le jeu figé. L'écran complet (score, tableau des scores) est SCRUM-149.
    public class GameOverMenu : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Fond plein écran et fenêtre, enfant de cet objet, caché pendant la partie")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _title;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _mainMenuButton;

        [Header("Textes")]
        [SerializeField] private LocalizedString _victoryText;
        [SerializeField] private LocalizedString _defeatText;

        [Header("Réglages")]
        [Tooltip("Nom de la scène du menu principal (dans les Build Settings). Vide : le bouton est caché")]
        [SerializeField] private string _mainMenuScene;

        private GameManager _gameManager;

        private void OnEnable()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager == null)
            {
                Debug.LogError($"{name} : GameOverMenu ne trouve pas de GameManager dans la scène", this);
                return;
            }

            _gameManager.PhaseChanged += OnPhaseChanged;
            _replayButton.onClick.AddListener(Replay);
            _mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }

        private void OnDisable()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.PhaseChanged -= OnPhaseChanged;
            _replayButton.onClick.RemoveListener(Replay);
            _mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        }

        private void Start()
        {
            _mainMenuButton.gameObject.SetActive(!string.IsNullOrEmpty(_mainMenuScene));
            _panel.SetActive(false);
            if (_gameManager != null && _gameManager.IsGameOver)
            {
                OnPhaseChanged(_gameManager.CurrentPhase);
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.Victory && phase != GamePhase.Defeat)
            {
                return;
            }

            _title.text = (phase == GamePhase.Victory ? _victoryText : _defeatText).GetLocalizedString();
            _panel.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_replayButton.gameObject);
            }
        }

        // Recharger la scène repart à la manche 1 ; le GameManager remet Time.timeScale à 1 au déchargement
        private void Replay()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void ReturnToMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(_mainMenuScene))
            {
                Debug.LogError($"{name} : la scène « {_mainMenuScene} » n'est pas dans les Build Settings", this);
                return;
            }

            SceneManager.LoadScene(_mainMenuScene);
        }

        [ContextMenu("Test : afficher la victoire")]
        private void TestVictory() => _gameManager?.TriggerVictory();

        [ContextMenu("Test : afficher la défaite")]
        private void TestDefeat() => _gameManager?.TriggerDefeat();
    }
}
