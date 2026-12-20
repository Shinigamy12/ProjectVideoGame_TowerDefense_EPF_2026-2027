using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Scripts.UI
{
    // Seul point d'entrée pour changer de scène (SCRUM-207) : passe par l'écran de chargement.
    // Ne jamais appeler SceneManager.LoadScene directement (Conventions).
    public static class SceneLoader
    {
        // Prefab rangé dans Assets/_Project/Resources : créé au premier chargement, gardé ensuite d'une scène à l'autre
        private const string ScreenPrefabPath = "LoadingScreen";

        private static LoadingScreen _screen;

        public static bool IsLoading => _screen != null && _screen.IsBusy;

        // Le projet démarre sans recharger les scripts : remise à zéro à chaque lancement du mode Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _screen = null;
        }

        // Ignoré pendant un chargement : un double clic ne lance pas deux chargements
        public static void Load(string sceneName)
        {
            if (IsLoading)
            {
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] La scène « {sceneName} » n'est pas dans les Build Settings");
                return;
            }

            if (_screen == null)
            {
                LoadingScreen prefab = Resources.Load<LoadingScreen>(ScreenPrefabPath);
                if (prefab == null)
                {
                    Debug.LogError($"[SceneLoader] Prefab Resources/{ScreenPrefabPath} introuvable : chargement sans écran");
                    SceneManager.LoadScene(sceneName);
                    return;
                }

                _screen = Object.Instantiate(prefab);
                Object.DontDestroyOnLoad(_screen.gameObject);
            }

            _screen.Load(sceneName);
        }

        // Relance la scène en cours (Rejouer)
        public static void Reload()
        {
            Load(SceneManager.GetActiveScene().name);
        }
    }
}
