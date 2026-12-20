# Défenses

Tours, mur et pièges posés sur la grille. Le code est dans `Scripts/Grid`, les prefabs dans `Prefabs/Defenses`, les données dans `ScriptableObjects/Buildings`. La pose est décrite dans [Grille](Grid.md#mode-construction). Valeurs chiffrées : voir [Équilibrage](../Equilibrage.md#bâtiments).

## Liste des défenses

**Rôle** : trois familles, chacune avec sa taille et le nombre de bâtiments donnés par une carte :

| Famille | Empreinte | Bâtiments par carte |
|---|---|---|
| Tours | 3 × 3 | 1 |
| Pièges | 2 × 2 (pics : 3 × 3) | 2 |
| Mur | 1 × 1 | 10 |

**Ciblage des tours** : toutes les tours tirent sur l'ennemi **le plus proche de la tour centrale** parmi ceux qui sont dans leur portée (et non sur l'ennemi le plus proche de la défense).

| Défense | Famille | Tir | Dégâts | Cadence | Portée |
|---|---|---|---|---|---|
| Canon magique | Tour | Projectile, une seule cible | Forts | Moyenne | Moyenne |
| Tour d'archer magique | Tour | Projectile, une seule cible | Faibles | Rapide | Grande |
| Tour de sorcier | Tour | Projectile guidé, dégâts de zone à l'impact | Moyens | Moyenne | Moyenne |
| Tour laser (légendaire, une seule par partie) | Tour | Toutes les 6 s, salve de 10 lasers : un laser par ennemi, sur les 10 plus proches de la tour centrale (moins s'il y a moins d'ennemis) | Forts | 6 s | Illimitée |
| Mur | Mur | Ne tire pas | — | — | — |
| Lanceur de bombe magique | Piège | Fait apparaître une bombe sur sa zone. Un ennemi qui passe dessus la fait exploser (dégâts de zone), puis une nouvelle bombe réapparaît au bout de 5 s | Forts, en zone | 1 bombe / 5 s | Sa zone |
| Piège à pics | Piège | Dégâts réguliers à tous les ennemis qui se trouvent dessus | Faibles | Rapide | Sa zone |

- **Mur** : bloque les ennemis au sol (`IsBlockingPath` vrai). Les ennemis le contournent. S'il n'existe aucun chemin vers la tour centrale, ils cassent le mur le plus proche d'eux.
- **Tours et pièges** : ne bloquent pas le passage (`IsBlockingPath` faux). Les ennemis marchent sur les pièges.
  Les valeurs chiffrées (PV, dégâts, cadence, portée) sont dans les données des bâtiments, `ScriptableObjects/Buildings`, et seront équilibrées plus tard.

