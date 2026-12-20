# Documentation du projet

Tower defense 3D rendu en effet 2D (sprites, style cartoon), PC, solo, sous Unity 6000.6. Une seule map, victoire après 20 manches. Boucle d'une manche : tirage de cartes (1 parmi 3) → pose des défenses → vague d'ennemis.

## Les documents

| Document | Contenu |
|---|---|
| [Conventions](Conventions.md) | Les règles de l'équipe : langue, nommage, dossiers, Git, Input System, layers, sprites, plateau, documentation, traduction |
| `architecture/` | Une fiche par système (tableau ci-dessous) : rôle, API publique, réglages, ce qu'il faut relier dans Unity, pièges, comment tester |
| [Équilibrage](Equilibrage.md) | Les tableaux de valeurs : bâtiments, ennemis, progression des 20 manches |
| [Map](Map.md) | Le plan de la map, ses zones bloquées, ses chemins et son générateur (`Tools/MapGenerator`) |
| [Jira](Jira.md) | L'index des tickets Jira, chacun relié à la section qui le décrit |

Les documents techniques ne citent pas Jira : pour savoir quel ticket a produit quoi, passer par [Jira.md](Jira.md).

## Les fiches par système

| Fiche | Contenu | Code |
|---|---|---|
| [Core](architecture/Core.md) | GameManager, phases, qui prévient le GameManager, events du jeu | `Scripts/Core` |
| [Combat](architecture/Combat.md) | Points de vie, ciblage, attaque, projectile (composants communs) | `Scripts/Core/Health`, `Scripts/Core/Combat` |
| [Grid](architecture/Grid.md) | Grille, case visée par la souris, mode construction | `Scripts/Grid`, `Scripts/Core/Placement` |
| [Defenses](architecture/Defenses.md) | Liste des défenses, données des bâtiments, tir, tour laser, pièges | `Scripts/Grid` |
| [Cards](architecture/Cards.md) | Données et affichage des cartes, tirage, écran de choix, relance, phase de tirage, variations, inventaire des défenses | `Scripts/Cards` |
| [Enemies](architecture/Enemies.md) | Types d'ennemis, chemin, déplacement, écart, murs, sapeur, gros mobs, boss, mort, attaque de la tour | `Scripts/Enemies` |
| [Waves](architecture/Waves.md) | Vagues en données, gestionnaire de vagues, progression des 20 manches | `Scripts/Enemies` |
| [Weapons](architecture/Weapons.md) | Armes de la sorcière, inventaire, contrôles, chaque arme, graphismes | `Scripts/Weapons` |
| [Player](architecture/Player.md) | Sorcière : visuel, animation, arme en main, obstacles, limites de déplacement | `Scripts/Player` |
| [Tower](architecture/Tower.md) | Tour centrale et ses images selon les PV | `Scripts/Core/Tower` |
| [Tutorial](architecture/Tutorial.md) | Scène du tutoriel, guide et ses étapes | `Scripts/Tutorial` |
| [UI](architecture/UI.md) | HUD, menu pause, écran de fin de partie, menu principal, écran de chargement, paramètres | `Scripts/UI`, `Scripts/Core/Settings` |
| [Score](architecture/Score.md) | Score de la partie et meilleurs scores | `Scripts/Core/Score` |
| [Audio](architecture/Audio.md) | Mixer, AudioManager, musique et volumes, lecteur d'effets, sons des objets, des events et des boutons, liste des sons | `Scripts/Audio` |
| [Build](architecture/Build.md) | Scènes de jeu, panneau de cheat, cadrage, transparence des objets qui en cachent d'autres, build Windows | `Scripts/Core/Display` |

## Vue d'ensemble

Le GameManager connaît l'état de la partie et décide quand on change de phase. Il ne fait pas le travail des autres systèmes : il annonce, les autres réagissent ([Core](architecture/Core.md)).

```
DrawCard → PlacementDefense → WaveDefense
    ↑                                  │
    └──── manche suivante ←────────────┤
                                       └→ Victory (après la dernière manche)

Tour détruite → Defeat
```

- La phase de tirage prévient le GameManager quand les tirages de la manche sont finis, le bouton « Lancer la vague » du HUD lance la vague, le gestionnaire de vagues signale la fin de la vague, et la tour détruite déclenche la défaite ([Core, « Qui prévient le GameManager »](architecture/Core.md#qui-prévient-le-gamemanager)).
- Les systèmes s'écoutent par des events C# ([Core, « Liste des events »](architecture/Core.md#liste-des-events)).

## Reste à faire

- Remplacer `WeaponInventoryTester` par `WeaponInventory` dans les scènes : voir [Cards, « Passage à l'inventaire d'armes final »](architecture/Cards.md#passage-à-linventaire-darmes-final).
