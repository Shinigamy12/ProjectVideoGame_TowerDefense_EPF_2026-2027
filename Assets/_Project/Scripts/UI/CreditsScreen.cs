using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    // Écran de crédits du menu principal : le texte défile de bas en haut, en boucle.
    // Flèches et stick pour accélérer ou revenir en arrière, molette pour avancer par crans, Échap pour fermer.
    public class CreditsScreen : MonoBehaviour
    {
        public event Action Closed;

        [Header("Références")]
        [SerializeField] private CreditsData _data;
        [SerializeField] private TextMeshProUGUI _text;

        [Tooltip("Zone visible, avec un RectMask2D")]
        [SerializeField] private RectTransform _viewport;

        [Tooltip("Objet qui défile : ancré en haut du viewport, pivot en haut, parent du texte")]
        [SerializeField] private RectTransform _content;

        [SerializeField] private Button _backButton;

        [Header("Commandes")]
        [Tooltip("Action UI/Cancel de GameInputActions (Échap, B)")]
        [SerializeField] private InputActionReference _cancelAction;

        [Tooltip("Action UI/Navigate de GameInputActions (flèches, stick)")]
        [SerializeField] private InputActionReference _navigateAction;

        [Tooltip("Action UI/ScrollWheel de GameInputActions (molette)")]
        [SerializeField] private InputActionReference _scrollAction;

        [Header("Défilement")]
        [Tooltip("Vitesse normale, en pixels par seconde")]
        [SerializeField, Min(1f)] private float _scrollSpeed = 70f;

        [Tooltip("Vitesse multipliée quand on pousse les flèches ou le stick (vers le bas : plus vite, vers le haut : en arrière)")]
        [SerializeField, Min(1f)] private float _fastMultiplier = 6f;

        [Tooltip("Pixels avancés par cran de molette")]
        [SerializeField, Min(1f)] private float _wheelStep = 90f;

        private const string Table = "UI";

        // Distance parcourue depuis le début : 0 = le haut du texte est au bas du viewport
        private float _offset;
        private float _contentHeight;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            _backButton.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            EnableAction(_cancelAction);
            EnableAction(_navigateAction);
            EnableAction(_scrollAction);

            if (_cancelAction != null)
            {
                _cancelAction.action.performed += OnCancelPerformed;
            }
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

            if (_cancelAction != null)
            {
                _cancelAction.action.performed -= OnCancelPerformed;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Rebuild();
            _offset = 0f;
            ApplyOffset();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_backButton.gameObject);
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void Update()
        {
            float speed = _scrollSpeed;

            if (_navigateAction != null)
            {
                float vertical = _navigateAction.action.ReadValue<Vector2>().y;

                // Bas : plus vite ; haut : en arrière
                if (vertical < -0.3f)
                {
                    speed *= _fastMultiplier;
                }
                else if (vertical > 0.3f)
                {
                    speed *= -_fastMultiplier;
                }
            }

            _offset += speed * Time.unscaledDeltaTime;

            if (_scrollAction != null)
            {
                float wheel = _scrollAction.action.ReadValue<Vector2>().y;

                // Molette vers soi : on avance
                if (!Mathf.Approximately(wheel, 0f))
                {
                    _offset -= Mathf.Sign(wheel) * _wheelStep;
                }
            }

            ApplyOffset();
        }

        // Boucle : quand le bas du texte sort par le haut, il revient par le bas, et inversement
        private void ApplyOffset()
        {
            float viewportHeight = _viewport.rect.height;
            float loop = viewportHeight + _contentHeight;

            if (loop > 0f)
            {
                _offset = Mathf.Repeat(_offset, loop);
            }

            _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, _offset - viewportHeight);
        }

        private void Rebuild()
        {
            _text.text = BuildText();
            _text.ForceMeshUpdate();
            _contentHeight = _text.GetPreferredValues(_text.text, _content.rect.width, 0f).y;
            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _contentHeight);
        }

        private string BuildText()
        {
            if (_data == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(_data.Header))
            {
                builder.Append("<size=140%><b>").Append(_data.Header.Trim()).Append("</b></size>\n\n\n");
            }

            foreach (CreditsData.Section section in _data.Sections)
            {
                builder.Append("<size=125%><b>").Append(Localize(section.TitleKey)).Append("</b></size>\n\n");

                foreach (CreditsData.Entry entry in section.Entries)
                {
                    builder.Append(entry.Name).Append('\n');

                    if (!string.IsNullOrWhiteSpace(entry.Detail))
                    {
                        builder.Append("<size=78%><i>").Append(entry.Detail.Trim()).Append("</i></size>\n");
                    }

                    builder.Append('\n');
                }

                builder.Append("\n");
            }

            return builder.ToString().TrimEnd();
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

        private void OnLocaleChanged(Locale locale)
        {
            if (IsOpen)
            {
                Rebuild();
                ApplyOffset();
            }
        }

        private void OnCancelPerformed(InputAction.CallbackContext context) => Close();

        private static void EnableAction(InputActionReference reference)
        {
            if (reference != null && !reference.action.enabled)
            {
                reference.action.Enable();
            }
        }
    }
}
