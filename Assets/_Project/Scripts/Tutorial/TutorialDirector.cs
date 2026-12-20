using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using _Project.Scripts.Cards;
using _Project.Scripts.Cards.Choice;
using _Project.Scripts.Cards.Defenses;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Placement;
using _Project.Scripts.Player;
using _Project.Scripts.UI;
using _Project.Scripts.Weapons;

namespace _Project.Scripts.Tutorial
{
    // Guide de la scène Tutorial : affiche les étapes dans l'ordre, au bon moment de la partie,
    // et gère la fin (victoire ou tour détruite) à la place de l'écran de fin habituel.
    public class TutorialDirector : MonoBehaviour
    {
        [Header("Étapes, dans l'ordre")]
        [SerializeField] private List<TutorialStep> _steps = new List<TutorialStep>();

        [Header("Jeu")]
        [SerializeField] private CardChoiceScreen _cardScreen;
        [SerializeField] private PlayerMovement _player;
        [SerializeField] private WeaponInventory _weapons;

        [Tooltip("Composant qui implémente IBuildingPlacer (BuildingPlacer, sur la grille)")]
        [SerializeField] private MonoBehaviour _buildingPlacer;

        [SerializeField] private DefenseInventory _defenses;

        [Tooltip("Action Player/Attack de GameInputActions")]
        [SerializeField] private InputActionReference _attackAction;

        [Header("Interface")]
        [Tooltip("Racine de l'interface du tutoriel, cachée quand aucun message n'est affiché")]
        [SerializeField] private GameObject _root;

        [Tooltip("Fond sombre qui bloque les clics vers le jeu pendant une explication")]
        [SerializeField] private GameObject _blocker;

        [SerializeField] private RectTransform _window;
        [SerializeField] private CanvasGroup _windowGroup;
        [SerializeField] private VerticalLayoutGroup _windowLayout;
        [SerializeField] private TextMeshProUGUI _text;

        [Tooltip("Ligne des boutons, cachée pour un objectif")]
        [SerializeField] private GameObject _buttonsRow;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TextMeshProUGUI _nextLabel;
        [SerializeField] private Button _primaryButton;
        [SerializeField] private TextMeshProUGUI _primaryLabel;
        [SerializeField] private Button _secondaryButton;
        [SerializeField] private TextMeshProUGUI _secondaryLabel;

        [Header("Fin du tutoriel")]
        [Tooltip("Scène lancée par « Jouer une partie » (dans les Build Settings)")]
        [SerializeField] private string _gameScene = "Game";

        [Tooltip("Scène lancée par « Menu principal » (dans les Build Settings)")]
        [SerializeField] private string _menuScene = "MainMenu";

        [Header("Réglages")]
        [Tooltip("Temps de déplacement, en secondes, qui valide l'étape « Move »")]
        [SerializeField, Min(0f)] private float _moveDuration = 0.8f;

        [Tooltip("Temps de tir, en secondes, qui valide l'étape « Attack »")]
        [SerializeField, Min(0f)] private float _attackDuration = 0.3f;

        [SerializeField, Min(200f)] private float _explanationWidth = 760f;
        [SerializeField, Min(10f)] private float _explanationFontSize = 28f;

        [Tooltip("Un objectif reste petit pour ne pas cacher le jeu")]
        [SerializeField, Min(200f)] private float _objectiveWidth = 440f;
        [SerializeField, Min(10f)] private float _objectiveFontSize = 24f;

        [Tooltip("Distance au bord de l'écran pour les positions Top, Bottom, Left et TopLeft")]
        [SerializeField] private Vector2 _edgeOffset = new Vector2(24f, 130f);

        private const string Table = "UI";

        private GameManager _gameManager;
        private IBuildingPlacer _placer;
        private int _index;
        private bool _isShowing;
        private bool _hasEnded;
        private bool _isVictory;
        private string _messageKey;

        // Progression de l'étape affichée
        private bool _cardPicked;
        private bool _weaponSwitched;
        private bool _defenseBuilt;
        private float _moveTime;
        private float _attackTime;

        private TutorialStep Current => _index < _steps.Count ? _steps[_index] : null;

        private void Awake()
        {
            _placer = _buildingPlacer as IBuildingPlacer;
            if (_buildingPlacer != null && _placer == null)
            {
                Debug.LogError($"{name} : le champ Building Placer doit implémenter IBuildingPlacer", this);
            }

            _nextButton.onClick.AddListener(OnNextClicked);
            _primaryButton.onClick.AddListener(OnPrimaryClicked);
            _secondaryButton.onClick.AddListener(OnSecondaryClicked);
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager != null)
            {
                _gameManager.PhaseChanged += OnPhaseChanged;
                _gameManager.SetTutorialRunning(true);
            }

