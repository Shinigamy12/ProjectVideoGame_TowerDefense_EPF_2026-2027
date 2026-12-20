# Conventions du projet

Ce document fixe les règles communes à toute l'équipe pour écrire le code et travailler sur le dépôt. En cas de doute, c'est la référence. Toute modification de ces règles se décide en équipe.
 
---

## 1. Langue

| Élément | Langue |
|---|---|
| Code (classes, méthodes, variables, fichiers, dossiers) | Anglais |
| Commentaires | Français |
| Messages de commit | Français |

**Commentaires : seulement quand ils sont vraiment utiles.** Un commentaire explique ce que le code ne dit pas : pourquoi un choix a été fait, un piège, une contrainte. Pas de commentaire qui répète ce que disent déjà les noms (`// Nombre total de manches` au-dessus de `_maxRounds`). Si un commentaire semble nécessaire pour comprendre ce que fait le code, renommer d'abord.
 
---

## 2. Nommage

| Élément | Règle | Exemple |
|---|---|---|
| Classe, struct | PascalCase | `CardManager` |
| Interface | `I` + PascalCase | `IDamageable` |
| Enum | PascalCase, au singulier | `GamePhase` |
| Valeur d'enum | PascalCase | `GamePhase.Draw` |
| Méthode | PascalCase, commence par un verbe | `DrawCards()` |
| Propriété | PascalCase | `CurrentRound` |
| Champ privé | `_` + camelCase | `_currentRound` |
| Variable locale, paramètre | camelCase | `cardCount` |
| Constante | PascalCase | `MaxRounds` |
| Booléen | préfixe `is`, `has`, `can` | `_isBlocking`, `HasWeapon` |
| Event | ce qui s'est passé, sans `On` | `PhaseChanged` |
| Méthode qui réagit à un event | `On` + nom de l'event | `OnPhaseChanged()` |

Exception : la propriété `transform` de `IDamageable` reste en minuscule, car elle doit porter exactement le nom de la propriété `transform` que Unity fournit déjà à tout `MonoBehaviour`.

### Exemple

```csharp
using System;
using UnityEngine;
 
namespace _Project.Scripts.Core
{
    public class RoundCounter : MonoBehaviour
    {
        [Header("Réglages")]
        [Tooltip("Nombre de manches à tenir pour gagner")]
        [SerializeField, Range(1, 20)] private int _maxRounds = 10;
 
        private int _currentRound;
 
        public int CurrentRound => _currentRound;
        public bool IsLastRound => _currentRound >= _maxRounds;
 
        public event Action<int> RoundStarted;
 
        public void StartNextRound()
        {
            _currentRound++;
            RoundStarted?.Invoke(_currentRound);
        }
    }
}
```

Et côté script qui écoute l'event :

```csharp
private void OnEnable()  => _roundCounter.RoundStarted += OnRoundStarted;
private void OnDisable() => _roundCounter.RoundStarted -= OnRoundStarted;
 
private void OnRoundStarted(int round)
{
    // Réaction au début de la manche
}
```

Règle : tout abonnement à un event dans `OnEnable` a son désabonnement dans `OnDisable`.
 
---

## 3. Fichiers et namespaces

