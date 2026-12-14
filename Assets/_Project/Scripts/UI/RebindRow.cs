using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using _Project.Scripts.Core.Settings;

namespace _Project.Scripts.UI
{
    // Une ligne de l'onglet Commandes (SCRUM-206) : une action, sa touche clavier / souris et son bouton de manette.
    // Clic sur une touche : on attend la nouvelle (Échap annule). Sans touche pour cet appareil, le bouton affiche « — » et reste grisé.
    public class RebindRow : MonoBehaviour
    {
        // Vrai pendant l'attente d'une touche et juste après : le menu pause ignore alors Échap
        // (l'Échap qui annule ne doit pas aussi fermer le menu). Temps réel : le jeu est figé pendant la pause.
        public static bool IsAnyRebinding => _isRebinding || Time.unscaledTime < _rebindEndTime + 0.2f;

        private static bool _isRebinding;
        private static float _rebindEndTime = float.NegativeInfinity;

        // Le projet démarre sans recharger les scripts : remise à zéro à chaque lancement du mode Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _isRebinding = false;
            _rebindEndTime = float.NegativeInfinity;
        }

        public event Action Rebound;

        [Header("Action")]
        [SerializeField] private InputActionReference _action;

        [Tooltip("Partie d'un composite (up, down, left, right pour le déplacement). Vide : action simple")]
        [SerializeField] private string _compositePart;

        [Header("Références")]
        [SerializeField] private Button _keyboardButton;
        [SerializeField] private TextMeshProUGUI _keyboardText;
        [SerializeField] private Button _gamepadButton;
        [SerializeField] private TextMeshProUGUI _gamepadText;

        private InputActionRebindingExtensions.RebindingOperation _operation;

        private void OnEnable()
        {
            _keyboardButton.onClick.AddListener(RebindKeyboard);
            _gamepadButton.onClick.AddListener(RebindGamepad);
            Refresh();
        }

        private void OnDisable()
        {
            _keyboardButton.onClick.RemoveListener(RebindKeyboard);
            _gamepadButton.onClick.RemoveListener(RebindGamepad);
            CancelRebind();
        }

        public void Refresh()
        {
            Show(_keyboardButton, _keyboardText, FindBinding(true));
            Show(_gamepadButton, _gamepadText, FindBinding(false));
        }

        private void Show(Button button, TextMeshProUGUI text, int bindingIndex)
        {
            button.interactable = bindingIndex >= 0;
            text.text = bindingIndex >= 0 ? _action.action.GetBindingDisplayString(bindingIndex) : "—";
        }

        // Première touche de l'appareil, d'après le chemin de la touche (les groupes du fichier d'actions ne sont pas tous remplis)
        private int FindBinding(bool isKeyboard)
        {
            var bindings = _action.action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                InputBinding binding = bindings[i];
                if (binding.isComposite)
                {
                    continue;
                }

                bool isPart = !string.IsNullOrEmpty(_compositePart);
                if (binding.isPartOfComposite != isPart || (isPart && !string.Equals(binding.name, _compositePart, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                string path = binding.effectivePath ?? string.Empty;
                bool isKeyboardPath = path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>");
                bool isGamepadPath = path.StartsWith("<Gamepad>");
                if (isKeyboard ? isKeyboardPath : isGamepadPath)
                {
                    return i;
                }
            }

            return -1;
        }

        private void RebindKeyboard()
        {
            StartRebind(FindBinding(true), _keyboardText, true);
        }

        private void RebindGamepad()
        {
            StartRebind(FindBinding(false), _gamepadText, false);
        }

        private void StartRebind(int bindingIndex, TextMeshProUGUI text, bool isKeyboard)
        {
            if (bindingIndex < 0 || _isRebinding)
            {
                return;
            }

            _isRebinding = true;
            text.text = "...";
            InputAction action = _action.action;
            bool wasEnabled = action.enabled;
            action.Disable();

            _operation = action.PerformInteractiveRebinding(bindingIndex)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Pointer>")
                .OnMatchWaitForAnother(0.1f);

            if (isKeyboard)
            {
                _operation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
            }
            else
            {
                _operation.WithControlsHavingToMatchPath("<Gamepad>");
            }

            _operation
                .OnComplete(_ => Finish(action, wasEnabled, true))
                .OnCancel(_ => Finish(action, wasEnabled, false))
                .Start();
        }

        private void Finish(InputAction action, bool wasEnabled, bool isSaved)
        {
            _operation?.Dispose();
            _operation = null;
            if (wasEnabled)
            {
                action.Enable();
            }

            if (isSaved)
            {
                GameSettings.SaveBindings();
                Rebound?.Invoke();
            }

            Refresh();
            _isRebinding = false;
            _rebindEndTime = Time.unscaledTime;
        }

        private void CancelRebind()
        {
            if (_operation != null)
            {
                _operation.Cancel();
            }
        }
    }
}
