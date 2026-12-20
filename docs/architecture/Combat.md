# Combat : points de vie, ciblage, attaque, projectile

Composants communs à la tour, aux défenses, aux ennemis et aux armes. Le code est dans `Scripts/Core/Health` (points de vie) et `Scripts/Core/Combat` (ciblage, attaque, projectile).

## Points de vie

**Rôle** : la tour, les ennemis et les murs utilisent tous le même composant.

**API publique** :
- **`IDamageable`** : interface de toute cible attaquable, avec `transform` (sa position), `IsAlive` (la cible est vivante) et `TakeDamage(float damage)`. Les attaquants (composant Attaque, projectiles, ciblage) ne connaissent que cette interface.
- **`HealthComponent`** : implémente `IDamageable`. Les PV max sont réglés dans l'inspector (minimum 1). `TakeDamage` ignore les dégâts nuls ou négatifs et les cibles déjà mortes, et les PV ne descendent pas sous 0.
- **`SetMaxHealth(float)`** : remplace les PV max et remet les PV au maximum. Appelé par celui qui crée l'objet, par exemple le gestionnaire de vagues avec les données de l'ennemi. À n'appeler que sur un objet neuf : sur une cible morte, il la ramène à la vie.
- **Events** : `DamageTaken` (dégâts reçus, PV restants) à chaque coup, puis `Died` (le `HealthComponent`) quand les PV atteignent 0. Voir le [tableau des events](Core.md#liste-des-events).
- **PV et dégâts en `float`** : pas d'arrondi des dégâts. À l'affichage, arrondir les PV au supérieur (`Mathf.CeilToInt`) : une cible à 0,3 PV est vivante et doit afficher 1.
- **Armure** : prévue plus tard, dans `TakeDamage`, avec un minimum de 1 dégât.

**Réglages** : **Invincible (test)** : case *Is Invincible* dans l'inspector (lisible avec `IsInvincible`). Cochée, `TakeDamage` ignore tous les coups : pas de `DamageTaken`, pas de `Died`. Sert à garder la tour en vie pour regarder une vague entière ; se coche et se décoche en mode Play. Vaut pour tout `HealthComponent` (un mur invincible résiste aussi au sapeur).

**Pièges** : ne jamais laisser *Is Invincible* cochée sur un prefab.

**Tester** : **Exemple et test** : `HealthTester` (clic droit sur le composant dans l'inspector pendant le jeu).

## Ciblage

**Rôle** : le composant `TargetingComponent` trouve la cible attaquable la plus proche. Il sert aux défenses, aux ennemis qui attaquent les murs, au kamikaze et au verrouillage de la sorcière.

**API publique** :
- **SetRange(float)** : remplace la portée. Une valeur inférieure à 0,1 est ignorée. Utilisé par les défenses pour appliquer leurs données.
- **`FindClosestTarget()`** : renvoie l'`IDamageable` vivant le plus proche dans la portée, ou `null` s'il n'y en a aucun. La recherche utilise `Physics.OverlapSphere` : chaque cible a besoin d'un collider sur le bon layer. L'`IDamageable` est cherché sur l'objet du collider, puis sur ses parents.
- **`FindTargetClosestTo(Vector3 point)`** : même recherche dans la portée du composant, mais renvoie la cible la plus proche **du point donné**. Les tours l'appellent avec la position de la tour centrale. `FindClosestTarget()` l'appelle avec la position du composant : la recherche n'est écrite qu'une fois.
- **`FindTargetsClosestTo(Vector3 point, int maxCount, List<IDamageable> results)`** : même recherche, mais remplit `results` avec jusqu'à `maxCount` cibles, triées de la plus proche à la plus éloignée du point (distance au sol). La liste est vidée au début : l'appelant la crée une fois et la réutilise. Une cible qui a plusieurs colliders n'apparaît qu'une fois. Utilisée par la tour laser.
- **Distance mesurée au sol** : la hauteur est ignorée pour choisir la cible la plus proche. La détection, elle, reste une sphère.
- **Recherche à la demande** : le composant ne garde pas de cible et ne cherche jamais tout seul. C'est l'appelant qui décide quand relancer la recherche, par exemple le script d'une défense quand sa cible meurt ou sort de portée. La référence renvoyée suit l'objet : relire `target.transform.position` donne sa position à jour.

**Réglages** : Target Layers (layers des cibles recherchées, voir la [section Layers des Conventions](../Conventions.md#8-layers)) et Target Range (portée). Les autres scripts lisent la portée avec `TargetRange`.

**Tester** :
- **Gizmo** : cercle de la portée dessiné au sol dans la vue Scene quand l'objet est sélectionné (éditeur seulement, exclu du build).
- **Exemple et test** : `TargetingTester` (clic droit sur le composant dans l'inspector). À lancer en mode Play : en mode édition, les PV ne sont pas encore remplis et toutes les cibles passent pour mortes.

## Attaque

**Rôle** : le composant `AttackComponent` gère ce qui est commun à toutes les attaques : les dégâts et la cadence. Il ne choisit pas ses cibles : c'est son utilisateur (défense, arme, ennemi) qui les trouve et les lui passe.

**API publique** :
- **`IsReady`** : le délai est écoulé et le jeu n'est pas figé. Pendant la pause, un tirage ou la fin de partie (`Time.timeScale` à 0), aucune attaque ne part, même une attaque déjà prête.
- **`TryAttack()`** : ne regarde que le délai. S'il est écoulé, relance le délai, émet `Attacked` et renvoie `true` ; sinon, renvoie `false`.
- **`DealDamage(IDamageable)`** : inflige les dégâts du composant à une cible. Une cible nulle ou morte est ignorée.
- **`CooldownRemaining`** : secondes avant la prochaine attaque possible, 0 si elle est prête. Lu par la barre d'armes ([UI](UI.md#hud)).
- **`Attacked`** : event d'instance sans paramètre, émis à chaque attaque, pour les sons et les effets.
- **`SetDamage(float)`** : remplace les dégâts, par exemple après une amélioration d'arme. Les bonus s'additionnent sur les dégâts de base (10 de base et deux bonus de 10 % donnent 12, pas 12,1), donc l'appelant garde la base. Où la garder reste à décider avec Valentine.
- **SetCooldown(float)** : remplace le délai entre deux attaques. Une valeur inférieure à 0,05 est ignorée. Utilisé par les défenses pour appliquer leurs données.
- **Enchaînement** : vérifier `IsReady`, trouver la ou les cibles, puis appeler `TryAttack()` et, s'il réussit, `DealDamage()` sur chaque cible. La cible se cherche avant `TryAttack` : sans cible, le délai n'est pas consommé et `Attacked` ne part pas. Exception : les armes de la sorcière frappent même dans le vide, dès que le joueur attaque (tir ou coup de zone sans ennemi), et consomment leur cooldown.
- **Exemples d'assemblage** : un canon associe l'Attaque et le Ciblage, et attaque tout seul dans l'`Update` de son script. Une épée associe l'Attaque et une détection de zone dans le script de l'arme, déclenchée par l'action `Attack`. Un ennemi contre un mur associe l'Attaque et un Ciblage réglé sur le layer Wall.

**Réglages** : Damage (dégâts infligés à chaque cible touchée) et Cooldown (délai entre deux attaques, en secondes).

**Tester** : **Exemple et test** : `AttackTester` (clic droit sur le composant, ou case « Attaque automatique » pour simuler un canon). À lancer en mode Play.

## Projectile

**Rôle** : `Projectile` est une classe abstraite qui gère ce qui est commun à tous les projectiles : la vitesse, la durée de vie et les dégâts à l'impact. Le déplacement et la détection de l'impact dépendent du type de tir : ils sont écrits dans une sous-classe, par ceux qui en ont besoin (défenses à distance, armes à distance).

**API publique** :
- **Durée de vie** : sécurité commune. Le projectile disparaît au bout de Max Life Time, même s'il n'a rien touché. Pour un tir en ligne droite, elle sert aussi de portée max. Le décompte suit `Time.deltaTime` : la pause le fige.
- **`Initialize(AttackComponent)`** : retient l'attaque du tireur et remet la durée de vie au maximum. Appelée par la méthode de lancement de chaque sous-classe. Sans elle, le projectile disparaît dès sa première frame.
- **`Move()`** : méthode abstraite, appelée à chaque frame par l'`Update` de la base. Chaque sous-classe y écrit son déplacement et sa détection de l'impact. Les sous-classes ne déclarent pas d'`Update` : celui de la base ne serait plus appelé.
- **`HitTarget(IDamageable)`** : inflige les dégâts avec le `DealDamage` de l'attaque du tireur, puis fait disparaître le projectile. Les dégâts sont lus à l'impact. Si l'attaque n'existe plus, le projectile disparaît sans infliger de dégâts.
- **`Attack`** (protégée) : l'attaque du tireur, pour une sous-classe qui inflige ses dégâts autrement (explosion de `HomingProjectile`). Une sous-classe ne redéclare pas son propre `_attack` : Unity signale deux champs du même nom.
- **`Despawn()`** : seul endroit où un projectile disparaît (`Destroy` aujourd'hui, réutilisation des projectiles possible plus tard). Une sous-classe l'appelle pour disparaître sans dégâts : cible morte en vol, obstacle touché.
- **Côté tireur** : un objet enfant vide au bout du canon ou de l'arme (`_firePoint`) et un champ prefab typé avec la sous-classe. Enchaînement : trouver la cible, `TryAttack()`, `Instantiate` du projectile au `_firePoint`, puis sa méthode de lancement. Le tireur n'appelle pas `DealDamage` : c'est le projectile qui le fait à l'impact.
- **Sous-classes** : guidée, `HomingProjectile`, utilisée par les défenses (voir [Défenses](Defenses.md#homingprojectile-projectile-guidé)) ; en ligne droite, `StraightProjectile`, utilisée par les armes de la sorcière (voir [Armes](Weapons.md#straightprojectile-tir-en-ligne-droite)).
- **Ce qui n'est pas un projectile** : un laser (dégâts immédiats, visuel étiré entre la tour et la cible) et une zone (dégâts à tout ce qui est dedans) n'utilisent pas `Projectile`. Ils ont leur propre composant, qui réutilise l'Attaque : `LaserShooter`, `SpikeTrap` et `BombTrap` (voir [Défenses](Defenses.md)).

**Réglages** : Speed (vitesse, en unités par seconde) et Max Life Time (durée de vie, en secondes). Ils apparaissent dans l'inspector de chaque sous-classe. Les sous-classes lisent la vitesse avec `Speed`.

**Pièges** : `Destroy` n'est pas immédiat. Dans `Move`, faire `return` juste après `HitTarget` ou `Despawn`, sinon le projectile peut toucher deux fois.

**Tester** : **Exemple et test** : `ProjectileTester`, sous-classe guidée vers une cible réglée dans l'inspector, lancée au `Start` (clic droit « Tuer la cible » pour tester la cible morte en vol). À lancer en mode Play.
