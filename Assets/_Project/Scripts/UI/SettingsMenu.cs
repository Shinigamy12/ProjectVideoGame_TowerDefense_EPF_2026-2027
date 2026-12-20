using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using _Project.Scripts.Audio;
using _Project.Scripts.Core.Settings;
using UnityEngine.Audio;

namespace _Project.Scripts.UI
{
    // Panneau des paramètres (SCRUM-206), utilisé par le menu principal et le menu pause.
    // Quatre onglets : Graphismes, Commandes, Langue, Son. Chaque changement est appliqué et enregistré tout de suite.
    public class SettingsMenu : MonoBehaviour
    {
        public event Action Closed;

        [Header("Onglets (même ordre pour les boutons et les pages)")]
        [SerializeField] private Button[] _tabButtons;
        [SerializeField] private GameObject[] _pages;
        [SerializeField] private Color _selectedTabColor = Color.white;
        [SerializeField] private Color _otherTabColor = new Color(0.75f, 0.68f, 0.58f);

        [Header("Graphismes")]
        [SerializeField] private TMP_Dropdown _resolutionDropdown;
        [SerializeField] private Toggle _fullscreenToggle;
        [SerializeField] private TMP_Dropdown _qualityDropdown;
        [SerializeField] private Toggle _vSyncToggle;

        [Tooltip("Lance la vague tout seul quand il ne reste plus de défense à poser")]
        [SerializeField] private Toggle _autoStartWaveToggle;

        [Header("Commandes")]
        [SerializeField] private Button _resetBindingsButton;

        [Header("Langue")]
        [SerializeField] private TMP_Dropdown _languageDropdown;

        [Header("Son")]
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _sfxSlider;
        
        [Tooltip("Audio Mixer du jeu : applique les volumes quand la scène n'a pas d'AudioManager (menu principal)")]
        [SerializeField] private AudioMixer _mixer;

        [Header("Fermer")]
        [SerializeField] private Button _backButton;

        private readonly List<Resolution> _resolutions = new List<Resolution>();
        private AudioManager _audioManager;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            // Absent du menu principal : les volumes sont alors seulement enregistrés
            _audioManager = FindAnyObjectByType<AudioManager>();

            for (int i = 0; i < _tabButtons.Length; i++)
            {
                int index = i;
                _tabButtons[i].onClick.AddListener(() => ShowTab(index));
            }

            _resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
            _fullscreenToggle.onValueChanged.AddListener(GameSettings.SetFullscreen);
            _qualityDropdown.onValueChanged.AddListener(GameSettings.SetQualityLevel);
            _vSyncToggle.onValueChanged.AddListener(GameSettings.SetVSync);
            _autoStartWaveToggle.onValueChanged.AddListener(GameSettings.SetAutoStartWave);
            _resetBindingsButton.onClick.AddListener(ResetBindings);
            _languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            _masterSlider.onValueChanged.AddListener(v => SetVolume(AudioChannel.Master, v));
            _musicSlider.onValueChanged.AddListener(v => SetVolume(AudioChannel.Music, v));
            _sfxSlider.onValueChanged.AddListener(v => SetVolume(AudioChannel.Sfx, v));
            _backButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            RefreshValues();
            ShowTab(0);
        }

        public void Close()
        {
            if (RebindRow.IsAnyRebinding)
            {
                return;
            }

            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void ShowTab(int index)
        {
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].SetActive(i == index);
                _tabButtons[i].image.color = i == index ? _selectedTabColor : _otherTabColor;
            }
        }

        // Valeurs actuelles, sans déclencher les events des contrôles
        private void RefreshValues()
        {
            _resolutions.Clear();
            _resolutions.AddRange(Screen.resolutions
                .GroupBy(r => (r.width, r.height))
                .Select(g => g.First())
                .OrderByDescending(r => r.width * r.height));
            _resolutionDropdown.ClearOptions();
            _resolutionDropdown.AddOptions(_resolutions.Select(r => $"{r.width} × {r.height}").ToList());
            int current = _resolutions.FindIndex(r => r.width == Screen.width && r.height == Screen.height);
            _resolutionDropdown.SetValueWithoutNotify(Mathf.Max(0, current));

            _qualityDropdown.ClearOptions();
            _qualityDropdown.AddOptions(QualitySettings.names.ToList());
            _qualityDropdown.SetValueWithoutNotify(GameSettings.QualityLevel);

            _fullscreenToggle.SetIsOnWithoutNotify(GameSettings.IsFullscreen);
            _vSyncToggle.SetIsOnWithoutNotify(GameSettings.IsVSyncOn);
            _autoStartWaveToggle.SetIsOnWithoutNotify(GameSettings.IsAutoStartWaveOn);

            _masterSlider.SetValueWithoutNotify(AudioManager.LoadVolume(AudioChannel.Master));
            _musicSlider.SetValueWithoutNotify(AudioManager.LoadVolume(AudioChannel.Music));
            _sfxSlider.SetValueWithoutNotify(AudioManager.LoadVolume(AudioChannel.Sfx));

            StartCoroutine(RefreshLanguages());
        }

        // Le package Localization s'initialise en asynchrone au lancement
        private IEnumerator RefreshLanguages()
        {
            yield return LocalizationSettings.InitializationOperation;

            var locales = LocalizationSettings.AvailableLocales.Locales;
            _languageDropdown.ClearOptions();
            _languageDropdown.AddOptions(locales.Select(l => Capitalize(l.Identifier.CultureInfo.NativeName)).ToList());
            _languageDropdown.SetValueWithoutNotify(Mathf.Max(0, locales.IndexOf(LocalizationSettings.SelectedLocale)));
        }

        private static string Capitalize(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text.Substring(1);
        }

        private void OnResolutionChanged(int index)
        {
            Resolution resolution = _resolutions[index];
            GameSettings.SetResolution(resolution.width, resolution.height);
        }

        // Le PlayerPrefLocaleSelector du package enregistre la langue choisie
        private void OnLanguageChanged(int index)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales[index];
        }

        private void SetVolume(AudioChannel channel, float volume)
        {
            if (_audioManager != null)
            {
                _audioManager.SetVolume(channel, volume);
            }
            else
            {
                AudioManager.SaveVolume(channel, volume);
                if (_mixer != null)
                {
                    AudioManager.ApplyVolume(_mixer, channel, volume);
                }
            }
        }

        private void ResetBindings()
        {
            GameSettings.ResetBindings();
            foreach (RebindRow row in GetComponentsInChildren<RebindRow>(true))
            {
                row.Refresh();
            }
        }
    }
}
