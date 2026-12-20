# Grille et mode construction

Le code est dans `Scripts/Grid`, et l'interface dans `Scripts/Core/Placement`. La grille sert d'abord à **poser les défenses**. Pour les ennemis, elle indique seulement quelles zones sont bloquées : ils se déplacent de façon fluide, pas de case en case. Les défenses elles-mêmes sont décrites dans [Défenses](Defenses.md).

## Grille

**Rôle** : `IPlacementGrid` (dans `Scripts/Core/Placement`), implémentée par `GridComponent`, objet unique de la scène. Ceux qui en ont besoin reçoivent une référence dans l'inspector.

**API publique** :
- **Repère** : 92 × 60 cases, 1 case = 1 unité, la tour au centre. Une case est désignée par ses deux indices (`Vector2Int`, x = colonne sur l'axe X, y = ligne sur l'axe Z).
- **Conversions** : `WorldToCell(position)` donne la case qui contient une position du monde (peut être hors du plateau : vérifier avec `IsInside`) ; `CellToWorld(case)` donne le centre de la case (à Y = 0).
- **Dimensions** : `Width` et `Height`, en cases.
- **Chaque case porte trois informations** : constructible (bordure, base de la tour, zones bloquées), franchissable (zones infranchissables, et défenses dont `IsBlockingPath` est vrai : seul le mur bloque), et son occupant. La base de la tour n'est pas constructible mais reste franchissable : les ennemis doivent pouvoir l'atteindre.
- **Pour la pose** (liste des défenses, mode construction) :
  - `CanPlace(coin, empreinte)` : vrai si toutes les cases de l'empreinte sont dans le plateau, constructibles et libres ;
  - `TryOccupy(coin, défense)` : enregistre la défense sur toutes les cases de son empreinte (lue dans `Footprint`). Renvoie false si la pose est impossible ou si la défense est déjà posée ;
  - `Free(défense)` : retire une défense de toutes ses cases. La grille retient les cases de chaque défense, il suffit donc de lui donner la défense ;
  - `GetCenteredAnchor(case, empreinte)` : coin d'une empreinte centrée sur une case (case − empreinte / 2), pour centrer l'aperçu sous la souris ;
  - `GetFootprintCenter(coin, empreinte)` : centre de l'empreinte dans le monde, où placer la défense ou son aperçu.
- **Pour les ennemis** : `IsWalkable(position)` et `IsWalkable(case)` : « cette zone est-elle franchissable ? ».
- **`GetOccupant(case)`** : la défense posée sur une case, ou null (par exemple pour le sapeur, qui détruit les murs des cases voisines).
- **Event `OccupancyChanged`** (global) : déclenché quand une défense est posée ou libérée. Il permet au calcul du chemin de se mettre à jour quand un mur apparaît ou disparaît.
- **Défense détruite** : si la défense a un `HealthComponent`, la grille s'abonne à son `Died` dans `TryOccupy` et libère ses cases à sa mort.
- **Ancrage d'une empreinte** : coin bas-gauche. Les méthodes de pose reçoivent ce coin et la taille de l'empreinte. Le mode construction calcule le coin pour que l'empreinte soit centrée sous la souris (voir [Conventions, section 10](../Conventions.md#10-plateau-et-caméra)).

**Réglages** (inspector) : dimensions (forcées à des nombres pairs pour que la tour reste centrée), largeur de la bordure cachée (`Border Size`, 4 cases), côté de la base de la tour (`Tower Size`, 4 cases), zones bloquées.

