using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Project.Scripts.Audio
{
    public class UiButtonSfx : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [Tooltip("Joué au survol de la souris")]
        [SerializeField] private SoundEffect _hover = new();

        [Tooltip("Joué au clic gauche")]
        [SerializeField] private SoundEffect _click = new();

        private Selectable _selectable;

        private bool IsInteractable => _selectable == null || _selectable.IsInteractable();

        private void Awake()
        {
            TryGetComponent(out _selectable);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsInteractable)
            {
                SfxPlayer.PlayUi(_hover);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsInteractable && eventData.button == PointerEventData.InputButton.Left)
            {
                SfxPlayer.PlayUi(_click);
            }
        }
    }
}