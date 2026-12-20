# Core : GameManager, phases et events

Comment les systèmes du jeu communiquent entre eux. Le code est dans `Scripts/Core`. Pour le nommage et les dossiers, voir les [Conventions](../Conventions.md).

## Le GameManager

**Rôle** : il connaît l'état de la partie et décide quand on change de phase. Il ne fait pas le travail des autres systèmes : il annonce, les autres réagissent.

**API publique** :
- Accès : `GameManager.Instance` (c'est le seul Singleton du projet).
- À lire : `CurrentPhase`, `CurrentRound`, `MaxRounds`, `IsPaused`, `IsGameplayFrozen`, `IsGameOver`.
- À écouter : `PhaseChanged` (nouvelle phase), `RoundStarted` (nouvelle manche) et `PauseChanged` (pause ou reprise).

**Pièges** : temps du jeu : le GameManager est le seul à écrire `Time.timeScale`. Le jeu est figé pendant la pause, pendant un choix de carte et après la fin de partie. Ces causes se cumulent : reprendre après une pause pendant un tirage laisse le jeu figé.

## Les phases

```
DrawCard → PlacementDefense → WaveDefense
    ↑                                  │
    └──── manche suivante ←────────────┤
                                       └→ Victory (après la dernière manche)
 
Tour détruite → Defeat
```

La pause n'est pas une phase : pendant la pause, la phase ne change pas.

## Qui prévient le GameManager

- Phase de tirage (`DrawPhase`) → `EndDrawing()`, quand les tirages de la manche sont finis.
- Bouton « Lancer la vague » du HUD (`RoundPhaseHud`) → `StartWave()`.
- Inventaire des défenses vide pendant la pose (`DefenseInventoryView`, option « Vague automatique ») → `StartWave()`.
- Gestionnaire de vagues (`WaveManager`) → `EndWave()`, quand tous les ennemis de la vague sont apparus et qu'il n'en reste plus en vie, invocations comprises.
- Tour détruite → `TriggerDefeat()`, appelé par `CentralTower` à la mort de la tour.
- Menu pause → `SetPaused(true)` ou `SetPaused(false)`.
- Écran de choix des cartes → `SetGameplayFrozen(true)` à l'ouverture, `SetGameplayFrozen(false)` au choix. Ce n'est pas une pause : pas de `PauseChanged`, donc pas de menu pause ni de son coupé.
- Messages du tutoriel → `SetTutorialFrozen(true)` à l'affichage d'une explication, `SetTutorialFrozen(false)` à sa fermeture ([Tutoriel](Tutorial.md)). Gel séparé du précédent : les deux se cumulent, fermer un message pendant un tirage ne dégèle pas l'écran des cartes. `IsGameplayFrozen` est vrai si l'un des deux est actif.
- Tutoriel → `SetTutorialRunning(true)` quand son `TutorialDirector` s'active, `false` quand il se désactive. `IsTutorialRunning` coupe le lancement automatique de la vague.
- Raccourci de test F11 (`NextPhaseCheat`, action `NextPhase`, dans `Scripts/Core/Cheats`) → selon la phase : `EndDrawing()`, `StartWave()` ou `EndWave()`. Ignoré pendant la pause, un choix de carte et après la fin de partie. Les ennemis encore en vie restent sur le plateau.
- Test : saut de manche → `JumpToRound(manche)`. Passe directement au tirage de cette manche (`RoundStarted` puis `PhaseChanged` vers `DrawCard`), sans jouer les vagues d'avant. Refusé pendant une vague, la pause, un choix de carte et après la fin de partie. Dans l'inspector du GameManager : champ *Test Target Round*, puis clic droit > « Test : aller à la manche choisie », puis F11 deux fois pour lancer la vague.

Un appel au mauvais moment est ignoré : on ne peut pas lancer une vague pendant le tirage.

Ce sont des appels directs et non des events : il n'y a qu'un destinataire, connu d'avance.

## Les events du jeu

Technique : events C# (`event Action<T>`). Les UnityEvent sont réservés aux boutons d'UI (`onClick`).

### Event d'instance ou event global

- **Event d'instance** : déclaré dans un composant présent en plusieurs exemplaires (le composant PV de chaque ennemi). Il faut une référence vers l'objet précis pour s'y abonner, et on n'entend que lui.
- **Event global** : déclaré dans un objet unique de la scène (GameManager, gestionnaire de vagues…). On s'y abonne une fois, via une référence dans l'inspector. « Global » ne veut pas dire `static` : c'est un event normal sur un objet unique.
- **Relais** : pour écouter des objets créés pendant la partie (les ennemis), c'est leur créateur qui s'abonne à leur event d'instance et le réannonce sur son propre event global. Exemple : le gestionnaire de vagues écoute le `Died` de chaque ennemi qu'il fait apparaître et déclenche `EnemyKilled`.

### Liste des events

| Event | Émetteur | Abonnés | Données transmises | Instance ou global |
|---|---|---|---|---|
| `PhaseChanged` | GameManager | Cartes (lancer le tirage), grille (activer la pose), vagues (lancer le spawn), UI (texte de la phase et bouton « Lancer la vague », `RoundPhaseHud` ; écrans victoire / défaite), son | La nouvelle `GamePhase` | Global |
| `RoundStarted` | GameManager | HUD (numéro de manche, `RoundPhaseHud`), vagues (choisir la vague de la manche) | Le numéro de manche (`int`) | Global |
| `PauseChanged` | GameManager | Menu pause, sons, tout ce qui doit se figer, HUD (bouton « Lancer la vague » grisé) | `bool` (en pause ou non) | Global |
| `DamageTaken` | `HealthComponent` | Tour → HUD (barre de PV), feedbacks de dégâts | Dégâts reçus + PV restants (`float`, `float`) | Instance |
| `Died` | `HealthComponent` | Tour → script de la tour, qui appelle `TriggerDefeat()`. Ennemi → `Enemy` (se détruit) et gestionnaire de vagues. Mur → `Defense` (se détruit) et grille (libérer ses cases) | Le `HealthComponent` qui est mort | Instance |
| `EnemyKilled` | Gestionnaire de vagues, `WaveManager` (relais des `Died`) | Score, HUD | L'ennemi tué (`Enemy`) | Global |
| `WaveCleared` | Gestionnaire de vagues, `WaveManager` | Sons, feedbacks de fin de vague (émis juste avant `EndWave()`) | Rien | Global |
| `CardsDrawn` | `CardDrawer` | Interface de choix (afficher les cartes proposées), testeur du tirage | Les cartes tirées (`IReadOnlyList<CardData>`) | Global |
| `CardPicked` | `CardChoiceScreen` | Son, feedbacks (l'effet est déjà appliqué par `CardChoiceScreen` avant l'event) | La `CardData` choisie | Global |
| `Changed` | `DefenseInventory` | Liste des défenses à droite (`DefenseInventoryView`) | Rien : relire `Cards` et `GetCount` | Global |
| `DefenseBuilt` | Mode construction, `BuildingPlacer` (`IBuildingPlacer`) | Liste des défenses (retirer la carte en cours), son | La défense posée (`GameObject`) | Global |
| `BuildCancelled` | Mode construction, `BuildingPlacer` (`IBuildingPlacer`) | Liste des défenses (sortir de la sélection, la carte reste) | Rien | Global |
| `OccupancyChanged` | Grille, `GridComponent` | Calcul du chemin des ennemis, `EnemyPathfinder` (le recalculer quand un mur est posé ou détruit) | Rien : relire `IsWalkable` | Global |
| `PathsUpdated` | Calcul du chemin, `EnemyPathfinder` | Ennemis (relire leur chemin, détecter un blocage), testeur du chemin | Rien : relire `HasPath` / `TryGetNextWaypoint` | Global |
| `Summoned` | `EnemySummoner` | Gestionnaire de vagues (compter les ennemis invoqués et s'abonner à leur `Died` : la vague ne se termine qu'à la mort du dernier) | L'ennemi invoqué (`Enemy`) | Instance |
| `DeathFinished` | `EnemyAnimator` | `Enemy` (détruit l'ennemi à la fin de son animation de mort) | Rien | Instance |
| `WeaponAdded` | `WeaponInventory` | HUD des armes, son | L'emplacement et l'arme créée (`int`, `Weapon`) | Global |
| `ActiveWeaponChanged` | `WeaponInventory` | HUD des armes (arme sélectionnée), visuel de la sorcière | Le nouvel emplacement actif et son arme (`int`, `Weapon`) | Global |

Pas d'event dédié pour le début et la fin de vague, ni pour la victoire et la défaite : `PhaseChanged` les couvre (entrée et sortie de `WaveDefense`, phases `Victory` et `Defeat`).

### Règles des events

- S'abonner dans `OnEnable`, se désabonner dans `OnDisable`.
- Un event part **après** la mise à jour de l'état : quand `PhaseChanged` est déclenché, `CurrentPhase` est déjà à jour.
- `Died` ne part qu'une seule fois, même si deux coups mortels arrivent dans la même frame.

**Pièges** : ordre d'exécution : au chargement de la scène, l'`OnEnable` d'un script peut s'exécuter avant l'`Awake` du GameManager. `GameManager.Instance` est alors encore null. Le GameManager s'exécute donc en premier (`[DefaultExecutionOrder]` avec une valeur négative).

### À valider avec l'équipe

- Décidé : un ennemi qui atteint la tour ne disparaît pas. Il l'attaque tant qu'il est en vie et ne disparaît que s'il est tué : un seul signal suffit donc au gestionnaire de vagues pour savoir quand la vague est vide, le `Died` de chaque ennemi.
- Noms des events de pose : on garde ceux de `IBuildingPlacer`, `DefenseBuilt` et `BuildCancelled`. `DefenseBuilt` ne transmet pas la carte : la liste des défenses sait déjà quelle carte a lancé la pose.
