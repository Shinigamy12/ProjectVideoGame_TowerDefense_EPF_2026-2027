using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.UI
{
    // Contenu de l'écran de crédits : modifiable dans l'inspector, sans toucher au code.
    [CreateAssetMenu(fileName = "Credits", menuName = "UI/Credits Data")]
    public class CreditsData : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Nom de la personne ou de la ressource (non traduit)")]
            public string Name;

            [Tooltip("Rôle, source ou licence, affiché sous le nom (non traduit, facultatif)")]
            [TextArea(1, 3)] public string Detail;
        }

        [Serializable]
        public class Section
        {
            [Tooltip("Clé du titre de la section dans la table de localisation UI")]
            public string TitleKey;

            public List<Entry> Entries = new List<Entry>();
        }

        [Tooltip("Lignes affichées en haut, avant les sections (non traduites)")]
        [TextArea(1, 4)] public string Header;

        public List<Section> Sections = new List<Section>();
    }
}
