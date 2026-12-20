using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Project.Scripts.Core.Input
{
    // Le clic va-t-il à l'interface plutôt qu'au jeu ? Seul un élément cliquable et actif (bouton, carte…) le prend :
    // textes, images et barre de vie laissent passer le tir et la pose.
    // Remplace IsPointerOverGameObject, qui répond pour l'image précédente quand on l'appelle depuis un callback de l'Input System
    public static class InteractiveUi
    {
        private static readonly List<RaycastResult> Hits = new();

        public static bool IsPointerOver(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            var pointerData = new PointerEventData(eventSystem) { position = screenPosition };
            eventSystem.RaycastAll(pointerData, Hits);
            if (Hits.Count == 0) return false;

            // Seul l'élément du dessus compte : c'est lui qui recevrait le clic
            GameObject target = Hits[0].gameObject;
            GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(target);
            if (handler == null) handler = ExecuteEvents.GetEventHandler<IPointerDownHandler>(target);
            if (handler == null) return false;

            return !handler.TryGetComponent(out Selectable selectable) || selectable.IsInteractable();
        }
    }
}