**Fait** : toutes les défenses de la liste existent (prefab, données et carte), le ciblage « le plus proche de la tour centrale » et « les N plus proches » (tour laser), le nombre de bâtiments par carte ([Cartes](Cards.md#données-dune-carte)).

## Defense

**Rôle** : composant `Defense` (`Scripts/Grid`), sur la racine de chaque prefab de défense. Il implémente `IGridOccupant` et lit tout dans son champ `Data`, un `BuildingData`. Il ne se pose pas tout seul : c'est le mode construction qui appelle `TryOccupy`.

**API publique** :
- Au démarrage (`Awake`), il applique ses données aux composants présents sur le même objet : PV max au `HealthComponent` (si le bâtiment a des PV), dégâts et cadence à l'`AttackComponent`, portée au `TargetingComponent`.
- Si la défense a un `HealthComponent`, elle se détruit à sa mort ; la grille, abonnée au même `Died`, libère alors ses cases et déclenche `OccupancyChanged`. Seuls les murs ont des PV.
- **Tour centrale transmise à la pose** : une défense est créée pendant la partie, son prefab ne peut donc pas référencer la tour. `BuildingPlacer` a un champ `Central Tower` (la tour de la scène) et appelle `Defense.SetCentralTower` juste après avoir créé la défense. La défense la rend disponible avec `CentralTower`.

**Pièges** : sans données, il écrit une erreur et se comporte comme une défense de 1 × 1 qui ne bloque pas.

**Tester** : gizmo : contour de l'empreinte quand l'objet est sélectionné (rouge s'il bloque, vert sinon).

## Types de bâtiments en données

**Rôle** : `BuildingData` (ScriptableObject, menu Create > Buildings > Building Data), un asset par type dans `ScriptableObjects/Buildings`.

**Réglages** : grille : empreinte (au moins 1 × 1), bloque le chemin. Combat : PV max (0 = pas de PV, ne peut pas être attaqué), dégâts (0 = ne tire pas), cadence (délai entre deux tirs, en secondes), portée (en cases). Valeurs des assets actuels : voir [Équilibrage](../Equilibrage.md#bâtiments).

## Prefabs

**Rôle** :
- **Prefabs provisoires** (`Prefabs/Defenses`) : `Defense_Cannon` (3 × 3, ne bloque pas) et `Defense_Wall` (1 × 1, bloque ; layer `Wall` et Box Collider sur la racine pour être ciblé par les ennemis). Sprites définitifs : voir « Sprites des défenses » plus bas. `Defense_Wall` a un `HealthComponent` (PV lus dans `Building_Wall`). `Defense_Cannon` tire avec `DefenseShooter` : Target Layers = `Enemy`, un enfant `FirePoint` en (0, 1,5, 0) et le projectile `Projectile_Cannon` (`HomingProjectile`, vitesse 15, durée de vie 3 s).
- **Autres défenses** :
  - `Defense_Archer` : même assemblage que le canon, sans fût orientable (`DefenseAim`) ; projectile `Projectile_Archer` (vitesse 25).
  - `Defense_Wizard` : même assemblage ; projectile `Projectile_Wizard` (vitesse 12, explosion de 2 cases, visuel `Explosion_Wizard`).
  - `Defense_Laser` : `LaserShooter` à la place de `DefenseShooter`, rayon `Laser_Beam`.
  - `Defense_Spikes` et `Defense_Bomb` : pièges posés à plat (enfant visuel en rotation X 90°), sans collider (ni ciblés, ni bloquants) ; `SpikeTrap` ou `BombTrap` (visuel `Explosion_Bomb`, enfant `Bomb` pour la bombe).

## Sprites des défenses

**Rôle** : un PNG par défense dans `Sprites`, nommé comme le prefab, même style crayonné que les ennemis, 64 pixels par case, plus aucune teinte sur les Sprite Renderer (couleur blanche).
- Tours (enfant `Visual` penché vers la caméra, pivot Bottom au bord avant de l'empreinte) : `Defense_Cannon` (affût et roues, 3 cases de large) avec le fût à part `Defense_Cannon_Barrel` orienté vers la cible par `DefenseAim` ; `Defense_Archer` (tour de guet en bois, toit de chaume), `Defense_Wizard` (tour de pierre, toit violet, orbe à la fenêtre) et `Defense_Laser` (obélisque, cristal cyan flottant), 3 cases de large et 4,5 de haut : le haut dépasse sur les cases de derrière, comme la tour centrale. Le `FirePoint` est placé sur le dessin : plateforme de l'archer (0 ; 1,4 ; 0,9), orbe du sorcier (0 ; 1,1 ; 0,4), cristal du laser (0 ; 1,8 ; 1,6), départ du rayon laser compris.
- Pièges, vus de dessus (enfant visuel à plat, 2 × 2 cases ; les pics agrandis à 3 × 3) : `Defense_Spikes` (cadre de planches, 16 pics) et `Defense_Bomb` (socle de pierre, plaque de pression rayée) ; la bombe posée dessus, `Defense_Bomb_Bomb` (enfant `Bomb`, penché vers la caméra, 48 pixels par unité). La racine des deux pièges est revenue à l'échelle 1 (elle était à 2 × 1 × 2, ce qui déformait la bombe penchée) : la taille vient du sprite.
- Projectiles : `Projectile_Cannon` (boulet), `Projectile_Archer` (flèche, dessinée pointée vers la droite, orientée dans le sens de son vol par `ProjectileFacing`) et `Projectile_Wizard` (orbe violet). Le mur garde `Defense_Wall`. Les explosions (`Explosion_Bomb`, `Explosion_Wizard`) restent provisoires.

## ProjectileFacing

**Rôle** : `Scripts/Grid`, sur la racine d'un projectile, réglage *Visual* (l'enfant penché vers la caméra). Dans `LateUpdate`, après le déplacement, il ramène le déplacement au sol de l'image dans le plan du visuel et le tourne autour de son axe, comme le fût de `DefenseAim`. Immobile, il garde sa direction.

## Tir des défenses

**Rôle** : `DefenseShooter` (`Scripts/Grid`), sur la racine de la défense, à côté de `Defense`. Il exige `Defense`, `TargetingComponent` et `AttackComponent` (`RequireComponent` : Unity les ajoute tout seul).

**API publique** : dans `Update`, il suit l'enchaînement de l'[Attaque](Combat.md#attaque) : `IsReady`, cible, `TryAttack()`, puis `Instantiate` du projectile et `Launch`. La cible est la plus proche de la tour centrale (`FindTargetClosestTo`) ; si la défense ne connaît pas la tour, la plus proche de la défense. Pendant la pause ou un tirage, `IsReady` est faux : les tours ne tirent pas. Les dégâts, la cadence et la portée viennent du `BuildingData`, appliqués par `Defense`.

**Réglages** : le prefab du projectile (champ typé `HomingProjectile`) et le point de tir (`Fire Point`, vide = centre de la défense).

## HomingProjectile, projectile guidé

**Rôle** : sous-classe guidée de [`Projectile`](Combat.md#projectile), dans `Scripts/Grid`, utilisée par les défenses.

**API publique** : lancement : `Launch(AttackComponent, IDamageable)`. Suit la cible à chaque frame ; l'impact est détecté par distance (Hit Distance, 0,3 par défaut), sans collider. Si la cible meurt ou est détruite en vol, le projectile va jusqu'à sa dernière position connue puis appelle `Despawn`, sans dégâts.

**Réglages** : Explosion Radius > 0 (tour de sorcier) : arrivé à la dernière position connue de la cible, le tir explose et inflige ses dégâts à tous les ennemis du cercle (`AreaDamage.DealInRadius`, layers Explosion Layers), même si la cible est morte en vol ; visuel facultatif (Explosion Effect, d'une case de diamètre, agrandi au diamètre de l'explosion, affiché Explosion Effect Duration secondes). Mêmes réglages que l'explosion de `StraightProjectile`. À 0 (canon, archer), rien ne change.

**Pièges** : il vise la position de la cible, c'est-à-dire sa racine, donc ses pieds : un point de visée sur les ennemis est à discuter si le rendu gêne.

## Tour laser

**Rôle** : `LaserShooter`, `Scripts/Grid`, sur la racine, à la place de `DefenseShooter` ; exige `Defense`, `TargetingComponent` et `AttackComponent`.

**API publique** : à chaque coup de sa cadence, cherche jusqu'à Max Targets (10) ennemis les plus proches de la tour centrale (`FindTargetsClosestTo` ; sans tour connue, les plus proches de la défense), fait un seul `TryAttack` pour la salve, puis `DealDamage` sur chaque cible : dégâts immédiats, pas de projectile. Sans cible, la cadence n'est pas consommée.

**Réglages** : visuel : un `Line Renderer` (prefab Beam Prefab, `Laser_Beam`) du point de tir jusqu'à la cible, Target Height (0,5) au-dessus de ses pieds, affiché Beam Duration (0,15 s). Une seule tour laser par partie : sa carte, `Card_Building_Laser`, a un Max Owned de 1 ; une fois obtenue, elle ne sort plus du tirage ([Cartes, « Tirage »](Cards.md#tirage)).

## Pièges

**Rôle** : zone = empreinte : les pièges blessent ce qui est sur leurs cases. La zone est une boîte de la taille de l'empreinte (lue dans `Defense.Footprint`), du sol jusqu'à Zone Height (2), centrée sur la racine (posée au centre de l'empreinte par `BuildingPlacer`), sur les layers Target Layers (`Enemy`). Seules les cibles vivantes comptent.

- **Piège à pics, `SpikeTrap`** : `Scripts/Grid`, exige `Defense` et `AttackComponent`. À chaque coup de sa cadence, `DealDamage` sur chaque ennemi de la zone (une fois chacun, même avec plusieurs colliders). Sans ennemi dans la zone, la cadence n'est pas consommée : le premier qui arrive est blessé tout de suite.
- **Lanceur de bombe, `BombTrap`** : `Scripts/Grid`, exige `Defense` et `AttackComponent`. La bombe (enfant Bomb Visual, affiché seulement quand elle est prête) s'arme dès que `IsReady` est vrai. Armée, elle explose quand un ennemi vivant entre dans la zone et que `TryAttack` réussit : dégâts à tous les ennemis à moins de Explosion Radius (2 cases) du centre du piège (`AreaDamage.DealInRadius`), visuel facultatif (Explosion Effect), puis elle disparaît. La cadence de l'Attaque est le délai de réapparition. Pendant la pause, elle reste affichée mais n'explose pas et ne revient pas.

## Lien avec les armes

`HomingProjectile` et `BombTrap` utilisent `AreaDamage` ([Armes](Weapons.md#dégâts-de-zone)), rangé dans `Scripts/Weapons`. La grille dépend donc des armes pour ce fichier ; sa place serait dans `Core/Combat` maintenant qu'il est commun (à décider avec Valentine).

## Tester les défenses

Dans `Test_Jonah`, mettre le prefab dans un champ de `BuildingPlacerTester`, poser la défense, puis déplacer les `TestEnemy` (prefab de `Scenes/Tests`) pendant le jeu et suivre `_currentHealth` (inspector en mode Debug).