**Tester** :
- **Gizmos** (éditeur uniquement) : lignes de la grille, contour jaune du plateau, contour cyan de la zone constructible, base de la tour en bleu, zones bloquées (orange : non constructible, rouge : infranchissable). En mode Play : cases occupées en jaune, case visée en vert (constructible) ou rouge.
- **Affichage en jeu** : *bonus, pas prévu pour l'instant*. Les gizmos n'existent que dans l'éditeur ; en jeu, le joueur repère la grille grâce à l'aperçu de la défense, qui saute de case en case et devient vert ou rouge.
- **Exemple et test** : `GridOccupantTester`, défense factice réglable (empreinte, bloque ou non le chemin). En mode Play, clic droit sur le composant : « Poser ici » (centre l'empreinte sur la case sous l'objet), « Retirer », « Tester la case sous moi ».

## IGridOccupant

**Rôle** : en plus de `IsBlockingPath`, l'interface fournit son **empreinte** (`Footprint`, largeur × profondeur en cases). Tout prefab de défense (`BuildingCardData`) doit fournir les deux.

## Case visée par la souris

**Rôle** : `GridPointer`, sur le même objet que la grille. Il lance un rayon depuis la caméra sur le layer `Ground`, à partir de l'action `Point`.

**API publique** : à lire : `HasHoveredCell` (la souris vise le plateau), `HoveredCell` et `ScreenPosition` (position de la souris à l'écran, lue dans l'action `Point`).

**Réglages** : la grille, la caméra, l'action `Point`, les layers du rayon (Ground uniquement).

## Mode construction

**Rôle** : `BuildingPlacer`, sur le même objet que la grille, implémente `IBuildingPlacer`.

**API publique** :
- `StartBuilding(prefab)` : refusé hors de la phase `PlacementDefense` ou si le prefab n'a pas de composant `IGridOccupant`. Crée un aperçu (copie du prefab, colliders et scripts désactivés) qui suit la souris de case en case, centré sur la case visée, vert si `CanPlace` le permet, rouge sinon. Pour une défense qui tire, un cercle de sa portée (`BuildingData.Range`) est posé à plat au sol autour de l'aperçu et le suit (anneau dessiné par le code, couleur Range Color) ; pas de cercle sans portée (pièges, mur) ni pour une portée qui couvre tout le plateau (100 cases ou plus : tour laser). Appelé pendant une pose, il remplace l'aperçu sans déclencher `BuildCancelled`.
- Clic gauche (`BuildConfirm`) : si la pose est possible, crée la défense au centre de l'empreinte, lui transmet la tour centrale (`SetCentralTower`), l'enregistre dans la grille (`TryOccupy`), arrête la pose puis déclenche `DefenseBuilt`. Ignoré pendant la pause, au-dessus d'un élément d'interface cliquable et actif (`InteractiveUi`, voir [Armes, WeaponController](Weapons.md#weaponcontroller) : la barre de vie, le score et les textes du HUD n'empêchent pas la pose), et sur l'image même où la pose a commencé (le clic sur une carte ne pose pas la défense).
- Clic droit (`BuildCancel`), `CancelBuilding()` ou changement de phase : arrête la pose, puis déclenche `BuildCancelled`.
- Une pose = une défense. Pour poser plusieurs bâtiments (une carte de murs), la liste des défenses rappelle `StartBuilding` après chaque `DefenseBuilt`.
- **Côté liste des défenses** : fait par `DefenseInventoryView` ([Cartes, « Pose depuis la liste des défenses »](Cards.md#pose-depuis-la-liste-des-défenses)) : au clic sur une ligne, `StartBuilding(carte.BuildingPrefab)` ; sur `DefenseBuilt`, `DefenseInventory.Remove(carte)` ; sur `BuildCancelled`, sortie de la sélection.

**Réglages** : la grille, le `GridPointer`, les actions `BuildConfirm` et `BuildCancel`, la tour centrale, les couleurs de l'aperçu et celle du cercle de portée.

**Tester** : **Exemple et test du mode construction** : `BuildingPlacerTester`. En mode Play, clic droit sur le composant : « Passer en phase de pose », « Construire la défense 1 / 2 », « Lancer la vague (annule la pose) ». Il écrit `DefenseBuilt` et `BuildCancelled` dans la console. La scène a besoin d'un `GameManager`.