            if (_cardScreen != null) _cardScreen.CardPicked += OnCardPicked;
            if (_weapons != null) _weapons.ActiveWeaponChanged += OnActiveWeaponChanged;
            if (_placer != null) _placer.DefenseBuilt += OnDefenseBuilt;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            if (_gameManager != null)
            {
                _gameManager.PhaseChanged -= OnPhaseChanged;
                _gameManager.SetTutorialFrozen(false);
                _gameManager.SetTutorialRunning(false);
            }

            if (_cardScreen != null) _cardScreen.CardPicked -= OnCardPicked;
            if (_weapons != null) _weapons.ActiveWeaponChanged -= OnActiveWeaponChanged;
            if (_placer != null) _placer.DefenseBuilt -= OnDefenseBuilt;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void Update()
        {
            TutorialStep step = Current;
            if (_hasEnded || _gameManager == null || step == null)
            {
                return;
            }

            if (!_isShowing)
            {
                if (IsPassed(step))
                {
                    _index++;
                }
                else if (CanShow(step))
                {
                    Show(step);
                }

                return;
            }

            // Une explication attend « Suivant » ; un objectif passe quand l'action est faite, ou quand la partie l'a dépassé
            if (step.Kind == TutorialStepKind.Objective && (IsGoalDone(step) || IsPassed(step)))
            {
                Hide();
                _index++;
            }
        }

        private bool CanShow(TutorialStep step)
        {
            if (_gameManager.IsGameOver)
            {
                return false;
            }

            bool isRightRound = step.Round == 0 || _gameManager.CurrentRound == step.Round;
            bool isRightPhase = !step.WaitForPhase || _gameManager.CurrentPhase == step.Phase;
            bool isCardScreenReady = !step.WaitForCardScreen || (_cardScreen != null && _cardScreen.IsOpen);
            return isRightRound && isRightPhase && isCardScreenReady;
        }

        // Le joueur est allé plus vite que le guide : l'étape n'a plus de sens
        private bool IsPassed(TutorialStep step)
        {
            int round = _gameManager.CurrentRound;
            if (step.Round > 0 && round > step.Round)
            {
                return true;
            }

            bool isSameRound = step.Round == 0 || round == step.Round;
            return step.WaitForPhase && isSameRound && PhaseOrder(_gameManager.CurrentPhase) > PhaseOrder(step.Phase);
        }

        private bool IsGoalDone(TutorialStep step)
        {
            switch (step.Goal)
            {
                case TutorialGoal.CardPicked:
                    return _cardPicked;

                case TutorialGoal.Move:
                    if (_player != null && _player.IsMoving)
                    {
                        _moveTime += Time.deltaTime;
                    }

                    return _player == null || _moveTime >= _moveDuration;

                case TutorialGoal.Attack:
                    if (_attackAction != null && _attackAction.action.IsPressed() && !_gameManager.IsGameplayFrozen)
                    {
                        _attackTime += Time.deltaTime;
                    }

                    return _attackAction == null || _attackTime >= _attackDuration;

                case TutorialGoal.SwitchWeapon:
                    return _weaponSwitched || !HasSideWeapon();

                case TutorialGoal.BuildDefense:
                    bool hasNothingToBuild = _defenses != null && _defenses.Cards.Count == 0 && (_placer == null || !_placer.IsBuilding);
                    return _defenseBuilt || hasNothingToBuild;

                case TutorialGoal.ReachPhase:
                    return PhaseOrder(_gameManager.CurrentPhase) >= PhaseOrder(step.GoalPhase);

                default:
                    return true;
            }
        }

