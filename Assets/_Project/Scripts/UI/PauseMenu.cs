using _Project.Scripts.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
        [SerializeField] private Button _mainMenuButton;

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
            _mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }

        private void OnDisable()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.PauseChanged -= OnPauseChanged;
            _pauseAction.action.performed -= OnPausePerformed;
            _resumeButton.onClick.RemoveListener(Resume);
            _mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        }

        private void Start()
        {
            _mainMenuButton.gameObject.SetActive(!string.IsNullOrEmpty(_mainMenuScene));
            Show(_gameManager != null && _gameManager.IsPaused);
        }

        // Après la fin de partie, SetPaused ne fait rien : le menu ne s'ouvre pas
        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            _gameManager.TogglePause();
        }

        private void OnPauseChanged(bool isPaused)
        {
            Show(isPaused);
        }

        private void Show(bool isVisible)
        {
            _panel.SetActive(isVisible);

            // Sélectionne « Reprendre » pour la manette
            if (isVisible && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_resumeButton.gameObject);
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

            SceneManager.LoadScene(_mainMenuScene);
        }
    }
}
