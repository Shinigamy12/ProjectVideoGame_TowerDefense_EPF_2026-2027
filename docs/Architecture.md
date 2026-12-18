# Architecture de base

Comment les systèmes du jeu communiquent entre eux. Pour le nommage et les dossiers, voir le document Conventions.

## 1. Le GameManager

Il connaît l'état de la partie et décide quand on change de phase. Il ne fait pas le travail des autres systèmes : il annonce, les autres réagissent.

- Accès : GameManager.Instance (c'est le seul Singleton du projet).
- À lire : CurrentPhase, CurrentRound, MaxRounds, IsPaused, IsGameplayFrozen, IsGameOver.
- Temps du jeu : le GameManager est le seul à écrire `Time.timeScale`. Le jeu est figé pendant la pause, pendant un choix de carte et après la fin de partie. Ces causes se cumulent : reprendre après une pause pendant un tirage laisse le jeu figé (SCRUM-29).
- À écouter : PhaseChanged (nouvelle phase), RoundStarted (nouvelle manche) et PauseChanged (pause ou reprise).

## 2. Les phases

```
DrawCard → PlacementDefense → WaveDefense
    ↑                                  │
    └──── manche suivante ←────────────┤
                                       └→ Victory (après la dernière manche)
 
Tour détruite → Defeat
```

La pause n'est pas une phase : pendant la pause, la phase ne change pas.

## 3. Qui prévient le GameManager

- Système de cartes → EndDrawing(), quand les tirages sont finis.
- Bouton « Lancer la vague » du HUD (`RoundPhaseHud`, SCRUM-143) → StartWave().
- Gestionnaire de vagues (`WaveManager`, SCRUM-79) → EndWave(), quand tous les ennemis de la vague sont apparus et qu'il n'en reste plus en vie, invocations comprises.
- Tour détruite → TriggerDefeat() (à brancher dans SCRUM-25).
- Menu pause → SetPaused(true) ou SetPaused(false).
- Écran de choix des cartes → SetGameplayFrozen(true) à l'ouverture, SetGameplayFrozen(false) au choix (SCRUM-29). Ce n'est pas une pause : pas de `PauseChanged`, donc pas de menu pause ni de son coupé.
- Raccourci de test F11 (`NextPhaseCheat`, action `NextPhase`, dans `Scripts/Core/Cheats`) → selon la phase : EndDrawing(), StartWave() ou EndWave() (SCRUM-140). Ignoré pendant la pause, un choix de carte et après la fin de partie. Les ennemis encore en vie restent sur le plateau.
- Test : saut de manche → JumpToRound(manche) (SCRUM-141). Passe directement au tirage de cette manche (`RoundStarted` puis `PhaseChanged` vers `DrawCard`), sans jouer les vagues d'avant. Refusé pendant une vague, la pause, un choix de carte et après la fin de partie. Dans l'inspector du GameManager : champ *Test Target Round*, puis clic droit > « Test : aller à la manche choisie », puis F11 deux fois pour lancer la vague.

Un appel au mauvais moment est ignoré : on ne peut pas lancer une vague pendant le tirage.

Ce sont des appels directs et non des events : il n'y a qu'un destinataire, connu d'avance.

## 4. Les events du jeu (SCRUM-108)

Technique : events C# (`event Action<T>`). Les UnityEvent sont réservés aux boutons d'UI (`onClick`).

### Event d'instance ou event global

- **Event d'instance** : déclaré dans un composant présent en plusieurs exemplaires (le composant PV de chaque ennemi). Il faut une référence vers l'objet précis pour s'y abonner, et on n'entend que lui.
- **Event global** : déclaré dans un objet unique de la scène (GameManager, gestionnaire de vagues…). On s'y abonne une fois, via une référence dans l'inspector. « Global » ne veut pas dire `static` : c'est un event normal sur un objet unique.
- **Relais** : pour écouter des objets créés pendant la partie (les ennemis), c'est leur créateur qui s'abonne à leur event d'instance et le réannonce sur son propre event global. Exemple : le gestionnaire de vagues écoute le `Died` de chaque ennemi qu'il fait apparaître et déclenche `EnemyKilled`.

### Liste des events

| Event | Émetteur | Abonnés | Données transmises | Instance ou global |
|---|---|---|---|---|
| `PhaseChanged` | GameManager | Cartes (lancer le tirage), grille (activer la pose), vagues (lancer le spawn), UI (texte de la phase et bouton « Lancer la vague », `RoundPhaseHud`, SCRUM-143 ; écrans victoire / défaite), son | La nouvelle `GamePhase` | Global |
| `RoundStarted` | GameManager | HUD (numéro de manche, `RoundPhaseHud`, SCRUM-143), vagues (choisir la vague de la manche) | Le numéro de manche (`int`) | Global |
| `PauseChanged` | GameManager | Menu pause, sons, tout ce qui doit se figer, HUD (bouton « Lancer la vague » grisé, SCRUM-143) | `bool` (en pause ou non) | Global |
| `DamageTaken` | `HealthComponent` (SCRUM-171) | Tour → HUD (barre de PV), feedbacks de dégâts | Dégâts reçus + PV restants (`float`, `float`) | Instance |
| `Died` | `HealthComponent` (SCRUM-171) | Tour → script de la tour, qui appelle `TriggerDefeat()`. Ennemi → `Enemy` (se détruit, SCRUM-128) et gestionnaire de vagues. Mur → `Defense` (se détruit) et grille (libérer ses cases, SCRUM-168) | Le `HealthComponent` qui est mort | Instance |
| `EnemyKilled` | Gestionnaire de vagues, `WaveManager` (relais des `Died`, SCRUM-79) | Score, HUD | L'ennemi tué (`Enemy`) | Global |
| `WaveCleared` | Gestionnaire de vagues, `WaveManager` (SCRUM-79) | Sons, feedbacks de fin de vague (émis juste avant `EndWave()`) | Rien | Global |
| `CardsDrawn` | `CardDrawer` (SCRUM-28) | Interface de choix (SCRUM-29, afficher les cartes proposées), testeur du tirage | Les cartes tirées (`IReadOnlyList<CardData>`) | Global |
| `CardPicked` | `CardChoiceScreen` (SCRUM-29) | Son, feedbacks (l'effet est déjà appliqué par `CardChoiceScreen` avant l'event, SCRUM-124) | La `CardData` choisie | Global |
| `Changed` | `DefenseInventory` (SCRUM-30) | Liste des défenses à droite (`DefenseInventoryView`) | Rien : relire `Cards` et `GetCount` | Global |
| `DefenseBuilt` | Mode construction, `BuildingPlacer` (`IBuildingPlacer`, SCRUM-18) | Liste des défenses (retirer la carte en cours), son | La défense posée (`GameObject`) | Global |
| `BuildCancelled` | Mode construction, `BuildingPlacer` (`IBuildingPlacer`, SCRUM-18) | Liste des défenses (sortir de la sélection, la carte reste) | Rien | Global |
| `OccupancyChanged` | Grille, `GridComponent` (SCRUM-14) | Calcul du chemin des ennemis, `EnemyPathfinder` (le recalculer quand un mur est posé ou détruit, SCRUM-40) | Rien : relire `IsWalkable` | Global |
| `PathsUpdated` | Calcul du chemin, `EnemyPathfinder` (SCRUM-40) | Ennemis (relire leur chemin, détecter un blocage : SCRUM-41, SCRUM-169), testeur du chemin | Rien : relire `HasPath` / `TryGetNextWaypoint` | Global |
| `Summoned` | `EnemySummoner` (SCRUM-165, SCRUM-194) | Gestionnaire de vagues (compter les ennemis invoqués et s'abonner à leur `Died` : la vague ne se termine qu'à la mort du dernier) | L'ennemi invoqué (`Enemy`) | Instance |
| `DeathFinished` | `EnemyAnimator` (SCRUM-197) | `Enemy` (détruit l'ennemi à la fin de son animation de mort) | Rien | Instance |
| `WeaponAdded` | `WeaponInventory` (SCRUM-26) | HUD des armes, son | L'emplacement et l'arme créée (`int`, `Weapon`) | Global |
| `ActiveWeaponChanged` | `WeaponInventory` (SCRUM-26) | HUD des armes (arme sélectionnée), visuel de la sorcière | Le nouvel emplacement actif et son arme (`int`, `Weapon`) | Global |

Pas d'event dédié pour le début et la fin de vague, ni pour la victoire et la défaite : `PhaseChanged` les couvre (entrée et sortie de `WaveDefense`, phases `Victory` et `Defeat`).

### Règles des events

- S'abonner dans `OnEnable`, se désabonner dans `OnDisable`.
- Un event part **après** la mise à jour de l'état : quand `PhaseChanged` est déclenché, `CurrentPhase` est déjà à jour.
- `Died` ne part qu'une seule fois, même si deux coups mortels arrivent dans la même frame.
- **Piège de l'ordre d'exécution :** au chargement de la scène, l'`OnEnable` d'un script peut s'exécuter avant l'`Awake` du GameManager. `GameManager.Instance` est alors encore null. Le GameManager s'exécute donc en premier (`[DefaultExecutionOrder]` avec une valeur négative).

### À valider avec l'équipe

- Décidé (SCRUM-42) : un ennemi qui atteint la tour ne disparaît pas. Il l'attaque tant qu'il est en vie et ne disparaît que s'il est tué : un seul signal suffit donc au gestionnaire de vagues pour savoir quand la vague est vide, le `Died` de chaque ennemi.
- Noms des events de pose : on garde ceux de `IBuildingPlacer`, `DefenseBuilt` et `BuildCancelled` (SCRUM-18). `DefenseBuilt` ne transmet pas la carte : la liste des défenses sait déjà quelle carte a lancé la pose.

## 5. Points de vie (SCRUM-171)

Le code est dans `Scripts/Core/Health`. La tour, les ennemis et les murs utilisent tous le même composant.

- **`IDamageable`** : interface de toute cible attaquable, avec `transform` (sa position), `IsAlive` (la cible est vivante) et `TakeDamage(float damage)`. Les attaquants (composant Attaque, projectiles, ciblage) ne connaissent que cette interface.
- **`HealthComponent`** : implémente `IDamageable`. Les PV max sont réglés dans l'inspector (minimum 1). `TakeDamage` ignore les dégâts nuls ou négatifs et les cibles déjà mortes, et les PV ne descendent pas sous 0.
- **`SetMaxHealth(float)`** : remplace les PV max et remet les PV au maximum. Appelé par celui qui crée l'objet, par exemple le gestionnaire de vagues avec les données de l'ennemi. À n'appeler que sur un objet neuf : sur une cible morte, il la ramène à la vie.
- **Events** : `DamageTaken` (dégâts reçus, PV restants) à chaque coup, puis `Died` (le `HealthComponent`) quand les PV atteignent 0. Voir le tableau de la section 4.
- **PV et dégâts en `float`** : pas d'arrondi des dégâts. À l'affichage, arrondir les PV au supérieur (`Mathf.CeilToInt`) : une cible à 0,3 PV est vivante et doit afficher 1.
- **Invincible (test, SCRUM-208)** : case *Is Invincible* dans l'inspector (lisible avec `IsInvincible`). Cochée, `TakeDamage` ignore tous les coups : pas de `DamageTaken`, pas de `Died`. Sert à garder la tour en vie pour regarder une vague entière ; se coche et se décoche en mode Play. Vaut pour tout `HealthComponent` (un mur invincible résiste aussi au sapeur). Ne jamais la laisser cochée sur un prefab.
- **Armure** : prévue plus tard, dans `TakeDamage`, avec un minimum de 1 dégât.
- **Exemple et test** : `HealthTester` (clic droit sur le composant dans l'inspector pendant le jeu).

## 6. Ciblage (SCRUM-172)

Le code est dans `Scripts/Core/Combat`. Le composant `TargetingComponent` trouve la cible attaquable la plus proche. Il sert aux défenses, aux ennemis qui attaquent les murs, au kamikaze et au verrouillage de la sorcière.

- **Réglages** : Target Layers (layers des cibles recherchées, voir la section Layers des Conventions) et Target Range (portée). Les autres scripts lisent la portée avec `TargetRange`.
- **SetRange(float)** : remplace la portée. Une valeur inférieure à 0,1 est ignorée. Utilisé par les défenses pour appliquer leurs données (SCRUM-130).
- **`FindClosestTarget()`** : renvoie l'`IDamageable` vivant le plus proche dans la portée, ou `null` s'il n'y en a aucun. La recherche utilise `Physics.OverlapSphere` : chaque cible a besoin d'un collider sur le bon layer. L'`IDamageable` est cherché sur l'objet du collider, puis sur ses parents.
- **`FindTargetClosestTo(Vector3 point)`** (SCRUM-131) : même recherche dans la portée du composant, mais renvoie la cible la plus proche **du point donné**. Les tours l'appellent avec la position de la tour centrale. `FindClosestTarget()` l'appelle avec la position du composant : la recherche n'est écrite qu'une fois.
- **`FindTargetsClosestTo(Vector3 point, int maxCount, List<IDamageable> results)`** (SCRUM-203) : même recherche, mais remplit `results` avec jusqu'à `maxCount` cibles, triées de la plus proche à la plus éloignée du point (distance au sol). La liste est vidée au début : l'appelant la crée une fois et la réutilise. Une cible qui a plusieurs colliders n'apparaît qu'une fois. Utilisée par la tour laser.
- **Distance mesurée au sol** : la hauteur est ignorée pour choisir la cible la plus proche. La détection, elle, reste une sphère.
- **Recherche à la demande** : le composant ne garde pas de cible et ne cherche jamais tout seul. C'est l'appelant qui décide quand relancer la recherche, par exemple le script d'une défense quand sa cible meurt ou sort de portée. La référence renvoyée suit l'objet : relire `target.transform.position` donne sa position à jour.
- **Gizmo** : cercle de la portée dessiné au sol dans la vue Scene quand l'objet est sélectionné (éditeur seulement, exclu du build).
- **Exemple et test** : `TargetingTester` (clic droit sur le composant dans l'inspector). À lancer en mode Play : en mode édition, les PV ne sont pas encore remplis et toutes les cibles passent pour mortes.

## 7. Attaque (SCRUM-173)

Le code est dans `Scripts/Core/Combat`. Le composant `AttackComponent` gère ce qui est commun à toutes les attaques : les dégâts et la cadence. Il ne choisit pas ses cibles : c'est son utilisateur (défense, arme, ennemi) qui les trouve et les lui passe.

- **Réglages** : Damage (dégâts infligés à chaque cible touchée) et Cooldown (délai entre deux attaques, en secondes).
- **`IsReady`** : le délai est écoulé et le jeu n'est pas figé. Pendant la pause, un tirage ou la fin de partie (`Time.timeScale` à 0), aucune attaque ne part, même une attaque déjà prête (SCRUM-29).
- **`TryAttack()`** : ne regarde que le délai. S'il est écoulé, relance le délai, émet `Attacked` et renvoie `true` ; sinon, renvoie `false`.
- **`DealDamage(IDamageable)`** : inflige les dégâts du composant à une cible. Une cible nulle ou morte est ignorée.
- **Enchaînement** : vérifier `IsReady`, trouver la ou les cibles, puis appeler `TryAttack()` et, s'il réussit, `DealDamage()` sur chaque cible. La cible se cherche avant `TryAttack` : sans cible, le délai n'est pas consommé et `Attacked` ne part pas. Exception : les armes de la sorcière frappent même dans le vide, dès que le joueur attaque (tir ou coup de zone sans ennemi), et consomment leur cooldown.
- **Exemples d'assemblage** : un canon associe l'Attaque et le Ciblage, et attaque tout seul dans l'`Update` de son script. Une épée associe l'Attaque et une détection de zone dans le script de l'arme, déclenchée par l'action `Attack`. Un ennemi contre un mur associe l'Attaque et un Ciblage réglé sur le layer Wall.
- **`Attacked`** : event d'instance sans paramètre, émis à chaque attaque, pour les sons et les effets.
- **`SetDamage(float)`** : remplace les dégâts, par exemple après une amélioration d'arme. Les bonus s'additionnent sur les dégâts de base (10 de base et deux bonus de 10 % donnent 12, pas 12,1), donc l'appelant garde la base. Où la garder reste à décider avec Valentine.
- **SetCooldown(float)** : remplace le délai entre deux attaques. Une valeur inférieure à 0,05 est ignorée. Utilisé par les défenses pour appliquer leurs données (SCRUM-130).
- **Exemple et test** : `AttackTester` (clic droit sur le composant, ou case « Attaque automatique » pour simuler un canon). À lancer en mode Play.

## 8. Projectile (SCRUM-174)

Le code est dans `Scripts/Core/Combat`. `Projectile` est une classe abstraite qui gère ce qui est commun à tous les projectiles : la vitesse, la durée de vie et les dégâts à l'impact. Le déplacement et la détection de l'impact dépendent du type de tir : ils sont écrits dans une sous-classe, par ceux qui en ont besoin (défenses à distance, armes à distance).

- **Réglages** : Speed (vitesse, en unités par seconde) et Max Life Time (durée de vie, en secondes). Ils apparaissent dans l'inspector de chaque sous-classe. Les sous-classes lisent la vitesse avec `Speed`.
- **Durée de vie** : sécurité commune. Le projectile disparaît au bout de Max Life Time, même s'il n'a rien touché. Pour un tir en ligne droite, elle sert aussi de portée max. Le décompte suit `Time.deltaTime` : la pause le fige.
- **`Initialize(AttackComponent)`** : retient l'attaque du tireur et remet la durée de vie au maximum. Appelée par la méthode de lancement de chaque sous-classe. Sans elle, le projectile disparaît dès sa première frame.
- **`Move()`** : méthode abstraite, appelée à chaque frame par l'`Update` de la base. Chaque sous-classe y écrit son déplacement et sa détection de l'impact. Les sous-classes ne déclarent pas d'`Update` : celui de la base ne serait plus appelé.
- **`HitTarget(IDamageable)`** : inflige les dégâts avec le `DealDamage` de l'attaque du tireur, puis fait disparaître le projectile. Les dégâts sont lus à l'impact. Si l'attaque n'existe plus, le projectile disparaît sans infliger de dégâts.
- **`Despawn()`** : seul endroit où un projectile disparaît (`Destroy` aujourd'hui, réutilisation des projectiles possible plus tard). Une sous-classe l'appelle pour disparaître sans dégâts : cible morte en vol, obstacle touché.
- **Piège** : `Destroy` n'est pas immédiat. Dans `Move`, faire `return` juste après `HitTarget` ou `Despawn`, sinon le projectile peut toucher deux fois.
- **Côté tireur** : un objet enfant vide au bout du canon ou de l'arme (`_firePoint`) et un champ prefab typé avec la sous-classe. Enchaînement : trouver la cible, `TryAttack()`, `Instantiate` du projectile au `_firePoint`, puis sa méthode de lancement. Le tireur n'appelle pas `DealDamage` : c'est le projectile qui le fait à l'impact.
- **Sous-classe guidée, `HomingProjectile` (SCRUM-131)** : dans `Scripts/Grid`, utilisée par les défenses. Lancement : `Launch(AttackComponent, IDamageable)`. Suit la cible à chaque frame ; l'impact est détecté par distance (Hit Distance, 0,3 par défaut), sans collider. Si la cible meurt ou est détruite en vol, le projectile va jusqu'à sa dernière position connue puis appelle `Despawn`, sans dégâts. Il vise la position de la cible, c'est-à-dire sa racine, donc ses pieds : un point de visée sur les ennemis est à discuter si le rendu gêne. Explosion Radius > 0 (SCRUM-200, tour de sorcier) : arrivé à la dernière position connue de la cible, le tir explose et inflige ses dégâts à tous les ennemis du cercle (`AreaDamage.DealInRadius`, layers Explosion Layers), même si la cible est morte en vol ; visuel facultatif (Explosion Effect, d'une case de diamètre, agrandi au diamètre de l'explosion, affiché Explosion Effect Duration secondes). Mêmes réglages que l'explosion de `StraightProjectile`. À 0 (canon, archer), rien ne change.
- **Sous-classe en ligne droite, `StraightProjectile` (SCRUM-183)** : dans `Scripts/Weapons`, utilisée par les armes de la sorcière. Lancement : `Launch(AttackComponent, direction, multiplicateur de vitesse)`. Direction fixe, à plat (la hauteur ne change pas). L'impact est cherché par un `SphereCast` entre la position de l'image précédente et la nouvelle (Hit Radius, 0,3 par défaut), sur les layers réglés dans Target Layers (`Enemy`) : un tir rapide ne traverse pas une cible entre deux images. Max Hits : nombre de cibles touchées avant de disparaître (1 = s'arrête au premier ennemi ; plus = le tir traverse, chaque cible n'est touchée qu'une fois). Sans rien toucher, il disparaît au bout de Max Life Time, qui sert de portée. Explosion Radius > 0 (SCRUM-190) : au premier ennemi touché, le tir explose et inflige ses dégâts à tous les ennemis du cercle (rayon × (1 + bonus `ExplosionRadius`), passé à `Launch`), puis disparaît ; visuel facultatif (Explosion Effect, sprite d'une case de diamètre agrandi au diamètre de l'explosion, affiché Explosion Effect Duration secondes). Sans impact, pas d'explosion.
- **Ce qui n'est pas un projectile** : un laser (dégâts immédiats, visuel étiré entre la tour et la cible) et une zone (dégâts à tout ce qui est dedans) n'utilisent pas `Projectile`. Ils ont leur propre composant, qui réutilise l'Attaque : `LaserShooter`, `SpikeTrap` et `BombTrap` (section 9, SCRUM-201 à 203).
- **Exemple et test** : `ProjectileTester`, sous-classe guidée vers une cible réglée dans l'inspector, lancée au `Start` (clic droit « Tuer la cible » pour tester la cible morte en vol). À lancer en mode Play.

## 9. Grille

Le code est dans `Scripts/Grid`, et l'interface dans `Scripts/Core/Placement`. La grille sert d'abord à **poser les défenses**. Pour les ennemis, elle indique seulement quelles zones sont bloquées : ils se déplacent de façon fluide, pas de case en case.

- **Interface** : `IPlacementGrid` (dans `Scripts/Core/Placement`), implémentée par `GridComponent`, objet unique de la scène (SCRUM-14). Ceux qui en ont besoin reçoivent une référence dans l'inspector.
- **Repère** : 92 × 60 cases, 1 case = 1 unité, la tour au centre. Une case est désignée par ses deux indices (`Vector2Int`, x = colonne sur l'axe X, y = ligne sur l'axe Z).
- **Conversions** : `WorldToCell(position)` donne la case qui contient une position du monde (peut être hors du plateau : vérifier avec `IsInside`) ; `CellToWorld(case)` donne le centre de la case (à Y = 0).
- **Dimensions** : `Width` et `Height`, en cases.
- **Réglages** (inspector) : dimensions (forcées à des nombres pairs pour que la tour reste centrée), largeur de la bordure cachée (`Border Size`, 4 cases), côté de la base de la tour (`Tower Size`, 4 cases), zones bloquées (SCRUM-180).
- **Chaque case porte trois informations** : constructible (bordure, base de la tour, zones bloquées), franchissable (zones infranchissables, et défenses dont `IsBlockingPath` est vrai : seul le mur bloque), et son occupant. La base de la tour n'est pas constructible mais reste franchissable : les ennemis doivent pouvoir l'atteindre.
- **Pour la pose** (liste des défenses, mode construction) :
  - `CanPlace(coin, empreinte)` : vrai si toutes les cases de l'empreinte sont dans le plateau, constructibles et libres ;
  - `TryOccupy(coin, défense)` : enregistre la défense sur toutes les cases de son empreinte (lue dans `Footprint`). Renvoie false si la pose est impossible ou si la défense est déjà posée ;
  - `Free(défense)` : retire une défense de toutes ses cases. La grille retient les cases de chaque défense, il suffit donc de lui donner la défense ;
  - `GetCenteredAnchor(case, empreinte)` : coin d'une empreinte centrée sur une case (case − empreinte / 2), pour centrer l'aperçu sous la souris ;
  - `GetFootprintCenter(coin, empreinte)` : centre de l'empreinte dans le monde, où placer la défense ou son aperçu.
- **Pour les ennemis** : `IsWalkable(position)` et `IsWalkable(case)` : « cette zone est-elle franchissable ? ».
- **`GetOccupant(case)`** : la défense posée sur une case, ou null (par exemple pour le sapeur, qui détruit les murs des cases voisines, SCRUM-170).
- **Event `OccupancyChanged`** (global) : déclenché quand une défense est posée ou libérée. Il permet au calcul du chemin de se mettre à jour quand un mur apparaît ou disparaît.
- **Défense détruite** : si la défense a un `HealthComponent`, la grille s'abonne à son `Died` dans `TryOccupy` et libère ses cases à sa mort.
- **Ancrage d'une empreinte** : coin bas-gauche. Les méthodes de pose reçoivent ce coin et la taille de l'empreinte. Le mode construction calcule le coin pour que l'empreinte soit centrée sous la souris (voir Conventions, section 10).
- **Case visée par la souris (SCRUM-13)** : `GridPointer`, sur le même objet que la grille. Il lance un rayon depuis la caméra sur le layer `Ground`, à partir de l'action `Point`. À lire : `HasHoveredCell` (la souris vise le plateau) et `HoveredCell`. Réglages : la grille, la caméra, l'action `Point`, les layers du rayon (Ground uniquement).
- **Gizmos** (éditeur uniquement) : lignes de la grille, contour jaune du plateau, contour cyan de la zone constructible, base de la tour en bleu, zones bloquées (orange : non constructible, rouge : infranchissable). En mode Play : cases occupées en jaune, case visée en vert (constructible) ou rouge.
- **Affichage en jeu** : *bonus, pas prévu pour l'instant*. Les gizmos n'existent que dans l'éditeur ; en jeu, le joueur repère la grille grâce à l'aperçu de la défense, qui saute de case en case et devient vert ou rouge (SCRUM-18).
- **Exemple et test** : `GridOccupantTester`, défense factice réglable (empreinte, bloque ou non le chemin). En mode Play, clic droit sur le composant : « Poser ici » (centre l'empreinte sur la case sous l'objet), « Retirer », « Tester la case sous moi ».
- **Défenses (SCRUM-15, SCRUM-130)** : composant `Defense` (`Scripts/Grid`), sur la racine de chaque prefab de défense. Il implémente `IGridOccupant` et lit tout dans son champ `Data`, un `BuildingData`. Il ne se pose pas tout seul : c'est le mode construction qui appelle `TryOccupy` (SCRUM-18). Au démarrage (`Awake`), il applique ses données aux composants présents sur le même objet : PV max au `HealthComponent` (si le bâtiment a des PV), dégâts et cadence à l'`AttackComponent`, portée au `TargetingComponent`. Sans données, il écrit une erreur et se comporte comme une défense de 1 × 1 qui ne bloque pas. Si la défense a un `HealthComponent`, elle se détruit à sa mort ; la grille, abonnée au même `Died`, libère alors ses cases et déclenche `OccupancyChanged` (SCRUM-168). Seuls les murs ont des PV. Gizmo : contour de l'empreinte quand l'objet est sélectionné (rouge s'il bloque, vert sinon).
- **Types de bâtiments en données (SCRUM-130)** : `BuildingData` (ScriptableObject, menu Create > Buildings > Building Data), un asset par type dans `ScriptableObjects/Buildings`. Grille : empreinte (au moins 1 × 1), bloque le chemin. Combat : PV max (0 = pas de PV, ne peut pas être attaqué), dégâts (0 = ne tire pas), cadence (délai entre deux tirs, en secondes), portée (en cases). Assets actuels (SCRUM-198) :

  | Asset | Empreinte | Dégâts | Cadence | Portée | Autre |
        |---|---|---|---|---|---|
  | `Building_Cannon` | 3 × 3 | 20 | 1,5 s | 8 | |
  | `Building_Archer` | 3 × 3 | 8 | 0,6 s | 12 | |
  | `Building_Wizard` | 3 × 3 | 12 | 1,5 s | 8 | explosion de 1,5 case (sur `Projectile_Wizard`) |
  | `Building_Laser` | 3 × 3 | 30 | 3 s | 120 (tout le plateau) | 20 cibles par salve (sur `LaserShooter`) |
  | `Building_Spikes` | 2 × 2 | 3 | 0,5 s | — | |
  | `Building_Bomb` | 2 × 2 | 40 | 5 s (réapparition de la bombe) | — | explosion de 2 cases (sur `BombTrap`) |
  | `Building_Wall` | 1 × 1 | — | — | — | bloque, 100 PV |

  Valeurs provisoires, à équilibrer (SCRUM-80). La portée « illimitée » de la tour laser est une portée de 120 : aucune distance du plateau (92 × 60) ne la dépasse.
- **Prefabs provisoires** (`Prefabs/Defenses`) : `Defense_Cannon` (3 × 3, ne bloque pas) et `Defense_Wall` (1 × 1, bloque ; layer `Wall` et Box Collider sur la racine pour être ciblé par les ennemis). Sprites définitifs : voir « Sprites des défenses » plus bas. `Defense_Wall` a un `HealthComponent` (PV lus dans `Building_Wall`, SCRUM-168). `Defense_Cannon` tire avec `DefenseShooter` (SCRUM-131) : Target Layers = `Enemy`, un enfant `FirePoint` en (0, 1,5, 0) et le projectile `Projectile_Cannon` (`HomingProjectile`, vitesse 15, durée de vie 3 s).
- **Autres défenses (SCRUM-198)** :
  - `Defense_Archer` (SCRUM-199) : même assemblage que le canon, sans fût orientable (`DefenseAim`) ; projectile `Projectile_Archer` (vitesse 25).
  - `Defense_Wizard` (SCRUM-200) : même assemblage ; projectile `Projectile_Wizard` (vitesse 12, explosion de 1,5 case, visuel `Explosion_Wizard`).
  - `Defense_Laser` (SCRUM-203) : `LaserShooter` à la place de `DefenseShooter`, rayon `Laser_Beam`.
  - `Defense_Spikes` (SCRUM-201) et `Defense_Bomb` (SCRUM-202) : pièges posés à plat (enfant visuel en rotation X 90°), sans collider (ni ciblés, ni bloquants) ; `SpikeTrap` ou `BombTrap` (visuel `Explosion_Bomb`, enfant `Bomb` pour la bombe).
- **Sprites des défenses (SCRUM-95)** : un PNG par défense dans `Sprites`, nommé comme le prefab, même style crayonné que les ennemis, 64 pixels par case, plus aucune teinte sur les Sprite Renderer (couleur blanche).
  - Tours (enfant `Visual` penché vers la caméra, pivot Bottom au bord avant de l'empreinte) : `Defense_Cannon` (affût et roues, 3 cases de large) avec le fût à part `Defense_Cannon_Barrel` orienté vers la cible par `DefenseAim` ; `Defense_Archer` (tour de guet en bois, toit de chaume), `Defense_Wizard` (tour de pierre, toit violet, orbe à la fenêtre) et `Defense_Laser` (obélisque, cristal cyan flottant), 3 cases de large et 4,5 de haut : le haut dépasse sur les cases de derrière, comme la tour centrale. Le `FirePoint` est placé sur le dessin : plateforme de l'archer (0 ; 1,4 ; 0,9), orbe du sorcier (0 ; 1,1 ; 0,4), cristal du laser (0 ; 1,8 ; 1,6), départ du rayon laser compris.
  - Pièges, vus de dessus (enfant visuel à plat, 2 × 2 cases) : `Defense_Spikes` (cadre de planches, 16 pics) et `Defense_Bomb` (socle de pierre, plaque de pression rayée) ; la bombe posée dessus, `Defense_Bomb_Bomb` (enfant `Bomb`, penché vers la caméra, 48 pixels par unité). La racine des deux pièges est revenue à l'échelle 1 (elle était à 2 × 1 × 2, ce qui déformait la bombe penchée) : la taille vient du sprite.
  - Projectiles : `Projectile_Cannon` (boulet), `Projectile_Archer` (flèche, dessinée pointée vers la droite, orientée dans le sens de son vol par `ProjectileFacing`) et `Projectile_Wizard` (orbe violet). Le mur garde `Defense_Wall`. Les explosions (`Explosion_Bomb`, `Explosion_Wizard`) restent provisoires.
- **`ProjectileFacing` (SCRUM-95)** : `Scripts/Grid`, sur la racine d'un projectile, réglage *Visual* (l'enfant penché vers la caméra). Dans `LateUpdate`, après le déplacement, il ramène le déplacement au sol de l'image dans le plan du visuel et le tourne autour de son axe, comme le fût de `DefenseAim`. Immobile, il garde sa direction.
- **Tir des défenses (SCRUM-131)** : `DefenseShooter` (`Scripts/Grid`), sur la racine de la défense, à côté de `Defense`. Il exige `Defense`, `TargetingComponent` et `AttackComponent` (`RequireComponent` : Unity les ajoute tout seul). Réglages : le prefab du projectile (champ typé `HomingProjectile`) et le point de tir (`Fire Point`, vide = centre de la défense). Dans `Update`, il suit l'enchaînement de la section 7 : `IsReady`, cible, `TryAttack()`, puis `Instantiate` du projectile et `Launch`. La cible est la plus proche de la tour centrale (`FindTargetClosestTo`) ; si la défense ne connaît pas la tour, la plus proche de la défense. Pendant la pause ou un tirage, `IsReady` est faux : les tours ne tirent pas. Les dégâts, la cadence et la portée viennent du `BuildingData`, appliqués par `Defense`.
- **Tour centrale transmise à la pose (SCRUM-131)** : une défense est créée pendant la partie, son prefab ne peut donc pas référencer la tour. `BuildingPlacer` a un champ `Central Tower` (la tour de la scène) et appelle `Defense.SetCentralTower` juste après avoir créé la défense. La défense la rend disponible avec `CentralTower`.
- **Tour laser, `LaserShooter` (SCRUM-203)** : `Scripts/Grid`, sur la racine, à la place de `DefenseShooter` ; exige `Defense`, `TargetingComponent` et `AttackComponent`. À chaque coup de sa cadence, cherche jusqu'à Max Targets (20) ennemis les plus proches de la tour centrale (`FindTargetsClosestTo` ; sans tour connue, les plus proches de la défense), fait un seul `TryAttack` pour la salve, puis `DealDamage` sur chaque cible : dégâts immédiats, pas de projectile. Visuel : un `Line Renderer` (prefab Beam Prefab, `Laser_Beam`) du point de tir jusqu'à la cible, Target Height (0,5) au-dessus de ses pieds, affiché Beam Duration (0,15 s). Sans cible, la cadence n'est pas consommée.
- **Pièges, zone = empreinte** : les pièges blessent ce qui est sur leurs cases. La zone est une boîte de la taille de l'empreinte (lue dans `Defense.Footprint`), du sol jusqu'à Zone Height (2), centrée sur la racine (posée au centre de l'empreinte par `BuildingPlacer`), sur les layers Target Layers (`Enemy`). Seules les cibles vivantes comptent.
- **Piège à pics, `SpikeTrap` (SCRUM-201)** : `Scripts/Grid`, exige `Defense` et `AttackComponent`. À chaque coup de sa cadence, `DealDamage` sur chaque ennemi de la zone (une fois chacun, même avec plusieurs colliders). Sans ennemi dans la zone, la cadence n'est pas consommée : le premier qui arrive est blessé tout de suite.
- **Lanceur de bombe, `BombTrap` (SCRUM-202)** : `Scripts/Grid`, exige `Defense` et `AttackComponent`. La bombe (enfant Bomb Visual, affiché seulement quand elle est prête) s'arme dès que `IsReady` est vrai. Armée, elle explose quand un ennemi vivant entre dans la zone et que `TryAttack` réussit : dégâts à tous les ennemis à moins de Explosion Radius (2 cases) du centre du piège (`AreaDamage.DealInRadius`), visuel facultatif (Explosion Effect), puis elle disparaît. La cadence de l'Attaque est le délai de réapparition. Pendant la pause, elle reste affichée mais n'explose pas et ne revient pas.
- **Lien avec les armes** : `HomingProjectile` et `BombTrap` utilisent `AreaDamage` (section 15), rangé dans `Scripts/Weapons`. La grille dépend donc des armes pour ce fichier ; sa place serait dans `Core/Combat` maintenant qu'il est commun (à décider avec Valentine).
- **Exemple et test des défenses** : dans `Test_Jonah`, mettre le prefab dans un champ de `BuildingPlacerTester`, poser la défense, puis déplacer les `TestEnemy` (prefab de `Scenes/Tests`) pendant le jeu et suivre `_currentHealth` (inspector en mode Debug).
- **Mode construction (SCRUM-18, SCRUM-132)** : `BuildingPlacer`, sur le même objet que la grille, implémente `IBuildingPlacer`. Réglages : la grille, le `GridPointer`, les actions `BuildConfirm` et `BuildCancel`, la tour centrale (SCRUM-131), les couleurs de l'aperçu.
  - `StartBuilding(prefab)` : refusé hors de la phase `PlacementDefense` ou si le prefab n'a pas de composant `IGridOccupant`. Crée un aperçu (copie du prefab, colliders et scripts désactivés) qui suit la souris de case en case, centré sur la case visée, vert si `CanPlace` le permet, rouge sinon. Appelé pendant une pose, il remplace l'aperçu sans déclencher `BuildCancelled`.
  - Clic gauche (`BuildConfirm`) : si la pose est possible, crée la défense au centre de l'empreinte, lui transmet la tour centrale (`SetCentralTower`), l'enregistre dans la grille (`TryOccupy`), arrête la pose puis déclenche `DefenseBuilt`. Ignoré pendant la pause, au-dessus d'un élément d'interface, et sur l'image même où la pose a commencé (le clic sur une carte ne pose pas la défense).
  - Clic droit (`BuildCancel`), `CancelBuilding()` ou changement de phase : arrête la pose, puis déclenche `BuildCancelled`.
  - Une pose = une défense. Pour poser plusieurs bâtiments (une carte de murs), la liste des défenses rappelle `StartBuilding` après chaque `DefenseBuilt`.
  - **Côté liste des défenses (SCRUM-125)** : fait par `DefenseInventoryView` (section 11, « Pose depuis la liste des défenses ») : au clic sur une ligne, `StartBuilding(carte.BuildingPrefab)` ; sur `DefenseBuilt`, `DefenseInventory.Remove(carte)` ; sur `BuildCancelled`, sortie de la sélection.
- **Exemple et test du mode construction** : `BuildingPlacerTester`. En mode Play, clic droit sur le composant : « Passer en phase de pose », « Construire la défense 1 / 2 », « Lancer la vague (annule la pose) ». Il écrit `DefenseBuilt` et `BuildCancelled` dans la console. La scène a besoin d'un `GameManager`.

**`IGridOccupant`** : en plus de `IsBlockingPath`, l'interface fournit son **empreinte** (`Footprint`, largeur × profondeur en cases) (SCRUM-14). Tout prefab de défense (`BuildingCardData`) doit fournir les deux.


### Liste des défenses (SCRUM-114)

Trois familles, chacune avec sa taille et le nombre de bâtiments donnés par une carte :

| Famille | Empreinte | Bâtiments par carte |
|---|---|---|
| Tours | 3 × 3 | 1 |
| Pièges | 2 × 2 | 2 |
| Mur | 1 × 1 | 10 |

**Ciblage des tours** : toutes les tours tirent sur l'ennemi **le plus proche de la tour centrale** parmi ceux qui sont dans leur portée (et non sur l'ennemi le plus proche de la défense).

| Défense | Famille | Tir | Dégâts | Cadence | Portée |
|---|---|---|---|---|---|
| Canon magique | Tour | Projectile, une seule cible | Forts | Moyenne | Moyenne |
| Tour d'archer magique | Tour | Projectile, une seule cible | Faibles | Rapide | Grande |
| Tour de sorcier | Tour | Projectile guidé, dégâts de zone à l'impact | Moyens | Moyenne | Moyenne |
| Tour laser (légendaire) | Tour | Toutes les 3 s, salve de 20 lasers : un laser par ennemi, sur les 20 plus proches de la tour centrale (moins s'il y a moins d'ennemis) | Forts | 3 s | Illimitée |
| Mur | Mur | Ne tire pas | — | — | — |
| Lanceur de bombe magique | Piège | Fait apparaître une bombe sur sa zone. Un ennemi qui passe dessus la fait exploser (dégâts de zone), puis une nouvelle bombe réapparaît au bout de 5 s | Forts, en zone | 1 bombe / 5 s | Sa zone |
| Piège à pics | Piège | Dégâts réguliers à tous les ennemis qui se trouvent dessus | Faibles | Rapide | Sa zone |

- **Mur** : bloque les ennemis au sol (`IsBlockingPath` vrai). Les ennemis le contournent. S'il n'existe aucun chemin vers la tour centrale, ils cassent le mur le plus proche d'eux (SCRUM-168, SCRUM-169).
- **Tours et pièges** : ne bloquent pas le passage (`IsBlockingPath` faux). Les ennemis marchent sur les pièges.
  Les valeurs chiffrées (PV, dégâts, cadence, portée) sont dans les données des bâtiments, `ScriptableObjects/Buildings` (SCRUM-130), et seront équilibrées plus tard (SCRUM-80).

**Fait (SCRUM-198)** : toutes les défenses de la liste existent (prefab, données et carte), le ciblage « le plus proche de la tour centrale » (SCRUM-131) et « les N plus proches » (tour laser, SCRUM-203), le nombre de bâtiments par carte (SCRUM-201, section 11).

## 10. Audio (SCRUM-85)

Le code est dans `Scripts/Audio` et le Mixer dans `Audio/MainMixer`. Toute la musique et tous les effets passent par ce Mixer, ce qui permet de régler les volumes depuis le menu d'options.

- **Mixer** : groupe Master, avec deux enfants, Music et SFX. Leurs volumes sont exposés sous les noms `MasterVolume`, `MusicVolume` et `SfxVolume`.
- **Règle** : toute Audio Source du jeu a son Output réglé sur le groupe Music ou SFX. Sinon, elle ignore les réglages de volume.
- **`AudioManager`** : objet unique de la scène, sans Singleton. Ceux qui en ont besoin reçoivent une référence dans l'inspector.
- **Musique** : suit `PhaseChanged`. Musique calme pendant le tirage et la pose (elle ne redémarre pas entre les deux), musique de vague pendant `WaveDefense`, jingle joué une fois à la victoire et à la défaite. Un champ laissé vide coupe la musique.
- **Pause** : suit `PauseChanged`. `AudioListener.pause` fige les effets, la musique continue (`ignoreListenerPause`). `AudioListener.pause` est global : l'AudioManager le remet à `false` quand il est détruit, comme le GameManager pour `Time.timeScale`.
- **`PlaySfx(AudioClip)`** : joue un effet global sur la source SFX. Un clip null est ignoré.
- **Volumes** : `SetVolume(AudioChannel, float)` et `GetVolume(AudioChannel)`, avec une valeur de 0 à 1 (`AudioChannel` : `Master`, `Music`, `Sfx`). La valeur est convertie en décibels, enregistrée dans les PlayerPrefs et réappliquée au lancement, dans `Start`, car le Mixer ignore les réglages faits dans `Awake`. Le menu d'options n'a qu'à appeler ces deux méthodes. Sans AudioManager dans la scène (menu principal), les méthodes statiques `SaveVolume` et `LoadVolume` lisent et enregistrent la valeur sans l'appliquer (SCRUM-206).
- **Sons des objets créés pendant la partie** (ennemis, défenses, projectiles) : une Audio Source sur leur prefab, branchée sur SFX, qui réagit à leurs events d'instance (`Attacked`, `DamageTaken`, `Died`). Le composant commun sera fait dans une tâche à part.
- **Exemple et test** : clic droit sur le composant `AudioManager` (« Test : musique à 20 % », « Test : volumes au max », « Test : jouer un effet »). À lancer en mode Play.

## 11. Cartes (SCRUM-27, SCRUM-28)

Le code est dans `Scripts/Cards`, rangé par thème : la base commune à la racine, puis `Draw` (tirage), `Choice` (écran de choix, affichage d'une carte), `Weapons` (cartes d'arme et d'amélioration) et `Defenses` (cartes de bâtiment, inventaire des défenses). Les cartes dans `ScriptableObjects/Cards` et le prefab dans `Prefabs/Cards`. Une carte existe sous deux formes : ses données (un asset) et son affichage (un prefab d'UI).

- **`CardData`** : classe abstraite (`ScriptableObject`) commune à toutes les cartes : nom affiché, description, icône et poids pour le tirage. Le champ s'appelle `DisplayName`, car `name` est déjà le nom du fichier de l'asset. Chaque carte a aussi une rareté (`Rarity`, champ de l'inspector, commune par défaut ; une amélioration la tire au hasard) et un type (`Type` : `Weapon`, `Upgrade`, `Building` ou `Variation`, donné par sa classe) (SCRUM-89). La rareté ne change pas les chances de tirage : c'est le poids.
- **Quatre types de cartes** : `WeaponCardData` (une arme), `WeaponUpgradeCardData` (carte modèle d'amélioration, voir « Cartes d'amélioration »), `WandVariationCardData` (variation de la baguette, voir « Variations de la baguette ») et `BuildingCardData` (prefab du bâtiment, qui doit implémenter `IGridOccupant` : vérifié dans `OnValidate` ; nombre de bâtiments donnés, Building Count, 1 par défaut : son effet appelle `DefenseInventory.Add` autant de fois, SCRUM-201). Création : clic droit > Create > Cards.
- **Contenu de la première version (SCRUM-127)** : 9 cartes d'arme, une par arme annexe (la baguette est l'arme de départ, sans carte). 1 carte modèle d'amélioration, `Card_Upgrade_Weapon`. 7 cartes de défense (SCRUM-198), une par défense, branchées sur leur prefab : `Card_Building_Cannon`, `Card_Building_Archer`, `Card_Building_Wizard`, `Card_Building_Laser` (légendaire, poids 0,2), `Card_Building_Spikes` et `Card_Building_Bomb` (2 pièges par carte), `Card_Building_Wall` (10 murs par carte). Pour qu'une carte sorte au tirage, l'ajouter au pool du `CardDrawer` de la scène. Pas encore d'icônes. 4 cartes de variation de la baguette (SCRUM-182), avec un nom et une description provisoires.
- **Liste des armes (`WeaponType`, SCRUM-127)** : `MagicWand` (baguette), `DesertEagle`, `MagicStaff`, `MagicBook`, `MagicSword`, `Tornado`, `IceAxe`, `Fireball`, `ElectricMace`, `InfinityGauntlet`. Les cartes enregistrent le numéro de la valeur : une nouvelle arme s'ajoute à la fin, sans insérer ni réordonner, sinon les cartes existantes changent d'arme.
- **Cartes d'amélioration (SCRUM-127)** : un seul asset dans le pool, `Card_Upgrade_Weapon` (`WeaponUpgradeCardData`). C'est une carte modèle : quand elle sort d'un tirage, `CreateDrawnCard` la remplace par une `WeaponUpgradeOffer` fabriquée au hasard : une arme que le joueur possède, une rareté, puis des stats différentes de cette arme. Raretés (tableau « Raretés » de l'inspector) : commune 1 stat à +10 %, rare 2 stats à +15 %, épique 2 stats à +25 %, légendaire 3 stats à +50 % ; chances 60 / 25 / 12 / 3 (à équilibrer, SCRUM-80). Une arme qui a moins de stats que la rareté n'en reçoit que le nombre qu'elle a. Le nombre de projectiles gagne toujours 1. Les stats de chaque arme sont dans le tableau « Stats améliorables » (exemple : la Desert Eagle a les projectiles, le livre magique le rayon). Pas de description écrite : le nom est « Arme (rareté) » et le texte affiche une ligne par stat (« Dégâts +15 % »). Au clic, l'offre appelle `UpgradeWeapon` pour chaque stat. Ce filtre « arme possédée » remplace celui prévu dans SCRUM-161.
- **Identifiant** : pas de champ id, une carte est désignée par la référence à son asset.
- **Effet** : méthode abstraite `Apply(CardContext)`. Un asset ne peut pas référencer un objet de la scène : le système de cartes construit un `CardContext` (l'`IWeaponInventory` et le `DefenseInventory`) et le passe à la carte choisie. Ajouter une cible = ajouter une propriété au contexte, sans toucher aux cartes. Effets (SCRUM-124) : une carte d'arme appelle `AddWeapon`, une amélioration `UpgradeWeapon` pour chacune de ses stats, une carte de bâtiment `DefenseInventory.Add`. Si la cible manque dans le contexte, la carte écrit un avertissement.
- **`CardView`** : script du prefab `CardView`. `Setup(CardData)` remplit le nom, la description et l'icône (cachée si la carte n'en a pas). Un seul prefab pour toutes les cartes : le design se modifie dans le prefab, le contenu dans les assets. Seul le fond reçoit les clics. Visuels (SCRUM-89) : un bandeau en haut de la carte affiche son type (« Arme », « Amélioration », « Défense », « Variation »), avec une couleur par type, et le contour du fond prend la couleur de la rareté (commune grise, rare bleue, épique violette, légendaire or). Libellés et couleurs se règlent dans l'inspector du prefab `CardView`. Cadre, illustrations et icônes sont provisoires en attendant la direction artistique (SCRUM-83). Le nom rétrécit tout seul (30 à 18 pt) pour tenir dans son cadre (SCRUM-127). Animations (SCRUM-91) : la carte apparaît en grandissant, grossit au survol de la souris, et `PlayPickAnimation` la fait grossir (carte choisie) ou disparaître (les autres). Seule la taille est animée, pas la position, car le Layout Group replacerait la carte. Les réglages (tailles, vitesse) sont dans l'inspector du prefab.
- **Exemple et test** : `CardViewTester` affiche les cartes de sa liste au lancement du mode Play (clic droit : « Test : réafficher les cartes », « Test : appliquer les effets »).
- **Tirage (SCRUM-28)** : `CardDrawer`, objet unique de la scène (code dans `Scripts/Cards/Draw`). L'inspector contient la liste des cartes qui peuvent sortir (le pool) et le nombre de cartes par tirage (3). Le menu ⋮ « Remplir avec toutes les cartes du projet » met dans le pool toutes les cartes de `Assets/_Project`, sauf les cartes de variation de la baguette, qui ne sortent que du tirage spécial (SCRUM-182).
- **`Draw()`** : tire des cartes toutes différentes, au hasard selon leur poids. L'algorithme est dans `WeightedPicker`, une classe générique (tirage pondéré sans remise) réutilisable ailleurs. S'il n'y a pas assez de cartes possibles, le tirage en propose moins et affiche un avertissement.
- **Tirage limité** : `Draw<WeaponCardData>()` ne propose que des armes (tirage du début de partie), `Draw<BuildingCardData>()` que des défenses. On peut aussi passer une condition supplémentaire que les cartes doivent remplir. `Draw` renvoie des `CardData` : une carte modèle y est déjà remplacée par la carte qu'elle a fabriquée (SCRUM-127).
- **Cartes impossibles (SCRUM-126)** : chaque carte dit si elle peut sortir avec `CanBeDrawn(CardContext)` (vrai par défaut). Le `CardDrawer` écarte automatiquement les cartes qui renvoient faux, à chaque tirage : la boucle de jeu n'a rien à faire. Il lit l'état du jeu dans le champ Weapon Inventory de son inspector (un composant qui implémente `IWeaponInventory`). Une carte d'arme ne sort pas si le joueur a déjà l'arme (`HasWeapon`) ou s'il n'a plus d'emplacement d'arme annexe libre (`HasFreeSideSlot`, 3 emplacements, la baguette a le sien). Champ vide : aucune carte n'est écartée. Une carte d'amélioration ne sort que si le joueur possède une arme améliorable (SCRUM-127).
- **`CardsDrawn`** : event global émis à chaque tirage avec les cartes tirées, écouté par l'interface de choix (SCRUM-29). Le `CardDrawer` ne décide pas quand tirer : c'est la boucle de jeu (SCRUM-118) qui appelle `Draw`.
- **Exemple et test du tirage** : `CardDrawTester` lance un tirage avec F9 (action `DebugDraw`, temporaire en attendant la boucle de jeu) et affiche les cartes tirées. Case « Weapons Only » pour le tirage d'armes. Clic droit « Test : statistiques sur de nombreux tirages » pour vérifier les poids. À lancer en mode Play.
- **Écran de choix (SCRUM-29)** : `CardChoiceScreen`, objet unique de la scène, sur un Canvas. Il écoute `CardsDrawn`, affiche une `CardView` par carte tirée sur un fond plein écran qui bloque les clics vers le jeu, puis se ferme au clic sur une carte et émet `CardPicked`. Le choix est obligatoire : pas de bouton pour fermer. Le jeu est figé tant que l'écran est ouvert (`SetGameplayFrozen`). On peut mettre en pause pendant un tirage : tant que le jeu est en pause, un clic sur une carte est ignoré. Au clic, il applique l'effet de la carte (`Apply`, avec les inventaires réglés dans son inspector, SCRUM-124), puis émet `CardPicked`. Il n'appelle pas `EndDrawing()` : c'est la boucle de jeu qui sait combien de tirages il reste. Le fond (Panel) doit être un enfant de l'objet qui porte le script, sinon le cacher le désabonnerait du tirage. Les `CardView` émettent `Clicked` au clic sur leur fond. Animations (SCRUM-91) : les cartes apparaissent l'une après l'autre (Appear Interval). Au clic, l'animation du choix dure Pick Duration (0,35 s), puis l'écran se ferme, applique l'effet et émet `CardPicked`. Les clics sont ignorés pendant cette animation. Toutes les animations comptent le temps réel (`unscaledDeltaTime`, `WaitForSecondsRealtime`), car le jeu est figé pendant le choix.
- **Test de l'écran de choix** : avec `CardDrawTester` (champ Choice Screen rempli), F9 ouvre l'écran et la carte choisie est écrite dans la console.
- **Relance (SCRUM-167)** : un bouton « Relancer (n) » sous les cartes refait le tirage. Le joueur a un stock de relances pour toute la partie (Rerolls Per Game dans l'inspector du `CardChoiceScreen`, 3 par défaut ; `RerollsLeft` pour le lire). `CardDrawer.Reroll()` refait le dernier tirage (même type de cartes, même filtre) sans les cartes qu'il vient de proposer, sauf s'il n'y en a pas assez d'autres : il complète alors avec celles-ci. Il émet `CardsDrawn`, comme un tirage normal. `CanReroll` est faux après `Offer` : le bouton est caché pour le tirage des variations. Il est grisé quand le stock est vide, et ignoré pendant la pause et l'animation d'un choix. La carte modèle d'amélioration est exclue comme les autres : une amélioration affichée ne revient pas à la relance, sauf pour compléter. Animation : les cartes affichées disparaissent (Reroll Duration, 0,25 s), puis les nouvelles apparaissent l'une après l'autre, comme à l'ouverture. Le bouton et les cartes ne répondent pas pendant ce temps. Test : F9 puis « Relancer ».
- **Test des effets (SCRUM-124)** : en attendant l'inventaire d'armes, `WeaponInventoryTester` (faux `IWeaponInventory`) se glisse dans le champ Weapon Inventory du `CardChoiceScreen` et écrit les armes obtenues et améliorées dans la console. Le champ n'accepte qu'un composant qui implémente `IWeaponInventory`. Il se glisse aussi dans le champ Weapon Inventory du `CardDrawer` (SCRUM-126) : une arme obtenue ne ressort plus, et après 3 armes plus aucune carte d'arme ne sort.
- **Variations de la baguette (SCRUM-182)** : `WandVariationDraw`, objet unique de la scène (code dans `Scripts/Cards/Draw`). Il écoute `CardPicked` et compte les améliorations de la baguette choisies : une carte compte 1, quel que soit son nombre de stats. À la 5e (réglable : Upgrades Needed), il propose les 4 cartes de variation (`WandVariationCardData`, assets `Card_Variation_<Nom>`) avec `CardDrawer.Offer(cartes)`, qui émet `CardsDrawn` avec exactement ces cartes, sans tirage au hasard : l'écran de choix se rouvre tout de suite avec 4 cartes. Une seule fois par partie, le choix est définitif. La carte choisie appelle `SetWandVariation` de l'`IWeaponInventory` (enum `WandVariation` : `None`, `Lightning`, `Light`, `Shadow`, `Water` ; une nouvelle valeur s'ajoute à la fin). Une carte de variation renvoie toujours faux à `CanBeDrawn` : elle ne sort jamais d'un tirage normal. Test : clic droit sur `WandVariationDraw` > « Test : ouvrir le tirage des variations », ou Upgrades Needed à 1 puis F9 jusqu'à choisir une amélioration de la baguette.
- **Passage à l'inventaire d'armes final (SCRUM-56, Valentine)** : l'inventaire `WeaponInventory` (section 15, SCRUM-26) implémente `IWeaponInventory`. Il répond `HasWeapon(MagicWand)` vrai dès son `Awake` et `HasFreeSideSlot()` vrai tant qu'un des 3 emplacements annexes est libre. Reste à faire :
  - dans chaque scène, glisser `WeaponInventory` (sur la sorcière) dans les champs Weapon Inventory du `CardDrawer` et du `CardChoiceScreen`, à la place de `WeaponInventoryTester`, puis supprimer `WeaponInventoryTester` ;
  - valider la liste de `WeaponType` (SCRUM-127) ;
  - stats des améliorations : valider avec Valentine le tableau « Stats améliorables » de `Card_Upgrade_Weapon`. Dégâts et cadence sont appliqués par la base `Weapon` ; les autres stats (portée, rayon, projectiles…) par chaque arme dans `ApplyStat`.
  - `SetWandVariation(WandVariation)` (SCRUM-182) enregistre la variation (`WeaponInventory.WandVariation`, définitive) et la transmet à la baguette, qui change de tir (`MagicWand.SetVariation`, section 15, SCRUM-193). Les améliorations de la baguette sont comptées côté cartes par `WandVariationDraw` : l'inventaire n'a pas à le faire (SCRUM-160).
- **Inventaire des défenses (SCRUM-30)** : `DefenseInventory`, objet unique de la scène. Une carte de bâtiment = un bâtiment à poser : il garde un compteur par `BuildingCardData`. `Add(card)`, `Remove(card)` (renvoie `false` si la carte n'y est pas), `GetCount(card)` et `Cards` (types possédés, dans l'ordre d'obtention ; un type disparaît quand son compteur tombe à 0). Event global `Changed` à chaque ajout ou retrait. Les cartes y arrivent par `BuildingCardData.Apply` (SCRUM-124) et en sortent à la pose (SCRUM-125).
- **Liste des défenses (SCRUM-30)** : `DefenseInventoryView` affiche à droite une ligne par type possédé (prefab `DefenseInventoryEntry`, script `DefenseInventoryEntryView` : icône, nom, « ×2 »). Il écoute `Changed` et reconstruit la liste. Depuis SCRUM-145, le panneau (`DefenseInventoryPanel`) fait partie du prefab `HUD` (section 17) ; sans Inventory ou Building Placer branchés, `OnEnable` l'écrit dans la console au lieu de planter.
- **Pose depuis la liste des défenses (SCRUM-125)** : un clic sur une ligne (`DefenseInventoryEntryView` émet `Clicked`) lance le mode construction de la grille avec le prefab de la carte (`StartBuilding`). Champ Building Placer de `DefenseInventoryView` : un composant qui implémente `IBuildingPlacer` (`BuildingPlacer`, sur l'objet de la grille). Refusé hors de la phase `PlacementDefense`. Bâtiment posé (`DefenseBuilt`) : la carte est retirée de l'inventaire et, s'il reste des bâtiments du même type, la pose suivante démarre tout de suite (murs). Clic droit ou changement de phase (`BuildCancelled`) : la carte reste. Cliquer une autre ligne pendant une pose change de défense. Une pose lancée par un autre script ne retire aucune carte.
- **Test de l'inventaire** : F9, puis choisir une carte de bâtiment : elle est ajoutée à l'inventaire. Menu ⋮ du `DefenseInventory` > « Test : retirer une carte de chaque type ». Pose (SCRUM-125) : dans `Test_Bastien`, F9 et choisir une carte de bâtiment, clic droit sur le composant `GameManager` > « Tirages terminés » (passe en phase de pose, en attendant la boucle de jeu, SCRUM-118), puis clic sur la ligne de la défense et clic sur le plateau.

## 12. Ennemis (SCRUM-114)

La partie dure **20 manches** (une vague par manche). Deux **gros mobs** (vagues 5 et 15) et deux **boss** (vagues 10 et 20). Tous les ennemis marchent au sol : pas d'ennemi volant. La composition des 20 vagues est dans « Progression des 20 manches » (SCRUM-141).

| Ennemi | Vitesse (cases/s) | PV | Délai entre 2 attaques (s) | Dégâts | Particularité |
|---|---|---|---|---|---|
| Gobelin | 3 | 25 | 1 | 5 | Arrive seul |
| Serpent | 4 | 25 | 1 | 5 | Arrive en groupe |
| Blob | 1,5 | 120 | 2 | 10 | — |
| Squelette | 1,5 | 180 | 2 | 25 | Invoqué par la nécromancienne |
| Araignée | 4 | 60 | 1 | 15 | Invoquée par l'ex de la sorcière |
| Sapeur | 4 | 10 | — | 50 (explosion sur la tour) | Voir plus bas |
| **Araignée géante** (gros mob, vague 5) | 4 | 300 | 1 | 15 | Version renforcée de l'araignée |
| **Troll** (gros mob, vague 15) | 1,5 | 600 | 2 | 50 | Invoqué ensuite par l'ex de la sorcière |
| **Nécromancienne** (boss, vague 10) | 1 | 3000 | — | — | N'attaque pas, plus lente que ses squelettes (SCRUM-165). Voir plus bas |
| **Ex de la sorcière** (boss, vague 20) | 1,5 | 6000 | 4 | 150 | Voir plus bas |

Les valeurs sont des valeurs de départ, réglées dans les données des ennemis (SCRUM-137) et équilibrées plus tard (SCRUM-80).

- **Types d'ennemis en données (SCRUM-137)** : `EnemyData` (ScriptableObject, menu Create > Enemies > Enemy Data, code dans `Scripts/Enemies`), un asset par type dans `ScriptableObjects/Enemies`. Champs : nom affiché (`DisplayName`), prefab à faire apparaître (`Prefab`, SCRUM-170 : `Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton` et `Enemy_Spider` pour les types ordinaires, SCRUM-92, `Enemy_Sapper` pour le sapeur, `Enemy_GiantSpider` et `Enemy_Troll` pour les gros mobs, SCRUM-195, `Enemy_Necromancer` et `Enemy_WitchEx` pour les boss), vitesse (`MoveSpeed`, en cases par seconde), rayon au sol (`Radius`, en cases, SCRUM-196 : 0,35 pour les petits ennemis, 0,5 pour le blob, 0,7 pour la nécromancienne, 0,8 pour l'araignée géante, 1 pour le troll, SCRUM-195, 1,2 pour l'ex de la sorcière, SCRUM-194), PV max (`MaxHealth`), dégâts (`Damage`) et délai entre deux attaques (`Cooldown`, en secondes). Dégâts à 0 : l'ennemi n'attaque pas (`CanAttack` faux), c'est le cas de la nécromancienne. Pour le sapeur, `Damage` est le dégât de son explosion sur la tour. Assets : `Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton`, `Enemy_Spider`, `Enemy_Sapper`, `Enemy_GiantSpider`, `Enemy_Troll`, `Enemy_Necromancer`, `Enemy_WitchEx`, avec les valeurs du tableau ci-dessus. Case `IsBoss` (SCRUM-192) : cochée sur `Enemy_Necromancer` et `Enemy_WitchEx` ; le gant de l'infini ne touche pas les boss.
- **Ce qui n'est pas dans les données** : les particularités (arrivée en groupe, invocations, explosion du sapeur, arrêt de la nécromancienne) viendront avec le comportement de chaque ennemi.
- **Appliquer les données** : comme `Defense` pour les bâtiments, celui qui crée l'ennemi appelle `SetMaxHealth` sur son `HealthComponent`, et `SetDamage` / `SetCooldown` sur son `AttackComponent` (PV des ennemis : SCRUM-128). La vitesse est lue par le déplacement (SCRUM-41).
- **Exemple et test** : `EnemyDataTester` (liste des types à tester dans l'inspector). Clic droit sur le composant : « Afficher les types d'ennemis » écrit les stats dans la console ; « Appliquer le type choisi à la cible » (en mode Play) applique le type choisi au `HealthComponent` et à l'`AttackComponent` de l'ennemi de test. Un nouveau type se crée avec Create > Enemies > Enemy Data.

### Vagues en données (SCRUM-140)

`WaveData` (ScriptableObject, menu Create > Enemies > Wave Data, code dans `Scripts/Enemies`), un asset par vague dans `ScriptableObjects/Waves`, nommé `Wave_<numéro>`. Il décrit la composition d'une vague sans rien faire apparaître : c'est le gestionnaire de vagues (SCRUM-79) qui le lit.

- **Groupes** (`Groups`, liste de `WaveGroup`) : un groupe = des ennemis du même type. Champs : le type (`Enemy`, un `EnemyData`), le nombre (`Count`, au moins 1), le délai avant le premier ennemi depuis le début de la vague (`StartDelay`, en secondes) et le délai entre deux ennemis du groupe (`SpawnInterval`, en secondes ; 0 = tout le groupe arrive en même temps, comme les serpents) et le regroupement (`IsGrouped`, SCRUM-141 : coché, tout le groupe arrive du même endroit du bord, comme les serpents ; décoché, chaque ennemi arrive d'un endroit différent, comme les gobelins). Les groupes démarrent chacun à leur délai : ils peuvent se chevaucher.
- **À lire** : `TotalEnemyCount` (ennemis prévus, sans les invocations) ; `WaveGroup.LastSpawnTime` (moment où apparaît le dernier ennemi du groupe).
- **Pas dans les données** : l'endroit d'apparition, tiré au hasard par le gestionnaire de vagues (SCRUM-141), et la liste des vagues par manche (SCRUM-79).
- **Vérification** : un groupe sans type d'ennemi écrit un avertissement dans la console.
- **Exemple et test** : `Wave_01` à `Wave_20` (SCRUM-141). Clic droit sur l'asset dans l'inspector > « Afficher la composition » écrit chaque groupe et le moment de la dernière apparition dans la console.

- **Murs** : par défaut, aucun ennemi n'attaque les murs, ils les contournent. Si aucun chemin ne mène à la tour centrale, tous les ennemis attaquent le mur le plus proche (SCRUM-169).
- **Sapeur** : se dirige vers le mur le plus proche (vers la tour centrale s'il n'y a aucun mur). Au contact, il explose : le mur et les murs des **8 cases voisines** sont détruits instantanément, et le sapeur meurt. Sans mur, il explose sur la tour (50 dégâts) et meurt (SCRUM-170, voir « Sapeur » plus bas).
- **Nécromancienne** : s'arrête à environ **20 cases** de la tour centrale (à vol d'oiseau) et n'attaque pas. Toutes les 10 s dès son apparition, elle invoque **5 à 10 squelettes**, avec un court arrêt avant et après chaque invocation. Pas de plafond de squelettes par défaut (réglable). Voir « Nécromancienne » plus bas (SCRUM-165).
- **Ex de la sorcière** : attaque la tour. Toutes les 10 s, elle invoque **5 trolls et 10 araignées**. Voir « Ex de la sorcière » plus bas (SCRUM-194).
- **Fin d'une vague de boss** : comme pour les autres vagues, la vague se termine quand il ne reste **plus aucun ennemi**, boss et invocations compris.

### Gestionnaire de vagues (SCRUM-79)

`WaveManager` (code dans `Scripts/Enemies`), objet unique de la scène, sans Singleton. Réglages : le calcul du chemin (`EnemyPathfinder`), la grille (`GridComponent`, SCRUM-141), la largeur de la bande d'apparition (`Spawn Band Width`, 2 cases) et l'étalement d'un groupe (`Group Spread`, 1,5 case) et la liste des vagues (`WaveData`, l'élément 0 est la manche 1).

- **Début** : à `PhaseChanged` vers `WaveDefense`, il lance la vague de `CurrentRound`, une image plus tard. Chaque groupe suit son `StartDelay` et son `SpawnInterval` avec le temps du jeu : la pause et le choix des cartes figent les apparitions.
- **Apparition (SCRUM-141)** : pas de point d'apparition fixe. Chaque groupe groupé (`IsGrouped`) tire une case au hasard sur le bord du plateau, sur les quatre côtés (chaque case du pourtour a la même chance), dans les `Spawn Band Width` cases les plus au bord de la bordure cachée, d'où un chemin mène à la tour (`HasPath`). Ses ennemis apparaissent dans un rayon de `Group Spread` cases autour. Un groupe non groupé tire une case pour chaque ennemi. Deux groupes d'une même vague arrivent donc de deux endroits différents, et le tirage change à chaque partie. **Côté sud (caméra)** : seulement sur la dernière rangée, et le groupe s'étale le long du bord sans remonter (Conventions §10). Si aucune case ne convient après 30 essais : avertissement, apparition sur l'objet `WaveManager`.
- **Manche sans vague** : une manche au-delà de la liste reprend la dernière vague, avec un avertissement. Liste vide : la vague se termine sans ennemi.
- **Création d'un ennemi** : `Instantiate` du prefab du type (`data.Prefab`), `SetData`, puis `Initialize(pathfinder)` (voir « Ennemi, PV et mort »).
- **Comptage** : il s'abonne au `Died` de chaque ennemi créé, et au `Summoned` des boss qui invoquent (`EnemySummoner` : nécromancienne, ex de la sorcière) pour compter aussi leurs invocations. À chaque mort, il émet `EnemyKilled`.
- **Fin** : quand tous les ennemis de la vague sont apparus et qu'aucun n'est plus en vie, il émet `WaveCleared` puis appelle `EndWave()`.
- **Sortie de phase** (raccourci F11, défaite) : les apparitions s'arrêtent, les ennemis déjà là restent.
- **À lire** : `IsWaveRunning`, `AliveCount`.
- **Exemple et test** : dans `Test_Bastien` (objet `WaveManager`, avec la grille et `Wave_01` à `Wave_20`), en mode Play : F11 jusqu'à la vague, les ennemis apparaissent ; clic droit sur le composant > « Test : tuer les ennemis en vie » termine la vague et passe à la manche suivante. Clic droit > « Afficher la progression » (SCRUM-141) écrit pour chaque manche le nombre d'ennemis, le total de leurs PV et le moment de la dernière apparition.

### Progression des 20 manches (SCRUM-141)

Assets `Wave_01` à `Wave_20`, une vague par manche. Beaucoup d'ennemis : 20 de deux types à la manche 1, 500 et le boss à la manche 20. Difficulté voulue : facile de 1 à 5, montée plus rapide de 5 à 10, une run moyenne souffre de 10 à 15, quasi impossible sans une bonne run de 15 à 20. Les PV totaux (sans les invocations des boss) servent de repère. Valeurs à équilibrer (SCRUM-80).

G gobelin, S serpent, B blob, K squelette, P araignée, A sapeur, X araignée géante, T troll.

| Manche | Composition | Ennemis | PV totaux |
|---|---|---|---|
| 1 | G12 S8 | 20 | 500 |
| 2 | G7 S16 | 23 | 575 |
| 3 | G14 S8 B2 (premiers blobs) | 24 | 790 |
| 4 | S16 B2 G10 | 28 | 890 |
| **5** | **Araignée géante** S26 B2 | 29 | 1 190 |
| 6 | G40 B4 A3 (premiers sapeurs) | 47 | 1 510 |
| 7 | P15 S28 B4 (premières araignées) | 47 | 2 080 |
| 8 | B16 G35 A6 | 57 | 2 855 |
| 9 | S40 P25 B12 A8 | 85 | 4 020 |
| **10** | **Nécromancienne** G50 S30 P15 | 96 | 5 900 |
| 11 | K20 B20 G40 (premiers squelettes) | 80 | 7 000 |
| 12 | P70 S80 A15 X6 | 171 | 8 150 |
| 13 | G120 B35 K20 A10 | 185 | 10 900 |
| 14 | K40 P50 S80 X5 A20 | 195 | 13 900 |
| **15** | **Troll** B60 G140 S80 K25 A20 | 326 | 18 000 |
| 16 | P110 X15 S140 K40 | 305 | 21 800 |
| 17 | T8 B80 G150 A30 K45 | 313 | 26 550 |
| 18 | S220 P120 X20 A40 K50 T6 | 456 | 31 700 |
| 19 | G180 B100 K80 T14 X12 A30 | 416 | 43 200 |
| **20** | **Ex de la sorcière** G120 S130 P80 B60 K50 T15 X15 A30 | 501 | 47 050 |

- **Chaque vague est différente** : elle ne contient qu'une partie des types (aucun type n'est présent partout, les gobelins disparaissent de certaines vagues à partir de la 5) . Le nombre d'ennemis varie d'une vague à l'autre (une vague de gros ennemis en a moins), mais les PV totaux augmentent toujours.
- **Rythme** : les apparitions s'étalent sur environ 25 s à la manche 1 et 2 min à la manche 20. Chaque type est réparti en 1 à 3 groupes, avec des départs décalés : chaque groupe arrive d'un endroit différent du bord. Gobelins et sapeurs ne sont pas groupés (chacun arrive d'ailleurs) ; tous les autres types arrivent groupés. Les serpents arrivent par paquets de 8 au plus, ensemble. Les sapeurs arrivent après le premier tiers de la vague.
- **Performances** : jusqu'à 560 ennemis en vie aux dernières manches. La séparation des ennemis, qui coûtait 71 ms par image à ce nombre, passe par une grille de voisinage (SCRUM-205, voir « Écart entre les ennemis »).

### Chemin vers la tour (SCRUM-40)

`EnemyPathfinder` (code dans `Scripts/Enemies`), objet unique de la scène, sans Singleton. Réglages : la grille (`GridComponent`) et le `Transform` de la tour centrale (lisible avec `Tower`). Les ennemis qui en ont besoin reçoivent une référence de leur créateur (gestionnaire de vagues).

- **Destination** : les cases qui bordent la base de la tour (franchissables, hors de la base, voisines d'une case de la base, diagonales comprises). La base est l'emprise au sol du Collider de la tour (4 × 4 cases). Les ennemis s'arrêtent ainsi au pied de la tour, répartis selon le côté d'où ils arrivent (SCRUM-42). Sans Collider, la destination est la case de la tour.
- **Carte des distances** : au lieu d'un calcul par ennemi, un seul calcul part des cases de destination et donne à chaque case de la grille sa distance à la tour (algorithme de Dijkstra, 92 × 60 cases). Tout ennemi, où qu'il soit (bordure d'apparition, squelette invoqué en pleine map), lit son chemin sans nouveau calcul.
- **Obstacles** : une case est un obstacle si `IsWalkable` est faux (zone infranchissable, ou défense dont `IsBlockingPath` est vrai : seul le mur). Canons et pièges ne bloquent pas.
- **8 directions** : diagonales autorisées (coût 1,41, contre 1 en ligne droite), mais jamais entre deux cases bloquées qui se touchent par un coin : un ennemi ne passe pas entre deux murs posés en diagonale. Plusieurs chemins peuvent avoir la même longueur ; le calcul en choisit un.
- **Recalcul** : au `Start`, puis à chaque `OccupancyChanged` de la grille (mur posé ou détruit). Après chaque calcul, l'event global `PathsUpdated` part.
- **`HasPath(position)`** : faux si aucun chemin ne mène à la tour depuis cette position. C'est le signal de SCRUM-169 (les ennemis attaquent alors le mur le plus proche).
- **`TryGetNextWaypoint(position, out waypoint)`** : centre de la case suivante vers la tour (sur une case de destination : son propre centre). À appeler à chaque étape du déplacement (SCRUM-41). Faux s'il n'y a pas de chemin.
- **`IsOnTowerGoal(position)`, `IsOnWallGoal(position)`** : vrai si la position est dans une case de destination (pied de la tour, ou case collée à un mur). **`CanStandOn(position)`** : vrai si un ennemi peut s'y tenir (case franchissable, hors de la base de la tour). Utilisés par l'écart entre les ennemis (SCRUM-196).
- **`TryGetPath(position, liste)`** : remplit la liste avec les centres des cases jusqu'à la tour, case de départ comprise (debug et tests). Liste vide et faux s'il n'y a pas de chemin.
- **Carte vers les murs (SCRUM-169)** : une seconde carte des distances, calculée en même temps, a pour destination les cases franchissables collées à un mur (voisines, diagonales comprises, d'une case dont l'occupant bloque le chemin). `HasPathToWall(position)` et `TryGetNextWaypointToWall(position, out waypoint)` fonctionnent comme pour la tour : l'ennemi bloqué marche jusqu'au mur le plus proche à pied, en contournant les zones infranchissables. Réutilisable par le sapeur (SCRUM-170).
- **Exemple et test** : `EnemyPathfinderTester`, sur un objet posé sur le plateau. En mode Play, clic droit « Calculer le chemin depuis ma position » écrit la longueur du chemin et le prochain point dans la console. Le chemin est dessiné dans la vue Scene (vert, ou croix rouge s'il n'y en a pas) et se met à jour à chaque `PathsUpdated` : poser des murs avec le mode construction pour le voir les contourner.

### Déplacement (SCRUM-41, SCRUM-43)

`EnemyMovement` (code dans `Scripts/Enemies`), sur la racine du prefab de chaque ennemi. Réglages : la vitesse (remplacée au démarrage par celle du type, appliquée par `Enemy` avec `SetMoveSpeed`), le `Sprite Renderer` de l'enfant `Visual`, et la case « Is Sprite Facing Left » si le sprite est dessiné tourné vers la gauche. Case « Is Going To Walls First » : l'ennemi va d'abord vers le mur le plus proche, même si un chemin mène à la tour (cochée seulement sur le sapeur, SCRUM-170). « Stop Distance From Tower » : distance à la tour (à vol d'oiseau, en cases) à laquelle l'ennemi s'arrête, `HasReachedStopPoint` devient alors vrai (0 : jusqu'au pied de la tour ; 20 pour la nécromancienne, SCRUM-165). `SetHeld(true)` immobilise l'ennemi sans changer son chemin (invocations de la nécromancienne).

- **Initialisation** : par `Enemy.Initialize(pathfinder)` (voir plus bas). Le champ Pathfinder de l'inspector ne sert que pour un ennemi posé à la main dans une scène de test.
- **Déplacement** : l'ennemi vise le centre de la case suivante (`TryGetNextWaypoint`) et y va en ligne droite, à vitesse constante (`MoveSpeed`, celle de son type, en cases par seconde, avec `Time.deltaTime` : figé pendant la pause et le choix des cartes). Une fois la case atteinte (à moins de 0,05 case), il vise la suivante.
- **Chemin modifié** : à chaque `PathsUpdated` (mur posé ou détruit), il redemande sa prochaine case depuis sa position.
- **Aucun chemin vers la tour** : `IsBlocked` devient vrai et l'ennemi suit la carte vers les murs jusqu'au mur le plus proche ; collé à un mur, il s'arrête et `HasReachedWall` devient vrai (voir « Chemin bloqué »). S'il n'y a aucun mur atteignable non plus, il reste sur place. Dès qu'un chemin vers la tour existe de nouveau (`PathsUpdated`), il le reprend.
- **Arrivée** : dès qu'il entre dans une case de destination, au pied de la tour, il s'arrête et `HasReachedTower` devient vrai (pas besoin d'en atteindre le centre : écarté par ses voisins, il ne l'atteint pas toujours). De même, il est arrivé au mur dès qu'il entre dans une case collée à un mur. Il attaque alors la tour (`EnemyAttack`, voir plus bas).
- **Déplacement imposé (SCRUM-188)** : `PullTowards(point, distance max)` rapproche l'ennemi d'un point (tornade de la sorcière), sans entrer dans un obstacle (`CanStandOn`, glissement sur un axe comme pour l'écart entre les ennemis). Il remet `HasReachedTower`, `HasReachedWall` et `HasReachedStopPoint` à faux puis redemande sa prochaine case : un ennemi qui attaquait la tour ou un mur s'arrête et repart de sa nouvelle position.
- **Orientation** : l'ennemi ne tourne pas (sprite incliné vers la caméra, Conventions §9) : son sprite est retourné (`flipX`) selon qu'il marche vers la gauche ou vers la droite. Les sprites d'ennemis sont dessinés tournés vers la droite.
- **À lire** : `IsMoving`, `MoveDirection` (dernière direction de marche), `MoveSpeed`, `IsBlocked`, `HasReachedTower`, `HasReachedWall`.
- **Prefab de base** : `Prefabs/Enemies/Enemy_Placeholder` (layer `Enemy`, Box Collider, `Enemy` réglé sur le gobelin, `HealthComponent`, `EnemyMovement`, `AttackComponent`, `EnemyAttack`, `TargetingComponent` sur le layer `Wall`, sprite provisoire `Sprites/Enemy_Placeholder`). Il ne sert plus qu'au prefab par défaut du testeur et de modèle : chaque type a son prefab, copie de celui-ci avec son sprite (SCRUM-92).
- **Sprites des ennemis (SCRUM-92)** : un PNG par type dans `Sprites`, nommé comme le type (`Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton`, `Enemy_Spider`, `Enemy_Sapper`, `Enemy_GiantSpider`, `Enemy_Troll`, `Enemy_Necromancer`, `Enemy_WitchEx`), style cartoon crayonné, dessiné tourné vers la droite, ombre au sol comprise, centré sur l'ombre (pivot Bottom = point posé au sol), 64 pixels par case. Plus aucune teinte sur les Sprite Renderer (couleur blanche). Le Box Collider de chaque prefab suit la taille du sprite : largeur et profondeur = 0,8 × largeur du sprite, hauteur = hauteur du sprite, multipliées par l'agrandissement du `Visual` pour les gros mobs et les boss.
- **Animations des ennemis (SCRUM-197)** : `EnemyAnimator` (code dans `Scripts/Enemies`), sur la racine de chaque prefab d'ennemi. Deux images de marche (*Walk Frames* : `Enemy_<Nom>` puis `Enemy_<Nom>_Walk`, même cadre, trait redessiné et petit saut, ou écrasement pour le serpent et le blob) jouées en boucle tant que `EnemyMovement.IsMoving` est vrai, toutes les *Walk Frame Duration* secondes (0,12 s pour les ennemis à 4 cases/s, 0,15 s pour le gobelin, 0,25 s pour les ennemis à 1,5 case/s, 0,3 s pour la nécromancienne) ; la première image à l'arrêt. Mort : `PlayDeath` affiche *Death Sprite* (`Enemy_<Nom>_Dead` : à terre, sur le dos ou en flaque pour le blob, explosion pour le sapeur), pleine la première moitié de *Death Duration* (0,7 s, 0,4 s pour le sapeur) puis en fondu, et déclenche `DeathFinished`. La mort compte en temps réel (`Time.unscaledDeltaTime`) : sinon, les corps de la fin de vague resteraient affichés pendant le tirage de cartes, qui fige le jeu. La marche, elle, suit `Time.deltaTime` comme le déplacement. Test : dans `Test_Tristan`, « Faire apparaître un ennemi de chaque type » sur `EnemySpawner` (marche), puis « Tuer les ennemis de test » (mort) ; la galerie montre la première image, immobile.
- **Exemple et test** : `EnemySpawnTester` (objet `EnemySpawner` de `Test_Tristan`). Chaque ennemi est créé à partir du prefab de son type (`Prefab` de l'`EnemyData`, sinon le prefab par défaut du testeur). Les ennemis apparaissent sur un de ses points d'apparition, tiré au hasard (`Spawn Points`, dessinés en magenta) : dans `Test_Tristan`, trois points dans la bordure cachée, à gauche, à droite et en haut (pas en bas, côté caméra : Conventions §10). En mode Play, clic droit : « Faire apparaître le type choisi », « Faire apparaître un ennemi de chaque type » (tous sur le même point, pour comparer les vitesses), « Faire apparaître un groupe (type choisi) » et « Faire apparaître un groupe (types au hasard) » (*Group Size* ennemis, 40 par défaut, tous sur le même point : SCRUM-196), « Tuer les ennemis de test » (ils meurent et disparaissent, SCRUM-128), « Supprimer les ennemis de test », « Galerie : aligner un ennemi de chaque type (immobiles) » (SCRUM-92 : une rangée devant la tour, réglée par *Gallery Center* et *Gallery Spacing*, ennemis immobilisés avec `SetHeld` et invocations des boss coupées, pour comparer les sprites ; « Supprimer les ennemis de test » les retire). Poser des murs pendant leur marche pour les voir changer de chemin. Les points d'apparition des vagues sont dans `Map.md` §3.

### Écart entre les ennemis (SCRUM-196)

Les ennemis ne se superposent pas : deux ennemis gardent entre eux au moins la somme de leurs rayons (`Radius` de leur type, appliqué par `Enemy` avec `EnemyMovement.SetRadius`). Un gros ennemi prend donc plus de place.

- **Écartement** : à chaque frame, après le déplacement de tous les ennemis (`LateUpdate`), chaque ennemi trop proche d'un autre s'en écarte de la moitié du chevauchement (l'autre fait l'autre moitié), à 8 cases/s au plus. Il le fait aussi à l'arrêt : un groupe apparu sur un même point s'étale, une file s'espace, et au pied de la tour ou contre un mur les ennemis se répartissent. Deux ennemis exactement au même endroit partent dans une direction au hasard.
- **Liste des ennemis** : `EnemyMovement` tient la liste des ennemis en jeu (ajout dans `OnEnable`, retrait dans `OnDisable`) et lit directement leurs positions, sans requête physique.
- **Grille de voisinage (SCRUM-205)** : comparer chaque ennemi à tous les autres coûtait 71 ms par image à 500 ennemis (250 000 paires). À chaque image, le premier ennemi traité range tous les ennemis dans une grille (une seule lecture de `transform.position` par ennemi, cellule de 2 × le plus grand rayon) ; chaque ennemi ne se compare ensuite qu'aux ennemis des 9 cellules autour de lui, avec un test sur la distance au carré (racine carrée seulement en cas de chevauchement). Tableaux réutilisés : rien n'est alloué à chaque image. Les voisins sont lus à leur position du début de l'image ; un ennemi créé plus tard dans l'image n'est pris en compte qu'à l'image suivante. Les variables statiques sont remises à zéro à chaque lancement du mode Play (le projet démarre sans recharger les scripts).
- **Obstacles** : l'écart ne pousse jamais un ennemi dans un mur, une zone infranchissable ou la base de la tour (`EnemyPathfinder.CanStandOn(position)`). Bloqué, il glisse le long de l'obstacle sur un seul axe.
- **Foule** : les premiers arrivés entourent la tour ; les suivants attendent derrière, en poussant, jusqu'à ce qu'une place se libère.
- **Test** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, « Faire apparaître un groupe (types au hasard) » : 40 ennemis apparaissent sur le même point, s'étalent et marchent vers la tour sans se superposer. *Group Size* règle le nombre (2 à 1000). Pour la performance (SCRUM-205) : *Group Size* monte jusqu'à 1000 ; à 400, « Faire apparaître un groupe (types au hasard) » fait apparaître 400 ennemis sur un point d'apparition (une seule ligne de console par groupe), puis regarder `EnemyMovement.LateUpdate` dans le profiler.

### Chemin bloqué : attaque du mur le plus proche (SCRUM-169)

Quand les murs ferment complètement l'accès à la tour, les ennemis cassent le mur le plus proche, puis reprennent le chemin.

- **Détection** : `HasPath` faux depuis la position de l'ennemi : `EnemyMovement.IsBlocked` devient vrai (à chaque recalcul, `PathsUpdated`).
- **Aller au mur** : l'ennemi suit la carte vers les murs d'`EnemyPathfinder` (`TryGetNextWaypointToWall`) jusqu'à une case collée à un mur, où `HasReachedWall` devient vrai.
- **Frapper** : `EnemyAttack` demande au composant Ciblage de l'ennemi (`TargetingComponent`, layer `Wall`, portée 1,5) le mur le plus proche, puis le frappe à chaque fin de délai (`TryAttack`, `DealDamage`) jusqu'à sa destruction. Un nouveau mur est cherché si le mur visé meurt.
- **Reprendre** : à la mort du mur, la grille libère sa case et déclenche `OccupancyChanged` (SCRUM-168), le chemin est recalculé et `PathsUpdated` part : l'ennemi n'est plus bloqué et repart vers la tour. Si un autre mur bloque encore, il recommence avec le mur suivant.
- **Seulement les murs** : les ennemis n'attaquent jamais les autres défenses (le Ciblage ne cherche que le layer `Wall`). La nécromancienne (0 dégât) reste contre le mur sans frapper. Le sapeur, lui, explose au contact (voir « Sapeur »).
- **Prérequis** : `Building_Wall` doit avoir « Is Blocking Path » coché (corrigé avec SCRUM-169 : la case était décochée depuis SCRUM-130, les murs ne bloquaient pas).
- **Exemple et test** : `WallRingTester` (objet du même nom dans `Test_Tristan` ; réglages : la grille, la tour, le prefab `Defense_Wall`, l'écart entre la base de la tour et l'anneau). En mode Play, clic droit « Encercler la tour de murs » pose un anneau complet de murs (enregistrés dans la grille comme avec le mode construction), « Retirer les murs de test » les enlève. Faire ensuite apparaître des ennemis avec `EnemySpawner` : ils vont au mur le plus proche, le cassent et passent par l'ouverture. On peut aussi poser les murs à la main avec le mode construction (`PlacerTester`).

### Sapeur (SCRUM-170)

Prefab dédié `Prefabs/Enemies/Enemy_Sapper` : même base que `Enemy_Placeholder` (sprite `Enemy_Sapper`, gobelin avec une bombe, SCRUM-92), avec `SapperExplosion` à la place d'`AttackComponent` et `EnemyAttack`, et « Is Going To Walls First » coché sur `EnemyMovement`. Le type `Enemy_Sapper` le désigne dans son champ `Prefab`.

- **Déplacement** : il va toujours vers le mur le plus proche à pied (carte vers les murs, SCRUM-169), même si un chemin mène à la tour. S'il n'y a aucun mur atteignable, il va vers la tour. Un mur posé pendant sa marche le fait changer de cible (`PathsUpdated`).
- **Explosion sur les murs** : au contact (`HasReachedWall`), le Ciblage (layer `Wall`) donne le mur visé ; tous les murs d'une zone de 3 × 3 cases centrée sur lui (le mur et ses 8 voisins, réglable : Area Size) reçoivent des dégâts égaux à leurs PV restants. Ils meurent par le circuit normal : destruction, case libérée, `OccupancyChanged`, chemin recalculé pour tous les ennemis.
- **Explosion sur la tour** : arrivé au pied de la tour (`HasReachedTower`), il inflige `Damage` de son type à la tour (50).
- **Mort** : après l'explosion, le sapeur se tue (`TakeDamage` de ses PV restants) : `Died` part et `Enemy` le détruit, comme pour une mort normale. Un sapeur tué avant d'arriver n'explose pas.
- **`Exploded`** : event d'instance émis à l'explosion, pour les sons et les effets (SCRUM-93, SCRUM-94).
- **Test** : dans `Test_Tristan`, en mode Play : « Encercler la tour de murs » sur `WallRingTester`, puis sur `EnemySpawner`, *Selected Index* à 5 (sapeur) et « Faire apparaître le type choisi » : l'explosion ouvre un trou de 3 murs dans l'anneau. Sans mur, le sapeur explose sur la tour.

### Gros mobs : araignée géante et troll (SCRUM-195)

Gros mobs des vagues 5 (araignée géante) et 15 (troll). Ce sont des ennemis normaux : mêmes composants que `Enemy_Placeholder` (attaque de la tour, et des murs si le chemin est bloqué), avec plus de PV (voir le tableau) et un sprite plus grand.

- **Prefabs dédiés** : `Prefabs/Enemies/Enemy_GiantSpider` (sprite `Enemy_GiantSpider` × 1,6) et `Prefabs/Enemies/Enemy_Troll` (sprite `Enemy_Troll` × 2, SCRUM-92). Le Box Collider suit la taille du sprite. Les types `Enemy_GiantSpider` et `Enemy_Troll` les désignent dans leur champ `Prefab`.
- **Place au sol** : rayon de 0,8 case pour l'araignée géante, 1 case pour le troll (écart entre les ennemis, SCRUM-196).
- **Vagues** : l'araignée géante arrive à la manche 5 et le troll à la manche 15 ; ils reviennent ensuite en ennemis normaux (SCRUM-141). Le troll sera aussi invoqué par l'ex de la sorcière (SCRUM-194).
- **Test** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, *Selected Index* à 6 (araignée géante) ou 7 (troll), puis « Faire apparaître le type choisi ».

### Nécromancienne (SCRUM-165)

Boss de la vague 10. Prefab dédié `Prefabs/Enemies/Enemy_Necromancer` : même base que `Enemy_Placeholder` (sprite `Enemy_Necromancer` × 1,6, Box Collider agrandi, SCRUM-92), sans `AttackComponent`, `EnemyAttack` ni Ciblage (elle n'attaque jamais), avec `EnemySummoner` et « Stop Distance From Tower » à 20 sur `EnemyMovement`. Le type `Enemy_Necromancer` le désigne dans son champ `Prefab`.

- **Déplacement** : elle marche vers la tour à 1 case/s, moins vite que ses squelettes (1,5 case/s), et s'arrête à 20 cases d'elle, à vol d'oiseau (`HasReachedStopPoint`).
- **Invocation** (`EnemySummoner`, commun aux boss qui invoquent) : dès son apparition, toutes les 10 s (Interval), elle invoque les ennemis de ses groupes (Groups : un groupe par type, avec Type, Min Count et Max Count ; pour elle, un seul groupe de 5 à 10 `Enemy_Skeleton`), à des positions au hasard dans un rayon de 2,5 cases autour d'elle (Radius), sur des cases d'où l'on peut rejoindre la tour ou un mur. Chaque invoqué est créé comme un ennemi normal (`data.Prefab`, `SetData`, `Initialize`) et marche vers la tour.
- **Arrêt pendant l'invocation** : elle s'immobilise 0,75 s avant et 0,75 s après chaque invocation (Pause Before, Pause After, via `SetHeld`). Le délai suivant repart après l'arrêt.
- **Plafond** : Max Alive limite le nombre d'invoqués vivants en même temps, tous groupes confondus (les premiers groupes de la liste passent en priorité) ; 0 (par défaut) = pas de plafond. `AliveCount` donne le nombre d'invoqués vivants.
- **Jeu figé** : le délai suit `Time.deltaTime`, il est figé pendant la pause et le choix des cartes.
- **Fin de vague** : `Summoned` (event d'instance, l'ennemi invoqué) permet au gestionnaire de vagues (`WaveManager`, SCRUM-79) de compter les squelettes et d'écouter leur `Died` : la vague se termine quand il ne reste plus personne, boss et invocations compris.
- **Test** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, *Selected Index* à 8 et « Faire apparaître le type choisi ». Elle apparaît dans la bordure, marche jusqu'à 20 cases de la tour et invoque des squelettes toutes les 10 s.

### Ex de la sorcière (SCRUM-194)

Boss de la vague 20. Prefab dédié `Prefabs/Enemies/Enemy_WitchEx` : même base que `Enemy_Placeholder` (sprite `Enemy_WitchEx` × 2,4, Box Collider à la même taille, SCRUM-92), donc elle marche jusqu'au pied de la tour et l'attaque (150 dégâts toutes les 4 s), ou attaque les murs si le chemin est bloqué. Elle porte en plus un `EnemySummoner`. Le type `Enemy_WitchEx` le désigne dans son champ `Prefab` ; son rayon au sol est de 1,2 case.

- **Invocation** (`EnemySummoner`, comme la nécromancienne) : toutes les 10 s dès son apparition, deux groupes : **5 `Enemy_Troll` et 10 `Enemy_Spider`** (Min Count = Max Count : nombres fixes), dans un rayon de 4 cases autour d'elle (plus grand que pour la nécromancienne, pour faire de la place aux trolls). Pas de plafond.
- **Arrêt pendant l'invocation** : 0,75 s avant et 0,75 s après chaque invocation, comme la nécromancienne.
- **Fin de vague et de partie** : ses invocations passent par `Summoned`, que le gestionnaire de vagues écoute : la vague 20 se termine quand il ne reste plus personne, elle et toutes ses invocations.
- **Foule** : ses araignées (4 cases/s) partent devant ; ses trolls marchent à son rythme. Arrivée après ses propres invocations, elle peut attendre derrière la foule au pied de la tour avant d'y trouver une place (écart entre les ennemis, SCRUM-196).
- **Test** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, *Selected Index* à 9 et « Faire apparaître le type choisi ». Elle invoque 5 trolls et 10 araignées toutes les 10 s en marchant vers la tour.

### Ennemi, PV et mort (SCRUM-128)

`Enemy` (code dans `Scripts/Enemies`), sur la racine du prefab de chaque ennemi, comme `Defense` pour les bâtiments. Réglage : le type d'ennemi (`Data`, un `EnemyData`).

- **Application des données** : au démarrage (`Awake`), et à chaque `SetData(type)`, il applique le type aux composants de l'objet : PV max au `HealthComponent` (`SetMaxHealth`), vitesse à `EnemyMovement` (`SetMoveSpeed`), dégâts et délai entre deux attaques à l'`AttackComponent` (`SetDamage`, `SetCooldown`). Sans données, il écrit une erreur.
- **Création d'un ennemi** : celui qui le crée (gestionnaire de vagues) fait l'`Instantiate` du prefab du type (`data.Prefab`), appelle `SetData(type)` (le prefab ordinaire sert à plusieurs types), puis `Initialize(pathfinder)`. `Initialize` donne le calcul du chemin à `EnemyMovement` et la tour (son `IDamageable`, lu sur `pathfinder.Tower`) à `EnemyAttack` ou à `SapperExplosion` (`SetTower`), et le calcul du chemin à `EnemySummoner` (pour les ennemis qu'un boss invoque).
- **Mort** : les défenses et la sorcière lui infligent des dégâts par son `HealthComponent`. À 0 PV, `Died` part et `Enemy` détruit l'ennemi. Le gestionnaire de vagues, abonné au même `Died`, pourra relayer `EnemyKilled` (score) et compter les ennemis restants : la destruction n'a lieu qu'en fin de frame. Avec un `EnemyAnimator` (SCRUM-197), `Enemy` coupe `EnemyMovement`, lance `PlayDeath` et ne détruit l'ennemi qu'à `DeathFinished` : le corps reste affiché le temps de l'animation, mais il est déjà compté comme mort, et l'attaque, les invocations, le ciblage et les projectiles l'ignorent (`IsAlive` faux).
- **À lire** : `Data`, `Health`, `Movement`.

### Attaque de la tour (SCRUM-42, SCRUM-129)

`EnemyAttack` (code dans `Scripts/Enemies`), sur la racine du prefab, avec un `AttackComponent` et `EnemyMovement` (ajoutés automatiquement, `RequireComponent`).

- **Règle** : un ennemi arrivé au pied de la tour (`HasReachedTower`) l'attaque à chaque fin de délai, tant qu'il est en vie. Il ne disparaît pas après avoir frappé : il ne disparaît que s'il est tué.
- **Enchaînement** : à chaque frame, si la cible est vivante, si l'ennemi est vivant et si `IsReady` est vrai, `TryAttack()` puis `DealDamage(tour)` (voir section 7). Dégâts et délai sont ceux de son type, appliqués par `Enemy`.
- **N'attaquent pas** : les ennemis à 0 dégât (nécromancienne). Le sapeur n'a pas d'`EnemyAttack` : il explose (voir « Sapeur »). Le jeu figé (pause, choix des cartes) bloque aussi les attaques (`IsReady`).
- **Cible** : la tour quand `HasReachedTower` est vrai (donnée par `Enemy.Initialize`), le mur le plus proche quand `HasReachedWall` est vrai (voir « Chemin bloqué »). À lire : `CurrentTarget`.
- **Test** : dans `Test_Tristan`, faire apparaître des ennemis avec `EnemySpawner` et regarder les PV de la tour (`HealthComponent` de `Tower`) baisser. « Tuer les ennemis de test » arrête leurs attaques. Dans `Test_Tristan`, la tour a 5 000 PV pour laisser le temps de tester (le prefab `Tower` garde 100 PV). À la mort de la tour, le GameManager passe en défaite et fige le jeu (`Time.timeScale` à 0) : sans écran de défaite, tout s'arrête.

## 13. Règles

- Le GameManager est le seul Singleton. Pour en ajouter un autre, on en discute en équipe.
- Entre objets de la scène : une référence dans l'inspector.
- Objet créé pendant la partie (ennemi, défense, projectile) : celui qui le crée lui donne ses références.
- Jamais de GameObject.Find ou FindFirstObjectByType dans le code du jeu.
- S'abonner à un event dans OnEnable, se désabonner dans OnDisable.

## 14. Reste à faire

- Brancher la mort de la tour sur TriggerDefeat (SCRUM-25).
- Remplacer `WeaponInventoryTester` par `WeaponInventory` dans les scènes (SCRUM-56) : voir la section 11, « Passage à l'inventaire d'armes final ».

## 15. Armes de la sorcière (SCRUM-26)

Le code est dans `Scripts/Weapons`. La sorcière a 4 emplacements d'arme : le 1 est réservé à la baguette (arme de départ, toujours possédée), les 2 à 4 aux armes annexes obtenues par cartes. Une arme obtenue n'est jamais retirée ni remplacée. Chaque arme a son propre cooldown, qui continue de se recharger quand elle n'est pas active : le joueur alterne pour maximiser les dégâts.

- **`Weapon`** : classe abstraite, base de toutes les armes. Racine d'un prefab, avec un `AttackComponent` (dégâts et cooldown de l'arme, section 7). Réglage : `Type` (`WeaponType`). À lire : `Type`, `IsReady`.
  - **`TryUse(Vector3 aimPoint)`** : méthode abstraite, écrite par chaque arme. Utilise l'arme vers un point du sol (Y = 0) ; renvoie false si elle n'a pas servi (cooldown…). Enchaînement habituel : `Attack.TryAttack()`, puis projectile (section 8) ou zone de dégâts.
  - **`Aim(Vector3 aimPoint)`** (SCRUM-193) : méthode virtuelle, vide par défaut, appelée à chaque image tant que l'attaque est maintenue, même pendant le cooldown. Sert aux visuels qui suivent la souris en continu (rayon de la baguette de lumière).
  - **`ApplyUpgrade(stat, amount)`** : additionne le bonus à ceux de la même stat (0,1 = +10 %, 1 pour le nombre de projectiles), puis appelle `ApplyStat`. La base gère `Damage` (dégâts de base × (1 + bonus)) et `AttackSpeed` (cooldown de base ÷ (1 + bonus)). `SetBaseMultipliers(dégâts, cooldown)` (protégée, SCRUM-193) multiplie les dégâts et le cooldown de base ; les bonus s'appliquent par-dessus. Les autres stats : surcharger `ApplyStat`, ou lire `GetBonus(stat)` au moment du tir.
- **`WeaponInventory`** : sur la sorcière, objet unique, implémente `IWeaponInventory` (section 11). Réglages : la liste des prefabs d'arme (un par `WeaponType`, la baguette comprise) et l'objet parent des armes créées. Crée la baguette dans son `Awake`. `AddWeapon` crée l'arme sur le premier emplacement annexe libre.
  - À lire : `ActiveSlot`, `ActiveWeapon`, `GetWeapon(slot)`, `WandVariation`.
  - **`SelectSlot(slot)`** : change l'arme active (emplacement 0 à 3). Ignoré si l'emplacement est vide. **`SelectNeighbour(direction)`** : arme suivante (1) ou précédente (−1), en bouclant et en sautant les emplacements vides.
  - Events globaux `WeaponAdded` et `ActiveWeaponChanged` (section 4).
- **`WeaponController`** : sur la sorcière, lit les contrôles. Touches 1 à 4 (actions `Weapon1` à `Weapon4`) et molette (actions `Previous` / `Next`) pour choisir l'arme, ignorées quand le jeu est figé. Tir continu : tant que `Attack` est maintenue, l'arme active reçoit `Aim` à chaque image et `TryUse` dès qu'elle est prête, vers la souris (action `Point`, intersection avec le plan Y = 0). Pas de tir au-dessus d'un élément d'interface, ni pendant une pose (`IBuildingPlacer.IsBuilding`) : après la pose, il faut relâcher le clic avant de tirer. Réglages : l'inventaire, la caméra, le `BuildingPlacer` (facultatif) et les actions.
- **Exemple et test** : `WeaponTester`, arme factice qui écrit chaque tir dans la console. Un prefab par type à tester (composants `WeaponTester` et `AttackComponent`), rangé dans `Scenes/Tests` (`WeaponTest_MagicWand`, `WeaponTest_DesertEagle`) et glissé dans la liste de l'inventaire. En mode Play : clic gauche pour tirer, 1 à 4 ou molette pour changer d'arme. Clic droit sur `WeaponInventory` : « Test : ajouter une arme annexe au hasard », « Test : ajouter l'arme choisie » (champ Test Weapon Type, SCRUM-191), « Test : améliorer l'arme active », « Test : améliorer la stat choisie de l'arme active » (champ Test Stat : +50 %, ou +1 projectile, SCRUM-191), « Test : appliquer la variation choisie » (champ Test Variation, ignore le choix définitif : on peut passer d'une variation à l'autre, SCRUM-193), « Test : arme suivante », « Test : afficher l'inventaire ».
- **Une tâche par arme** (epic SCRUM-6) : une sous-classe de `Weapon` par arme, avec son prefab (`Prefabs/Weapons/Weapon_<Nom>`, Conventions §4).
- **Baguette magique, `MagicWand` (SCRUM-183)** : arme de départ. À chaque `TryUse`, un tir `StraightProjectile` part vers la souris depuis le point de tir (`Fire Point`, vide = position de l'arme) et s'arrête au premier ennemi touché. Réglages : le prefab du tir et le point de tir ; dégâts et cadence dans son `AttackComponent`. Stats améliorables : dégâts, cadence (base `Weapon`) et vitesse du tir (`ProjectileSpeed`, lue à chaque tir : vitesse du prefab × (1 + bonus)). Souris juste sous la sorcière : pas de tir, le cooldown n'est pas consommé. Prefabs : `Weapon_MagicWand` et son tir `Projectile_MagicWand`. Après le choix d'une variation, c'est le mode de la variation qui tire (voir ci-dessous).
- **Variations de la baguette (SCRUM-193)** : choisies une fois, après 5 améliorations de la baguette (tirage spécial, section 11). La baguette ne change pas d'objet : elle garde son `AttackComponent`, donc son cooldown et les bonus déjà obtenus, et seule sa façon de tirer change. Chaque variation est un composant `WandVariationMode` sur la racine de `Weapon_MagicWand`, avec sa case Variation, un multiplicateur des dégâts et un du cooldown de base (`SetBaseMultipliers`). `MagicWand.SetVariation`, appelée par `WeaponInventory.SetWandVariation`, active le mode de la variation (`None` : tir de base) ; `MagicWand.Variation` la donne. Valeurs de départ, à équilibrer (SCRUM-80) :
  - **Foudre** (`WandProjectileMode`) : dégâts × 0,4, cooldown × 0,25 (4 dégâts toutes les 0,1 s). Éclair `Projectile_WandLightning` (vitesse 25, s'arrête au premier ennemi).
  - **Lumière** (`WandBeamMode`) : dégâts × 0,3, cooldown × 0,25. Rayon continu de Length (10) cases sur Width (0,4) case vers la souris, tant que l'attaque est maintenue : le visuel (`Effect_WandLight`, carré couché à plat étiré comme celui du bâton) suit la souris à chaque image (`Aim`), et à chaque fin de cooldown tous les ennemis traversés sont touchés (`Physics.OverlapBox`). Le visuel est créé une fois puis déplacé ; il se cache 0,1 s (temps réel) après le dernier `Aim` : attaque relâchée, autre arme, pause.
  - **Ombre** (`WandZoneMode`) : cooldown × 4. Envoie depuis la sorcière, vers la souris, une zone `Effect_WandShadow` (composant `BlackHole`, comme le livre, avec une vitesse : `BlackHole.SetVelocity`) de Radius (1,2) case, qui avance comme un projectile à Speed (5) cases/s × (1 + bonus `ProjectileSpeed`), traverse les ennemis, reste Duration (2,5) s et blesse tous les ennemis du cercle toutes les Tick Interval (0,25) s. Portée : vitesse × durée (12,5 cases).
  - **Eau** (`WandProjectileMode`) : dégâts × 1,5, cooldown × 2,5. Vague `Projectile_WandWater`, large (Hit Radius 0,5), plus lente (vitesse 9) et qui traverse les ennemis (Max Hits 99, chacun touché une fois). Case Is Flat On Ground cochée : le tir part au ras du sol et sa racine est tournée vers la direction du tir ; son `Visual` est couché à plat (rotation X 90, Y = 0,3) et le sprite est dessiné pointé vers le haut de l'image. Debout et orientée par `ProjectileFacing`, la vague passait en partie sous le sol selon la direction. L'éclair, lui, reste debout avec `ProjectileFacing`.
  - Les modes de tir gardent le bonus de vitesse du tir (`ProjectileSpeed`). Sprites provisoires : `WandLightning_Placeholder`, `WandWave_Placeholder`, `WandShadow_Placeholder`, `WandLightBeam_Placeholder`.
  - **Test** : dans `Test_Valentine`, en mode Play, champ Test Variation de `WeaponInventory` puis clic droit « Test : appliquer la variation choisie », et tirer sur des ennemis. Par le vrai tirage : Upgrades Needed à 1 sur `WandVariationDraw`, puis F9 jusqu'à une amélioration de la baguette.
- **Desert Eagle, `DesertEagle` (SCRUM-184)** : balle `StraightProjectile` vers la souris, qui **traverse** les ennemis (Max Hits du prefab de tir : 5, chaque ennemi n'est touché qu'une fois). Gros dégâts, cadence lente. Stats améliorables : dégâts, cadence, vitesse du tir et nombre de balles (`ProjectileCount` : +1 balle par amélioration ; les balles partent en éventail centré sur la souris, Spread Angle degrés entre deux balles voisines, 10 par défaut). Prefabs : `Weapon_DesertEagle` et `Projectile_DesertEagle`.
- **Dégâts de zone, `AreaDamage` (SCRUM-190)** : classe statique de `Scripts/Weapons`, pour les armes à effet de zone. `DealInRadius(attaque, centre, rayon, layers)` inflige les dégâts de l'attaque à chaque cible vivante du cercle (distance mesurée au sol, jusqu'au bord du collider ; une cible n'est touchée qu'une fois) et renvoie leur nombre. `FindTargetsInRadius` remplit une liste sans infliger de dégâts, pour les zones qui filtrent ensuite (cône). Ne consomme pas le cooldown : l'arme a déjà fait son `TryAttack`. Utilisé aussi par les défenses : explosion de la tour de sorcier et du lanceur de bombe (SCRUM-200, SCRUM-202).
- **Boule de feu, `Fireball` (SCRUM-190)** : tir `StraightProjectile` vers la souris qui explose au premier ennemi touché (Explosion Radius du prefab : 2 cases) et touche tous les ennemis de la zone. Sans impact, il file au loin et disparaît. Dégâts et cadence moyens. Stats améliorables : dégâts, cadence, rayon d'explosion (`ExplosionRadius`) et vitesse du tir. Prefabs : `Weapon_Fireball`, `Projectile_Fireball` et le visuel `Explosion_Fireball`.
- **Hache de glace, `IceAxe` (SCRUM-189)** : chaque coup inflige ses dégâts à tous les ennemis d'un cercle centré sur la sorcière (Radius, 2,5 cases), sans viser avec la souris. Le coup part même sans ennemi dans le cercle et consomme le cooldown. Dégâts et cadence moyens. Stats améliorables : dégâts, cadence et portée (`Range` : rayon × (1 + bonus)). Visuel facultatif (Hit Effect, disque d'une case de diamètre agrandi au diamètre de la zone). Gizmo : cercle de la zone quand l'arme est sélectionnée. Prefabs : `Weapon_IceAxe` et le visuel `Effect_IceAxe`.
- **Masse électrique, `ElectricMace` (SCRUM-191)** : coup lourd sur une zone ronde à côté de la sorcière, du côté de la souris : cercle de Radius (1,5 case) centré à Reach (2 cases) de la sorcière. Souris juste sous la sorcière : le dernier côté visé est gardé. Le coup part même sans ennemi dans la zone et consomme le cooldown. Gros dégâts, gros cooldown. Stats améliorables : dégâts, cadence et rayon (`ExplosionRadius` : rayon × (1 + bonus)). Visuel facultatif (Hit Effect, comme la hache). Gizmo : cercle de la zone quand l'arme est sélectionnée. Prefabs : `Weapon_ElectricMace` et le visuel `Effect_ElectricMace`.
- **Épée magique, `MagicSword` (SCRUM-187)** : coup en cône devant la sorcière, tourné vers la souris (Angle : 120°, Range : 2,5 cases). Touche tous les ennemis du cône (recherche avec `AreaDamage.FindTargetsInRadius`, puis filtre sur l'angle mesuré jusqu'au centre de l'ennemi ; un ennemi à moins de 0,5 case est toujours touché). Souris juste sous la sorcière : le dernier côté visé est gardé. Le coup part même sans ennemi. Dégâts moyens à forts, cooldown moyen. Stats améliorables : dégâts, cadence et portée (`Range` : longueur × (1 + bonus)). Visuel facultatif (Hit Effect, sprite `SwordSlash_Placeholder` : cône de 120° pointé vers le haut de l'image, pivot au centre, tourné vers la souris et agrandi à la longueur du cône). Gizmo : contour du cône. Prefabs : `Weapon_MagicSword` et le visuel `Effect_MagicSword`.
- **Bâton magique, `MagicStaff` (SCRUM-185)** : gros rayon large et instantané, de la sorcière vers la souris (Length : 12 cases, Width : 0,5 case). Ce n'est pas un projectile : tous les ennemis dont le collider touche le rectangle du rayon (`Physics.OverlapBox`) sont touchés en une fois. Souris juste sous la sorcière : le dernier côté visé est gardé. Le coup part même sans ennemi. Dégâts forts, long cooldown. Stats améliorables : dégâts, cadence et portée (`Range` : longueur × (1 + bonus)). Visuel facultatif (Beam Effect, carré d'une case couché à plat, étiré à la taille du rayon et tourné vers la souris, affiché Beam Effect Duration secondes ; son enfant `Visual` est à Y = 0,3 : plus bas, le sol recouvre la bande par endroits, en rayures). Gizmo : rectangle du rayon. Prefabs : `Weapon_MagicStaff` et le visuel `Effect_MagicStaff` (sprite `Beam_Placeholder`).
- **Livre magique, `MagicBook` (SCRUM-186)** : crée un trou noir (`BlackHole`, `Scripts/Weapons`) à la position de la souris, sans limite de distance. Le trou noir reste Duration secondes (3) et, toutes les Tick Interval secondes (0,5, première salve tout de suite), inflige les dégâts de l'Attaque du livre à tous les ennemis du cercle (`AreaDamage.DealInRadius`, Radius : 2 cases). Dégâts forts au total (une salve par tick), long cooldown. Le livre peut en poser un nouveau avant la fin du précédent si son cooldown est plus court que Duration. Le temps du trou noir suit `Time.deltaTime` : la pause et le choix des cartes le figent. Le coup part même sans ennemi. Stats améliorables : dégâts, cadence et rayon (`ExplosionRadius` : rayon × (1 + bonus), lu à la pose). Visuel : le prefab du trou noir fait une case de diamètre et est agrandi au diamètre de la zone ; son enfant `Visual` (couché à plat, Y = 0,3) tourne sur lui-même (Spin Speed). Gizmo : cercle de la zone. Pas d'aspiration des ennemis (possible plus tard avec `EnemyMovement.PullTowards`, SCRUM-188). Prefabs : `Weapon_MagicBook` et le trou noir `Effect_MagicBook` (sprite `BlackHole_Placeholder`).
- **Tornade, `Tornado` (SCRUM-188)** : crée une zone (`TornadoZone`, `Scripts/Weapons`) à la position de la souris, qui attire vers son centre tous les ennemis de son cercle (Radius : 3 cases) pendant Duration secondes (2), à Pull Speed cases par seconde (8), y compris ceux qui attaquent la tour ou un mur. Aucun dégât, long cooldown. Les ennemis sont déplacés par `EnemyMovement.PullTowards` (section 12), sans jamais entrer dans un mur, une zone infranchissable ni la base de la tour, et reprennent leur chemin dès que la tornade s'arrête. Un ennemi mort (animation de mort) n'est pas déplacé. Le temps de la zone suit `Time.deltaTime` : la pause et le choix des cartes la figent. Le coup part même sans ennemi. Stats améliorables : cadence, rayon (`ExplosionRadius` : rayon × (1 + bonus)) et durée (`Range` : durée × (1 + bonus)) ; les dégâts aussi, sans effet. Visuel : le prefab de la zone fait une case de diamètre, agrandi au diamètre de la zone ; son enfant `Visual` (couché à plat, Y = 0,3) tourne sur lui-même (Spin Speed). Gizmo : cercle de la zone. Prefabs : `Weapon_Tornado` et la zone `Effect_Tornado` (sprite `Tornado_Placeholder`).
- **Gant de l'infini, `InfinityGauntlet` (SCRUM-192)** : tue la moitié des ennemis en vie (Kill Fraction : 0,5, arrondi au supérieur), choisis au hasard, sauf les boss (`EnemyData.IsBoss`). Les ennemis sont cherchés dans un rayon de Search Radius (120 cases : tout le plateau) autour de la sorcière, sur le layer `Enemy`. Chaque victime reçoit des dégâts égaux à ses PV restants : `Died` part comme pour une mort normale (vague, score, animation de mort). La souris ne sert pas à viser. Le coup part même sans ennemi. Très long cooldown (60 s). Stats améliorables : cadence ; dégâts et nombre de projectiles sont dans sa liste mais sans effet. Pas de visuel pour l'instant. Prefab : `Weapon_InfinityGauntlet`.
- **Test d'une arme réelle** : glisser son prefab `Weapon_<Nom>` dans la liste de `WeaponInventory` à la place du `WeaponTest_<Nom>`, poser des `TestEnemy` (`Scenes/Tests`, 100 PV) sur le plateau, puis tirer dessus en mode Play et regarder leurs PV baisser dans l'inspector (`HealthComponent`).
- **Graphismes des armes (SCRUM-105)** : style crayonné du jeu, sans teinte sur les Sprite Renderer.
  - **Dessin de l'arme** : `Sprites/Weapon_<Nom>` (256 px, 256 pixels par unité : 1 case de long), pointée vers la droite, pivot sur la poignée (0,2 ; 0,5). Rangé dans le champ *Icon* de `Weapon` (à lire : `Weapon.Icon`) : la sorcière le tient en main et la barre d'armes l'affiche. Une nouvelle arme = son dessin dans *Icon*, sinon la sorcière a les mains vides.
  - **Tirs** (`Sprites/` du même nom que le prefab) : `Projectile_MagicWand` (étincelle violette), `Projectile_DesertEagle` (balle), `Projectile_Fireball` (boule de feu), dessinés pointés vers la droite et tournés dans le sens du vol par `ProjectileFacing` (ajouté sur ces trois prefabs) ; `Projectile_WandLightning` (éclair) ; `Projectile_WandWater` (vague, à plat, pointée vers le haut de l'image). Mêmes tailles que les sprites provisoires.
  - **Effets à plat** (1 case de diamètre, agrandis par le script) : `Explosion_Fireball`, `Effect_IceAxe` (givre), `Effect_ElectricMace` (éclairs), `Effect_MagicBook` (trou noir), `Effect_WandShadow` (nuage d'ombre), `Effect_Tornado` (spirale de vent), `Effect_MagicSword` (arc de coupe de 120° pointé vers le haut de l'image, centre au milieu). Rayons étirés `Effect_MagicStaff` et `Effect_WandLight` : bande verticale (la longueur du rayon suit l'axe vertical de l'image), qui s'étire sans se déformer. Les zones sont un peu transparentes (alpha 0,85 à 0,95) pour garder les ennemis visibles.
  - **Cartes** : champ *Icon* rempli sur les cartes d'arme (`Weapon_<Nom>`) et de variation (`Icon_Variation_Lightning`, `_Light`, `_Shadow`, `_Water`). Les cartes d'amélioration n'ont pas d'icône.
  - Les sprites provisoires partagés (`Projectile_Placeholder`, `Explosion_Placeholder`, `Beam_Placeholder`) restent dans le projet : d'autres prefabs s'en servent encore.

---

## 16. Tour centrale (SCRUM-98)

Prefab `Tower` (layer Tower) : racine avec `HealthComponent`, `CentralTower` (défaite à `Died`) et `TowerDamageVisual` ; sprite sur l'enfant `Visual` (4 × 8 cases, 256 × 512 px à 64 px par case, pivot en bas).

- **Images** : `Sprites/Tower` (intacte), `Sprites/Tower_Damaged` (fissures, ardoises et briques manquantes, fenêtre cassée, fumée) `Sprites/Tower_Ruined` (toit cassé en feu, grande fissure, gravats) et `Sprites/Tower_Destroyed` (à 0 PV : tronçon de mur en feu, toit tombé au sol, gravats, grosse fumée). Tour de sorcière en briques, toit d'ardoise pointu, d'après le croquis de l'équipe.
- **`TowerDamageVisual`** (code dans `Scripts/Core/Tower`) : écoute `DamageTaken` de la tour et choisit l'image selon la part des PV restants. À 0 PV, image détruite : elle reste affichée à la défaite (le jeu est figé, d'où une image fixe plutôt qu'une animation). Réglages : le `Sprite Renderer` du `Visual`, les quatre images, et les seuils *Damaged Threshold* (0,66 : abîmée en dessous) et *Ruined Threshold* (0,33 : en ruine en dessous). Lit aussi l'état au `Start`, car `SetMaxHealth` remet les PV au maximum sans event.
- **Test** : en mode Play, clic droit sur `TowerDamageVisual` > « Test : retirer 35 % des PV » : 65 % (abîmée), puis 30 % (en ruine), puis la tour est détruite (défaite). Ou laisser les ennemis attaquer la tour dans `Test_Tristan`.

---

## 17. HUD (SCRUM-142 à SCRUM-145)

Le code est dans `Scripts/UI`, le prefab dans `Prefabs/UI/HUD`. Le HUD est un Canvas posé dans la scène (Screen Space - Overlay, Canvas Scaler en *Scale With Screen Size*, 1920 × 1080, Match 0,5) : il garde la même taille quelle que soit la résolution.

- **Jauge des PV de la tour, `TowerHealthBar`** : sur un Slider en haut au centre, non interactif et sans poignée. Écoute `DamageTaken` du `HealthComponent` de la tour et affiche la part des PV restants (`normalizedValue` : indépendant du Min et du Max réglés sur le Slider), avec le texte « PV / PV max » arrondi au supérieur (section 5). Lit aussi l'état au `Start`, car `SetMaxHealth` remet les PV au maximum sans event (même piège que `TowerDamageVisual`, section 16).
- **Réglages** : Tower Health (le `HealthComponent` de la tour), Bar (le Slider), Health Text (facultatif : vide, la jauge s'affiche sans texte).
- **Référence à la tour** : la tour est un objet de la scène, le prefab `HUD` ne peut donc pas la garder. Dans chaque scène, glisser la `Tower` de la **Hierarchy** dans Tower Health (pas le prefab `Tower` du dossier Project : la jauge écouterait une tour qui n'est pas en jeu). Ne pas appliquer ce champ au prefab (Overrides > Apply All) : il reste propre à la scène.
- **EventSystem** : une scène avec le HUD a un EventSystem dont l'*Input System UI Input Module* pointe vers `GameInputActions` (Conventions, section 7).
- **Test** : en mode Play, clic droit sur le `TowerDamageVisual` de la tour > « Test : retirer 35 % des PV » : la jauge passe à 65 / 100, puis 30 / 100, puis 0 / 100 (défaite).
- **Manche, phase et bouton « Lancer la vague », `RoundPhaseHud` (SCRUM-143)** : sur la racine du prefab `HUD` (pas sur le bouton : caché par `SetActive(false)`, le script s'arrêterait avec lui). En haut à gauche, « Manche 3 / 20 » (`RoundText`) et la phase en français (`PhaseText` : Tirage des cartes, Pose des défenses, Vague en cours, Victoire !, Défaite). En bas à droite, `StartWaveButton`, affiché seulement en phase de pose et grisé pendant la pause ; son clic, branché dans le code (`onClick.AddListener`), appelle `GameManager.StartWave()`.
- **Pas de référence à régler** : `RoundPhaseHud` passe par `GameManager.Instance` (le prefab ne peut pas garder le `GameManager` de la scène). Les trois champs pointent vers des enfants du prefab : rien à rebrancher par scène. S'abonne à `RoundStarted`, `PhaseChanged` et `PauseChanged`, et affiche l'état actuel dès son activation. Sans `GameManager` dans la scène, il l'écrit dans la console.
- **Clic sur le bouton pendant la pose d'une défense** : `BuildingPlacer` ignore les clics sur l'interface (aucune défense posée sous le bouton) et annule la pose au changement de phase.
- **Test** : en mode Play, clic droit sur le `GameManager` (ou F11 si `NextPhaseCheat` est dans la scène) : « Tirages terminés » fait apparaître le bouton ; un clic lance la vague et le cache ; « Vague terminée » passe à la manche suivante ; « Pause / reprise » grise le bouton.
- **Affichage de test** : `RoundPhaseDisplay` (SCRUM-108, scène `Test_Bastien`) affiche la manche et le nom technique de la phase pour les tests ; le HUD le remplace dans le jeu.
- **Score et record, `ScoreHud` (SCRUM-144)** : sur la racine du prefab `HUD`, en haut à droite (`ScoreText`, `HighscoreText`). Passe par `ScoreManager.Instance` (section 21) et écoute `ScoreChanged`. Textes traduits par la table `UI` : champs `LocalizedString` Score Label (`hud.score`, « Score : {0} ») et Highscore Label (`hud.highscore`, « Record : {0} ») ; le nombre est passé dans `Arguments`, et l'event `StringChanged` du package écrit le texte (aussi au changement de langue). Le record affiché est le plus grand entre le record enregistré et le score en cours : il monte en direct quand on le bat.
- **Barre d'armes, `WeaponBar` (SCRUM-145)** : objet `WeaponBar` en bas au centre (Horizontal Layout Group), 4 cases `Slot1` à `Slot4` dans l'ordre des emplacements (1 = baguette). Chaque case a un `WeaponSlotView` (fond `Image`, icône `Icon` à gauche (SCRUM-105 : `Weapon.Icon`, cachée pour une case vide) et texte `Name`, couleurs Active Color violet pour l'arme en main, Idle Color noir transparent sinon) et un texte `Number` fixe (1 à 4, la touche). `WeaponBar` écoute `WeaponAdded` et `ActiveWeaponChanged` de `WeaponInventory`, ainsi que `LocalizationSettings.SelectedLocaleChanged`, et relit tout au `Start` (la baguette est ajoutée dans l'`Awake` de l'inventaire, parfois avant l'abonnement). Noms traduits : clé `weapon.<type>` de la table `UI`, construite depuis `WeaponType` (`MagicWand` → `weapon.magic_wand`) ; une arme ajoutée à l'enum doit avoir sa clé, sinon la case affiche « No translation found ».
- **Liste des défenses dans le HUD (SCRUM-145)** : `DefenseInventoryPanel` (`DefenseInventoryView`, section 11), en haut à droite sous le score (ancre top-right).
- **Références à brancher dans chaque scène** (objets de la scène, que le prefab ne peut pas garder) : `TowerHealthBar` > Tower Health (la `Tower`), `WeaponBar` > Inventory (le `WeaponInventory` de la sorcière), `DefenseInventoryPanel` > Inventory (le `DefenseInventory`) et Building Placer (le composant `BuildingPlacer` de `Grid` : champ typé `MonoBehaviour`, glisser le titre du composant depuis un second Inspector, pas l'objet `Grid`, sinon Unity prend le premier script de l'objet). Un champ oublié est signalé dans la console au lancement.
- **Test du HUD, `HudTester`** (`Scripts/UI`) : clic droit > « Test : ajouter les cartes de défense » applique l'effet de chaque carte de la liste Test Cards (`Apply`, donc 10 murs et 2 pièges par carte) à l'inventaire des défenses. Dans `Test_Jonah` : objets `WeaponInventory` (prefabs d'armes), `DefenseInventory` et `HudTester` ; menus de test de `WeaponInventory` (« ajouter une arme annexe au hasard », « arme suivante ») pour la barre d'armes.
- **Textes encore en dur** : la manche, la phase et le bouton de `RoundPhaseHud` (SCRUM-143) sont écrits en français dans le code : à passer dans la table `UI` (Conventions, section 13).

---

## 18. Visuel de la sorcière (SCRUM-104, SCRUM-179)

Prefab `Witch` (déplacement : `PlayerMovement`, SCRUM-5). Sprite sur l'enfant `Visual` : `Sprites/Witch` (chapeau pointu, robe violette, bas rayés, mains libres : les armes s'affichent à part ; tournée vers la droite ; 66 × 134 px à 64 px par case, pivot en bas).

- **`WitchAnimator`** (code dans `Scripts/Player`), sur la racine à côté de `PlayerMovement`. Marche : deux images (*Walk Frames* : `Witch` puis `Witch_Walk`, même cadre, trait redessiné et petit saut) jouées en boucle tant que `PlayerMovement.IsMoving` est vrai, toutes les *Walk Frame Duration* secondes (0,15 s) ; la première image à l'arrêt. Orientation : le sprite est retourné (`flipX`) quand la sorcière va vers la gauche (`MoveDirection.x`), et garde son côté à l'arrêt ou en déplacement purement vertical. Case *Is Sprite Facing Left* si un futur sprite est dessiné tourné vers la gauche.
- **Arme en main, `WitchWeaponHolder` (SCRUM-105)** (`Scripts/Player`), sur la racine du prefab, avec l'enfant `Weapon` de `Visual` (SpriteRenderer, dessiné juste devant la sorcière). Affiche `Icon` de l'arme active (`ActiveWeaponChanged`) dans la main (*Hand Position* : (0,18 ; 0,85) dans le plan du sprite, de l'autre côté quand le sprite est retourné) et la tourne vers la souris dans le plan de l'image, retournée quand elle vise à gauche (comme le fût du canon). Le point visé vient de `WeaponController.TryGetAimPoint` (rendue publique). L'inventaire et le contrôleur sont ajoutés dans les scènes, pas dans le prefab : vides, ils sont cherchés sur la sorcière puis dans la scène ; sans armes dans la scène, la sorcière a les mains vides.
- **Test** : dans `Test_Valentine`, en mode Play, déplacer la sorcière (action `Move`) : elle marche et se tourne vers la gauche ou la droite.
- **Traverse les obstacles (SCRUM-210)** : la sorcière n'est bloquée ni par les ennemis, ni par les défenses, ni par la tour centrale. `PlayerMovement` a un champ *Pass Through Layers* (par défaut `Enemy`, `Wall` et `Tower`), copié dans le *Exclude Layers* de son `CharacterController` au démarrage (et à chaque changement dans l'inspector en mode Play). Les colliders des ennemis, des murs et de la tour ne changent pas : ils servent toujours au ciblage (`Physics.OverlapSphere`). Les tours de défense et les pièges n'ont pas de collider : ils ne bloquaient déjà pas. Seules les limites de `PlayerMovement` arrêtent la sorcière ; les zones infranchissables de la grille (rivière) ne sont pas des colliders et ne l'arrêtent pas, ni avant ni après. Test : dans `Test_Valentine`, poser des murs et des défenses, faire apparaître des ennemis, puis marcher à travers ; clic droit sur `PlayerMovement` > « Test : afficher les layers traversés » écrit les layers ignorés dans la console.
- **Toujours visible (SCRUM-210)** : le Sprite Renderer du `Visual` de la sorcière a un *Order in Layer* de 10 (les autres sprites du jeu sont à 0, le fût du canon à 1). Unity dessine les sprites par *Order in Layer* avant de regarder leur distance à la caméra : la sorcière est donc dessinée par-dessus la tour, les défenses et les ennemis, même quand elle passe derrière. L'arme en main suit (`WitchWeaponHolder` lui donne l'ordre du corps + 1, elle reste devant la sorcière).
- **Pas changé** : les limites de déplacement de `PlayerMovement` (zone de 20 × 12 cases autour de la tour, d'avant la map de SCRUM-138).

## 19. Menu pause (SCRUM-148)

Prefab `Prefabs/UI/PauseMenu`, code `Scripts/UI/PauseMenu.cs`. Un Canvas à part, posé dans la scène à côté du HUD : Screen Space - Overlay, Sort Order 100 (au-dessus du HUD et de l'écran de choix des cartes), Canvas Scaler comme le HUD (1920 × 1080, Match 0,5).

- **Ouvrir / fermer** : l'action `Pause` (Échap, Start) appelle `GameManager.TogglePause()`. Après la fin de partie, `SetPaused` ne fait rien : le menu ne s'ouvre pas.
- **Affichage** : `PauseMenu` écoute `PauseChanged` et affiche ou cache l'enfant `Panel` (fond sombre plein écran qui bloque les clics vers le jeu, et la fenêtre). Il suit donc aussi une pause lancée ailleurs (clic droit « Pause / reprise » sur le `GameManager`). À l'ouverture, « Reprendre » est sélectionné pour la manette.
- **Reprendre** : `SetPaused(false)`. Pendant un tirage de cartes, le jeu reste figé jusqu'au choix (section 1).
- **Paramètres (SCRUM-206)** : le bouton cache la fenêtre et ouvre le panneau `SettingsMenu` (prefab imbriqué, enfant de `Panel`, section 20) ; « Retour » ou Échap le ferment et réaffichent la fenêtre. Pendant l'attente d'une touche (onglet Commandes), Échap annule l'attente sans fermer le menu.
- **Retour au menu** : charge la scène *Main Menu Scene* (nom, à mettre dans les Build Settings). Champ vide : le bouton est caché (scènes de test). Dans `GameTest_Tristan`, il vaut `MainMenu` (SCRUM-206). Le `GameManager` remet `Time.timeScale` à 1 quand la scène est déchargée.
- **Textes** : traduits par la table `UI` (Conventions, section 13).
- **Graphismes** : `Sprites/UI_PausePanel` (papier) et `Sprites/UI_Button` (bois clair), même style crayonné que les sprites du jeu, 100 pixels par unité, bordures réglées pour le mode *Sliced* (le centre s'étire, les coins non). Textes en TextMeshPro, couleur de l'encre des dessins (#2A211E).
- **Dans une scène** : glisser le prefab dans la Hierarchy. Il faut un EventSystem dont l'*Input System UI Input Module* pointe vers `GameInputActions` (Conventions, section 7) ; `Test_Tristan` en a un.
- **Test** : dans `Test_Tristan`, en mode Play, Échap ouvre le menu (ennemis, tirs et sons figés), Échap ou « Reprendre » le ferme.

## 20. Menu principal et paramètres (SCRUM-206)

Scène `Scenes/MainMenu`, première des Build Settings, puis `Scenes/Tests/GameTest_Tristan` (copie de `Test_Tristan` qui sert de scène de jeu en attendant SCRUM-146) et `SampleScene`.

- **Scène** : une caméra, un EventSystem (module branché sur `GameInputActions`), et le Canvas `MainMenu` (Screen Space - Overlay, 1920 × 1080, Match 0,5) : fond `Sprites/Menu_Background` (illustration peinte, sans effet crayon : duel de magie entre la sorcière, ses défenses derrière elle, et son ex devant la horde, la tour au centre ; `AspectRatioFitter` en *Envelope Parent* : il remplit l'écran quel que soit le format), titre `Sprites/Menu_Title` (« Skibidi Tower ») en haut, colonne de boutons sur un panneau papier à gauche, panneau des paramètres caché.
- **`MainMenu`** (`Scripts/UI`), sur le Canvas : « Nouvelle partie » charge *Game Scene* (`GameTest_Tristan`) : la scène est rechargée de zéro, donc la partie repart à la manche 1. « Paramètres » cache les boutons et ouvre `SettingsMenu`. « Quitter » ferme le jeu (`Application.Quit`), ou arrête le mode Play dans l'éditeur. Le premier bouton est sélectionné pour la manette.
- **`SettingsMenu`** (`Scripts/UI`), prefab `Prefabs/UI/SettingsMenu`, utilisé par le menu principal et le menu pause. Fond sombre plein écran, fenêtre papier, quatre onglets (boutons *Tab Buttons* et pages *Pages*, même ordre), bouton « Retour » (event `Closed`). Chaque changement est appliqué et enregistré tout de suite.
  - **Graphismes** : résolution (résolutions de l'écran, sans doublon), plein écran, qualité (niveaux de Project Settings > Quality), synchro verticale. La résolution et le plein écran n'ont pas d'effet dans l'éditeur : à tester dans un build.
  - **Commandes** : une ligne `RebindRow` par action (déplacement haut, bas, gauche, droite ; attaquer ; interagir ; arme précédente, suivante ; armes 1 à 4 ; pause ; poser, annuler la pose), colonne clavier / souris et colonne manette. Clic sur une touche : « ... », puis la touche suivante devient la nouvelle (Échap annule). La ligne trouve la touche à changer par son chemin (`<Keyboard>`, `<Mouse>` ou `<Gamepad>`), car les groupes du fichier d'actions ne sont pas tous remplis ; pour le déplacement, c'est la touche de la partie du composite (`up`…), la première (ZQSD, pas les flèches). Sans touche pour un appareil (armes 1 à 4 à la manette, stick du déplacement), le bouton affiche « — » et reste grisé. « Réinitialiser » remet toutes les touches d'origine.
  - **Langue** : liste des langues de la table (nom dans la langue elle-même : « Français », « English »).
  - **Son** : Volume général, Musique, Effets (0 à 1), via l'`AudioManager` de la scène s'il y en a un (`SetVolume`), sinon seulement enregistrés (`AudioManager.SaveVolume`, section 10).
- **`GameSettings`** (`Scripts/Core/Settings`, classe statique) : enregistre graphismes et touches dans les PlayerPrefs (`Settings.*`) et les réapplique au lancement, avant le chargement de la première scène (`RuntimeInitializeOnLoadMethod`). Les touches sont des *binding overrides* de `InputSystem.actions` (`SaveBindingOverridesAsJson`), le fichier d'actions n'est pas modifié. La langue est enregistrée par le package Localization (*PlayerPref Locale Selector*, clé `selected-locale`) ; sans langue enregistrée, le jeu démarre en français. Les volumes sont gardés par l'`AudioManager`.
- **Traduction** : package Unity Localization, langues `fr` et `en`, table `UI` (Conventions, section 13). *Initialize Synchronously* est coché : les textes sont dans la bonne langue dès la première image.
- **Build** : le package range les tables dans les Addressables. Avant un build, Window > Asset Management > Addressables > Groups > Build > New Build > Default Build Script (sinon les textes restent ceux de l'aperçu).
- **Graphismes de l'interface** : `UI_PausePanel` (papier), `UI_Button` (bois), `UI_Field` (fond des listes et des cases), `UI_Check` (coche), `UI_Knob` (poignée), `UI_SliderFill` (remplissage violet), même style crayonné, en mode *Sliced* pour ceux qui s'étirent.
- **Test** : ouvrir `MainMenu`, mode Play : Paramètres (changer chaque réglage, la langue change tous les textes), Retour, Nouvelle partie, Échap, Paramètres depuis la pause, Retour au menu, Quitter. Relancer le mode Play : les réglages sont gardés.

---

## 21. Score et meilleurs scores (SCRUM-135, SCRUM-136)

Code dans `Scripts/Core/Score`. Décision d'équipe (14/12) : le score se gagne **à chaque vague gagnée**, pour que deux joueurs arrivés à la même manche soient départagés par leur rapidité.

- **Formule d'une vague gagnée** : `100 × numéro de la manche` (score fixe du niveau) + **bonus de rapidité**, de 100 points (vague finie instantanément) à 0 (vague de 60 s ou plus), jamais négatif. Exemple : manche 3 finie en 15 s = 300 + 75 = 375. Les trois nombres sont réglables sur le `ScoreManager` (Points Per Round, Max Time Bonus, Reference Wave Duration), à équilibrer (SCRUM-80).
- **Temps mesuré** : seulement la phase de vague (`WaveDefense`), du clic sur « Lancer la vague » à la fin de la vague. Le temps de pose ne compte pas. Le chronomètre additionne `Time.deltaTime` : il s'arrête pendant la pause et le choix des cartes.
- **Défaite** : la vague en cours ne rapporte rien ; le total des vagues gagnées est gardé. **Partie abandonnée** (retour au menu) : rien n'est enregistré.
- **`ScoreManager`** : objet unique de la scène de jeu (à ajouter dans chaque scène qui joue une partie, comme le `GameManager`), singleton `ScoreManager.Instance`. `[DefaultExecutionOrder(-90)]` : passe juste après le `GameManager` (-100) et avant les autres scripts. Écoute `PhaseChanged` : en entrant en vague, note la manche et remet le chrono à 0 (la manche est notée au départ car `EndWave` l'augmente avant de changer de phase) ; en sortant d'une vague autrement que par une défaite, ajoute les points ; en victoire ou défaite, enregistre le total une seule fois (un score de 0 n'est pas enregistré).
  - Lecture : `Score` (partie en cours), `Highscore` (le plus grand entre le record enregistré et le score en cours).
  - Event global `ScoreChanged` (le nouveau score, `int`) : HUD (SCRUM-144), écran de fin.
  - Menus de test (clic droit sur le composant) : « Test : afficher les meilleurs scores », « Test : effacer les meilleurs scores ».
- **`ScoreSave`** (classe statique, utilisable sans partie en cours, par exemple depuis l'écran titre, SCRUM-147) : les 5 meilleurs scores (`MaxEntries`), dans les PlayerPrefs `Score.Best0` (le record) à `Score.Best4`.
  - `Highscore` : le meilleur score (0 s'il n'y en a pas).
  - `GetBestScores()` : la liste, du meilleur au moins bon (seulement les cases remplies).
  - `Submit(score)` : range le score à sa place et renvoie son rang (0 = nouveau record), ou -1 s'il n'entre pas dans les 5.
  - `Clear()` : efface le tableau (tests).
- **Test** : dans `Test_Jonah` (objet `ScoreManager`, HUD), « Test : effacer les meilleurs scores », puis en mode Play avec le `GameManager` (clic droit ou F11) : « Tirages terminés », « Lancer la vague », attendre, « Vague terminée » ; le score monte de 100 × manche + bonus. « Tour détruite » enregistre le total ; relancer le mode Play : le record est gardé.