- **Une classe par fichier.** Le nom du fichier est exactement le nom de la classe (`CardManager.cs` contient `CardManager`). C'est obligatoire pour les `MonoBehaviour` et les `ScriptableObject`.
- **Tout le code est dans un namespace**, qui reprend exactement le chemin du fichier à partir de `Assets` (c'est aussi ce que Rider propose par défaut).
  - `Assets/_Project/Scripts/Cards/CardManager.cs` → `_Project.Scripts.Cards`
  - `Assets/_Project/Scripts/Cards/Draw/WeightedPicker.cs` → `_Project.Scripts.Cards.Draw`
- **Ne pas renommer ni déplacer un dossier de scripts** une fois des scripts attachés à des objets : le namespace changerait et Unity perdrait la référence au script (« The referenced script is missing »).

| Dossier | Namespace | Contenu |
|---|---|---|
| `Scripts/Core` | `_Project.Scripts.Core` | GameManager, phases de jeu (GamePhase) |
| `Scripts/Core/Placement` | `_Project.Scripts.Core.Placement` | Contrats de pose sur la grille (IGridOccupant, IBuildingPlacer, IPlacementGrid) |
| `Scripts/Core/Weapons` | `_Project.Scripts.Core.Weapons` | Contrat avec le système d'armes (IWeaponInventory, WeaponType, WeaponStat) |
| `Scripts/Core/Health` | `_Project.Scripts.Core.Health` | Système de PV commun : interface cible attaquable, composant PV |
| `Scripts/Core/Combat` | `_Project.Scripts.Core.Combat` | Composants Ciblage, Attaque, Projectile |
| `Scripts/Core/Input` | `_Project.Scripts.Core.Input` | Exemple de lecture des contrôles (InputTester), voir [section 7](#7-contrôles-input-system) ; test « le clic va-t-il à l'interface ? » partagé par le tir et la pose (InteractiveUi) |
| `Scripts/Core/Settings` | `_Project.Scripts.Core.Settings` | Réglages du joueur enregistrés (GameSettings : graphismes, touches) |
| `Scripts/Core/Display` | `_Project.Scripts.Core.Display` | Affichage selon l'écran : cadrage de la caméra (CameraAspectFit) |
| `Scripts/Core/Score` | `_Project.Scripts.Core.Score` | Score de la partie et meilleurs scores enregistrés (ScoreManager, ScoreSave) |
| `Scripts/Core/Tower` | `_Project.Scripts.Core.Tower` | Tour centrale : défaite à sa mort, image selon ses PV (CentralTower, TowerDamageVisual) |
| `Scripts/Core/Cheats` | `_Project.Scripts.Core.Cheats` | Raccourcis de test (NextPhaseCheat, InstantVictoryCheat, InstantVictoryButton) |
| `Scripts/Cards` | `_Project.Scripts.Cards` | Base commune des cartes (CardData, CardContext, CardRarity) |
| `Scripts/Cards/Draw` | `_Project.Scripts.Cards.Draw` | Tirage pondéré des cartes |
| `Scripts/Cards/Choice` | `_Project.Scripts.Cards.Choice` | Écran de choix et affichage d'une carte (CardChoiceScreen, CardView) |
| `Scripts/Cards/Weapons` | `_Project.Scripts.Cards.Weapons` | Cartes d'arme et d'amélioration, faux inventaire d'armes de test |
| `Scripts/Cards/Defenses` | `_Project.Scripts.Cards.Defenses` | Cartes de bâtiment, inventaire et liste des défenses |
| `Scripts/Enemies` | `_Project.Scripts.Enemies` | Ennemis, vagues, déplacement |
| `Scripts/Grid` | `_Project.Scripts.Grid` | Grille, pose et défenses |
| `Scripts/Player` | `_Project.Scripts.Player` | Sorcière, déplacements |
| `Scripts/Weapons` | `_Project.Scripts.Weapons` | Armes, inventaire d'armes |
| `Scripts/UI` | `_Project.Scripts.UI` | HUD, menus, écrans |
| `Scripts/Audio` | `_Project.Scripts.Audio` | AudioManager, canaux de volume |

Un nouveau système = un nouveau dossier et un nouveau namespace, à ajouter dans ce tableau. Dans Core, les fichiers sont rangés dans des sous-dossiers par thème, et non par sorte de fichier : pas de dossier Interfaces ni Enums.
 
---

## 4. Arborescence des dossiers

```
Assets/
├── _Project/
│   ├── Scripts/            (un sous-dossier par système, voir section 3)
│   ├── Settings/
│   │   ├── Input/          (fichier d'actions de l'Input System, voir section 7)
│   │   └── Localization/   (langues et tables de textes, voir section 13)
│   ├── Prefabs/
│   ├── Resources/          (seulement LoadingScreen, créé par SceneLoader : voir plus bas)
│   ├── ScriptableObjects/  (données des cartes, des ennemis…)
│   ├── Scenes/
│   │   ├── MainMenu, Game  (menu principal et scène de jeu, seules scènes du build)
│   │   └── Tests/          (une scène de test par personne, et Test_Game : le jeu complet avec les outils de test)
│   ├── Materials/
│   ├── Sprites/
│   ├── Audio/
│   └── UI/
└── (packs d'assets importés)
```

- Tout ce que l'équipe crée va dans `_Project`.
- **`Resources`** : réservé au prefab `LoadingScreen`, que `SceneLoader` crée lui-même au premier changement de scène. Ne rien y ranger d'autre : tout ce qui est dans `Resources` part dans le build, utilisé ou non.
- **Changer de scène** : toujours `SceneLoader.Load("NomDeLaScène")` ou `SceneLoader.Reload()` (`Scripts/UI`), jamais `SceneManager.LoadScene` directement : sinon pas d'écran de chargement ([UI](architecture/UI.md#écran-de-chargement)).
- Les packs d'assets importés restent à la racine de `Assets`, **sans modification**. Pour modifier un asset d'un pack, on le copie dans `_Project`.
- **Assets de cartes** : un fichier par carte dans `ScriptableObjects/Cards`, nommé `Card_<Type>_<Nom>` en anglais (Type = `Weapon`, `Upgrade`, `Building` ou `Variation` ; exemple : `Card_Building_Cannon`, `Card_Upgrade_FireWandDamage`). Le menu Create > Cards propose déjà le préfixe. Le prefab d'affichage des cartes est dans `Prefabs/Cards`.
- **Prefabs de défenses** : dans `Prefabs/Defenses`, nommés `Defense_<Nom>` en anglais (exemple : `Defense_Cannon`). La racine porte le composant `Defense`.
- **Données des bâtiments** : un asset `BuildingData` par type dans `ScriptableObjects/Buildings`, nommé `Building_<Nom>` en anglais (exemple : `Building_Cannon`). Le prefab de la défense le reçoit dans le champ `Data` de son composant `Defense`.
- **Projectiles des défenses** : dans `Prefabs/Defenses`, à côté de leur défense, nommés `Projectile_<Nom de la défense>` en anglais (exemple : `Projectile_Cannon`).
- **Visuels d'effet des défenses** : dans `Prefabs/Defenses`, nommés `Explosion_<Nom de la défense>` (exemple : `Explosion_Wizard`) ou d'après l'effet (`Laser_Beam`). Copie indépendante (Ctrl + D) plutôt que réutiliser celui d'une arme : changer l'un ne change pas l'autre.
- **Prefabs d'armes** : dans `Prefabs/Weapons`, nommés `Weapon_<Nom>` en anglais (exemple : `Weapon_MagicWand`). La racine porte la sous-classe de `Weapon` et son `AttackComponent`. Leurs tirs sont à côté, nommés `Projectile_<Nom de l'arme>` (exemple : `Projectile_MagicWand`).
- **Objets de test** (fausses cibles…) : prefabs rangés dans `Scenes/Tests`, jamais dans `Prefabs` (exemple : `TestEnemy`).
- **Sons** : dans `Audio/Music` (groupe Music du Mixer) et `Audio/Sfx/<Domaine>` (groupe SFX ; domaines `Ui`, `Cards`, `Game`, `Defenses`, `Enemies`, `Weapons`), nommés en anglais `Music_<Nom>`, `Jingle_<Nom>` et `Sfx_<Domaine>_<Nom>`, avec `_1`, `_2`… pour les variantes d'un même son (exemple : `Sfx_Enemy_Hit_2`). Les fichiers audio passent par Git LFS, quelle que soit la casse de leur extension (`.ogg`, `.wav`, `.mp3`, `.MP3`). Pour remplacer un son, écraser le fichier (même nom, même extension) afin de garder son `.meta` et les références. Liste des sons et déclencheurs : [Audio, « Liste des sons »](architecture/Audio.md#liste-des-sons).
- **Prefabs audio** : dans `Prefabs/Audio` (exemple : `GameAudio`, le lecteur d'effets et les sons des events de la scène).
- **Prefabs d'interface** : dans `Prefabs/UI` (exemple : `HUD`). Un champ qui désigne un objet de la scène (la tour…) n'est pas enregistré dans le prefab : il se remplit dans chaque scène (liste dans [UI, « HUD »](architecture/UI.md#hud)).
- **Données des ennemis** : un asset `EnemyData` par type dans `ScriptableObjects/Enemies`, nommé `Enemy_<Nom>` en anglais (exemple : `Enemy_Goblin`). Le menu Create > Enemies propose déjà le préfixe. Son champ `Prefab` désigne le prefab à faire apparaître. Son champ `Radius` (rayon au sol, en cases) doit suivre la taille du sprite : deux ennemis restent écartés de la somme de leurs rayons.
- **Données des vagues** : un asset `WaveData` par vague dans `ScriptableObjects/Waves`, nommé `Wave_<numéro sur deux chiffres>` (exemple : `Wave_01`) ; celles du tutoriel `Wave_Tuto_<numéro sur deux chiffres>`. Le menu Create > Enemies > Wave Data propose déjà le préfixe.
- **Prefabs d'ennemis** : dans `Prefabs/Enemies`, nommés `Enemy_<Nom>` en anglais. Chaque type d'ennemi a son prefab, même ordinaire, et son sprite dans `Sprites`, nommé comme le prefab (exemple : `Sprites/Enemy_Goblin`). Ses images d'animation sont à côté, avec le même nom suivi de `_Walk` et `_Dead`. Composants de la racine, ennemis spéciaux et gros mobs : voir [Ennemis, « Prefabs d'ennemis »](architecture/Enemies.md#prefabs-dennemis).

---

## 5. Inspector

- Pour exposer une variable dans l'inspector, utiliser `[SerializeField] private`, **jamais** `public` juste pour la rendre visible.
- Si un autre script a besoin de la lire, ajouter une propriété en lecture seule (`public int CurrentRound => _currentRound;`).
- Sur les valeurs réglables par le level design :
  - `[Header("…")]` pour regrouper les champs,
  - `[Tooltip("…")]` pour expliquer à quoi sert la valeur,
  - `[Range(min, max)]` pour borner les valeurs numériques.

---

## 6. Git

### Branches

- `main` contient toujours une version qui compile et se lance.
- **Une branche par tâche Jira**, nommée avec la clé de la tâche : `SCRUM-107-architecture`.
- On ne travaille jamais directement sur `main`.

### Commits

- La clé Jira en tête du message : `SCRUM-107 : ajout du GameManager`.
- Un commit = un changement cohérent. Éviter les commits fourre-tout.
- Avant de pousser : le projet compile et la console Unity n'affiche pas d'erreur.

### Scènes

- **Chacun teste dans sa propre scène** : `Scenes/Tests/Test_Prenom.unity`.
- **Une seule personne à la fois modifie la scène principale.** Prévenir l'équipe avant de l'ouvrir pour la modifier, et après avoir poussé.
- Raison : les conflits de merge sur les scènes Unity sont très difficiles à résoudre.

### `.gitignore`

Le dépôt utilise le `.gitignore` Unity standard. Ne jamais versionner les dossiers `Library/`, `Temp/`, `Logs/`, `obj/`, `Build/` ni `UserSettings/`.
 
---

## 7. Contrôles (Input System)

- Tous les contrôles sont définis dans un seul fichier d'actions : `Settings/Input/GameInputActions`. Il est déclaré comme *Project-wide Actions* (Project Settings > Input System Package), donc ses actions sont activées automatiquement au lancement.
- Deux maps :
  - `Gameplay` : `Move`, `Attack`, `Interact`, `Previous` et `Next` (molette vers le haut / le bas, croix gauche / droite : arme précédente / suivante), `Weapon1` à `Weapon4` (touches 1 à 4 : choisir l'arme de cet emplacement), `Pause`, `InstantVictory`, `DebugDraw` (F9 : lance un tirage de cartes de test, temporaire en attendant la boucle de jeu), `NextPhase` (F11 : raccourci de test, passe à la phase suivante), `Point` (position de la souris à l'écran, pour viser une case de la grille), `BuildConfirm` (clic gauche : poser la défense), `BuildCancel` (clic droit : annuler la pose). Le clic gauche est aussi lié à `Attack` : pendant une pose (`IsBuilding`), l'attaque de la sorcière l'ignore (`WeaponController`).
  - `UI` : utilisée par l'EventSystem pour les boutons et la souris. Ne pas la modifier.
- L'ancien système (`Input.GetKey`, `Input.mousePosition`…) est désactivé dans le projet et provoque une erreur.
- **Jamais de touche testée en dur dans un script.** Une nouvelle commande = une nouvelle action dans l'asset.
- Pour lire une action dans un script : `[SerializeField] private InputActionReference _moveAction;`, puis glisser l'action dans l'inspector. Pas de `FindAction("…")` avec le nom en texte.
  - Bouton à appui unique : s'abonner à `action.performed` dans `OnEnable`, se désabonner dans `OnDisable`.
  - Valeur continue ou bouton maintenu : lire dans `Update` avec `action.ReadValue<Vector2>()` ou `action.IsPressed()`.
- **Clavier AZERTY** : l'Input System repère les touches par leur position sur un clavier QWERTY. Pour obtenir ZQSD, on lie `W`, `A`, `S`, `D`.
- Dans chaque scène, le composant *Input System UI Input Module* de l'EventSystem pointe vers `GameInputActions` (et non vers `DefaultInputActions` du package).
- **Touches modifiables par le joueur** : l'onglet Commandes des paramètres change les touches des actions de jeu (pas les raccourcis de test F9 à F11). Ce sont des *binding overrides* enregistrés à part : le fichier d'actions n'est pas modifié. Une nouvelle action que le joueur doit pouvoir changer = une ligne de plus dans l'onglet (voir [UI, « Paramètres »](architecture/UI.md#paramètres)).
- Exemple complet : `Scripts/Core/Input/InputTester.cs` (déplacement, tir continu, attaque chargée en commentaire, boutons).

---

## 8. Layers

- Les layers servent à filtrer les requêtes physiques (`Physics.OverlapSphere`, raycasts). Exemple : le composant Ciblage ne cherche que sur les layers cochés dans son inspector.
- Layers du projet : `Enemy` (6), `Wall` (7), `Tower` (8), `Ground` (9).
- Ne jamais créer, renommer ni déplacer un layer sans prévenir l'équipe. La liste est enregistrée dans `ProjectSettings/TagManager.asset` : deux layers créés en même temps sur la même case provoquent un conflit Git, ou un objet qui se retrouve sur le mauvais layer.
- Un nouveau layer = une nouvelle entrée dans la liste ci-dessus, avec son numéro.
- `Ground` (9) : le sol du plateau. Il sert à repérer la case visée par la souris lors de la pose (raycast).

---

## 9. Sprites

- **Échelle : 1 case de la grille = 1 unité Unity = 64 pixels.** Tous les sprites sont importés avec *Pixels Per Unit* = 64, l'image du sol de la map comprise (`Map_Ground_V2`, 5888 × 3840 px, pivot au centre) : son *Max Size* est monté à 8192, sinon Unity la réduit à 2048 et elle devient floue.
- **Import** : *Texture Type* = Sprite (2D and UI), *Sprite Mode* = Single, *Pivot* = Bottom, *Generate Mip Maps* coché (dans Advanced). Sans les mip maps, les traits fins se cassent quand le sprite est affiché en petit.
- **Pivot en bas** pour tout ce qui est posé au sol (tour, défenses, ennemis, sorcière) : posé à Y = 0, l'objet touche le sol.
- **Pivot au centre** pour ce qui vole (projectiles) : le sprite est centré sur la position de l'objet.
- **Posé à plat au sol** (pièges) : le `Visual` a une **Rotation X de 90°**, comme une dalle, et non l'angle de la caméra ; légèrement au-dessus du sol (Y ≈ 0,02 à 0,2) pour ne pas disparaître dedans. Un objet debout posé sur le piège (la bombe) garde la rotation de la caméra. Tous les sprites du piège ont un *Order in Layer* de **-1** : sinon, posés plus haut que le pied des ennemis, ils sont dessinés par-dessus l'ennemi qui marche dessus.
- **Rendu en sprite, même sans visuel définitif** : les visuels provisoires sont des sprites, jamais des formes 3D (cube, sphère). Un sprite provisoire peut être généré par Unity (clic droit > Create > 2D > Sprites > Circle ou Square) et se nomme `<Objet>_Placeholder` (exemple : `Projectile_Placeholder`), à remplacer.
- **Collider ou pas** : le collider sert de hitbox et n'est jamais visible. Il est sur la racine quand l'objet doit être trouvé par la physique (cibles des tours et des ennemis : `Physics.OverlapSphere`). Un projectile guidé n'en a pas : il touche par distance.
- **Format** : PNG à fond transparent, rangé dans `Assets/_Project/Sprites/`. Prévoir des traits épais : les sprites sont affichés petits à l'écran.
- **Structure d'un prefab affiché en sprite** :
  - la racine porte le collider, les scripts et le layer, et n'est **jamais inclinée** ;
  - un enfant `Visual` porte le *Sprite Renderer*, avec une **Rotation X égale à l'angle de la caméra** (60° aujourd'hui), pour que le sprite apparaisse droit à l'écran.
  - le `Visual` est placé sur le **bord avant de l'empreinte** : position Z = − profondeur / 2 (exemple : −1,5 pour une empreinte de 3 × 3, −2 pour la tour). L'image penche ainsi vers l'arrière par-dessus ses propres cases.
- **Transparence** : la tour, les défenses et les ennemis portent un `OcclusionFader` sur leur racine. *Can Fade* coché pour ce qui est debout et peut cacher un ennemi (tour, défenses), *Fade For Defenses* seulement sur la tour, *Hidden As* = `Defense` ou `Enemy` selon l'objet ([Build, « Transparence »](architecture/Build.md#transparence-occlusionfader)).
- Si l'angle de la caméra change, il faut changer la rotation du `Visual` de tous les prefabs.
- **Matériaux** : préfixe `M_` (exemple : `M_Ground_Placeholder`).

---

## 10. Plateau et caméra

Valeurs provisoires.

- **Une seule carte.** La variété du jeu vient des vagues.
- **Plateau** : 92 × 60 cases, avec **1 case = 1 unité**. Une bordure cachée hors de l'écran sert à l'apparition des ennemis et n'est pas constructible. Prefab `Ground`.
- **Repère** : la tour est au centre, en (0, 0, 0). La surface du sol est à Y = 0.
- **Tour** : prefab `Tower`, layer Tower. Sa base occupe **4 × 4 cases** (Box Collider de 4 × 8 × 4). Son image change selon ses PV : `Tower`, `Tower_Damaged`, `Tower_Ruined`, `Tower_Destroyed`.
- **Empreinte** : la place occupée au sol par un objet se mesure **à sa base**, pas à la taille de son sprite. Un sprite haut déborde visuellement sur les cases de derrière sans les occuper.
- **Ancrage d'une empreinte** : dans le code, une empreinte est désignée par la case de son **coin bas-gauche** (les plus petits x et z), comme les zones bloquées. Elle couvre les cases de ce coin jusqu'à coin + taille − 1 sur chaque axe. Pour le joueur, le mode construction centre l'empreinte sous la souris : le coin est calculé à partir de la case visée (case visée − taille / 2).
- **Caméra** : un objet `CameraRig` à l'origine, avec une Rotation X de 60°, ce qui donne une vue du dessus inclinée de 30°. `Main Camera` est son enfant, en position locale (0, 0, -50) et en rotation (0, 0, 0). Elle est orthographique, avec une *Size* d'environ 23,6 pour un écran en 16:9. Pour changer l'angle, on ne modifie que le rig.
- **Ombres** : la distance maximale des ombres dans les réglages URP doit couvrir tout le plateau.
- **Attention à l'apparition des ennemis** : les sprites dépassent vers le haut de l'écran. Un ennemi qui apparaît dans la bordure cachée du **bas** (côté caméra) sera en partie visible. Il faut donc le faire apparaître plus loin de ce côté : le gestionnaire de vagues n'utilise que la dernière rangée du bas. Les sprites de moins de 2 cases de haut y restent invisibles ; le troll, la nécromancienne et l'ex de la sorcière dépassent de quelques pixels.

---

## 11. Zones bloquées

- Les cases bloquées par le décor (rivière, rochers…) sont saisies dans l'Inspector de la grille, sous forme de zones rectangulaires. Chaque zone a une position et une taille en cases. Pour la map du jeu, elles sont produites par le générateur `Tools/MapGenerator` à partir des formes du décor, et pas modifiées à la main ([Map.md, §5](Map.md#5-modifier-la-map--le-générateur)).
- **Deux catégories** :
  - **non constructible** : on ne peut pas y poser de défense, mais les ennemis au sol peuvent y passer (cailloux, chemin…) ;
  - **non constructible et infranchissable** : ni défense, ni ennemi (rivière…).
- Les zones sont dessinées en gizmos dans la vue Scene, par-dessus l'image du sol : on les ajuste à l'œil.
- Le décor est peint sur l'image du sol, avec le moins de sprites de décor possible. Si on ajoute ou déplace un élément de décor qui bloque, on met à jour les zones et l'image du sol ensemble.

---

## 12. Documentation

- Les documents de référence sont dans le **dépôt**, dossier `docs/` :
  - `README.md` : index des documents et vue d'ensemble du jeu ;
  - `Conventions.md` : les règles (ce document) ;
  - `architecture/` : une fiche par système (`Core`, `Combat`, `Grid`, `Defenses`, `Cards`, `Enemies`, `Waves`, `Weapons`, `Player`, `Tower`, `UI`, `Score`, `Audio`, `Build`) ;
  - `Equilibrage.md` : les tableaux de valeurs (bâtiments, ennemis, vagues) ;
  - `Map.md` : le plan de la map et ses zones bloquées ;
  - `Jira.md` : l'index des tickets Jira, chacun relié à la section qui le décrit.
- **Un changement dans le code qui modifie ce que décrivent ces documents** (nouveau namespace, dossier, action d'Input, layer, event, composant commun, appel au GameManager…) **met à jour les documents dans la même branche que le code**.
- **Plan d'une fiche** : `# Système`, son rôle en 2 ou 3 phrases, puis une section `##` par composant. Dans chaque section, des paragraphes en gras, toujours dans cet ordre : **Rôle**, **API publique**, **Réglages**, **À relier dans Unity**, **Pièges**, **Tester** (un paragraphe sans contenu est omis). Un nouveau système = une nouvelle fiche, ajoutée au `README.md`.
- **Pas de Jira dans les documents techniques** : ni clé `SCRUM-…`, ni historique (« corrigé avec… »), dans les fiches, les Conventions, `Equilibrage.md`, `Map.md` et le `README.md`. Seules les règles Git (section 6) citent une clé, comme exemple de nom de branche et de message.
- **Chaque tâche ajoute sa ligne dans `Jira.md`** : clé, titre du ticket, lien vers la ou les sections qui le décrivent, sous l'epic du ticket.
- Le fichier `CLAUDE.md` à la racine du dépôt donne ces règles à Claude Code, qui les applique automatiquement.

---

## 13. Textes affichés et traduction

- Le jeu est en français et en anglais, avec le package **Unity Localization**. Réglages dans `Settings/Localization` : `LocalizationSettings`, les langues (`Locales/Locale_fr`, `Locale_en`) et la table de textes `UI` (`Tables`).
- **Tout texte affiché au joueur passe par la table `UI`**, pas de texte écrit en dur dans un TextMeshPro : sur l'objet du texte, ajouter le composant *Localize String Event* (clic droit sur le composant TextMeshPro > Localize), choisir la table `UI` et la clé, et relier *Update String* au champ `text` du TextMeshPro. Le texte écrit dans le TextMeshPro n'est qu'un aperçu dans l'éditeur.
- **Clés** en anglais, en minuscules, rangées par écran avec des points : `menu.new_game`, `settings.tab.sound`, `action.attack`. Chaque clé a un texte en français et en anglais (fenêtre Window > Asset Management > Localization Tables).
- Texte construit dans un script (nombre, nom) : une entrée avec des emplacements (`{0}`) et `LocalizedString` dans le script, plutôt que de coller des morceaux de texte.
- Les textes du HUD et des cartes, écrits avant l'arrivée de la traduction, ne sont pas encore traduits : à passer dans la table quand on y touche.
- Le package utilise les Addressables (`Assets/AddressableAssetsData`, créé par le package : ne pas le modifier à la main).

---

## 14. Règles d'architecture

- Le GameManager est le seul Singleton. Pour en ajouter un autre, on en discute en équipe.
- Entre objets de la scène : une référence dans l'inspector.
- Objet créé pendant la partie (ennemi, défense, projectile) : celui qui le crée lui donne ses références.
- Jamais de GameObject.Find ou FindFirstObjectByType dans le code du jeu.
- S'abonner à un event dans OnEnable, se désabonner dans OnDisable.
