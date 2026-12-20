# Sorcière

Prefab `Witch` (déplacement : `PlayerMovement`). Code dans `Scripts/Player`. Ses armes sont décrites dans [Armes](Weapons.md).

## Visuel

**Rôle** : sprite sur l'enfant `Visual` : `Sprites/Witch` (chapeau pointu, robe violette, bas rayés, mains libres : les armes s'affichent à part ; tournée vers la droite ; 66 × 134 px à 64 px par case, pivot en bas).

**Réglages** :
- **Taille** : le `Visual` de la sorcière est à l'échelle 1,3 (l'arme en main, son enfant, grandit avec), et l'enfant `Weapon` est en plus à l'échelle 1,25. Marges d'écran de `PlayerMovement` ajustées : côtés 0,8, haut 2,9.
- **Toujours visible** : le Sprite Renderer du `Visual` de la sorcière a un *Order in Layer* de 10 (les autres sprites du jeu sont à 0, le fût du canon à 1). Unity dessine les sprites par *Order in Layer* avant de regarder leur distance à la caméra : la sorcière est donc dessinée par-dessus la tour, les défenses et les ennemis, même quand elle passe derrière. L'arme en main suit (`WitchWeaponHolder` lui donne l'ordre du corps + 1, elle reste devant la sorcière).

## Animation

**Rôle** : **`WitchAnimator`** (code dans `Scripts/Player`), sur la racine à côté de `PlayerMovement`.

**API publique** :
- Marche : deux images (*Walk Frames* : `Witch` puis `Witch_Walk`, même cadre, trait redessiné et petit saut) jouées en boucle tant que `PlayerMovement.IsMoving` est vrai, toutes les *Walk Frame Duration* secondes (0,15 s) ; la première image à l'arrêt.
- Orientation : le sprite est retourné (`flipX`) quand la sorcière va vers la gauche (`MoveDirection.x`), et garde son côté à l'arrêt ou en déplacement purement vertical.

**Réglages** : case *Is Sprite Facing Left* si un futur sprite est dessiné tourné vers la gauche.

**Tester** : dans `Test_Valentine`, en mode Play, déplacer la sorcière (action `Move`) : elle marche et se tourne vers la gauche ou la droite.

## Arme en main

**Rôle** : `WitchWeaponHolder` (`Scripts/Player`), sur la racine du prefab, avec l'enfant `Weapon` de `Visual` (SpriteRenderer, dessiné juste devant la sorcière).

**API publique** : affiche `Icon` de l'arme active (`ActiveWeaponChanged`) dans la main (*Hand Position* : (0,18 ; 0,85) dans le plan du sprite, de l'autre côté quand le sprite est retourné) et la tourne vers la souris dans le plan de l'image, retournée quand elle vise à gauche (comme le fût du canon). Le point visé vient de `WeaponController.TryGetAimPoint` (rendue publique).

**À relier dans Unity** : l'inventaire et le contrôleur sont ajoutés dans les scènes, pas dans le prefab : vides, ils sont cherchés sur la sorcière puis dans la scène ; sans armes dans la scène, la sorcière a les mains vides.

## Traverse les obstacles

**Rôle** : la sorcière n'est bloquée ni par les ennemis, ni par les défenses, ni par la tour centrale.

**Réglages** : `PlayerMovement` a un champ *Pass Through Layers* (par défaut `Enemy`, `Wall` et `Tower`), copié dans le *Exclude Layers* de son `CharacterController` au démarrage (et à chaque changement dans l'inspector en mode Play).

**Pièges** :
- Les colliders des ennemis, des murs et de la tour ne changent pas : ils servent toujours au ciblage (`Physics.OverlapSphere`). Les tours de défense et les pièges n'ont pas de collider : ils ne bloquaient déjà pas.
- Seules les limites de `PlayerMovement` arrêtent la sorcière ; les zones infranchissables de la grille (rivière) ne sont pas des colliders et ne l'arrêtent pas, ni avant ni après.

**Tester** : dans `Test_Valentine`, poser des murs et des défenses, faire apparaître des ennemis, puis marcher à travers ; clic droit sur `PlayerMovement` > « Test : afficher les layers traversés » écrit les layers ignorés dans la console.

## Limites de déplacement

**Rôle** : la sorcière va partout sur la carte visible. `PlayerMovement` la garde sur le plateau de la grille (`GridComponent`, `Width` × `Height`, bordure cachée comprise, moins *Board Edge Margin* : 0,5 case), recoupé avec la partie du sol vue par la caméra. Le plateau entier, et non la seule zone constructible : quand la caméra voit une partie de la bordure, la sorcière peut y aller.

**API publique** : le sol visible est recalculé à chaque image en projetant sur le plan Y = 0 le milieu des bords de l'écran : il suit la taille de la caméra, son angle et le format de l'écran. Les anciennes bornes fixes (20 × 12 cases au centre) sont supprimées.

**Réglages** : marges réglables, en cases à l'écran : côtés (0,8, demi-largeur du sprite), bas (0,2) et haut (2,9, hauteur du sprite agrandi, pour que la tête reste à l'écran).

**À relier dans Unity** : dans chaque scène (objets de la scène, que le prefab `Witch` ne peut pas garder) : *Grid* (l'objet `Grid`) et *Camera* (`Main Camera`). Un champ vide est signalé dans la console au lancement ; la sorcière n'est alors limitée que par l'autre. Sans aucun des deux, elle n'est pas limitée.

**Tester** : sorcière sélectionnée, gizmos dans la vue Scene : cyan (plateau, marge comprise), blanc (sol visible, marges comprises), jaune (zone autorisée). En mode Play, clic droit sur `PlayerMovement` > « Test : afficher les limites » (les trois zones dans la console) et « Test : aller au coin suivant » (place la sorcière à un coin de la zone autorisée, puis au suivant : elle doit rester entièrement à l'écran).