        private bool HasSideWeapon()
        {
            if (_weapons == null)
            {
                return false;
            }

            for (int slot = 1; slot < 4; slot++)
            {
                if (_weapons.GetWeapon(slot) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void Show(TutorialStep step)
        {
            _isShowing = true;
            _cardPicked = false;
            _weaponSwitched = false;
            _defenseBuilt = false;
            _moveTime = 0f;
            _attackTime = 0f;

            bool isExplanation = step.Kind == TutorialStepKind.Explanation;
            ShowWindow(step.MessageKey, step.Position, isExplanation);
            _buttonsRow.SetActive(isExplanation);
            _nextButton.gameObject.SetActive(isExplanation);
            _primaryButton.gameObject.SetActive(false);
            _secondaryButton.gameObject.SetActive(false);

            if (isExplanation)
            {
                _gameManager.SetTutorialFrozen(true);
                Select(_nextButton);
            }
        }

        private void ShowWindow(string key, TutorialMessagePosition position, bool isBlocking)
        {
            _root.SetActive(true);
            _blocker.SetActive(isBlocking);

            // Un objectif laisse passer les clics vers le jeu
            _windowGroup.blocksRaycasts = isBlocking;
            _messageKey = key;
            RefreshTexts();

            _text.fontSize = isBlocking ? _explanationFontSize : _objectiveFontSize;
            _windowLayout.padding = isBlocking ? new RectOffset(48, 48, 36, 36) : new RectOffset(26, 26, 18, 18);
            Place(position, isBlocking ? _explanationWidth : _objectiveWidth);
        }

        private void Hide()
        {
            _isShowing = false;
            _root.SetActive(false);
            _gameManager.SetTutorialFrozen(false);
        }

        private void Place(TutorialMessagePosition position, float width)
        {
            Vector2 anchor;
            Vector2 offset;
            switch (position)
            {
                case TutorialMessagePosition.Top:
                    anchor = new Vector2(0.5f, 1f);
                    offset = new Vector2(0f, -_edgeOffset.y);
                    break;
                case TutorialMessagePosition.Bottom:
                    anchor = new Vector2(0.5f, 0f);
                    offset = new Vector2(0f, _edgeOffset.y);
                    break;
                case TutorialMessagePosition.Left:
                    anchor = new Vector2(0f, 0.5f);
                    offset = new Vector2(_edgeOffset.x, 0f);
                    break;
                case TutorialMessagePosition.TopLeft:
                    anchor = new Vector2(0f, 1f);
                    offset = new Vector2(_edgeOffset.x, -_edgeOffset.y);
                    break;
                default:
                    anchor = new Vector2(0.5f, 0.5f);
                    offset = Vector2.zero;
                    break;
            }

            _window.anchorMin = anchor;
            _window.anchorMax = anchor;
            _window.pivot = anchor;
            _window.anchoredPosition = offset;
            _window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        private void OnNextClicked()
        {
            if (!_isShowing || _hasEnded)
            {
                return;
            }

            Hide();
            _index++;
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.Victory && phase != GamePhase.Defeat)
            {
                return;
            }

            if (_isShowing)
            {
                Hide();
            }

            _hasEnded = true;
            _isVictory = phase == GamePhase.Victory;
            ShowWindow(_isVictory ? "tuto.end.victory" : "tuto.end.defeat", TutorialMessagePosition.Center, true);
            _buttonsRow.SetActive(true);
            _nextButton.gameObject.SetActive(false);
            _primaryButton.gameObject.SetActive(true);
            _secondaryButton.gameObject.SetActive(true);
            Select(_primaryButton);
        }

        // Victoire : une vraie partie ; tour détruite : le tutoriel recommence
        private void OnPrimaryClicked()
        {
            if (_isVictory)
            {
                SceneLoader.Load(_gameScene);
            }
            else
            {
                SceneLoader.Reload();
            }
        }

        private void OnSecondaryClicked() => SceneLoader.Load(_menuScene);

        private void RefreshTexts()
        {
            _text.text = Localize(_messageKey);
            _nextLabel.text = Localize("tuto.next");
            _primaryLabel.text = Localize(_isVictory ? "tuto.play_game" : "tuto.restart");
            _secondaryLabel.text = Localize("pause.main_menu");
        }

        private void OnLocaleChanged(Locale locale)
        {
            if (_root.activeSelf)
            {
                RefreshTexts();
            }
        }

        private void OnCardPicked(CardData card) => _cardPicked = true;
        private void OnActiveWeaponChanged(int slot, Weapon weapon) => _weaponSwitched = true;
        private void OnDefenseBuilt(GameObject defense) => _defenseBuilt = true;

        private static int PhaseOrder(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.DrawCard: return 0;
                case GamePhase.PlacementDefense: return 1;
                case GamePhase.WaveDefense: return 2;
                default: return 3;
            }
        }

        private static string Localize(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            string value = LocalizationSettings.StringDatabase.GetLocalizedString(Table, key);
            return string.IsNullOrEmpty(value) ? key : value;
        }

        private static void Select(Selectable selectable)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            }
        }
    }
}
