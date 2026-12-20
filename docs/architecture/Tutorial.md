# Tutoriel

La scène `Scenes/Tutorial` apprend le jeu sur une partie courte de 4 manches. Un guide présente chaque mécanique au moment où elle arrive. Le code est dans `Scripts/Tutorial`.

## La scène

**Rôle** : copie de `Scenes/Game` (mêmes systèmes, même plateau), lancée par le bouton « Tutoriel » du [menu principal](UI.md#menu-principal), placée après `Game` dans les Build Settings. Ce qui change :

- **`GameManager`** : *Max Rounds* = 4. La victoire arrive après la 4e vague.
- **`WaveManager`** : 4 vagues courtes, `ScriptableObjects/Waves/Wave_Tuto_01` à `Wave_Tuto_04` (5 gobelins ; 8 gobelins et 4 serpents ; 8 gobelins, 5 serpents et 1 blob ; 10 gobelins, 6 serpents et 2 blobs).
- **`ScoreManager`** : *Save Highscore* décoché. Le score s'affiche, mais n'entre pas dans les meilleurs scores ([Score](Score.md#scoremanager)).
- **Pas d'écran de fin de partie** (`GameOverMenu`) : le guide s'en charge.
- **Prefab `Prefabs/UI/TutorialGuide`** sous `--- UI ---` : le guide et son interface.

Les tirages ne changent pas : une arme, puis deux tirages de défenses à la manche 1, puis 2 cartes par manche.

**Pièges** : la scène est une copie. Un changement fait dans `Game` (nouveau système, réglage, objet) n'arrive pas dans `Tutorial` : il est à refaire à la main si le tutoriel en a besoin, comme pour `Test_Game` ([Build](Build.md#deux-scènes-de-jeu)).

## TutorialDirector

**Rôle** : sur la racine du prefab `TutorialGuide` (Canvas en Overlay, *Sort Order* 50 : au-dessus du HUD et de l'écran des cartes, sous le menu pause). Il parcourt la liste des étapes dans l'ordre et affiche chacune au bon moment de la partie.

**Une étape, `TutorialStep`** (liste *Steps*, modifiable dans l'inspector) :
- *Message Key* : clé du texte dans la table `UI` (`tuto.…`). Le texte accepte les balises de TextMeshPro (`<b>`, `<size=120%>`).
- *Kind* (`TutorialStepKind`) :
  - `Explanation` : fenêtre au centre, fond sombre qui bloque les clics, jeu figé, bouton « Suivant » (sélectionné : Entrée le valide).
  - `Objective` : petit encart, le jeu continue, les clics passent au travers. L'étape passe quand le joueur a fait l'action (*Goal*).
- *Position* (`TutorialMessagePosition`) : `Center`, `Top`, `Bottom`, `Left` ou `TopLeft` (sous le numéro de manche : ne cache ni le plateau ni les cartes ; utilisé par les objectifs).
- **Quand l'afficher** : *Round* (0 = n'importe laquelle), *Wait For Phase* et *Phase*, *Wait For Card Screen* (attend que l'écran de choix des cartes soit ouvert).
- *Goal* (`TutorialGoal`, pour un objectif) : `CardPicked` (une carte choisie), `Move` (*Move Duration* secondes de déplacement), `Attack` (*Attack Duration* secondes de tir, action `Gameplay/Attack`), `SwitchWeapon` (changement d'arme active ; validé tout de suite s'il n'y a pas d'arme annexe), `BuildDefense` (une défense posée ; validé tout de suite s'il n'y a rien à poser), `ReachPhase` (*Goal Phase* atteinte). Une nouvelle valeur s'ajoute à la fin.

**Étapes sautées** : si le joueur va plus vite que le guide (il lance la vague avant d'avoir posé une défense), les étapes d'une manche ou d'une phase déjà finie sont sautées. Le guide ne bloque jamais la partie.

**Déroulé** :

| Manche | Moment | Étape | Sorte |
|---|---|---|---|
| 1 | Premier tirage | Bienvenue : le but et les 3 phases | Explication |
| 1 | Premier tirage | Choisir une arme, le bouton Relancer | Objectif (carte choisie) |
| 1 | Tirage de défenses | Les défenses vont dans la liste à droite | Objectif (carte choisie) |
| 1 | Pose | La phase de pose, d'où viennent les ennemis | Explication |
| 1 | Pose | Se déplacer (ZQSD) | Objectif |
| 1 | Pose | Tirer (clic gauche) | Objectif |
| 1 | Pose | Changer d'arme (1 à 4, molette) | Objectif |
| 1 | Pose | Poser une défense, clic droit pour annuler | Objectif |
| 1 | Pose | Poser le reste, puis Lancer la vague | Objectif (phase de vague) |
| 1 | Vague | Les défenses tirent seules, la vie de la tour | Explication |
| 2 | Tirage | Nouveau tirage : 2 cartes, améliorations | Explication |
| 2 | Vague | Le score | Explication |
| 3 | Pose | La pause et les paramètres | Explication |
| 4 | Vague | Dernière vague | Explication |

**Fin** : à `PhaseChanged` vers `Victory` ou `Defeat`, le message affiché est fermé et la fenêtre de fin s'ouvre. Victoire (`tuto.end.victory`) : « Jouer une partie » charge *Game Scene* (`Game`), « Menu principal » charge *Menu Scene* (`MainMenu`). Tour détruite (`tuto.end.defeat`) : « Recommencer » recharge le tutoriel, « Menu principal ». Tous les chargements passent par `SceneLoader` ([écran de chargement](UI.md#écran-de-chargement)).

**Gel du jeu** : une explication appelle `GameManager.SetTutorialFrozen` ([Core](Core.md#qui-prévient-le-gamemanager)), un gel séparé de celui de l'écran des cartes : fermer un message pendant un tirage ne dégèle pas le jeu tant que les cartes sont affichées.

**Pas de vague automatique** : le `TutorialDirector` appelle `GameManager.SetTutorialRunning` à son activation et à sa désactivation ; pendant le tutoriel, la vague ne part pas seule quand l'inventaire des défenses est vide, même si l'option « Vague automatique » est cochée ([Cards](Cards.md#inventaire-des-défenses)).

**Réglages** : *Explanation Width* (760) et *Explanation Font Size* (28), *Objective Width* (440) et *Objective Font Size* (24), *Edge Offset* (distance au bord pour les positions autres que `Center`).

**À relier dans Unity** (dans la scène, déjà fait) : Card Screen (`CardChoiceScreen`), Player (`PlayerMovement` de la sorcière), Weapons (`WeaponInventory`), Building Placer (`BuildingPlacer`, sur la grille), Defenses (`DefenseInventory`). Dans le prefab : Attack Action (`Gameplay/Attack`), la fenêtre, son texte, sa ligne de boutons et ses trois boutons.

**Tester** : mode Play sur `MainMenu` > « Tutoriel », ou directement sur `Scenes/Tutorial`. Suivre chaque étape ; lancer la vague trop tôt : les étapes de la pose sont sautées. Laisser la tour tomber : « Recommencer » relance le tutoriel. Gagner les 4 manches : « Jouer une partie » lance `Game`. Changer la langue dans la pause : le message affiché change.
