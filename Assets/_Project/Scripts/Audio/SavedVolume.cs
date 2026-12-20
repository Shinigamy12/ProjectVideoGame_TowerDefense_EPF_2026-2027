using UnityEngine;
using UnityEngine.Audio;

namespace _Project.Scripts.Audio
{
    public class SavedVolumes : MonoBehaviour
    {
        [Tooltip("Audio Mixer du jeu, avec les volumes Master, Music et Sfx exposés")]
        [SerializeField] private AudioMixer _mixer;

        private void Start()
        {
            if (_mixer != null)
            {
                AudioManager.ApplySavedVolumes(_mixer);
            }
        }
    }
}