using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    // Menu principal (SCRUM-206), sur le Canvas de la scène MainMenu : Nouvelle partie, Tutoriel, Paramètres, Crédits, Quitter.
    public class MainMenu : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _tutorialButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _quitButton;

        [Tooltip("Boutons du menu, cachés pendant les paramètres et les crédits")]
        [SerializeField] private GameObject _buttons;

        [Tooltip("Tableau des meilleurs scores, caché pendant les paramètres et les crédits (facultatif)")]
        [SerializeField] private GameObject _highscores;

        [SerializeField] private SettingsMenu _settingsMenu;
        [SerializeField] private CreditsScreen _creditsScreen;

        [Header("Réglages")]
        [Tooltip("Nom de la scène de jeu lancée par « Nouvelle partie » (dans les Build Settings)")]
        [SerializeField] private string _gameScene = "Game";

        [Tooltip("Nom de la scène du tutoriel lancée par « Tutoriel » (dans les Build Settings)")]
        [SerializeField] private string _tutorialScene = "Tutorial";

        private void OnEnable()
        {
            _newGameButton.onClick.AddListener(StartNewGame);
            _tutorialButton.onClick.AddListener(StartTutorial);
            _settingsButton.onClick.AddListener(OpenSettings);
            _creditsButton.onClick.AddListener(OpenCredits);
            _quitButton.onClick.AddListener(Quit);
            _settingsMenu.Closed += OnSettingsClosed;
            _creditsScreen.Closed += OnCreditsClosed;
        }

        private void OnDisable()
        {
            _newGameButton.onClick.RemoveListener(StartNewGame);
            _tutorialButton.onClick.RemoveListener(StartTutorial);
            _settingsButton.onClick.RemoveListener(OpenSettings);
            _creditsButton.onClick.RemoveListener(OpenCredits);
            _quitButton.onClick.RemoveListener(Quit);
            _settingsMenu.Closed -= OnSettingsClosed;
            _creditsScreen.Closed -= OnCreditsClosed;
        }

        private void Start()
        {
            _settingsMenu.gameObject.SetActive(false);
            _creditsScreen.gameObject.SetActive(false);
            Select(_newGameButton);
        }

        // Une nouvelle partie repart toujours de la manche 1 : la scène est rechargée de zéro (écran de chargement, SCRUM-207)
        private void StartNewGame() => LoadScene(_gameScene);

        private void StartTutorial() => LoadScene(_tutorialScene);

        private void LoadScene(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"{name} : la scène « {sceneName} » n'est pas dans les Build Settings", this);
                return;
            }

            SceneLoader.Load(sceneName);
        }

        private void OpenSettings()
        {
            SetMenuVisible(false);
            _settingsMenu.Open();
        }

        private void OnSettingsClosed()
        {
            SetMenuVisible(true);
            Select(_settingsButton);
        }

        private void OpenCredits()
        {
            SetMenuVisible(false);
            _creditsScreen.Open();
        }

        private void OnCreditsClosed()
        {
            SetMenuVisible(true);
            Select(_creditsButton);
        }

        private void SetMenuVisible(bool isVisible)
        {
            _buttons.SetActive(isVisible);

            if (_highscores != null)
            {
                _highscores.SetActive(isVisible);
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Pour la manette
        private static void Select(Selectable selectable)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            }
        }
    }
}
