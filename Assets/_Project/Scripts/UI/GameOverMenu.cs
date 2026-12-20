using _Project.Scripts.Core;
using _Project.Scripts.Core.Score;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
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

        [Tooltip("Champ du nom du joueur, affiché seulement quand le score entre dans les meilleurs scores")]
        [SerializeField] private TMP_InputField _nameInput;

        [Header("Textes")]
        [SerializeField] private LocalizedString _victoryText;
        [SerializeField] private LocalizedString _defeatText;
        [SerializeField] private LocalizedString _namePlaceholder;

        [Header("Réglages")]
        [Tooltip("Nom de la scène du menu principal (dans les Build Settings). Vide : le bouton est caché")]
        [SerializeField] private string _mainMenuScene;

        private GameManager _gameManager;
        private int _scoreRank = -1;
        private RectTransform _window;
        private Vector2 _windowSize;
        private float[] _childrenY;

        // Positions du prefab, pour pouvoir y revenir quand le champ de nom réapparaît
        private void Awake()
        {
            _window = (RectTransform)_replayButton.transform.parent;
            _windowSize = _window.sizeDelta;
            _childrenY = new float[_window.childCount];
            for (int i = 0; i < _window.childCount; i++)
            {
                _childrenY[i] = ((RectTransform)_window.GetChild(i)).anchoredPosition.y;
            }
        }

        private void OnEnable()
        {
            ScoreSave.Submitted += OnScoreSubmitted;
            _nameInput.onEndEdit.AddListener(SaveName);
            _replayButton.onClick.AddListener(Replay);
            _mainMenuButton.onClick.AddListener(ReturnToMainMenu);

            _gameManager = GameManager.Instance;
            if (_gameManager == null)
            {
                Debug.LogError($"{name} : GameOverMenu ne trouve pas de GameManager dans la scène", this);
                return;
            }

            _gameManager.PhaseChanged += OnPhaseChanged;
        }

        // ScoreSave.Submitted est statique : il survit au changement de scène, donc on s'en désabonne toujours,
        // même si le GameManager a déjà été détruit (déchargement de la scène)
        private void OnDisable()
        {
            ScoreSave.Submitted -= OnScoreSubmitted;
            _nameInput.onEndEdit.RemoveListener(SaveName);
            _replayButton.onClick.RemoveListener(Replay);
            _mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);

            if (_gameManager != null)
            {
                _gameManager.PhaseChanged -= OnPhaseChanged;
            }
        }

        private void Start()
        {
            _mainMenuButton.gameObject.SetActive(!string.IsNullOrEmpty(_mainMenuScene));
            _panel.SetActive(false);
            ShowNameInput(_scoreRank >= 0);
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
            SelectFirst();
        }

        // Le ScoreManager et ce menu écoutent tous deux PhaseChanged : l'ordre n'est pas garanti, d'où la sélection aux deux endroits
        private void OnScoreSubmitted(int rank)
        {
            _scoreRank = rank;
            ShowNameInput(true);
            _nameInput.text = ScoreSave.LastName;
            ((TMP_Text)_nameInput.placeholder).text = _namePlaceholder.GetLocalizedString();
            SelectFirst();
        }

        // Sans champ de nom, la fenêtre perd la place du champ (écart entre le champ et « Rejouer » dans le prefab) :
        // elle rétrécit par le haut et par le bas, ce qui est au-dessus du champ descend, ce qui est en dessous remonte
        private void ShowNameInput(bool isVisible)
        {
            _nameInput.gameObject.SetActive(isVisible);

            int nameIndex = _nameInput.transform.GetSiblingIndex();
            int replayIndex = _replayButton.transform.GetSiblingIndex();
            float removed = isVisible ? 0f : _childrenY[nameIndex] - _childrenY[replayIndex];
            _window.sizeDelta = new Vector2(_windowSize.x, _windowSize.y - removed);

            for (int i = 0; i < _childrenY.Length; i++)
            {
                if (i == nameIndex)
                {
                    continue;
                }

                var child = (RectTransform)_window.GetChild(i);
                float shift = _childrenY[i] > _childrenY[nameIndex] ? -removed / 2f : removed / 2f;
                child.anchoredPosition = new Vector2(child.anchoredPosition.x, _childrenY[i] + shift);
            }
        }

        private void SelectFirst()
        {
            if (EventSystem.current == null || !_panel.activeSelf)
            {
                return;
            }

            GameObject first = _nameInput.gameObject.activeSelf ? _nameInput.gameObject : _replayButton.gameObject;
            EventSystem.current.SetSelectedGameObject(first);
        }

        private void SaveName(string playerName)
        {
            ScoreSave.SetName(_scoreRank, playerName);
        }

        // Recharger la scène repart à la manche 1 ; le GameManager remet Time.timeScale à 1 au déchargement
        private void Replay()
        {
            SaveName(_nameInput.text);
            SceneLoader.Reload();
        }

        private void ReturnToMainMenu()
        {
            SaveName(_nameInput.text);
            if (!Application.CanStreamedLevelBeLoaded(_mainMenuScene))
            {
                Debug.LogError($"{name} : la scène « {_mainMenuScene} » n'est pas dans les Build Settings", this);
                return;
            }

            SceneLoader.Load(_mainMenuScene);
        }

        [ContextMenu("Test : afficher la victoire")]
        private void TestVictory() => _gameManager?.TriggerVictory();

        [ContextMenu("Test : afficher la défaite")]
        private void TestDefeat() => _gameManager?.TriggerDefeat();
    }
}
