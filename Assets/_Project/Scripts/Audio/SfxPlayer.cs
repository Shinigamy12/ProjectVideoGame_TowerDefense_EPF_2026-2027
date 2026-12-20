using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Audio
{
    [DefaultExecutionOrder(-80)]
    public class SfxPlayer : MonoBehaviour
    {
        private static SfxPlayer _instance;

        [Header("Sources")]
        [Tooltip("Source des effets du jeu (Output : groupe SFX). Se fige pendant la pause")]
        [SerializeField] private AudioSource _gameSource;

        [Tooltip("Source des effets d'interface (Output : groupe SFX). Joue aussi pendant la pause")]
        [SerializeField] private AudioSource _uiSource;

        [Header("Limite")]
        [Tooltip("Délai minimal, en secondes, avant de rejouer le même son (évite 50 sons de mort au même instant)")]
        [SerializeField, Min(0f)] private float _minRepeatDelay = 0.05f;

        private readonly Dictionary<AudioClip, float> _lastPlayTimes = new();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            if (_uiSource != null)
            {
                _uiSource.ignoreListenerPause = true;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public static void Play(SoundEffect effect)
        {
            if (_instance != null)
            {
                _instance.PlayOn(_instance._gameSource, effect);
            }
        }

        public static void PlayUi(SoundEffect effect)
        {
            if (_instance != null)
            {
                _instance.PlayOn(_instance._uiSource, effect);
            }
        }

        private void PlayOn(AudioSource source, SoundEffect effect)
        {
            if (source == null || effect == null || !effect.HasClips)
            {
                return;
            }

            AudioClip key = effect.Key;
            float now = Time.unscaledTime;
            if (key != null && _lastPlayTimes.TryGetValue(key, out float lastTime) && now - lastTime < _minRepeatDelay)
            {
                return;
            }

            AudioClip clip = effect.PickClip();
            if (clip == null)
            {
                return;
            }

            if (key != null)
            {
                _lastPlayTimes[key] = now;
            }
            source.PlayOneShot(clip, effect.Volume);
        }
    }
}