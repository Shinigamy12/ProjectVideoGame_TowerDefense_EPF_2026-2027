using System;
using _Project.Scripts.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace _Project.Scripts.Audio
{
    public class AudioManager : MonoBehaviour
    {
        private const string MasterVolumeParameter = "MasterVolume";
        private const string MusicVolumeParameter = "MusicVolume";
        private const string SfxVolumeParameter = "SfxVolume";
        
        private const float MinVolume = 0.0001f;
        private const float DefaultVolume = 1f;

        [Header("Mixer")]
        [Tooltip("Audio Mixer du jeu, avec les volumes Master, Music et Sfx exposés")]
        [SerializeField] private AudioMixer _mixer;
        
        [Header("Références")]
        [Tooltip("GameManager de la scène, dont on écoute les changements de phase et la pause")]
        [SerializeField] private GameManager _gameManager;

        [Tooltip("Source de la musique, branchée sur le groupe Music du Mixer")]
        [SerializeField] private AudioSource _musicSource;

        [Tooltip("Source des effets globaux, branchée sur le groupe SFX du Mixer")]
        [SerializeField] private AudioSource _sfxSource;

        [Header("Musiques")]
        [Tooltip("Jouée en boucle pendant le tirage des cartes et la pose des défenses")]
        [SerializeField] private AudioClip _calmMusic;

        [Tooltip("Jouée en boucle pendant la vague")]
        [SerializeField] private AudioClip _waveMusic;
        
        [Tooltip("Intro jouée une fois avant la musique de vague (facultatif). Vide : la musique de vague boucle dès le début")]
        [SerializeField] private AudioClip _waveMusicIntro;

        [Tooltip("Seconde source de musique (groupe Music), pour enchaîner l'intro et la boucle sans coupure")]
        [SerializeField] private AudioSource _musicLoopSource;

        [Tooltip("Jouée une fois à la victoire")]
        [SerializeField] private AudioClip _victoryJingle;

        [Tooltip("Jouée une fois à la défaite")]
        [SerializeField] private AudioClip _defeatJingle;

        [Header("Pause")]
        [Tooltip("Volume de la musique pendant la pause, en part du volume normal (0 : coupée, 1 : inchangée)")]
        [SerializeField, Range(0f, 1f)] private float _pauseMusicVolume = 0.3f;

        [Header("Test")]
        [Tooltip("Effet joué par le menu « Test : jouer un effet » (clic droit sur le composant)")]
        [SerializeField] private AudioClip _testSfx;

        private float _musicSourceVolume;
        private float _musicLoopSourceVolume;

        private void Awake()
        {
            // La musique continue pendant la pause : seuls les effets se figent
            _musicSource.ignoreListenerPause = true;
            _musicSourceVolume = _musicSource.volume;
            if (_musicLoopSource != null)
            {
                _musicLoopSource.ignoreListenerPause = true;
                _musicLoopSourceVolume = _musicLoopSource.volume;
            }
        }

        private void OnEnable()
        {
            _gameManager.PhaseChanged += OnPhaseChanged;
            _gameManager.PauseChanged += OnPauseChanged;
        }

        private void OnDisable()
        {
            _gameManager.PhaseChanged -= OnPhaseChanged;
            _gameManager.PauseChanged -= OnPauseChanged;
        }

        private void Start()
        {
            ApplySavedVolumes(_mixer);
        }

        private void OnDestroy()
        {
            // AudioListener.pause est global : sans ça, quitter la scène pendant une pause couperait le son ensuite
            AudioListener.pause = false;
        }

        public void PlaySfx(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip);
        }

        public void SetVolume(AudioChannel channel, float volume)
        {
            volume = Mathf.Clamp01(volume);
            SaveVolume(channel, volume);
            ApplyVolume(_mixer, channel, volume);
        }

        public float GetVolume(AudioChannel channel)
        {
            return LoadVolume(channel);
        }

        // Sans AudioManager dans la scène (menu principal, SCRUM-206) : enregistre le volume, appliqué au lancement de la partie
        public static void SaveVolume(AudioChannel channel, float volume)
        {
            PlayerPrefs.SetFloat(GetParameterName(channel), Mathf.Clamp01(volume));
        }

        public static float LoadVolume(AudioChannel channel)
        {
            return PlayerPrefs.GetFloat(GetParameterName(channel), DefaultVolume);
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.DrawCard:
                case GamePhase.PlacementDefense:
                    PlayMusic(_calmMusic, true);
                    break;
                case GamePhase.WaveDefense:
                    PlayWaveMusic();
                    break;
                case GamePhase.Victory:
                    PlayMusic(_victoryJingle, false);
                    break;
                case GamePhase.Defeat:
                    PlayMusic(_defeatJingle, false);
                    break;
            }
        }

        private void OnPauseChanged(bool isPaused)
        {
            AudioListener.pause = isPaused;

            float factor = isPaused ? _pauseMusicVolume : 1f;
            _musicSource.volume = _musicSourceVolume * factor;
            if (_musicLoopSource != null)
            {
                _musicLoopSource.volume = _musicLoopSourceVolume * factor;
            }
        }

        private void PlayWaveMusic()
        {
            if (_waveMusicIntro == null || _musicLoopSource == null)
            {
                PlayMusic(_waveMusic, true);
                return;
            }

            PlayMusic(null, false);

            double start = AudioSettings.dspTime + 0.1;
            double introLength = (double)_waveMusicIntro.samples / _waveMusicIntro.frequency;

            _musicSource.clip = _waveMusicIntro;
            _musicSource.loop = false;
            _musicSource.PlayScheduled(start);

            _musicLoopSource.clip = _waveMusic;
            _musicLoopSource.loop = true;
            _musicLoopSource.PlayScheduled(start + introLength);
        }
        
        
        private void PlayMusic(AudioClip clip, bool loop)
        {
            if (_musicLoopSource != null)
            {
                _musicLoopSource.Stop();
            }
            if (clip == null)
            {
                _musicSource.Stop();
                _musicSource.clip = null;
                return;
            }

            // Pas de redémarrage si la musique est déjà en cours (passage du tirage à la pose)
            if (_musicSource.clip == clip && _musicSource.isPlaying)
            {
                return;
            }

            _musicSource.clip = clip;
            _musicSource.loop = loop;
            _musicSource.Play();
        }

        public static void ApplyVolume(AudioMixer mixer, AudioChannel channel, float volume)
        {
            float decibels = Mathf.Log10(Mathf.Max(volume, MinVolume)) * 20f;

            if (!mixer.SetFloat(GetParameterName(channel), decibels))
            {
                Debug.LogError($"Paramètre « {GetParameterName(channel)} » introuvable dans le Mixer : est-il bien exposé ?", mixer);
            }
        }

        public static void ApplySavedVolumes(AudioMixer mixer)
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel)))
            {
                ApplyVolume(mixer, channel, LoadVolume(channel));
            }
        }

        private static string GetParameterName(AudioChannel channel)
        {
            return channel switch
            {
                AudioChannel.Master => MasterVolumeParameter,
                AudioChannel.Music => MusicVolumeParameter,
                AudioChannel.Sfx => SfxVolumeParameter,
                _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, null)
            };
        }

        [ContextMenu("Test : musique à 20 %")]
        private void TestMusicLow()
        {
            SetVolume(AudioChannel.Music, 0.2f);
        }

        [ContextMenu("Test : volumes au max")]
        private void TestAllVolumesMax()
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel)))
            {
                SetVolume(channel, 1f);
            }
        }

        [ContextMenu("Test : jouer un effet")]
        private void TestPlaySfx()
        {
            PlaySfx(_testSfx);
        }
    }
}
