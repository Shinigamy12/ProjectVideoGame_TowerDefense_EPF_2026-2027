# Scènes de jeu et build Windows

## Deux scènes de jeu

- **`Scenes/Game`** : la vraie scène du jeu, lancée par « Nouvelle partie ». Tous les systèmes (GameManager, tirage, cartes, inventaires, grille et ses zones bloquées, sol `MapGround`, vagues, score, son, HUD, menu pause, écran de fin de partie, sorcière et ses armes), **sans aucun outil de test** : pas de F9 (`CardDrawTester`), pas de F11 (`NextPhaseCheat`), pas de victoire instantanée au clavier, pas de faux inventaire (seul le [bouton invisible de victoire](#bouton-invisible-de-victoire) du menu pause reste). Tour à 1 000 PV, non invincible. Ne la modifier que pour un changement voulu dans le jeu, en prévenant l'équipe (une personne à la fois, comme la scène principale).
- **`Scenes/Tests/Test_Game`** : la même scène, avec les outils de test (F9, F11, `InstantVictoryCheat`, `WeaponInventoryTester`, `CheatPanel`). C'est là qu'on essaie le jeu complet. Un changement fait dans l'une est à refaire dans l'autre.
- **`Scenes/Tutorial`** : une troisième copie, pour le tutoriel (4 manches, guide, pas d'écran de fin ; voir [Tutoriel](Tutorial.md)). Elle n'est pas synchronisée avec `Game`.
- Le pool du `CardDrawer` des deux scènes contient toutes les cartes du projet (17). Après l'ajout d'une carte : menu ⋮ du `CardDrawer` > « Remplir avec toutes les cartes du projet », dans les deux scènes.

## Panneau de cheat

**Rôle** : `CheatPanel` (`Scripts/UI`, objet `CheatPanel` sous `--- Tests ---`, Test_Game seulement) : bouton « Cheats » en haut à gauche, dessiné en IMGUI (`OnGUI`, sans prefab ni Canvas).

**API publique** : onglets : Manche (aller à une manche avec `JumpToRound`, refusé pendant une vague ou un choix de carte ; phase suivante comme F11), Armes (`AddWeapon`, une arme par bouton), Amélio (arme possédée et stat lues dans `Card_Upgrade_Weapon` : +10 %, +50 % ou +1 projectile avec `UpgradeWeapon` ; variation de la baguette, définitive), Défenses (+1 carte de chaque défense, avec le même effet que la carte : `Apply`).

**Réglages** : le `WeaponInventory` de la sorcière, le `DefenseInventory`, les 7 cartes de défense et `Card_Upgrade_Weapon`.

**Pièges** : les clics sur le panneau passent aussi au jeu (tir de la sorcière, pose d'une défense en cours).

## Bouton invisible de victoire

**Rôle** : `InstantVictoryButton` (`Scripts/Core/Cheats`), sur l'objet `InstantVictoryButton` du prefab `PauseMenu` (sous `Panel`) : un carré de 60 × 60 dans le coin en bas à droite de l'écran, cliquable seulement quand le menu pause est ouvert. Un clic reprend le jeu (ce qui ferme le menu pause), puis déclenche la victoire (`TriggerVictory`) avec le score actuel : la vague en cours ne rapporte rien (voir [Score](Score.md#règles-du-score)). Présent dans toutes les scènes qui utilisent ce prefab, `Game` compris.

**Réglages** : Button (sans transition ni navigation) et Image. La couleur de l'Image (rouge à 40 %) sert à voir le bouton dans l'éditeur, hors mode Play ; en jeu (mode Play et build), `Awake` la rend transparente.

**Tester** : en mode Play, ouvrir le menu pause et cliquer tout en bas à droite (le carré rouge visible dans le prefab) : écran de victoire, score inchangé.

## Cadrage, `CameraAspectFit`

**Rôle** : `Scripts/Core/Display`, sur la `Main Camera` de `Game` et `Test_Game`. Le plateau est cadré pour le 16:9 (*Size* réglée dans l'inspector de la caméra, 23,6). Plus large (21:9) : la caméra garde la largeur du 16:9 et voit moins en hauteur. Plus étroit (16:10, 4:3) : la hauteur ne change pas et on voit moins sur les côtés. On ne voit jamais plus de plateau qu'en 16:9.

**Pièges** : taille appliquée dans `Awake` (avant les limites de la sorcière, qui lisent la vue de la caméra) puis à chaque changement de format.

**Tester** : clic droit sur le composant > « Test : tailles pour 16:9, 21:9, 16:10 et 4:3 », ou changer le format de la vue Game en mode Play.

## Transparence, `OcclusionFader`

**Rôle** : `Scripts/Core/Display`, sur la racine des prefabs affichés en sprite. Avec la caméra inclinée, un sprite haut cache ce qui est juste derrière lui. Selon la phase :

- **Hors de la vague** (tirage, pose) : seule la tour devient semi-transparente, quand une défense posée ou l'aperçu de pose est caché derrière elle (on voit le mur qu'on place derrière la tour).
- **Pendant la vague** : la tour et les défenses debout deviennent semi-transparentes quand un ennemi est caché derrière elles. Les défenses cachées ne comptent plus.

Elles redeviennent opaques en fondu quand plus rien n'est caché.

- **Caché** : l'autre objet est plus au nord (plus loin de la caméra) et son sprite est recouvert à l'écran sur au moins *Min Overlap* (20 %) de sa surface. Le rectangle à l'écran d'un objet couvre tous ses sprites visibles (les 4 coins de chaque sprite, pas sa boîte englobante, trop haute pour un sprite incliné).
- **Test** : tous les `OcclusionFader` de la scène sont comparés entre eux 10 fois par seconde (liste statique partagée), assez léger pour des centaines d'ennemis. La phase est lue sur `GameManager.Instance` ; sans GameManager (scène de test), les deux règles s'appliquent en même temps.
- **Fondu** : en temps réel (marche aussi pendant le choix des cartes). Seule l'opacité des sprites de l'objet change, multipliée par leur opacité d'origine : le changement d'image de la tour selon ses PV n'est pas gêné.
- **Aperçu du mode construction** : c'est une copie du prefab avec ses scripts désactivés. L'objet s'inscrit dans `Awake` (appelé même script désactivé) : l'aperçu compte donc comme défense cachée.

**Réglages** :

| Prefab | *Can Fade* (transparent pendant la vague, ennemi derrière) | *Fade For Defenses* (transparent hors de la vague, défense derrière) | *Hidden As* (ce qu'il compte quand il est caché) |
|---|---|---|---|
| `Tower` | oui | oui | `None` |
| `Defense_Archer`, `Defense_Cannon`, `Defense_Laser`, `Defense_Wizard`, `Defense_Wall` | oui | non | `Defense` |
| `Defense_Spikes`, `Defense_Bomb` (posés à plat) | non | non | `Defense` |
| Tous les ennemis | non | non | `Enemy` |

*Hidden As* (`OcclusionKind`) : `None`, `Defense` ou `Enemy` ; une nouvelle valeur s'ajoute à la fin. *Faded Alpha* (0,45 : opacité quand quelque chose est caché), *Fade Duration* (0,2 s), *Min Overlap* (0,2). La sorcière n'en a pas : elle est déjà dessinée devant tout.

**Pièges** :
- Un objet qui peut devenir transparent ne doit pas avoir d'autre script qui écrit la couleur de ses sprites (seul `BuildingPlacer` colore l'aperçu, qui ne devient pas transparent).
- Les ennemis ne deviennent pas transparents : `EnemyAnimator` règle leur opacité pendant la mort.

**Tester** : en mode Play dans `Test_Game`, pendant la pose, placer un mur juste derrière la tour (au nord) : la tour devient transparente pendant l'aperçu et après la pose, un archer devant un mur reste opaque. Lancer la vague : la tour redevient opaque, puis la tour et les défenses deviennent transparentes quand un ennemi passe derrière.

## Build Windows

**Réglages** :
- **Build Settings** : `MainMenu`, `Game` puis `Tutorial`, rien d'autre. Plateforme Windows, x86_64.
- **Player Settings** : Product Name « No Ex Allowed », Company Name « EPF Student », version 1.0.0 (même numéro que le tag Git de la version), icône `Sprites/Icon_Game` (la tour, 512 × 512, fond transparent). Plein écran fenêtré à la résolution de l'écran.

**Pièges** : les PlayerPrefs (réglages, meilleurs scores) dépendent de ces deux noms : les changer repart de réglages vides.

**Tester** :
- **Faire le build** : File > Build Profiles > Windows > Build, dans `Build/Windows` (ignoré par Git), exécutable `No Ex Allowed.exe`. Les tables de traduction (Addressables) sont construites avec le build (préférence *Build Addressables on Player Build* de l'éditeur, cochée sur le PC de Bastien) ; si les textes du build restent en aperçu, faire d'abord Addressables > Build > New Build ([UI, « Traduction »](UI.md#traduction)). À distribuer : tout le dossier sauf `No Ex Allowed_BackUpThisFolder_ButDontShipItWithYourGame`.
- **Journal du build** : `%USERPROFILE%\AppData\LocalLow\EPF Student\No Ex Allowed\Player.log`.
