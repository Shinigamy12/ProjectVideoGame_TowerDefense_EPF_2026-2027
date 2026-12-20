# Ennemis

Le code est dans `Scripts/Enemies`, les prefabs dans `Prefabs/Enemies`, les données dans `ScriptableObjects/Enemies`. La partie dure **20 manches** (une vague par manche). Deux **gros mobs** (vagues 5 et 15) et deux **boss** (vagues 10 et 20). Tous les ennemis marchent au sol : pas d'ennemi volant. La composition des 20 vagues est dans [Vagues](Waves.md#progression-des-20-manches).

Stats de chaque type (vitesse, PV, délai entre 2 attaques, dégâts, particularité) : voir [Équilibrage](../Equilibrage.md#ennemis). Les valeurs sont des valeurs de départ, réglées dans les données des ennemis et équilibrées plus tard.

## Comportements particuliers

- **Murs** : par défaut, aucun ennemi n'attaque les murs, ils les contournent. Si aucun chemin ne mène à la tour centrale, tous les ennemis attaquent le mur le plus proche (voir [« Chemin bloqué »](#chemin-bloqué--attaque-du-mur-le-plus-proche)).
- **Sapeur** : se dirige vers le mur le plus proche (vers la tour centrale s'il n'y a aucun mur). Au contact, il explose : le mur et les murs des **8 cases voisines** sont détruits instantanément, et le sapeur meurt. Sans mur, il explose sur la tour (50 dégâts) et meurt (voir [« Sapeur »](#sapeur)).
- **Nécromancienne** : s'arrête à environ **20 cases** de la tour centrale (à vol d'oiseau) et n'attaque pas. Toutes les 10 s dès son apparition, elle invoque **5 à 10 squelettes**, avec un court arrêt avant et après chaque invocation. Pas de plafond de squelettes par défaut (réglable). Voir [« Nécromancienne »](#nécromancienne).
- **Ex de la sorcière** : attaque la tour. Toutes les 10 s, elle invoque **3 trolls** (au plus 3 vivants à la fois). Voir [« Ex de la sorcière »](#ex-de-la-sorcière).
- **Fin d'une vague de boss** : comme pour les autres vagues, la vague se termine quand il ne reste **plus aucun ennemi**, boss et invocations compris.

## Types d'ennemis en données

**Rôle** : `EnemyData` (ScriptableObject, menu Create > Enemies > Enemy Data, code dans `Scripts/Enemies`), un asset par type dans `ScriptableObjects/Enemies`.

**Réglages** :
- Champs : nom affiché (`DisplayName`), prefab à faire apparaître (`Prefab` : `Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton` et `Enemy_Spider` pour les types ordinaires, `Enemy_Sapper` pour le sapeur, `Enemy_GiantSpider` et `Enemy_Troll` pour les gros mobs, `Enemy_Necromancer` et `Enemy_WitchEx` pour les boss), vitesse (`MoveSpeed`, en cases par seconde), rayon au sol (`Radius`, en cases : 0,455 pour les petits ennemis, 0,65 pour le blob, 0,91 pour la nécromancienne, 1,04 pour l'araignée géante, 1,3 pour le troll, 1,56 pour l'ex de la sorcière ; valeurs d'origine × 1,3 avec l'agrandissement des ennemis), PV max (`MaxHealth`), dégâts (`Damage`) et délai entre deux attaques (`Cooldown`, en secondes).
- Dégâts à 0 : l'ennemi n'attaque pas (`CanAttack` faux), c'est le cas de la nécromancienne. Pour le sapeur, `Damage` est le dégât de son explosion sur la tour.
- Assets : `Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton`, `Enemy_Spider`, `Enemy_Sapper`, `Enemy_GiantSpider`, `Enemy_Troll`, `Enemy_Necromancer`, `Enemy_WitchEx`, avec les valeurs du [tableau](../Equilibrage.md#ennemis).
- Case `IsBoss` : cochée sur `Enemy_Necromancer` et `Enemy_WitchEx` ; le gant de l'infini ne touche pas les boss.
- Le champ `Radius` doit suivre la taille du sprite ([Conventions, section 4](../Conventions.md#4-arborescence-des-dossiers)).

**API publique** :
- **Ce qui n'est pas dans les données** : les particularités (arrivée en groupe, invocations, explosion du sapeur, arrêt de la nécromancienne) viendront avec le comportement de chaque ennemi.
- **Appliquer les données** : comme `Defense` pour les bâtiments, celui qui crée l'ennemi appelle `SetMaxHealth` sur son `HealthComponent`, et `SetDamage` / `SetCooldown` sur son `AttackComponent` (voir [« Ennemi, PV et mort »](#ennemi-pv-et-mort)). La vitesse est lue par le déplacement.

**Tester** : **Exemple et test** : `EnemyDataTester` (liste des types à tester dans l'inspector). Clic droit sur le composant : « Afficher les types d'ennemis » écrit les stats dans la console ; « Appliquer le type choisi à la cible » (en mode Play) applique le type choisi au `HealthComponent` et à l'`AttackComponent` de l'ennemi de test. Un nouveau type se crée avec Create > Enemies > Enemy Data.

## Prefabs d'ennemis

**Rôle** : dans `Prefabs/Enemies`, nommés `Enemy_<Nom>` en anglais (règle de nommage : [Conventions, section 4](../Conventions.md#4-arborescence-des-dossiers)). La racine est sur le layer `Enemy`, à l'échelle 1,3 (ennemis agrandis), et porte `Enemy` (avec son `EnemyData`), `HealthComponent`, `EnemyMovement`, `AttackComponent`, `EnemyAttack` et un `TargetingComponent` réglé sur le layer `Wall` (portée 1,5) ; le sprite, tourné vers la droite, est sur l'enfant `Visual`.

- Un ennemi spécial a son propre prefab : `Enemy_Sapper` remplace `AttackComponent` et `EnemyAttack` par `SapperExplosion` ; `Enemy_Necromancer` n'a pas d'attaque et porte `EnemySummoner` ; `Enemy_WitchEx` attaque et porte aussi `EnemySummoner`.
- Un ennemi ordinaire plus grand (gros mob) a aussi son prefab, avec le sprite de l'enfant `Visual` agrandi et le Box Collider à la même taille : `Enemy_GiantSpider`, `Enemy_Troll`.
- Chaque type d'ennemi a son prefab, même ordinaire (`Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton`, `Enemy_Spider`), et son sprite dans `Sprites`, nommé comme le prefab (exemple : `Sprites/Enemy_Goblin`).
- Ses images d'animation sont à côté, avec le même nom suivi de `_Walk` (2e image de marche, même cadre que le sprite de base) et `_Dead` (image de mort), et la racine du prefab porte `EnemyAnimator`.
- **Prefab de base** : `Prefabs/Enemies/Enemy_Placeholder` (layer `Enemy`, Box Collider, `Enemy` réglé sur le gobelin, `HealthComponent`, `EnemyMovement`, `AttackComponent`, `EnemyAttack`, `TargetingComponent` sur le layer `Wall`, sprite provisoire `Sprites/Enemy_Placeholder`). Il ne sert plus qu'au prefab par défaut du testeur et de modèle : chaque type a son prefab, copie de celui-ci avec son sprite.

## Sprites des ennemis

**Rôle** : un PNG par type dans `Sprites`, nommé comme le type (`Enemy_Goblin`, `Enemy_Snake`, `Enemy_Blob`, `Enemy_Skeleton`, `Enemy_Spider`, `Enemy_Sapper`, `Enemy_GiantSpider`, `Enemy_Troll`, `Enemy_Necromancer`, `Enemy_WitchEx`), style cartoon crayonné, dessiné tourné vers la droite, ombre au sol comprise, centré sur l'ombre (pivot Bottom = point posé au sol), 64 pixels par case. Plus aucune teinte sur les Sprite Renderer (couleur blanche).

**Réglages** :
- **Agrandissement** : la racine de chaque prefab d'ennemi (sauf `Enemy_Placeholder`) est à l'échelle 1,3 ; sprite et collider grandissent ensemble, et le rayon au sol de chaque type a été multiplié par 1,3.
- Le Box Collider de chaque prefab suit le sprite **tel qu'on le voit à l'écran** : largeur = 0,8 × largeur du sprite, hauteur = hauteur du sprite (multipliées par l'agrandissement du `Visual` pour les gros mobs et les boss). En profondeur, il va de l'avant des pieds (− 0,4 × largeur) jusqu'à z = hauteur du sprite / sin 60° (1,155 × hauteur), vers l'arrière : le sprite penché vers la caméra dessine la tête au-dessus de ce point du sol, et la visée de la sorcière prend le point du sol sous la souris. Un nouvel ennemi suit la même règle.

**Pièges** : avec un collider limité aux pieds, un tir visé sur la tête passait derrière l'ennemi.

## Animations des ennemis

**Rôle** : `EnemyAnimator` (code dans `Scripts/Enemies`), sur la racine de chaque prefab d'ennemi.

**API publique** :
- Deux images de marche (*Walk Frames* : `Enemy_<Nom>` puis `Enemy_<Nom>_Walk`, même cadre, trait redessiné et petit saut, ou écrasement pour le serpent et le blob) jouées en boucle tant que `EnemyMovement.IsMoving` est vrai, toutes les *Walk Frame Duration* secondes (0,12 s pour les ennemis à 4 cases/s, 0,15 s pour le gobelin, 0,25 s pour les ennemis à 1,5 case/s, 0,3 s pour la nécromancienne) ; la première image à l'arrêt.
- Mort : `PlayDeath` affiche *Death Sprite* (`Enemy_<Nom>_Dead` : à terre, sur le dos ou en flaque pour le blob, explosion pour le sapeur), pleine la première moitié de *Death Duration* (0,7 s, 0,4 s pour le sapeur) puis en fondu, et déclenche `DeathFinished`.

**Pièges** : la mort compte en temps réel (`Time.unscaledDeltaTime`) : sinon, les corps de la fin de vague resteraient affichés pendant le tirage de cartes, qui fige le jeu. La marche, elle, suit `Time.deltaTime` comme le déplacement.

**Tester** : dans `Test_Tristan`, « Faire apparaître un ennemi de chaque type » sur `EnemySpawner` (marche), puis « Tuer les ennemis de test » (mort) ; la galerie montre la première image, immobile.

## Chemin vers la tour

**Rôle** : `EnemyPathfinder` (code dans `Scripts/Enemies`), objet unique de la scène, sans Singleton. Les ennemis qui en ont besoin reçoivent une référence de leur créateur (gestionnaire de vagues).

**API publique** :
- **Destination** : les cases qui bordent la base de la tour (franchissables, hors de la base, voisines d'une case de la base, diagonales comprises). La base est l'emprise au sol du Collider de la tour (4 × 4 cases). Les ennemis s'arrêtent ainsi au pied de la tour, répartis selon le côté d'où ils arrivent. Sans Collider, la destination est la case de la tour.
- **Carte des distances** : au lieu d'un calcul par ennemi, un seul calcul part des cases de destination et donne à chaque case de la grille sa distance à la tour (algorithme de Dijkstra, 92 × 60 cases). Tout ennemi, où qu'il soit (bordure d'apparition, squelette invoqué en pleine map), lit son chemin sans nouveau calcul.
- **Obstacles** : une case est un obstacle si `IsWalkable` est faux (zone infranchissable, ou défense dont `IsBlockingPath` est vrai : seul le mur). Canons et pièges ne bloquent pas.
- **8 directions** : diagonales autorisées (coût 1,41, contre 1 en ligne droite), mais jamais entre deux cases bloquées qui se touchent par un coin : un ennemi ne passe pas entre deux murs posés en diagonale. Plusieurs chemins peuvent avoir la même longueur ; le calcul en choisit un.
- **Recalcul** : au `Start`, puis à chaque `OccupancyChanged` de la grille (mur posé ou détruit). Après chaque calcul, l'event global `PathsUpdated` part.
- **`HasPath(position)`** : faux si aucun chemin ne mène à la tour depuis cette position. C'est le signal du [chemin bloqué](#chemin-bloqué--attaque-du-mur-le-plus-proche) (les ennemis attaquent alors le mur le plus proche).
- **`TryGetNextWaypoint(position, out waypoint)`** : centre de la case suivante vers la tour (sur une case de destination : son propre centre). À appeler à chaque étape du déplacement. Faux s'il n'y a pas de chemin.
- **`IsOnTowerGoal(position)`, `IsOnWallGoal(position)`** : vrai si la position est dans une case de destination (pied de la tour, ou case collée à un mur). **`CanStandOn(position)`** : vrai si un ennemi peut s'y tenir (case franchissable, hors de la base de la tour). Utilisés par l'écart entre les ennemis.
- **`TryGetPath(position, liste)`** : remplit la liste avec les centres des cases jusqu'à la tour, case de départ comprise (debug et tests). Liste vide et faux s'il n'y a pas de chemin.
- **Carte vers les murs** : une seconde carte des distances, calculée en même temps, a pour destination les cases franchissables collées à un mur (voisines, diagonales comprises, d'une case dont l'occupant bloque le chemin). `HasPathToWall(position)` et `TryGetNextWaypointToWall(position, out waypoint)` fonctionnent comme pour la tour : l'ennemi bloqué marche jusqu'au mur le plus proche à pied, en contournant les zones infranchissables. Réutilisable par le sapeur.

**Réglages** : la grille (`GridComponent`) et le `Transform` de la tour centrale (lisible avec `Tower`).

**Tester** : **Exemple et test** : `EnemyPathfinderTester`, sur un objet posé sur le plateau. En mode Play, clic droit « Calculer le chemin depuis ma position » écrit la longueur du chemin et le prochain point dans la console. Le chemin est dessiné dans la vue Scene (vert, ou croix rouge s'il n'y en a pas) et se met à jour à chaque `PathsUpdated` : poser des murs avec le mode construction pour le voir les contourner.

## Déplacement

**Rôle** : `EnemyMovement` (code dans `Scripts/Enemies`), sur la racine du prefab de chaque ennemi.

**API publique** :
- **Initialisation** : par `Enemy.Initialize(pathfinder)` (voir [« Ennemi, PV et mort »](#ennemi-pv-et-mort)). Le champ Pathfinder de l'inspector ne sert que pour un ennemi posé à la main dans une scène de test.
- **Déplacement** : l'ennemi vise le centre de la case suivante (`TryGetNextWaypoint`) et y va en ligne droite, à vitesse constante (`MoveSpeed`, celle de son type, en cases par seconde, avec `Time.deltaTime` : figé pendant la pause et le choix des cartes). Une fois la case atteinte (à moins de 0,05 case), il vise la suivante.
- **Chemin modifié** : à chaque `PathsUpdated` (mur posé ou détruit), il redemande sa prochaine case depuis sa position.
- **Aucun chemin vers la tour** : `IsBlocked` devient vrai et l'ennemi suit la carte vers les murs jusqu'au mur le plus proche ; collé à un mur, il s'arrête et `HasReachedWall` devient vrai (voir [« Chemin bloqué »](#chemin-bloqué--attaque-du-mur-le-plus-proche)). S'il n'y a aucun mur atteignable non plus, il reste sur place. Dès qu'un chemin vers la tour existe de nouveau (`PathsUpdated`), il le reprend.
- **Arrivée** : dès qu'il entre dans une case de destination, au pied de la tour, il s'arrête et `HasReachedTower` devient vrai (pas besoin d'en atteindre le centre : écarté par ses voisins, il ne l'atteint pas toujours). De même, il est arrivé au mur dès qu'il entre dans une case collée à un mur. Il attaque alors la tour (`EnemyAttack`, voir [« Attaque de la tour »](#attaque-de-la-tour)).
- **Déplacement imposé** : `PullTowards(point, distance max)` rapproche l'ennemi d'un point (tornade de la sorcière), sans entrer dans un obstacle (`CanStandOn`, glissement sur un axe comme pour l'écart entre les ennemis). Il remet `HasReachedTower`, `HasReachedWall` et `HasReachedStopPoint` à faux puis redemande sa prochaine case : un ennemi qui attaquait la tour ou un mur s'arrête et repart de sa nouvelle position.
- **Orientation** : l'ennemi ne tourne pas (sprite incliné vers la caméra, [Conventions, section 9](../Conventions.md#9-sprites)) : son sprite est retourné (`flipX`) selon qu'il marche vers la gauche ou vers la droite. Les sprites d'ennemis sont dessinés tournés vers la droite.
- `SetHeld(true)` immobilise l'ennemi sans changer son chemin (invocations de la nécromancienne).
- **À lire** : `IsMoving`, `MoveDirection` (dernière direction de marche), `MoveSpeed`, `IsBlocked`, `HasReachedTower`, `HasReachedWall`.

**Réglages** : la vitesse (remplacée au démarrage par celle du type, appliquée par `Enemy` avec `SetMoveSpeed`), le `Sprite Renderer` de l'enfant `Visual`, et la case « Is Sprite Facing Left » si le sprite est dessiné tourné vers la gauche. Case « Is Going To Walls First » : l'ennemi va d'abord vers le mur le plus proche, même si un chemin mène à la tour (cochée seulement sur le sapeur). « Stop Distance From Tower » : distance à la tour (à vol d'oiseau, en cases) à laquelle l'ennemi s'arrête, `HasReachedStopPoint` devient alors vrai (0 : jusqu'au pied de la tour ; 20 pour la nécromancienne).

**Tester** : **Exemple et test** : `EnemySpawnTester` (objet `EnemySpawner` de `Test_Tristan`). Chaque ennemi est créé à partir du prefab de son type (`Prefab` de l'`EnemyData`, sinon le prefab par défaut du testeur). Les ennemis apparaissent sur un de ses points d'apparition, tiré au hasard (`Spawn Points`, dessinés en magenta) : dans `Test_Tristan`, trois points dans la bordure cachée, à gauche, à droite et en haut (pas en bas, côté caméra : [Conventions, section 10](../Conventions.md#10-plateau-et-caméra)). En mode Play, clic droit : « Faire apparaître le type choisi », « Faire apparaître un ennemi de chaque type » (tous sur le même point, pour comparer les vitesses), « Faire apparaître un groupe (type choisi) » et « Faire apparaître un groupe (types au hasard) » (*Group Size* ennemis, 40 par défaut, tous sur le même point), « Tuer les ennemis de test » (ils meurent et disparaissent), « Supprimer les ennemis de test », « Galerie : aligner un ennemi de chaque type (immobiles) » (une rangée devant la tour, réglée par *Gallery Center* et *Gallery Spacing*, ennemis immobilisés avec `SetHeld` et invocations des boss coupées, pour comparer les sprites ; « Supprimer les ennemis de test » les retire). Poser des murs pendant leur marche pour les voir changer de chemin. Les points d'apparition des vagues sont dans [`Map.md` §3](../Map.md).

## Écart entre les ennemis

**Rôle** : les ennemis ne se superposent pas : deux ennemis gardent entre eux au moins la somme de leurs rayons (`Radius` de leur type, appliqué par `Enemy` avec `EnemyMovement.SetRadius`). Un gros ennemi prend donc plus de place.

**API publique** :
- **Écartement** : à chaque frame, après le déplacement de tous les ennemis (`LateUpdate`), chaque ennemi trop proche d'un autre s'en écarte de la moitié du chevauchement (l'autre fait l'autre moitié), à 8 cases/s au plus. Il le fait aussi à l'arrêt : un groupe apparu sur un même point s'étale, une file s'espace, et au pied de la tour ou contre un mur les ennemis se répartissent. Deux ennemis exactement au même endroit partent dans une direction au hasard.
- **Liste des ennemis** : `EnemyMovement` tient la liste des ennemis en jeu (ajout dans `OnEnable`, retrait dans `OnDisable`) et lit directement leurs positions, sans requête physique.
- **Grille de voisinage** : comparer chaque ennemi à tous les autres coûtait 71 ms par image à 500 ennemis (250 000 paires). À chaque image, le premier ennemi traité range tous les ennemis dans une grille (une seule lecture de `transform.position` par ennemi, cellule de 2 × le plus grand rayon) ; chaque ennemi ne se compare ensuite qu'aux ennemis des 9 cellules autour de lui, avec un test sur la distance au carré (racine carrée seulement en cas de chevauchement). Tableaux réutilisés : rien n'est alloué à chaque image. Les voisins sont lus à leur position du début de l'image ; un ennemi créé plus tard dans l'image n'est pris en compte qu'à l'image suivante.
- **Obstacles** : l'écart ne pousse jamais un ennemi dans un mur, une zone infranchissable ou la base de la tour (`EnemyPathfinder.CanStandOn(position)`). Bloqué, il glisse le long de l'obstacle sur un seul axe.
- **Foule** : les premiers arrivés entourent la tour ; les suivants attendent derrière, en poussant, jusqu'à ce qu'une place se libère.

**Pièges** : les variables statiques sont remises à zéro à chaque lancement du mode Play (le projet démarre sans recharger les scripts).

**Tester** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, « Faire apparaître un groupe (types au hasard) » : 40 ennemis apparaissent sur le même point, s'étalent et marchent vers la tour sans se superposer. *Group Size* règle le nombre (2 à 1000). Pour la performance : *Group Size* monte jusqu'à 1000 ; à 400, « Faire apparaître un groupe (types au hasard) » fait apparaître 400 ennemis sur un point d'apparition (une seule ligne de console par groupe), puis regarder `EnemyMovement.LateUpdate` dans le profiler.

## Chemin bloqué : attaque du mur le plus proche

**Rôle** : quand les murs ferment complètement l'accès à la tour, les ennemis cassent le mur le plus proche, puis reprennent le chemin.

**API publique** :
- **Détection** : `HasPath` faux depuis la position de l'ennemi : `EnemyMovement.IsBlocked` devient vrai (à chaque recalcul, `PathsUpdated`).
- **Aller au mur** : l'ennemi suit la carte vers les murs d'`EnemyPathfinder` (`TryGetNextWaypointToWall`) jusqu'à une case collée à un mur, où `HasReachedWall` devient vrai.
- **Frapper** : `EnemyAttack` demande au composant Ciblage de l'ennemi (`TargetingComponent`, layer `Wall`, portée 1,5) le mur le plus proche, puis le frappe à chaque fin de délai (`TryAttack`, `DealDamage`) jusqu'à sa destruction. Un nouveau mur est cherché si le mur visé meurt.
- **Reprendre** : à la mort du mur, la grille libère sa case et déclenche `OccupancyChanged`, le chemin est recalculé et `PathsUpdated` part : l'ennemi n'est plus bloqué et repart vers la tour. Si un autre mur bloque encore, il recommence avec le mur suivant.
- **Seulement les murs** : les ennemis n'attaquent jamais les autres défenses (le Ciblage ne cherche que le layer `Wall`). La nécromancienne (0 dégât) reste contre le mur sans frapper. Le sapeur, lui, explose au contact (voir [« Sapeur »](#sapeur)).

**Pièges** : **Prérequis** : `Building_Wall` doit avoir « Is Blocking Path » coché (sinon les murs ne bloquent pas).

**Tester** : **Exemple et test** : `WallRingTester` (objet du même nom dans `Test_Tristan` ; réglages : la grille, la tour, le prefab `Defense_Wall`, l'écart entre la base de la tour et l'anneau). En mode Play, clic droit « Encercler la tour de murs » pose un anneau complet de murs (enregistrés dans la grille comme avec le mode construction), « Retirer les murs de test » les enlève. Faire ensuite apparaître des ennemis avec `EnemySpawner` : ils vont au mur le plus proche, le cassent et passent par l'ouverture. On peut aussi poser les murs à la main avec le mode construction (`PlacerTester`).

## Sapeur

**Rôle** : prefab dédié `Prefabs/Enemies/Enemy_Sapper` : même base que `Enemy_Placeholder` (sprite `Enemy_Sapper`, gobelin avec une bombe), avec `SapperExplosion` à la place d'`AttackComponent` et `EnemyAttack`, et « Is Going To Walls First » coché sur `EnemyMovement`. Le type `Enemy_Sapper` le désigne dans son champ `Prefab`.

**API publique** :
- **Déplacement** : il va toujours vers le mur le plus proche à pied (carte vers les murs), même si un chemin mène à la tour. S'il n'y a aucun mur atteignable, il va vers la tour. Un mur posé pendant sa marche le fait changer de cible (`PathsUpdated`).
- **Explosion sur les murs** : au contact (`HasReachedWall`), le Ciblage (layer `Wall`) donne le mur visé ; tous les murs d'une zone de 3 × 3 cases centrée sur lui (le mur et ses 8 voisins, réglable : Area Size) reçoivent des dégâts égaux à leurs PV restants. Ils meurent par le circuit normal : destruction, case libérée, `OccupancyChanged`, chemin recalculé pour tous les ennemis.
- **Explosion sur la tour** : arrivé au pied de la tour (`HasReachedTower`), il inflige `Damage` de son type à la tour (50).
- **Mort** : après l'explosion, le sapeur se tue (`TakeDamage` de ses PV restants) : `Died` part et `Enemy` le détruit, comme pour une mort normale. Un sapeur tué avant d'arriver n'explose pas.
- **`Exploded`** : event d'instance émis à l'explosion, pour les sons et les effets.

**Tester** : dans `Test_Tristan`, en mode Play : « Encercler la tour de murs » sur `WallRingTester`, puis sur `EnemySpawner`, *Selected Index* à 5 (sapeur) et « Faire apparaître le type choisi » : l'explosion ouvre un trou de 3 murs dans l'anneau. Sans mur, le sapeur explose sur la tour.

## Gros mobs : araignée géante et troll

**Rôle** : gros mobs des vagues 5 (araignée géante) et 15 (troll). Ce sont des ennemis normaux : mêmes composants que `Enemy_Placeholder` (attaque de la tour, et des murs si le chemin est bloqué), avec plus de PV (voir le [tableau](../Equilibrage.md#ennemis)) et un sprite plus grand.

**API publique** :
- **Prefabs dédiés** : `Prefabs/Enemies/Enemy_GiantSpider` (sprite `Enemy_GiantSpider` × 1,6) et `Prefabs/Enemies/Enemy_Troll` (sprite `Enemy_Troll` × 2). Le Box Collider suit la taille du sprite. Les types `Enemy_GiantSpider` et `Enemy_Troll` les désignent dans leur champ `Prefab`.
- **Place au sol** : rayon de 0,8 case pour l'araignée géante, 1 case pour le troll (écart entre les ennemis).
- **Vagues** : l'araignée géante arrive à la manche 5 et le troll à la manche 15 ; ils reviennent ensuite en ennemis normaux. Le troll sera aussi invoqué par l'ex de la sorcière.

**Tester** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, *Selected Index* à 6 (araignée géante) ou 7 (troll), puis « Faire apparaître le type choisi ».

## Nécromancienne

**Rôle** : boss de la vague 10. Prefab dédié `Prefabs/Enemies/Enemy_Necromancer` : même base que `Enemy_Placeholder` (sprite `Enemy_Necromancer` × 1,6, Box Collider agrandi), sans `AttackComponent`, `EnemyAttack` ni Ciblage (elle n'attaque jamais), avec `EnemySummoner` et « Stop Distance From Tower » à 20 sur `EnemyMovement`. Le type `Enemy_Necromancer` le désigne dans son champ `Prefab`.

**API publique** :
- **Déplacement** : elle marche vers la tour à 1 case/s, moins vite que ses squelettes (1,5 case/s), et s'arrête à 20 cases d'elle, à vol d'oiseau (`HasReachedStopPoint`).
- **Invocation** (`EnemySummoner`, commun aux boss qui invoquent) : dès son apparition, toutes les 10 s (Interval), elle invoque les ennemis de ses groupes (Groups : un groupe par type, avec Type, Min Count et Max Count ; pour elle, un seul groupe de 5 à 10 `Enemy_Skeleton`), à des positions au hasard dans un rayon de 2,5 cases autour d'elle (Radius), sur des cases d'où l'on peut rejoindre la tour ou un mur. Chaque invoqué est créé comme un ennemi normal (`data.Prefab`, `SetData`, `Initialize`) et marche vers la tour.
- **Arrêt pendant l'invocation** : elle s'immobilise 0,75 s avant et 0,75 s après chaque invocation (Pause Before, Pause After, via `SetHeld`). Le délai suivant repart après l'arrêt.
- **Plafond** : Max Alive limite le nombre d'invoqués vivants en même temps, tous groupes confondus (les premiers groupes de la liste passent en priorité) ; 0 (par défaut) = pas de plafond. `AliveCount` donne le nombre d'invoqués vivants.
- **Jeu figé** : le délai suit `Time.deltaTime`, il est figé pendant la pause et le choix des cartes.
- **Fin de vague** : `Summoned` (event d'instance, l'ennemi invoqué) permet au gestionnaire de vagues (`WaveManager`) de compter les squelettes et d'écouter leur `Died` : la vague se termine quand il ne reste plus personne, boss et invocations compris.

**Tester** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, *Selected Index* à 8 et « Faire apparaître le type choisi ». Elle apparaît dans la bordure, marche jusqu'à 20 cases de la tour et invoque des squelettes toutes les 10 s.

## Ex de la sorcière

**Rôle** : boss de la vague 20. Prefab dédié `Prefabs/Enemies/Enemy_WitchEx` : même base que `Enemy_Placeholder` (sprite `Enemy_WitchEx` × 2,4, Box Collider à la même taille), donc elle marche jusqu'au pied de la tour et l'attaque (150 dégâts toutes les 4 s), ou attaque les murs si le chemin est bloqué. Elle porte en plus un `EnemySummoner`. Le type `Enemy_WitchEx` le désigne dans son champ `Prefab` ; son rayon au sol est de 1,2 case.

**API publique** :
- **Invocation** (`EnemySummoner`, comme la nécromancienne) : toutes les 10 s dès son apparition, un groupe de **3 `Enemy_Troll`** (Min Count = Max Count : nombre fixe), dans un rayon de 4 cases autour d'elle (plus grand que pour la nécromancienne, pour faire de la place aux trolls). Plafond (Max Alive) de 3 : tant que ses 3 trolls sont vivants, elle n'en invoque pas d'autres.
- **Arrêt pendant l'invocation** : 0,75 s avant et 0,75 s après chaque invocation, comme la nécromancienne.
- **Fin de vague et de partie** : ses invocations passent par `Summoned`, que le gestionnaire de vagues écoute : la vague 20 se termine quand il ne reste plus personne, elle et toutes ses invocations.
- **Déplacement** : 1 case/s, moins vite que ses trolls (1,5 case/s), qui partent donc devant elle. Arrivée après ses propres invocations, elle peut attendre derrière la foule au pied de la tour avant d'y trouver une place (écart entre les ennemis).

**Tester** : dans `Test_Tristan`, en mode Play, sur `EnemySpawner`, *Selected Index* à 9 et « Faire apparaître le type choisi ». Elle invoque 3 trolls toutes les 10 s (pas plus de 3 vivants) en marchant vers la tour.

## Ennemi, PV et mort

**Rôle** : `Enemy` (code dans `Scripts/Enemies`), sur la racine du prefab de chaque ennemi, comme `Defense` pour les bâtiments.

**API publique** :
- **Application des données** : au démarrage (`Awake`), et à chaque `SetData(type)`, il applique le type aux composants de l'objet : PV max au `HealthComponent` (`SetMaxHealth`), vitesse à `EnemyMovement` (`SetMoveSpeed`), dégâts et délai entre deux attaques à l'`AttackComponent` (`SetDamage`, `SetCooldown`). Sans données, il écrit une erreur.
- **Création d'un ennemi** : celui qui le crée (gestionnaire de vagues) fait l'`Instantiate` du prefab du type (`data.Prefab`), appelle `SetData(type)` (le prefab ordinaire sert à plusieurs types), puis `Initialize(pathfinder)`. `Initialize` donne le calcul du chemin à `EnemyMovement` et la tour (son `IDamageable`, lu sur `pathfinder.Tower`) à `EnemyAttack` ou à `SapperExplosion` (`SetTower`), et le calcul du chemin à `EnemySummoner` (pour les ennemis qu'un boss invoque).
- **Mort** : les défenses et la sorcière lui infligent des dégâts par son `HealthComponent`. À 0 PV, `Died` part et `Enemy` détruit l'ennemi. Le gestionnaire de vagues, abonné au même `Died`, pourra relayer `EnemyKilled` (score) et compter les ennemis restants : la destruction n'a lieu qu'en fin de frame. Avec un `EnemyAnimator`, `Enemy` coupe `EnemyMovement`, lance `PlayDeath` et ne détruit l'ennemi qu'à `DeathFinished` : le corps reste affiché le temps de l'animation, mais il est déjà compté comme mort, et l'attaque, les invocations, le ciblage et les projectiles l'ignorent (`IsAlive` faux).
- **À lire** : `Data`, `Health`, `Movement`.

**Réglages** : le type d'ennemi (`Data`, un `EnemyData`).

## Attaque de la tour

**Rôle** : `EnemyAttack` (code dans `Scripts/Enemies`), sur la racine du prefab, avec un `AttackComponent` et `EnemyMovement` (ajoutés automatiquement, `RequireComponent`).

**API publique** :
- **Règle** : un ennemi arrivé au pied de la tour (`HasReachedTower`) l'attaque à chaque fin de délai, tant qu'il est en vie. Il ne disparaît pas après avoir frappé : il ne disparaît que s'il est tué.
- **Enchaînement** : à chaque frame, si la cible est vivante, si l'ennemi est vivant et si `IsReady` est vrai, `TryAttack()` puis `DealDamage(tour)` (voir [Attaque](Combat.md#attaque)). Dégâts et délai sont ceux de son type, appliqués par `Enemy`.
- **N'attaquent pas** : les ennemis à 0 dégât (nécromancienne). Le sapeur n'a pas d'`EnemyAttack` : il explose (voir [« Sapeur »](#sapeur)). Le jeu figé (pause, choix des cartes) bloque aussi les attaques (`IsReady`).
- **Cible** : la tour quand `HasReachedTower` est vrai (donnée par `Enemy.Initialize`), le mur le plus proche quand `HasReachedWall` est vrai (voir [« Chemin bloqué »](#chemin-bloqué--attaque-du-mur-le-plus-proche)). À lire : `CurrentTarget`.

**Tester** : dans `Test_Tristan`, faire apparaître des ennemis avec `EnemySpawner` et regarder les PV de la tour (`HealthComponent` de `Tower`) baisser. « Tuer les ennemis de test » arrête leurs attaques. Dans `Test_Tristan`, la tour a 5 000 PV pour laisser le temps de tester (le prefab `Tower` a 1 000 PV). À la mort de la tour, le GameManager passe en défaite et fige le jeu (`Time.timeScale` à 0) : sans écran de défaite, tout s'arrête.
