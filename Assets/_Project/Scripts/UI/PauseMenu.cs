using _Project.Scripts.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    // Menu pause (SCRUM-148), sur la racine du prefab PauseMenu (Canvas au-dessus du reste de l'interface).
    // L'action Pause (Échap, Start) met en pause ou reprend. Le menu suit PauseChanged : il s'affiche aussi pour une pause lancée ailleurs.
    public class PauseMenu : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Action Pause de GameInputActions (Échap, Start)")]
        [SerializeField] private InputActionReference _pauseAction;

        [Tooltip("Fond plein écran et fenêtre du menu, enfant de cet objet, caché hors de la pause")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _mainMenuButton;

        [Tooltip("Fenêtre du menu, cachée pendant les paramètres")]
        [SerializeField] private GameObject _window;

        [Tooltip("Panneau des paramètres (SCRUM-206), enfant de Panel")]
        [SerializeField] private SettingsMenu _settingsMenu;

        [Header("Réglages")]
        [Tooltip("Nom de la scène du menu principal (dans les Build Settings). Vide : le bouton « Retour au menu » est caché")]
        [SerializeField] private string _mainMenuScene;

        private GameManager _gameManager;

        private void OnEnable()
        {
            // GameManager s'exécute avant les autres scripts : Instance existe déjà
            _gameManager = GameManager.Instance;
            if (_gameManager == null)
            {
                Debug.LogError($"{name} : PauseMenu ne trouve pas de GameManager dans la scène", this);
                return;
            }

            _gameManager.PauseChanged += OnPauseChanged;
            _pauseAction.action.performed += OnPausePerformed;
            _resumeButton.onClick.AddListener(Resume);
            _settingsButton.onClick.AddListener(OpenSettings);
            _mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            _settingsMenu.Closed += OnSettingsClosed;
        }

        private void OnDisable()
        {
            // Au déchargement de la scène, le GameManager peut être détruit avant ce menu : « == null » serait vrai
            // et l'action Pause (qui survit à la scène) garderait ce menu détruit abonné.
            if (ReferenceEquals(_gameManager, null))
            {
                return;
            }

            _gameManager.PauseChanged -= OnPauseChanged;
            _pauseAction.action.performed -= OnPausePerformed;
            _resumeButton.onClick.RemoveListener(Resume);
            _settingsButton.onClick.RemoveListener(OpenSettings);
            _mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
            _settingsMenu.Closed -= OnSettingsClosed;
        }

        private void Start()
        {
            _mainMenuButton.gameObject.SetActive(!string.IsNullOrEmpty(_mainMenuScene));
            Show(_gameManager != null && _gameManager.IsPaused);
        }

        // Après la fin de partie, SetPaused ne fait rien : le menu ne s'ouvre pas.
        // Paramètres ouverts : Échap les ferme et revient au menu pause. Pendant l'attente d'une touche : ignoré.
        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            if (RebindRow.IsAnyRebinding)
            {
                return;
            }

            if (_settingsMenu.IsOpen)
            {
                _settingsMenu.Close();
                return;
            }

            _gameManager.TogglePause();
        }

        private void OnPauseChanged(bool isPaused)
        {
            Show(isPaused);
        }

        private void Show(bool isVisible)
        {
            _panel.SetActive(isVisible);
            _window.SetActive(true);
            _settingsMenu.gameObject.SetActive(false);

            // Sélectionne « Reprendre » pour la manette
            if (isVisible && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_resumeButton.gameObject);
            }
        }

        private void OpenSettings()
        {
            _window.SetActive(false);
            _settingsMenu.Open();
        }

        private void OnSettingsClosed()
        {
            _window.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_settingsButton.gameObject);
            }
        }

        private void Resume()
        {
            _gameManager.SetPaused(false);
        }

        // Le GameManager remet Time.timeScale à 1 quand la scène est déchargée
        private void ReturnToMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(_mainMenuScene))
            {
                Debug.LogError($"{name} : la scène « {_mainMenuScene} » n'est pas dans les Build Settings", this);
                return;
            }

            SceneLoader.Load(_mainMenuScene);
        }
    }
}
