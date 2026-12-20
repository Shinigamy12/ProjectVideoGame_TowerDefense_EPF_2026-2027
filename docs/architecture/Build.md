# Scènes de jeu et build Windows

## Deux scènes de jeu

- **`Scenes/Game`** : la vraie scène du jeu, lancée par « Nouvelle partie ». Tous les systèmes (GameManager, tirage, cartes, inventaires, grille et ses 19 zones bloquées, sol `MapGround`, vagues, score, son, HUD, menu pause, écran de fin de partie, sorcière et ses armes), **sans aucun outil de test** : pas de F9 (`CardDrawTester`), pas de F11 (`NextPhaseCheat`), pas de victoire instantanée, pas de faux inventaire. Tour à 1 000 PV, non invincible. Ne la modifier que pour un changement voulu dans le jeu, en prévenant l'équipe (une personne à la fois, comme la scène principale).
- **`Scenes/Tests/Test_Game`** : la même scène, avec les outils de test (F9, F11, `InstantVictoryCheat`, `WeaponInventoryTester`, `CheatPanel`). C'est là qu'on essaie le jeu complet. Un changement fait dans l'une est à refaire dans l'autre.
- **`Scenes/Tutorial`** : une troisième copie, pour le tutoriel (4 manches, guide, pas d'écran de fin ; voir [Tutoriel](Tutorial.md)). Elle n'est pas synchronisée avec `Game`.
- Le pool du `CardDrawer` des deux scènes contient toutes les cartes du projet (17). Après l'ajout d'une carte : menu ⋮ du `CardDrawer` > « Remplir avec toutes les cartes du projet », dans les deux scènes.

## Panneau de cheat

**Rôle** : `CheatPanel` (`Scripts/UI`, objet `CheatPanel` sous `--- Tests ---`, Test_Game seulement) : bouton « Cheats » en haut à gauche, dessiné en IMGUI (`OnGUI`, sans prefab ni Canvas).

**API publique** : onglets : Manche (aller à une manche avec `JumpToRound`, refusé pendant une vague ou un choix de carte ; phase suivante comme F11), Armes (`AddWeapon`, une arme par bouton), Amélio (arme possédée et stat lues dans `Card_Upgrade_Weapon` : +10 %, +50 % ou +1 projectile avec `UpgradeWeapon` ; variation de la baguette, définitive), Défenses (+1 carte de chaque défense, avec le même effet que la carte : `Apply`).

**Réglages** : le `WeaponInventory` de la sorcière, le `DefenseInventory`, les 7 cartes de défense et `Card_Upgrade_Weapon`.

**Pièges** : les clics sur le panneau passent aussi au jeu (tir de la sorcière, pose d'une défense en cours).

## Cadrage, `CameraAspectFit`

**Rôle** : `Scripts/Core/Display`, sur la `Main Camera` de `Game` et `Test_Game`. Le plateau est cadré pour le 16:9 (*Size* réglée dans l'inspector de la caméra, 23,6). Plus large (21:9) : la caméra garde la largeur du 16:9 et voit moins en hauteur. Plus étroit (16:10, 4:3) : la hauteur ne change pas et on voit moins sur les côtés. On ne voit jamais plus de plateau qu'en 16:9.

**Pièges** : taille appliquée dans `Awake` (avant les limites de la sorcière, qui lisent la vue de la caméra) puis à chaque changement de format.

**Tester** : clic droit sur le composant > « Test : tailles pour 16:9, 21:9, 16:10 et 4:3 », ou changer le format de la vue Game en mode Play.

## Build Windows

**Réglages** :
- **Build Settings** : `MainMenu`, `Game` puis `Tutorial`, rien d'autre. Plateforme Windows, x86_64.
- **Player Settings** : Product Name « No Ex Allowed », Company Name « EPF Student », version 0.1.0, icône `Sprites/Icon_Game` (la tour, 512 × 512, fond transparent). Plein écran fenêtré à la résolution de l'écran.

**Pièges** : les PlayerPrefs (réglages, meilleurs scores) dépendent de ces deux noms : les changer repart de réglages vides.

**Tester** :
- **Faire le build** : File > Build Profiles > Windows > Build, dans `Build/Windows` (ignoré par Git), exécutable `No Ex Allowed.exe`. Les tables de traduction (Addressables) sont construites avec le build (préférence *Build Addressables on Player Build* de l'éditeur, cochée sur le PC de Bastien) ; si les textes du build restent en aperçu, faire d'abord Addressables > Build > New Build ([UI, « Traduction »](UI.md#traduction)). À distribuer : tout le dossier sauf `No Ex Allowed_BackUpThisFolder_ButDontShipItWithYourGame`.
- **Journal du build** : `%USERPROFILE%\AppData\LocalLow\EPF Student\No Ex Allowed\Player.log`.
