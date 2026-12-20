using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _Project.Scripts.Audio
{
    [Serializable]
    public class SoundEffect
    {
        [Tooltip("Variantes du son : une est tirée au hasard à chaque lecture")]
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

        [Tooltip("Volume de ce son, de 0 à 1")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        public float Volume => _volume;
        public bool HasClips => _clips != null && _clips.Length > 0;
        public AudioClip Key => HasClips ? _clips[0] : null;

        public AudioClip PickClip()
        {
            if (!HasClips)
            {
                return null;
            }

            return _clips[Random.Range(0, _clips.Length)];
        }
    }
}