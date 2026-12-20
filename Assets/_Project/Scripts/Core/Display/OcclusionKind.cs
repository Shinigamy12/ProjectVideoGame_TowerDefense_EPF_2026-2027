namespace _Project.Scripts.Core.Display
{
    // Ce qu'un objet compte comme quand il est caché derrière un autre. Une nouvelle valeur s'ajoute à la fin.
    public enum OcclusionKind
    {
        // Ne fait jamais devenir transparent ce qui le cache
        None,
        // Défense posée ou aperçu de pose : compte hors de la vague, seulement pour la tour
        Defense,
        // Ennemi : compte pendant la vague, pour la tour et les défenses
        Enemy
    }
}
