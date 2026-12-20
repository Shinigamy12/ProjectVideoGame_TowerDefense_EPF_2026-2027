# Armes de la sorcière

Le code est dans `Scripts/Weapons`. La sorcière a 4 emplacements d'arme : le 1 est réservé à la baguette (arme de départ, toujours possédée), les 2 à 4 aux armes annexes obtenues par cartes. Une arme obtenue n'est jamais retirée ni remplacée. Chaque arme a son propre cooldown, qui continue de se recharger quand elle n'est pas active : le joueur alterne pour maximiser les dégâts.

Une sous-classe de `Weapon` par arme, avec son prefab (`Prefabs/Weapons/Weapon_<Nom>`, [Conventions, section 4](../Conventions.md#4-arborescence-des-dossiers)).

## Weapon

**Rôle** : classe abstraite, base de toutes les armes. Racine d'un prefab, avec un `AttackComponent` (dégâts et cooldown de l'arme, voir [Attaque](Combat.md#attaque)).

**API publique** :
- À lire : `Type`, `IsReady`, `Cooldown` (cooldown actuel, bonus compris) et `CooldownRemaining` (secondes avant d'être prête).
- **`TryUse(Vector3 aimPoint)`** : méthode abstraite, écrite par chaque arme. Utilise l'arme vers un point du sol (Y = 0) ; renvoie false si elle n'a pas servi (cooldown…). Enchaînement habituel : `Attack.TryAttack()`, puis projectile ([Projectile](Combat.md#projectile)) ou zone de dégâts.
- **`Aim(Vector3 aimPoint)`** : méthode virtuelle, vide par défaut, appelée à chaque image tant que l'attaque est maintenue, même pendant le cooldown. Sert aux visuels qui suivent la souris en continu (rayon de la baguette de lumière).
- **`ApplyUpgrade(stat, amount)`** : additionne le bonus à ceux de la même stat (0,1 = +10 %, 1 pour le nombre de projectiles), puis appelle `ApplyStat`. La base gère `Damage` (dégâts de base × (1 + bonus)) et `AttackSpeed` (cooldown de base ÷ (1 + bonus)). `SetBaseMultipliers(dégâts, cooldown)` (protégée) multiplie les dégâts et le cooldown de base ; les bonus s'appliquent par-dessus. Les autres stats : surcharger `ApplyStat`, ou lire `GetBonus(stat)` au moment du tir.

**Réglages** : `Type` (`WeaponType`).

## WeaponInventory

**Rôle** : sur la sorcière, objet unique, implémente `IWeaponInventory` (voir [Cartes](Cards.md#passage-à-linventaire-darmes-final)). Crée la baguette dans son `Awake`. `AddWeapon` crée l'arme sur le premier emplacement annexe libre.

**API publique** :
- À lire : `ActiveSlot`, `ActiveWeapon`, `GetWeapon(slot)`, `WandVariation`.
- **`SelectSlot(slot)`** : change l'arme active (emplacement 0 à 3). Ignoré si l'emplacement est vide. **`SelectNeighbour(direction)`** : arme suivante (1) ou précédente (−1), en bouclant et en sautant les emplacements vides.
- Events globaux `WeaponAdded` et `ActiveWeaponChanged` (voir le [tableau des events](Core.md#liste-des-events)).

**Réglages** : la liste des prefabs d'arme (un par `WeaponType`, la baguette comprise) et l'objet parent des armes créées.

**Tester** : clic droit sur `WeaponInventory` : « Test : ajouter une arme annexe au hasard », « Test : ajouter l'arme choisie » (champ Test Weapon Type), « Test : améliorer l'arme active », « Test : améliorer la stat choisie de l'arme active » (champ Test Stat : +50 %, ou +1 projectile), « Test : appliquer la variation choisie » (champ Test Variation, ignore le choix définitif : on peut passer d'une variation à l'autre), « Test : arme suivante », « Test : afficher l'inventaire ».

## WeaponController

**Rôle** : sur la sorcière, lit les contrôles.

**API publique** :
- Touches 1 à 4 (actions `Weapon1` à `Weapon4`) et molette (actions `Previous` / `Next`) pour choisir l'arme, ignorées quand le jeu est figé.
- Tir continu : tant que `Attack` est maintenue, l'arme active reçoit `Aim` à chaque image et `TryUse` dès qu'elle est prête, vers la souris (action `Point`, intersection avec le plan Y = 0).
- Pas de tir au-dessus d'un élément d'interface cliquable et actif (bouton, carte, entrée de l'inventaire des défenses : ce qui réagit au clic), ni pendant une pose (`IBuildingPlacer.IsBuilding`) : après la pose, il faut relâcher le clic avant de tirer.

**Réglages** : l'inventaire, la caméra, le `BuildingPlacer` (facultatif) et les actions.

**Pièges** : le test est fait par `InteractiveUi.IsPointerOver(position à l'écran)` (`Scripts/Core/Input`), partagé avec la pose des défenses ([Grid, Mode construction](Grid.md#mode-construction)). Un élément du HUD bloque le clic seulement s'il réagit au clic (composant `IPointerClickHandler` ou `IPointerDownHandler`, comme un `Button`) et qu'il est actif. Un `Selectable` non interactif (la barre de vie, un `Slider` sans *Interactable*) laisse passer le tir, comme les textes et les images. Seul l'élément du dessus compte : c'est lui qui recevrait le clic. Contrairement à `IsPointerOverGameObject`, le test lance un rayon neuf : il est juste aussi dans un callback de l'Input System.

## Tester les armes

- **Exemple et test** : `WeaponTester`, arme factice qui écrit chaque tir dans la console. Un prefab par type à tester (composants `WeaponTester` et `AttackComponent`), rangé dans `Scenes/Tests` (`WeaponTest_MagicWand`, `WeaponTest_DesertEagle`) et glissé dans la liste de l'inventaire. En mode Play : clic gauche pour tirer, 1 à 4 ou molette pour changer d'arme. Menus de test de `WeaponInventory` : voir plus haut.
- **Test d'une arme réelle** : glisser son prefab `Weapon_<Nom>` dans la liste de `WeaponInventory` à la place du `WeaponTest_<Nom>`, poser des `TestEnemy` (`Scenes/Tests`, 100 PV) sur le plateau, puis tirer dessus en mode Play et regarder leurs PV baisser dans l'inspector (`HealthComponent`).

## StraightProjectile, tir en ligne droite

**Rôle** : sous-classe en ligne droite de [`Projectile`](Combat.md#projectile), dans `Scripts/Weapons`, utilisée par les armes de la sorcière.

**API publique** : lancement : `Launch(AttackComponent, direction, multiplicateur de vitesse)`. `StraightProjectile.LaunchSpread(prefab, origine, attaque, direction, nombre, angle, tourné vers la direction, multiplicateurs)` lance plusieurs tirs en éventail centré sur la direction, avec l'angle donné entre deux tirs voisins (un seul tir : droit vers la souris) ; c'est par lui que tirent la baguette, ses variations foudre et eau, le Desert Eagle et la boule de feu, qui ont chacun leur Spread Angle. Direction fixe, à plat (la hauteur ne change pas). L'impact est cherché par un `SphereCast` entre la position de l'image précédente et la nouvelle, sur les layers réglés dans Target Layers (`Enemy`) : un tir rapide ne traverse pas une cible entre deux images. Sans rien toucher, il disparaît au bout de Max Life Time, qui sert de portée.

**Réglages** :
- Hit Radius, 0,3 par défaut.
- Max Hits : nombre de cibles touchées avant de disparaître (1 = s'arrête au premier ennemi ; plus = le tir traverse, chaque cible n'est touchée qu'une fois).
- Explosion Radius > 0 : au premier ennemi touché, le tir explose et inflige ses dégâts à tous les ennemis du cercle (rayon × (1 + bonus `ExplosionRadius`), passé à `Launch`), puis disparaît ; visuel facultatif (Explosion Effect, sprite d'une case de diamètre agrandi au diamètre de l'explosion, affiché Explosion Effect Duration secondes). Sans impact, pas d'explosion.

## Dégâts de zone

**Rôle** : `AreaDamage`, classe statique de `Scripts/Weapons`, pour les armes à effet de zone. Utilisé aussi par les défenses : explosion de la tour de sorcier et du lanceur de bombe ([Défenses](Defenses.md)).

**API publique** : `DealInRadius(attaque, centre, rayon, layers)` inflige les dégâts de l'attaque à chaque cible vivante du cercle (distance mesurée au sol, jusqu'au bord du collider ; une cible n'est touchée qu'une fois) et renvoie leur nombre. `FindTargetsInRadius` remplit une liste sans infliger de dégâts, pour les zones qui filtrent ensuite (cône). Ne consomme pas le cooldown : l'arme a déjà fait son `TryAttack`.

## Baguette magique

**Rôle** : `MagicWand`, arme de départ. À chaque `TryUse`, un tir `StraightProjectile` part vers la souris depuis le point de tir (`Fire Point`, vide = position de l'arme) et s'arrête au premier ennemi touché. Après le choix d'une variation, c'est le mode de la variation qui tire (voir ci-dessous).

**Réglages** : le prefab du tir et le point de tir ; dégâts (15) et cadence (0,4 s) dans son `AttackComponent`. Stats améliorables : dégâts, cadence (base `Weapon`), nombre de tirs (`ProjectileCount` : +1 tir par amélioration, en éventail centré sur la souris, Spread Angle degrés entre deux tirs voisins, 10 par défaut ; `Weapon.ProjectileCount` donne le total) et vitesse du tir (`ProjectileSpeed`, lue à chaque tir : vitesse du prefab × (1 + bonus)). Prefabs : `Weapon_MagicWand` et son tir `Projectile_MagicWand`.

**Pièges** : souris juste sous la sorcière : pas de tir, le cooldown n'est pas consommé.

## Variations de la baguette

**Rôle** : choisies une fois, après 5 améliorations de la baguette (tirage spécial, voir [Cartes](Cards.md#variations-de-la-baguette)). La baguette ne change pas d'objet : elle garde son `AttackComponent`, donc son cooldown et les bonus déjà obtenus, et seule sa façon de tirer change.

**API publique** : chaque variation est un composant `WandVariationMode` sur la racine de `Weapon_MagicWand`, avec sa case Variation, un multiplicateur des dégâts et un du cooldown de base (`SetBaseMultipliers`). `MagicWand.SetVariation`, appelée par `WeaponInventory.SetWandVariation`, active le mode de la variation (`None` : tir de base) ; `MagicWand.Variation` la donne.

**Réglages** : valeurs de départ, à équilibrer :
- **Foudre** (`WandProjectileMode`) : dégâts × 0,5, cooldown × 0,25 (7,5 dégâts toutes les 0,1 s). Éclair `Projectile_WandLightning` (vitesse 25, s'arrête au premier ennemi).
- **Lumière** (`WandBeamMode`) : dégâts × 0,3, cooldown × 0,25. Rayon continu de Length (10) cases × (1 + bonus `ProjectileSpeed` : la vitesse du tir allonge le rayon) sur Width (0,4) case vers la souris, tant que l'attaque est maintenue : le visuel (`Effect_WandLight`, carré couché à plat étiré comme celui du bâton) suit la souris à chaque image (`Aim`), et à chaque fin de cooldown tous les ennemis traversés sont touchés (`Physics.OverlapBox`). Le visuel est créé une fois puis déplacé ; il se cache 0,1 s (temps réel) après le dernier `Aim` : attaque relâchée, autre arme, pause.
- **Ombre** (`WandZoneMode`) : cooldown × 4. Envoie depuis la sorcière, vers la souris, une zone `Effect_WandShadow` (composant `BlackHole`, comme le livre, avec une vitesse : `BlackHole.SetVelocity`) de Radius (2 cases), qui avance comme un projectile à Speed (5) cases/s × (1 + bonus `ProjectileSpeed`), traverse les ennemis, reste Duration (2,5) s et blesse tous les ennemis du cercle toutes les Tick Interval (0,25) s. Portée : vitesse × durée (12,5 cases).
- **Eau** (`WandProjectileMode`) : dégâts × 1,5, cooldown × 2,5. Vague `Projectile_WandWater`, large (Hit Radius 1,2, visuel élargi en conséquence), plus lente (vitesse 9) et qui traverse les ennemis (Max Hits 99, chacun touché une fois). Case Is Flat On Ground cochée : le tir part au ras du sol et sa racine est tournée vers la direction du tir ; son `Visual` est couché à plat (rotation X 90, Y = 0,3) et le sprite est dessiné pointé vers le haut de l'image. L'éclair, lui, reste debout avec `ProjectileFacing`.
- Les modes de tir gardent le bonus de vitesse du tir (`ProjectileSpeed`) ; pour la lumière, il allonge le rayon. Toutes les variations gardent aussi le nombre de tirs (`ProjectileCount`), en éventail centré sur la souris (Spread Angle de chaque mode, 10° par défaut, réglé sur `WandVariationMode` ; `SpreadDirection` donne la direction de chaque tir) : plusieurs éclairs ou vagues, plusieurs zones d'ombre, et pour la lumière plusieurs rayons (un visuel par rayon ; chaque rayon touche ses ennemis, donc un ennemi traversé par deux rayons, près de la sorcière, est touché deux fois). Sprites provisoires : `WandLightning_Placeholder`, `WandWave_Placeholder`, `WandShadow_Placeholder`, `WandLightBeam_Placeholder`.

**Pièges** : vague d'eau : debout et orientée par `ProjectileFacing`, la vague passait en partie sous le sol selon la direction (d'où Is Flat On Ground).

**Tester** : dans `Test_Valentine`, en mode Play, champ Test Variation de `WeaponInventory` puis clic droit « Test : appliquer la variation choisie », et tirer sur des ennemis. Par le vrai tirage : Upgrades Needed à 1 sur `WandVariationDraw`, puis F9 jusqu'à une amélioration de la baguette.

## Desert Eagle

**Rôle** : `DesertEagle`. Balle `StraightProjectile` vers la souris (vitesse 40), qui **traverse** les ennemis (Max Hits du prefab de tir : 5, chaque ennemi n'est touché qu'une fois). Portée : Max Life Time de 3 s à vitesse 40, soit 120 cases. Gros dégâts, cadence lente.

**Réglages** : stats améliorables : dégâts, cadence, vitesse du tir et nombre de balles (`ProjectileCount` : +1 balle par amélioration ; les balles partent en éventail centré sur la souris, Spread Angle degrés entre deux balles voisines, 10 par défaut). Prefabs : `Weapon_DesertEagle` et `Projectile_DesertEagle`.

## Boule de feu

**Rôle** : `Fireball`. Tir `StraightProjectile` vers la souris qui explose au premier ennemi touché (Explosion Radius du prefab : 2 cases) et touche tous les ennemis de la zone. Sans impact, il file au loin et disparaît. Dégâts et cadence moyens.

**Réglages** : stats améliorables : dégâts, cadence, rayon d'explosion (`ExplosionRadius`), nombre de boules (`ProjectileCount` : +1 boule par amélioration, en éventail, Spread Angle de 15° par défaut) et vitesse du tir. Prefabs : `Weapon_Fireball`, `Projectile_Fireball` et le visuel `Explosion_Fireball`.

## Hache de glace

**Rôle** : `IceAxe`. Chaque coup inflige ses dégâts à tous les ennemis d'un cercle centré sur la sorcière (Radius, 3,5 cases), sans viser avec la souris. Le coup part même sans ennemi dans le cercle et consomme le cooldown. Gros dégâts (30), cadence lente (1,5 s).

**Réglages** : stats améliorables : dégâts, cadence et portée (`Range` : rayon × (1 + bonus)). Visuel facultatif (Hit Effect, disque d'une case de diamètre agrandi au diamètre de la zone). Prefabs : `Weapon_IceAxe` et le visuel `Effect_IceAxe`.

**Tester** : gizmo : cercle de la zone quand l'arme est sélectionnée.

## Masse électrique

**Rôle** : `ElectricMace`. Coup lourd sur une zone ronde à côté de la sorcière, du côté de la souris : cercle de Radius (2,2 cases) centré à Reach (2 cases) de la sorcière. Le coup part même sans ennemi dans la zone et consomme le cooldown. Gros dégâts, cooldown de 1,8 s.

**Réglages** : stats améliorables : dégâts, cadence et rayon (`ExplosionRadius` : rayon × (1 + bonus)). Visuel facultatif (Hit Effect, comme la hache). Prefabs : `Weapon_ElectricMace` et le visuel `Effect_ElectricMace`.

**Pièges** : souris juste sous la sorcière : le dernier côté visé est gardé.

**Tester** : gizmo : cercle de la zone quand l'arme est sélectionnée.

## Épée magique

**Rôle** : `MagicSword`. Coup en cône devant la sorcière, tourné vers la souris (Angle : 120°, Range : 2,5 cases). Touche tous les ennemis du cône (recherche avec `AreaDamage.FindTargetsInRadius`, puis filtre sur l'angle mesuré jusqu'au centre de l'ennemi ; un ennemi à moins de 0,5 case est toujours touché). Le coup part même sans ennemi. Dégâts moyens à forts, cooldown moyen.

**Réglages** : stats améliorables : dégâts, cadence et portée (`Range` : longueur × (1 + bonus)). Visuel facultatif (Hit Effect, sprite `SwordSlash_Placeholder` : cône de 120° pointé vers le haut de l'image, pivot au centre, tourné vers la souris et agrandi à la longueur du cône). Prefabs : `Weapon_MagicSword` et le visuel `Effect_MagicSword`.

**Pièges** : souris juste sous la sorcière : le dernier côté visé est gardé.

**Tester** : gizmo : contour du cône.

## Bâton magique

**Rôle** : `MagicStaff`. Gros rayon large et instantané, de la sorcière vers la souris (Length : 120 cases, il traverse toute la map d'où que parte la sorcière ; Width : 6 cases ; dégâts 120, cooldown 8 s). Ce n'est pas un projectile : tous les ennemis dont le collider touche le rectangle du rayon (`Physics.OverlapBox`) sont touchés en une fois. Le coup part même sans ennemi. Dégâts forts, long cooldown.

**Réglages** : stats améliorables : dégâts, cadence et largeur (`Width` : largeur × (1 + bonus) ; le rayon traverse déjà la map, la longueur ne s'améliore pas). Visuel facultatif (Beam Effect, carré d'une case couché à plat, étiré à la taille du rayon et tourné vers la souris, affiché Beam Effect Duration secondes, réglé sur la durée de son son ; `SpriteFadeOut` sur la racine de l'effet l'efface en fondu sur ses Fade Duration dernières secondes ; son enfant `Visual` est à Y = 0,3 : plus bas, le sol recouvre la bande par endroits, en rayures). Prefabs : `Weapon_MagicStaff` et le visuel `Effect_MagicStaff` (sprite `Beam_Placeholder`).

**Pièges** : souris juste sous la sorcière : le dernier côté visé est gardé. Les dégâts sont faits une seule fois, au tir : la durée d'affichage du rayon est purement visuelle.

**Tester** : gizmo : rectangle du rayon.

## SpriteFadeOut

**Rôle** : composant à poser sur la racine d'un visuel temporaire. Il efface en fondu tous ses `SpriteRenderer` (enfants compris) sur la fin de sa durée de vie, en partant de leur transparence d'origine.

**API publique** : `Begin(float lifetime)`, à appeler par celui qui crée le visuel, avec la même durée que son `Destroy`. Sans appel, le visuel ne change pas. Le fondu suit `Time.time` : il est figé pendant la pause, comme le `Destroy`.

**Réglages** : Fade Duration (0,6 s ; raccourci si la durée de vie est plus courte).

**À relier dans Unity** : sur `Effect_MagicStaff` (appelé par `MagicStaff`).

## Livre magique

**Rôle** : `MagicBook`. Crée un trou noir (`BlackHole`, `Scripts/Weapons`) à la position de la souris, sans limite de distance. Le trou noir reste Duration secondes (5) et, toutes les Tick Interval secondes (0,5, première salve tout de suite), inflige les dégâts de l'Attaque du livre (20, cooldown 9 s) à tous les ennemis du cercle (`AreaDamage.DealInRadius`, Radius : 4 cases, soit 8 de diamètre). Dégâts forts au total (une salve par tick), long cooldown. Le livre peut en poser un nouveau avant la fin du précédent si son cooldown est plus court que Duration. Le temps du trou noir suit `Time.deltaTime` : la pause et le choix des cartes le figent. Le coup part même sans ennemi. Pas d'aspiration des ennemis (possible plus tard avec `EnemyMovement.PullTowards`).

**Réglages** : stats améliorables : dégâts, cadence et rayon (`ExplosionRadius` : rayon × (1 + bonus), lu à la pose). Visuel : le prefab du trou noir fait une case de diamètre et est agrandi au diamètre de la zone ; son enfant `Visual` (couché à plat, Y = 0,3) tourne sur lui-même (Spin Speed). Prefabs : `Weapon_MagicBook` et le trou noir `Effect_MagicBook` (sprite `BlackHole_Placeholder`).

**Tester** : gizmo : cercle de la zone.

## Tornade

**Rôle** : `Tornado`. Crée une zone (`TornadoZone`, `Scripts/Weapons`) à la position de la souris, qui attire vers son centre tous les ennemis de son cercle (Radius : 4,5 cases) pendant Duration secondes (2), à Pull Speed cases par seconde (8), y compris ceux qui attaquent la tour ou un mur. Aucun dégât, long cooldown. Les ennemis sont déplacés par `EnemyMovement.PullTowards` ([Ennemis](Enemies.md#déplacement)), sans jamais entrer dans un mur, une zone infranchissable ni la base de la tour, et reprennent leur chemin dès que la tornade s'arrête. Un ennemi mort (animation de mort) n'est pas déplacé. Le temps de la zone suit `Time.deltaTime` : la pause et le choix des cartes la figent. Le coup part même sans ennemi.

**Réglages** : stats améliorables : cadence et rayon (`ExplosionRadius` : rayon × (1 + bonus)) seulement (plus de dégâts ni de durée sur les cartes). `Range` (durée × (1 + bonus)) reste lu par l'arme. Visuel : le prefab de la zone fait une case de diamètre, agrandi au diamètre de la zone ; son enfant `Visual` (couché à plat, Y = 0,3) tourne sur lui-même (Spin Speed). Prefabs : `Weapon_Tornado` et la zone `Effect_Tornado` (sprite `Tornado_Placeholder`).

**Tester** : gizmo : cercle de la zone.

## Gant de l'infini

**Rôle** : `InfinityGauntlet`. Tue la moitié des ennemis en vie (Kill Fraction : 0,5, arrondi au supérieur), choisis au hasard, sauf les boss (`EnemyData.IsBoss`). Les ennemis sont cherchés dans un rayon de Search Radius (120 cases : tout le plateau) autour de la sorcière, sur le layer `Enemy`. Chaque victime reçoit des dégâts égaux à ses PV restants : `Died` part comme pour une mort normale (vague, score, animation de mort). La souris ne sert pas à viser. Le coup part même sans ennemi. Long cooldown (45 s).

**Réglages** : seule stat améliorable : la cadence. Pas de visuel pour l'instant. Prefab : `Weapon_InfinityGauntlet`.

## Graphismes des armes

Style crayonné du jeu, sans teinte sur les Sprite Renderer.

- **Dessin de l'arme** : `Sprites/Weapon_<Nom>` (256 px, 256 pixels par unité : 1 case de long), pointée vers la droite, pivot sur la poignée (0,2 ; 0,5). Rangé dans le champ *Icon* de `Weapon` (à lire : `Weapon.Icon`) : la sorcière le tient en main et la barre d'armes l'affiche. Une nouvelle arme = son dessin dans *Icon*, sinon la sorcière a les mains vides.
- **Tirs** (`Sprites/` du même nom que le prefab) : `Projectile_MagicWand` (étincelle violette), `Projectile_DesertEagle` (balle), `Projectile_Fireball` (boule de feu), dessinés pointés vers la droite et tournés dans le sens du vol par `ProjectileFacing` (ajouté sur ces trois prefabs) ; `Projectile_WandLightning` (éclair) ; `Projectile_WandWater` (vague, à plat, pointée vers le haut de l'image). Visuels des tirs agrandis de 30 % et Hit Radius augmenté de 0,2 case (0,5 ; 1,2 pour la vague d'eau, élargie ensuite) pour toucher plus facilement.
- **Effets à plat** (1 case de diamètre, agrandis par le script) : `Explosion_Fireball`, `Effect_IceAxe` (givre), `Effect_ElectricMace` (éclairs), `Effect_MagicBook` (trou noir), `Effect_WandShadow` (nuage d'ombre), `Effect_Tornado` (spirale de vent), `Effect_MagicSword` (arc de coupe de 120° pointé vers le haut de l'image, centre au milieu). Rayons étirés `Effect_MagicStaff` et `Effect_WandLight` : bande verticale (la longueur du rayon suit l'axe vertical de l'image), qui s'étire sans se déformer. Les zones sont un peu transparentes (alpha 0,85 à 0,95) pour garder les ennemis visibles.
- **Cartes** : champ *Icon* rempli sur les cartes d'arme (`Weapon_<Nom>`) et de variation (`Icon_Variation_Lightning`, `_Light`, `_Shadow`, `_Water`). Les cartes d'amélioration n'ont pas d'icône.
- Les sprites provisoires partagés (`Projectile_Placeholder`, `Explosion_Placeholder`, `Beam_Placeholder`) restent dans le projet : d'autres prefabs s'en servent encore.
