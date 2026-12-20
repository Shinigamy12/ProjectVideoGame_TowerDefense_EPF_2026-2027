using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Core.Settings
{
    // Réglages du joueur (SCRUM-206) : graphismes et touches, enregistrés dans les PlayerPrefs et réappliqués au lancement.
    // La langue est gardée par le package Localization (PlayerPrefLocaleSelector) et les volumes par l'AudioManager.
    public static class GameSettings
    {
        private const string ResolutionWidthKey = "Settings.ResolutionWidth";
        private const string ResolutionHeightKey = "Settings.ResolutionHeight";
        private const string FullscreenKey = "Settings.Fullscreen";
        private const string QualityKey = "Settings.Quality";
        private const string VSyncKey = "Settings.VSync";
        private const string BindingsKey = "Settings.Bindings";
        private const string AutoStartWaveKey = "Settings.AutoStartWave";

        private static bool? _isAutoStartWaveOn;

        public static bool IsFullscreen => Screen.fullScreenMode != FullScreenMode.Windowed;
        public static int QualityLevel => QualitySettings.GetQualityLevel();
        public static bool IsVSyncOn => QualitySettings.vSyncCount > 0;

        // Lu chaque image par l'inventaire des défenses : gardé en mémoire après la première lecture
        public static bool IsAutoStartWaveOn => _isAutoStartWaveOn ??= PlayerPrefs.GetInt(AutoStartWaveKey, 1) == 1;

        // Avant le chargement de la première scène : les touches modifiées sont en place avant que les scripts lisent leurs actions
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            if (PlayerPrefs.HasKey(QualityKey))
            {
                QualitySettings.SetQualityLevel(PlayerPrefs.GetInt(QualityKey), true);
            }

            if (PlayerPrefs.HasKey(VSyncKey))
            {
                QualitySettings.vSyncCount = PlayerPrefs.GetInt(VSyncKey);
            }

            if (PlayerPrefs.HasKey(ResolutionWidthKey))
            {
                FullScreenMode mode = PlayerPrefs.GetInt(FullscreenKey, 1) == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                Screen.SetResolution(PlayerPrefs.GetInt(ResolutionWidthKey), PlayerPrefs.GetInt(ResolutionHeightKey), mode);
            }

            string bindings = PlayerPrefs.GetString(BindingsKey, string.Empty);
            if (!string.IsNullOrEmpty(bindings) && InputSystem.actions != null)
            {
                InputSystem.actions.LoadBindingOverridesFromJson(bindings);
            }
        }

        // Sans effet dans l'éditeur (la fenêtre Game garde sa taille) : à tester dans un build
        public static void SetResolution(int width, int height)
        {
            Screen.SetResolution(width, height, Screen.fullScreenMode);
            PlayerPrefs.SetInt(ResolutionWidthKey, width);
            PlayerPrefs.SetInt(ResolutionHeightKey, height);
        }

        public static void SetFullscreen(bool isFullscreen)
        {
            Screen.fullScreenMode = isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            PlayerPrefs.SetInt(FullscreenKey, isFullscreen ? 1 : 0);
        }

        public static void SetQualityLevel(int level)
        {
            QualitySettings.SetQualityLevel(level, true);
            PlayerPrefs.SetInt(QualityKey, level);
        }

        public static void SetVSync(bool isOn)
        {
            QualitySettings.vSyncCount = isOn ? 1 : 0;
            PlayerPrefs.SetInt(VSyncKey, QualitySettings.vSyncCount);
        }

        // À appeler après chaque touche changée
        public static void SetAutoStartWave(bool isOn)
        {
            _isAutoStartWaveOn = isOn;
            PlayerPrefs.SetInt(AutoStartWaveKey, isOn ? 1 : 0);
        }

        public static void SaveBindings()
        {
            PlayerPrefs.SetString(BindingsKey, InputSystem.actions.SaveBindingOverridesAsJson());
        }

        // Remet toutes les touches d'origine
        public static void ResetBindings()
        {
            InputSystem.actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(BindingsKey);
        }
    }
}
