using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Core.Display
{
    // Un objet debout devient semi-transparent quand un autre objet est caché derrière lui à l'écran :
    // pendant la vague, la tour et les défenses quand un ennemi passe derrière ; hors de la vague, seulement la tour,
    // quand une défense (ou l'aperçu de pose) est derrière. Tous les OcclusionFader sont comparés quelques fois par seconde.
    [DefaultExecutionOrder(50)]
    public class OcclusionFader : MonoBehaviour
    {
        [Header("Rôle")]
        [Tooltip("Coché : pendant la vague, l'objet devient transparent quand un ennemi est caché derrière (tour, défenses debout)")]
        [SerializeField] private bool _canFade = true;

        [Tooltip("Coché : hors de la vague (tirage, pose), l'objet devient aussi transparent quand une défense ou l'aperçu de pose " +
                 "est caché derrière. Seulement sur la tour")]
        [SerializeField] private bool _fadeForDefenses;

        [Tooltip("Ce que l'objet compte comme quand il est caché : Defense (défenses, pièges, aperçu de pose, " +
                 "même scripts désactivés), Enemy (ennemis) ou None")]
        [SerializeField] private OcclusionKind _hiddenAs = OcclusionKind.Defense;

        [Header("Transparence")]
        [Tooltip("Opacité quand quelque chose est caché derrière")]
        [SerializeField, Range(0.05f, 1f)] private float _fadedAlpha = 0.45f;

        [Tooltip("Durée du fondu, en secondes (temps réel : marche aussi pendant le choix des cartes)")]
        [SerializeField, Min(0.01f)] private float _fadeDuration = 0.2f;

        [Tooltip("Part minimale de l'objet caché qui doit être recouverte à l'écran (0,2 = 20 %)")]
        [SerializeField, Range(0.01f, 1f)] private float _minOverlap = 0.2f;

        // Nombre de tests par seconde, partagé par tous les objets
        private const float CheckInterval = 0.1f;
        // Écart minimal vers le nord pour être « derrière », en cases
        private const float DepthMargin = 0.05f;

        private static readonly List<OcclusionFader> All = new List<OcclusionFader>();
        private static float _nextCheckTime;
        private static Camera _camera;

        private SpriteRenderer[] _renderers;
        private float[] _baseAlpha;
        private float _alpha = 1f;
        private bool _isOccluding;
        private Rect _screenRect;
        private bool _hasScreenRect;

        public bool IsOccluding => _isOccluding;

        // Entrée en mode Play sans rechargement du domaine : la liste ne doit pas garder les objets de la partie précédente
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            _nextCheckTime = 0f;
            _camera = null;
        }

        // Awake et pas OnEnable : l'aperçu du mode construction désactive ses scripts, il doit quand même compter
        private void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _baseAlpha = new float[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _baseAlpha[i] = _renderers[i].color.a;
            }

            All.Add(this);
        }

        private void OnDestroy()
        {
            All.Remove(this);
        }

        private void OnDisable()
        {
            // Un objet désactivé ne doit pas rester transparent
            _isOccluding = false;
            if (_canFade)
            {
                SetAlpha(1f);
            }
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextCheckTime)
            {
                _nextCheckTime = Time.unscaledTime + CheckInterval;
                CheckAll();
            }

            if (!_canFade)
            {
                return;
            }

            float target = _isOccluding ? _fadedAlpha : 1f;
            if (!Mathf.Approximately(_alpha, target))
            {
                float step = (1f - _fadedAlpha) * Time.unscaledDeltaTime / _fadeDuration;
                SetAlpha(Mathf.MoveTowards(_alpha, target, step));
            }
        }

        private static void CheckAll()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null) return;
            }

            foreach (OcclusionFader fader in All)
            {
                fader.UpdateScreenRect();
            }

            // Sans GameManager (scène de test), les deux règles s'appliquent
            GameManager gameManager = GameManager.Instance;
            bool hasManager = gameManager != null;
            bool isWave = hasManager && gameManager.CurrentPhase == GamePhase.WaveDefense;

            foreach (OcclusionFader occluder in All)
            {
                if (!occluder._canFade || !occluder.isActiveAndEnabled || !occluder._hasScreenRect)
                {
                    occluder._isOccluding = false;
                    continue;
                }

                bool watchEnemies = isWave || !hasManager;
                bool watchDefenses = occluder._fadeForDefenses && (!isWave || !hasManager);
                occluder._isOccluding = (watchEnemies || watchDefenses) && occluder.HidesSomething(watchEnemies, watchDefenses);
            }
        }

        private bool HidesSomething(bool watchEnemies, bool watchDefenses)
        {
            float depth = transform.position.z;
            foreach (OcclusionFader target in All)
            {
                bool isWatched = (target._hiddenAs == OcclusionKind.Enemy && watchEnemies) || (target._hiddenAs == OcclusionKind.Defense && watchDefenses);
                if (target == this || !isWatched || !target._hasScreenRect || !target.gameObject.activeInHierarchy)
                {
                    continue;
                }

                // Derrière = plus au nord, donc plus loin de la caméra inclinée
                if (target.transform.position.z <= depth + DepthMargin || target.transform.IsChildOf(transform))
                {
                    continue;
                }

                Rect other = target._screenRect;
                float width = Mathf.Min(_screenRect.xMax, other.xMax) - Mathf.Max(_screenRect.xMin, other.xMin);
                float height = Mathf.Min(_screenRect.yMax, other.yMax) - Mathf.Max(_screenRect.yMin, other.yMin);
                float area = other.width * other.height;
                if (width > 0f && height > 0f && area > 0f && width * height / area >= _minOverlap)
                {
                    return true;
                }
            }

            return false;
        }

        // Rectangle à l'écran qui contient tous les sprites visibles de l'objet
        private void UpdateScreenRect()
        {
            _hasScreenRect = false;
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (SpriteRenderer spriteRenderer in _renderers)
            {
                if (spriteRenderer == null || !spriteRenderer.enabled || !spriteRenderer.gameObject.activeInHierarchy || spriteRenderer.sprite == null)
                {
                    continue;
                }

                // Les 4 coins du sprite lui-même : la boîte englobante d'un sprite incliné serait trop haute à l'écran
                Bounds local = spriteRenderer.sprite.bounds;
                Transform spriteTransform = spriteRenderer.transform;
                for (int corner = 0; corner < 4; corner++)
                {
                    var point = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x, (corner & 2) == 0 ? local.min.y : local.max.y, 0f);
                    Vector3 screen = _camera.WorldToScreenPoint(spriteTransform.TransformPoint(point));
                    minX = Mathf.Min(minX, screen.x); maxX = Mathf.Max(maxX, screen.x);
                    minY = Mathf.Min(minY, screen.y); maxY = Mathf.Max(maxY, screen.y);
                }

                _hasScreenRect = true;
            }

            if (_hasScreenRect)
            {
                _screenRect = Rect.MinMaxRect(minX, minY, maxX, maxY);
            }
        }

        // Garde l'opacité propre à chaque sprite : seule la part due à la transparence change
        private void SetAlpha(float alpha)
        {
            _alpha = alpha;
            if (_renderers == null) return;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                Color color = _renderers[i].color;
                color.a = _baseAlpha[i] * alpha;
                _renderers[i].color = color;
            }
        }
    }
}
