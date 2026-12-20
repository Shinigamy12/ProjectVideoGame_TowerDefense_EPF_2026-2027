# Cartes

Le code est dans `Scripts/Cards`, rangé par thème : la base commune à la racine, puis `Draw` (tirage), `Choice` (écran de choix, affichage d'une carte), `Weapons` (cartes d'arme et d'amélioration) et `Defenses` (cartes de bâtiment, inventaire des défenses). Les cartes dans `ScriptableObjects/Cards` et le prefab dans `Prefabs/Cards`. Une carte existe sous deux formes : ses données (un asset) et son affichage (un prefab d'UI).

## Données d'une carte

**Rôle** : **`CardData`** : classe abstraite (`ScriptableObject`) commune à toutes les cartes : nom affiché, description, icône et poids pour le tirage. Chaque carte a aussi une rareté (`Rarity`, champ de l'inspector, commune par défaut ; une amélioration la tire au hasard) et un type (`Type` : `Weapon`, `Upgrade`, `Building` ou `Variation`, donné par sa classe).

**API publique** :
- **Quatre types de cartes** : `WeaponCardData` (une arme), `WeaponUpgradeCardData` (carte modèle d'amélioration, voir « Cartes d'amélioration »), `WandVariationCardData` (variation de la baguette, voir [« Variations de la baguette »](#variations-de-la-baguette)) et `BuildingCardData` (prefab du bâtiment, qui doit implémenter `IGridOccupant` : vérifié dans `OnValidate` ; nombre de bâtiments donnés, Building Count, 1 par défaut : son effet appelle `DefenseInventory.Add` autant de fois ; nombre maximum de ces bâtiments obtenus dans une partie, Max Owned, 0 = pas de limite : au-delà, la carte ne sort plus du tirage, voir « Tirage »). Création : clic droit > Create > Cards.
- **Identifiant** : pas de champ id, une carte est désignée par la référence à son asset.
- **Effet** : méthode abstraite `Apply(CardContext)`. Un asset ne peut pas référencer un objet de la scène : le système de cartes construit un `CardContext` (l'`IWeaponInventory` et le `DefenseInventory`) et le passe à la carte choisie. Ajouter une cible = ajouter une propriété au contexte, sans toucher aux cartes. Effets : une carte d'arme appelle `AddWeapon`, une amélioration `UpgradeWeapon` pour chacune de ses stats, une carte de bâtiment `DefenseInventory.Add`. Si la cible manque dans le contexte, la carte écrit un avertissement.

**Réglages** :
- La rareté ne change pas les chances de tirage : c'est le poids.
- Manche minimum (`MinRound`, 1 par défaut) : la carte ne sort d'aucun tirage avant cette manche (`CardDrawer` l'écarte, comme une carte impossible) ; `Card_Building_Laser` est à 10.

**Pièges** : le champ s'appelle `DisplayName`, car `name` est déjà le nom du fichier de l'asset.

### Contenu de la première version

9 cartes d'arme, une par arme annexe (la baguette est l'arme de départ, sans carte). 1 carte modèle d'amélioration, `Card_Upgrade_Weapon`. 7 cartes de défense, une par défense, branchées sur leur prefab : `Card_Building_Cannon`, `Card_Building_Archer`, `Card_Building_Wizard`, `Card_Building_Laser` (légendaire, poids 0,2, à partir de la manche 10), `Card_Building_Spikes` et `Card_Building_Bomb` (2 pièges par carte), `Card_Building_Wall` (10 murs par carte). Pour qu'une carte sorte au tirage, l'ajouter au pool du `CardDrawer` de la scène. Pas encore d'icônes. 4 cartes de variation de la baguette, avec un nom et une description provisoires.

### Liste des armes (`WeaponType`)

`MagicWand` (baguette), `DesertEagle`, `MagicStaff`, `MagicBook`, `MagicSword`, `Tornado`, `IceAxe`, `Fireball`, `ElectricMace`, `InfinityGauntlet`.

**Pièges** : les cartes enregistrent le numéro de la valeur : une nouvelle arme s'ajoute à la fin, sans insérer ni réordonner, sinon les cartes existantes changent d'arme.

### Cartes d'amélioration

Un seul asset dans le pool, `Card_Upgrade_Weapon` (`WeaponUpgradeCardData`). C'est une carte modèle : quand elle sort d'un tirage, `CreateDrawnCard` la remplace par une `WeaponUpgradeOffer` fabriquée au hasard : une arme que le joueur possède, une rareté, puis des stats différentes de cette arme.

- Raretés (tableau « Raretés » de l'inspector) : commune 1 stat à +10 %, rare 2 stats à +15 %, épique 2 stats à +25 %, légendaire 3 stats à +50 % ; chances 45 / 32 / 20 / 3. Une arme qui a moins de stats que la rareté n'en reçoit que le nombre qu'elle a. Le nombre de projectiles gagne toujours 1.
- Les stats de chaque arme sont dans le tableau « Stats améliorables » (exemple : la Desert Eagle a les projectiles, le livre magique le rayon).
- Pas de description écrite : le nom est « Arme (rareté) » et le texte affiche une ligne par stat (« Dégâts +15 % »). L'icône est le dessin de l'arme améliorée (champ *Icon* de chaque ligne du tableau « Stats améliorables », `WeaponUpgradeOffer.Icon` ; vide : icône de la carte modèle).
- Au clic, l'offre appelle `UpgradeWeapon` pour chaque stat.
- Un même tirage peut proposer plusieurs améliorations, chacune pour une arme différente (`GetMaxCopiesPerDraw` : autant que d'armes améliorables ; `CreateDrawnCard` reçoit les cartes déjà fabriquées du tirage et écarte leurs armes).
- Ce filtre « arme possédée » remplace celui prévu à l'origine pour les cartes d'amélioration.

## Affichage d'une carte

**Rôle** : **`CardView`** : script du prefab `CardView`. Un seul prefab pour toutes les cartes : le design se modifie dans le prefab, le contenu dans les assets. Seul le fond reçoit les clics.

**API publique** :
- `Setup(CardData)` remplit le nom, la description et l'icône (cachée si la carte n'en a pas).
- `PlayPickAnimation` fait grossir la carte (carte choisie) ou disparaître (les autres).

**Réglages** :
- **Visuels** : un bandeau en haut de la carte affiche son type (« Arme », « Amélioration », « Défense », « Variation »), avec une couleur par type, et le contour du fond prend la couleur de la rareté (commune grise, rare bleue, épique violette, légendaire or). Libellés et couleurs se règlent dans l'inspector du prefab `CardView`. Cadre, illustrations et icônes sont provisoires en attendant la direction artistique. Le nom rétrécit tout seul (30 à 18 pt) pour tenir dans son cadre.
- **Animations** : la carte apparaît en grandissant, grossit au survol de la souris, et `PlayPickAnimation` la fait grossir (carte choisie) ou disparaître (les autres). Les réglages (tailles, vitesse) sont dans l'inspector du prefab.
- **Cadres** : un dessin de carte entière par rareté (`Sprites/Card_Frame_Common`, `_Rare`, `_Epic`, `_Legendary` : fond papier, bordure grise, bleue, violette ou dorée, fenêtre d'illustration pour l'icône, trait sous le nom, pierre en bas), réglé dans le champ *Frame* de chaque style de rareté de `CardView` et posé sur le fond de la carte (*Frame Image*) ; quand une rareté a un cadre, le contour coloré (`Outline`) est coupé. Le bandeau de type est un ruban (`Card_TypeRibbon`, découpé en 9, blanc teinté par la couleur du type). Nom et description en encre foncée, taille automatique (nom 18 à 28, description 13 à 20) pour ne pas déborder.
- **Icônes** : les cartes de défense prennent le sprite de leur défense (`Defense_<Nom>`, la bombe `Defense_Bomb_Bomb` pour le lanceur ; le canon `Defense_Cannon_Card`, socle et fût réunis en une image), la carte modèle d'amélioration `Icon_Upgrade` (les offres générées prennent le dessin de leur arme). La description commence sous le losange du cadre (haut à 140 px du bas de la carte). Chaque carte d'arme a sa description (effet de l'arme).

**Pièges** : seule la taille est animée, pas la position, car le Layout Group replacerait la carte.

**Tester** : **Exemple et test** : `CardViewTester` affiche les cartes de sa liste au lancement du mode Play (clic droit : « Test : réafficher les cartes », « Test : appliquer les effets »).

## Tirage

**Rôle** : `CardDrawer`, objet unique de la scène (code dans `Scripts/Cards/Draw`).

**API publique** :
- **`Draw()`** : pour chaque carte, tire d'abord son type (arme, amélioration, défense) à chances égales parmi les types qui ont encore une carte possible (1/3 chacun, 1/2 quand plus aucune arme ne peut sortir), puis une carte de ce type selon son poids. Les cartes sont toutes différentes, sauf les améliorations (voir [« Cartes d'amélioration »](#cartes-damélioration)). Le poids ne compare donc que les cartes d'un même type. Le tirage pondéré est dans `WeightedPicker`, une classe générique (tirage pondéré sans remise) réutilisable ailleurs. S'il n'y a pas assez de cartes possibles, le tirage en propose moins et affiche un avertissement.
- **Tirage limité** : `Draw<WeaponCardData>()` ne propose que des armes (tirage du début de partie), `Draw<BuildingCardData>()` que des défenses. On peut aussi passer une condition supplémentaire que les cartes doivent remplir. `Draw` renvoie des `CardData` : une carte modèle y est déjà remplacée par la carte qu'elle a fabriquée.
- **`CardsDrawn`** : event global émis à chaque tirage avec les cartes tirées, écouté par l'interface de choix. Le `CardDrawer` ne décide pas quand tirer : c'est la phase de tirage (`DrawPhase`) qui appelle `Draw`.

**Réglages** : l'inspector contient la liste des cartes qui peuvent sortir (le pool) et le nombre de cartes par tirage (3). Le menu ⋮ « Remplir avec toutes les cartes du projet » met dans le pool toutes les cartes de `Assets/_Project`, sauf les cartes de variation de la baguette, qui ne sortent que du tirage spécial.

**Tester** : **Exemple et test du tirage** : `CardDrawTester` lance un tirage avec F9 (action `DebugDraw`, temporaire en attendant la boucle de jeu) et affiche les cartes tirées. Case « Weapons Only » pour le tirage d'armes. Clic droit « Test : statistiques sur de nombreux tirages » pour vérifier les poids. À lancer en mode Play.

### Cartes impossibles

Chaque carte dit si elle peut sortir avec `CanBeDrawn(CardContext)` (vrai par défaut). Le `CardDrawer` écarte automatiquement les cartes qui renvoient faux, à chaque tirage : la boucle de jeu n'a rien à faire. Il lit l'état du jeu dans le champ Weapon Inventory de son inspector (un composant qui implémente `IWeaponInventory`). Une carte d'arme ne sort pas si le joueur a déjà l'arme (`HasWeapon`) ou s'il n'a plus d'emplacement d'arme annexe libre (`HasFreeSideSlot`, 3 emplacements, la baguette a le sien). Champ vide : aucune carte n'est écartée. Une carte d'amélioration ne sort que si le joueur possède une arme améliorable. Une carte de bâtiment limitée (Max Owned > 0, tour laser : 1) ne sort plus quand le joueur a déjà obtenu ce nombre de bâtiments, posés compris (`DefenseInventory.GetObtainedCount`) ; le `CardDrawer` lit l'inventaire dans son champ Defense Inventory (vide : pas de limite).

## Écran de choix

**Rôle** : `CardChoiceScreen`, objet unique de la scène, sur un Canvas. Il écoute `CardsDrawn`, affiche une `CardView` par carte tirée sur un fond plein écran qui bloque les clics vers le jeu, puis se ferme au clic sur une carte et émet `CardPicked`.

**API publique** :
- Le choix est obligatoire : pas de bouton pour fermer. Le jeu est figé tant que l'écran est ouvert (`SetGameplayFrozen`). On peut mettre en pause pendant un tirage : tant que le jeu est en pause, un clic sur une carte est ignoré.
- Au clic, il applique l'effet de la carte (`Apply`, avec les inventaires réglés dans son inspector), puis émet `CardPicked`. Il n'appelle pas `EndDrawing()` : c'est la boucle de jeu qui sait combien de tirages il reste.
- Les `CardView` émettent `Clicked` au clic sur leur fond.

**Réglages** : animations : les cartes apparaissent l'une après l'autre (Appear Interval). Au clic, l'animation du choix dure Pick Duration (0,35 s), puis l'écran se ferme, applique l'effet et émet `CardPicked`. Les clics sont ignorés pendant cette animation.

**Pièges** :
- Le fond (Panel) doit être un enfant de l'objet qui porte le script, sinon le cacher le désabonnerait du tirage.
- Toutes les animations comptent le temps réel (`unscaledDeltaTime`, `WaitForSecondsRealtime`), car le jeu est figé pendant le choix.

**Tester** :
- **Test de l'écran de choix** : avec `CardDrawTester` (champ Choice Screen rempli), F9 ouvre l'écran et la carte choisie est écrite dans la console.
- **Test des effets** : en attendant l'inventaire d'armes, `WeaponInventoryTester` (faux `IWeaponInventory`) se glisse dans le champ Weapon Inventory du `CardChoiceScreen` et écrit les armes obtenues et améliorées dans la console. Le champ n'accepte qu'un composant qui implémente `IWeaponInventory`. Il se glisse aussi dans le champ Weapon Inventory du `CardDrawer` : une arme obtenue ne ressort plus, et après 3 armes plus aucune carte d'arme ne sort.

## Relance

**Rôle** : un bouton « Relancer (n) » sous les cartes refait le tirage. Le joueur a un stock de relances pour toute la partie.

**API publique** :
- `CardDrawer.Reroll()` refait le dernier tirage (même type de cartes, même filtre) sans les cartes qu'il vient de proposer, sauf s'il n'y en a pas assez d'autres : il complète alors avec celles-ci. Il émet `CardsDrawn`, comme un tirage normal.
- `CanReroll` est faux après `Offer` : le bouton est caché pour le tirage des variations. Il est grisé quand le stock est vide, et ignoré pendant la pause et l'animation d'un choix.
- La carte modèle d'amélioration est exclue comme les autres : une amélioration affichée ne revient pas à la relance, sauf pour compléter.

**Réglages** : Rerolls Per Game dans l'inspector du `CardChoiceScreen`, 3 par défaut ; `RerollsLeft` pour le lire. Animation : les cartes affichées disparaissent (Reroll Duration, 0,25 s), puis les nouvelles apparaissent l'une après l'autre, comme à l'ouverture. Le bouton et les cartes ne répondent pas pendant ce temps. Habillage : même bouton bois que le reste de l'interface (`Sprites/UI_Button`, mode *Sliced*), texte en encre foncée (`#2A211E`), gras, taille automatique (16 à 28 pt) sans retour à la ligne (*Overflow* = *Ellipsis*).

**Tester** : F9 puis « Relancer ».

## Phase de tirage

**Rôle** : `DrawPhase` (`Scripts/Cards/Draw`), objet unique de la scène, sans Singleton.

**API publique** :
- **Enchaînement** : à `PhaseChanged` vers `DrawCard`, il prépare les tirages de la manche en cours (`CurrentRound` = 1 : ceux du début de partie), attend une image, puis lance chaque tirage et attend que l'écran de choix se referme avant le suivant. Après le dernier, il appelle `EndDrawing()`.
- **Variations de la baguette** : le choix d'une carte peut rouvrir aussitôt l'écran avec les variations (`WandVariationDraw`, abonné au même `CardPicked`). `DrawPhase` vérifie l'écran une image après le choix : s'il est rouvert, il attend aussi ce choix-là.
- **Tirage vide** (plus aucune carte possible, par exemple toutes les armes prises) : l'écran ne s'ouvre pas, le tirage est sauté avec un avertissement.
- **Sortie de phase** en plein enchaînement (F11, saut de manche) : les tirages restants sont abandonnés. Un saut vers la manche 1 relance les tirages du début de partie.
- **À lire** : `IsDrawing`, `PendingDrawCount`.

**Réglages** : le `CardDrawer`, le `CardChoiceScreen`, les tirages de la manche 1 (First Round Draws, dans l'ordre : Armes, Défenses, Défenses) et, pour les manches suivantes, Draws Per Round tirages (2), et Boss Round Draws (3) au début des manches de la liste Boss Rounds (10 et 20 : le tirage avant la vague de boss), de la sorte Later Rounds Kind (Tout). Sortes de tirage (`DrawKind`) : `Any` (`Draw()`), `Weapons` (`Draw<WeaponCardData>()`), `Defenses` (`Draw<BuildingCardData>()`) ; une nouvelle valeur s'ajoute à la fin.

**Tester** : clic droit sur le composant > « Test : afficher les tirages prévus ». En mode Play : au lancement, tirage d'armes, puis deux tirages de défenses, puis la pose ; « Lancer la vague », puis F11 (ou « Test : tuer les ennemis en vie » sur le `WaveManager`) : 2 tirages mélangés (3 avant une manche de boss), puis la pose de la manche suivante. Le raccourci F9 (`CardDrawTester`) reste un tirage de test en dehors de la phase.

## Variations de la baguette

**Rôle** : `WandVariationDraw`, objet unique de la scène (code dans `Scripts/Cards/Draw`). Il écoute `CardPicked` et compte les améliorations de la baguette choisies : une carte compte 1, quel que soit son nombre de stats. À la 5e (réglable : Upgrades Needed), il propose les 4 cartes de variation (`WandVariationCardData`, assets `Card_Variation_<Nom>`) avec `CardDrawer.Offer(cartes)`, qui émet `CardsDrawn` avec exactement ces cartes, sans tirage au hasard : l'écran de choix se rouvre tout de suite avec 4 cartes. Une seule fois par partie, le choix est définitif.

**API publique** : la carte choisie appelle `SetWandVariation` de l'`IWeaponInventory` (enum `WandVariation` : `None`, `Lightning`, `Light`, `Shadow`, `Water` ; une nouvelle valeur s'ajoute à la fin). Une carte de variation renvoie toujours faux à `CanBeDrawn` : elle ne sort jamais d'un tirage normal.

**Tester** : clic droit sur `WandVariationDraw` > « Test : ouvrir le tirage des variations », ou Upgrades Needed à 1 puis F9 jusqu'à choisir une amélioration de la baguette.

## Passage à l'inventaire d'armes final

L'inventaire `WeaponInventory` ([Armes](Weapons.md)) implémente `IWeaponInventory`. Il répond `HasWeapon(MagicWand)` vrai dès son `Awake` et `HasFreeSideSlot()` vrai tant qu'un des 3 emplacements annexes est libre. Responsable : Valentine. Reste à faire :
- dans chaque scène, glisser `WeaponInventory` (sur la sorcière) dans les champs Weapon Inventory du `CardDrawer` et du `CardChoiceScreen`, à la place de `WeaponInventoryTester`, puis supprimer `WeaponInventoryTester` ;
- valider la liste de `WeaponType` ;
- stats des améliorations : valider avec Valentine le tableau « Stats améliorables » de `Card_Upgrade_Weapon`. Dégâts et cadence sont appliqués par la base `Weapon` ; les autres stats (portée, rayon, projectiles…) par chaque arme dans `ApplyStat`.
- `SetWandVariation(WandVariation)` enregistre la variation (`WeaponInventory.WandVariation`, définitive) et la transmet à la baguette, qui change de tir (`MagicWand.SetVariation`, voir [Armes](Weapons.md#variations-de-la-baguette)). Les améliorations de la baguette sont comptées côté cartes par `WandVariationDraw` : l'inventaire n'a pas à le faire.

## Inventaire des défenses

**Rôle** : `DefenseInventory`, objet unique de la scène. Une carte de bâtiment = un bâtiment à poser : il garde un compteur par `BuildingCardData`.

**API publique** : `Add(card)`, `Remove(card)` (renvoie `false` si la carte n'y est pas), `GetCount(card)` (bâtiments encore à poser), `GetObtainedCount(card)` (bâtiments obtenus depuis le début de la partie, posés compris : une défense posée ne se vend ni ne se perd) et `Cards` (types possédés, dans l'ordre d'obtention ; un type disparaît quand son compteur tombe à 0). Event global `Changed` à chaque ajout ou retrait. Les cartes y arrivent par `BuildingCardData.Apply` et en sortent à la pose.

**Tester** : F9, puis choisir une carte de bâtiment : elle est ajoutée à l'inventaire. Menu ⋮ du `DefenseInventory` > « Test : retirer une carte de chaque type ».

## Liste des défenses

**Rôle** : `DefenseInventoryView` affiche à droite une ligne par type possédé (prefab `DefenseInventoryEntry`, script `DefenseInventoryEntryView` : icône, nom, « ×2 »). Il écoute `Changed` et reconstruit la liste. Le panneau (`DefenseInventoryPanel`) fait partie du prefab `HUD` ([UI](UI.md#hud)).

**Lancement automatique de la vague** : pendant la pose, dès que l'inventaire est vide et qu'aucune pose n'est en cours (phase de pose atteinte sans défense, ou dernière défense posée), `Update` appelle `GameManager.StartWave()`, sauf en pause, jeu figé (choix des cartes, message du tutoriel), tutoriel en cours (`GameManager.IsTutorialRunning` : le joueur lance chaque vague lui-même) ou option désactivée (« Vague automatique » des paramètres, `GameSettings.IsAutoStartWaveOn`). Tant qu'il reste des défenses, le bouton « Lancer la vague » reste le seul moyen. Vérifié chaque image et non dans `PhaseChanged` : appeler `StartWave` pendant cet event enchaînerait deux changements de phase, et les abonnés suivants recevraient la pose après la vague.

**Pièges** : sans Inventory ou Building Placer branchés, `OnEnable` l'écrit dans la console au lieu de planter.

## Pose depuis la liste des défenses

**Rôle** : un clic sur une ligne (`DefenseInventoryEntryView` émet `Clicked`) lance le [mode construction](Grid.md#mode-construction) de la grille avec le prefab de la carte (`StartBuilding`).

**API publique** :
- Refusé hors de la phase `PlacementDefense`.
- Bâtiment posé (`DefenseBuilt`) : la carte est retirée de l'inventaire et, s'il reste des bâtiments du même type, la pose suivante démarre tout de suite (murs).
- Clic droit ou changement de phase (`BuildCancelled`) : la carte reste.
- Cliquer une autre ligne pendant une pose change de défense.
- **Effet de sélection** : la ligne de la défense en cours de pose est mise en avant via `DefenseInventoryEntryView.SetSelected(bool)` (même style que la barre d'armes : fond teinté crème et cadre doré `UI_SlotActive`). La sélection est maintenue après la reconstruction de la liste (pose enchaînée de murs ou de pièges), déplacée au clic sur une autre ligne, et retirée à la fin de la pose, au clic droit ou au changement de phase.
- Une pose lancée par un autre script ne retire aucune carte.

**À relier dans Unity** : champ Building Placer de `DefenseInventoryView` : un composant qui implémente `IBuildingPlacer` (`BuildingPlacer`, sur l'objet de la grille).

**Tester** : dans `Test_Bastien`, F9 et choisir une carte de bâtiment, clic droit sur le composant `GameManager` > « Tirages terminés » (passe en phase de pose ; avec `DrawPhase` dans la scène, la pose arrive toute seule après les tirages), puis clic sur la ligne de la défense et clic sur le plateau.
