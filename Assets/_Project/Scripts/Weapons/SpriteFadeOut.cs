using UnityEngine;

namespace _Project.Scripts.Weapons
{
    public class SpriteFadeOut : MonoBehaviour
    {
        [Tooltip("Durée du fondu, en secondes, à la fin de la durée de vie du visuel")]
        [SerializeField, Min(0.01f)] private float _fadeDuration = 0.6f;

        private SpriteRenderer[] _renderers;
        private float[] _baseAlphas;
        private float _fadeStart;
        private float _fadeEnd;
        private bool _started;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>();
            _baseAlphas = new float[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _baseAlphas[i] = _renderers[i].color.a;
            }
        }

        public void Begin(float lifetime)
        {
            _fadeEnd = Time.time + lifetime;
            _fadeStart = _fadeEnd - Mathf.Min(_fadeDuration, lifetime);
            _started = true;
        }

        private void Update()
        {
            if (!_started) return;

            float factor = 1f - Mathf.InverseLerp(_fadeStart, _fadeEnd, Time.time);
            for (int i = 0; i < _renderers.Length; i++)
            {
                Color color = _renderers[i].color;
                color.a = _baseAlphas[i] * factor;
                _renderers[i].color = color;
            }
        }
    }
}