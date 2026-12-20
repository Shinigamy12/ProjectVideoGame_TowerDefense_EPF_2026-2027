using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _Project.Scripts.UI
{
    // Écran de chargement (SCRUM-207), sur la racine du prefab Resources/LoadingScreen, créé par SceneLoader.
    // Fondu d'entrée, chargement en arrière-plan affiché au moins Min Display Time, une illustration tirée au hasard
    // (une autre au chargement suivant), une astuce en bas, puis fondu de sortie. Tout en temps réel : le jeu peut être en pause ou figé (fin de partie).
    public class LoadingScreen : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Groupe de tout l'écran : transparence des fondus et blocage des clics")]
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Images plein écran de l'illustration (les deux reçoivent la même)")]
        [SerializeField] private Image _illustrationBack;
        [SerializeField] private Image _illustrationFront;

        [SerializeField] private Slider _progressBar;

        [Tooltip("Sorcière qui marche au bout de la partie remplie de la barre (facultatif)")]
        [SerializeField] private Image _runner;

        [SerializeField] private TextMeshProUGUI _tipText;

        [Header("Contenu")]
        [SerializeField] private Sprite[] _illustrations;
        [SerializeField] private Sprite[] _runnerFrames;

        [Tooltip("Clés des astuces dans la table UI : une est tirée au hasard à chaque chargement")]
        [SerializeField] private string[] _tipKeys;

        [Header("Réglages")]
        [SerializeField, Min(0f)] private float _fadeDuration = 0.3f;

        [Tooltip("Durée minimale de l'écran, même si la scène est déjà chargée")]
        [SerializeField, Min(0f)] private float _minDisplayTime = 3f;

        [SerializeField, Min(0.05f)] private float _runnerFrameDuration = 0.15f;

        private const string TableName = "UI";

        // L'écran est gardé d'une scène à l'autre : il se souvient de la dernière illustration montrée
        private int _lastIllustration = -1;

        public bool IsBusy { get; private set; }

        private void Awake()
        {
            Hide();
        }

        public void Load(string sceneName)
        {
            if (IsBusy)
            {
                return;
            }

            StartCoroutine(LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            IsBusy = true;
            _group.blocksRaycasts = true;
            ShowTip();
            _lastIllustration = PickIllustration();
            SetIllustration(_illustrationBack, _lastIllustration);
            SetIllustration(_illustrationFront, _lastIllustration);
            SetProgress(0f, 0f);

            yield return Fade(0f, 1f);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            operation.allowSceneActivation = false;
            float elapsed = 0f;
            // Le chargement s'arrête à 0,9 tant que la scène n'est pas activée
            while (operation.progress < 0.9f || elapsed < _minDisplayTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float loaded = Mathf.Clamp01(operation.progress / 0.9f);
                float timed = _minDisplayTime > 0f ? Mathf.Clamp01(elapsed / _minDisplayTime) : 1f;
                SetProgress(Mathf.Min(loaded, timed), elapsed);

                yield return null;
            }

            SetProgress(1f, elapsed);
            operation.allowSceneActivation = true;
            while (!operation.isDone)
            {
                yield return null;
            }

            // Une image dans la nouvelle scène avant le fondu : ses objets sont placés
            yield return null;
            yield return Fade(1f, 0f);
            Hide();
        }

        private void Hide()
        {
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            IsBusy = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < _fadeDuration; t += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Lerp(from, to, t / _fadeDuration);
                yield return null;
            }
            _group.alpha = to;
        }

        // Au hasard, jamais la même que la dernière fois (s'il y en a plusieurs)
        private int PickIllustration()
        {
            if (_illustrations.Length <= 1 || _lastIllustration < 0)
            {
                return Random.Range(0, Mathf.Max(1, _illustrations.Length));
            }

            int next = Random.Range(0, _illustrations.Length - 1);
            return next >= _lastIllustration ? next + 1 : next;
        }

        private void SetIllustration(Image image, int index)
        {
            if (_illustrations.Length > 0)
            {
                image.sprite = _illustrations[index];
            }
        }

        private void SetProgress(float value, float time)
        {
            _progressBar.value = value;
            if (_runner == null)
            {
                return;
            }

            // La sorcière suit le bout de la barre remplie
            RectTransform fillArea = _progressBar.fillRect.parent as RectTransform;
            RectTransform runner = _runner.rectTransform;
            float width = fillArea.rect.width;
            runner.anchoredPosition = new Vector2(fillArea.anchoredPosition.x - width / 2f + width * value, runner.anchoredPosition.y);
            if (_runnerFrames.Length > 0)
            {
                _runner.sprite = _runnerFrames[(int)(time / _runnerFrameDuration) % _runnerFrames.Length];
            }
        }

        private void ShowTip()
        {
            if (_tipKeys.Length == 0)
            {
                _tipText.text = string.Empty;
                return;
            }

            string key = _tipKeys[Random.Range(0, _tipKeys.Length)];
            _tipText.text = LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key);
        }
    }
}
