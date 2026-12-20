# Interface : HUD, menus et paramètres

Le code est dans `Scripts/UI`, les prefabs dans `Prefabs/UI`. Les réglages enregistrés sont dans `Scripts/Core/Settings`.

## HUD

**Rôle** : le prefab est `Prefabs/UI/HUD`. Le HUD est un Canvas posé dans la scène (Screen Space - Overlay, Canvas Scaler en *Scale With Screen Size*, 1920 × 1080, Match 0,5) : il garde la même taille quelle que soit la résolution.

**Habillage** : même style crayonné que les menus. Plaques de papier (`UI_PausePanel`, découpé en 9) pour la manche (`RoundPanel`), le score (`ScorePanel`) et la liste des défenses ; cases `UI_Slot` pour les armes et les défenses ; badges ronds `UI_Knob` pour les numéros de touche et les compteurs ; bouton bois `UI_Button` pour « Lancer la vague ». Icônes : `Icon_Phase_Draw`, `Icon_Phase_Build`, `Icon_Phase_Wave`, `Icon_Hourglass`, `Icon_Tower`, `Icon_Medal_Gold`. Textes en encre foncée sur le papier.

**Textes dans leur case** : tous les textes du HUD ont *Auto Size* (taille réduite jusqu'à un minimum pour tenir) et *Overflow* = *Ellipsis* (« … » en dernier recours) ; les noms d'armes passent sur deux lignes. Un texte ajouté au HUD suit la même règle.

**À relier dans Unity** :
- **Références à brancher dans chaque scène** (objets de la scène, que le prefab ne peut pas garder) : `TowerHealthBar` > Tower Health (la `Tower`), `WeaponBar` > Inventory (le `WeaponInventory` de la sorcière), `DefenseInventoryPanel` > Inventory (le `DefenseInventory`) et Building Placer (le composant `BuildingPlacer` de `Grid` : champ typé `MonoBehaviour`, glisser le titre du composant depuis un second Inspector, pas l'objet `Grid`, sinon Unity prend le premier script de l'objet). Un champ oublié est signalé dans la console au lancement.
- **EventSystem** : une scène avec le HUD a un EventSystem dont l'*Input System UI Input Module* pointe vers `GameInputActions` ([Conventions, section 7](../Conventions.md#7-contrôles-input-system)).

**Tester** : **Test du HUD, `HudTester`** (`Scripts/UI`) : clic droit > « Test : ajouter les cartes de défense » applique l'effet de chaque carte de la liste Test Cards (`Apply`, donc 10 murs et 2 pièges par carte) à l'inventaire des défenses. Dans `Test_Jonah` : objets `WeaponInventory` (prefabs d'armes), `DefenseInventory` et `HudTester` ; menus de test de `WeaponInventory` (« ajouter une arme annexe au hasard », « arme suivante ») pour la barre d'armes.

### Jauge des PV de la tour, `TowerHealthBar`

**Rôle** : sur un Slider en haut au centre, non interactif et sans poignée. Écoute `DamageTaken` du `HealthComponent` de la tour et affiche la part des PV restants (`normalizedValue` : indépendant du Min et du Max réglés sur le Slider), avec le texte « PV / PV max » arrondi au supérieur ([Points de vie](Combat.md#points-de-vie)). Cadre en bois `UI_HealthFrame`, icône de la tour à gauche (`TowerIcon`), remplissage clair et hachuré `UI_HealthFill` coloré selon les PV, texte blanc à contour (matériau `LiberationSans SDF - Outline`).

**Réglages** : Tower Health (le `HealthComponent` de la tour), Bar (le Slider), Health Text (facultatif : vide, la jauge s'affiche sans texte), Fill (facultatif : l'image du remplissage) et Fill Colors (dégradé : rouge à 0 %, orange à 50 %, vert à 100 %).

**À relier dans Unity** : **Référence à la tour** : la tour est un objet de la scène, le prefab `HUD` ne peut donc pas la garder. Dans chaque scène, glisser la `Tower` de la **Hierarchy** dans Tower Health (pas le prefab `Tower` du dossier Project : la jauge écouterait une tour qui n'est pas en jeu). Ne pas appliquer ce champ au prefab (Overrides > Apply All) : il reste propre à la scène.

**Pièges** : lit aussi l'état au `Start`, car `SetMaxHealth` remet les PV au maximum sans event (même piège que `TowerDamageVisual`, voir [Tour](Tower.md#towerdamagevisual)).

**Tester** : en mode Play, clic droit sur le `TowerDamageVisual` de la tour > « Test : retirer 35 % des PV » : la jauge passe à 650 / 1000, puis 300 / 1000, puis 0 / 1000 (défaite).

### Manche, phase et bouton « Lancer la vague », `RoundPhaseHud`

**Rôle** : sur la racine du prefab `HUD` (pas sur le bouton : caché par `SetActive(false)`, le script s'arrêterait avec lui). En haut à gauche, sur la plaque `RoundPanel`, « Manche 3 / 20 » (`RoundText`, clé `hud.round`) et la phase (`PhaseText`, clés `hud.phase.draw`, `hud.phase.placement`, `hud.phase.wave`, `hud.phase.victory`, `hud.phase.defeat`), avec l'icône de la phase (`PhaseIcon` : cartes au tirage, marteau à la pose, épées pendant la vague, à la victoire et à la défaite). Textes relus au changement de langue. En bas à droite, `StartWaveButton`, affiché seulement en phase de pose et grisé pendant la pause ; son clic, branché dans le code (`onClick.AddListener`), appelle `GameManager.StartWave()`.

**À relier dans Unity** : **Pas de référence à régler** : `RoundPhaseHud` passe par `GameManager.Instance` (le prefab ne peut pas garder le `GameManager` de la scène). Les trois champs pointent vers des enfants du prefab : rien à rebrancher par scène. S'abonne à `RoundStarted`, `PhaseChanged` et `PauseChanged`, et affiche l'état actuel dès son activation. Sans `GameManager` dans la scène, il l'écrit dans la console.

**Pièges** :
- **Clic sur le bouton pendant la pose d'une défense** : `BuildingPlacer` ignore les clics sur l'interface (aucune défense posée sous le bouton) et annule la pose au changement de phase.
- **Bouton** : son texte vient de la clé `hud.start_wave` (champ Start Wave Label) ; les épées sont l'enfant `Icon`.

**Tester** : en mode Play, clic droit sur le `GameManager` (ou F11 si `NextPhaseCheat` est dans la scène) : « Tirages terminés » fait apparaître le bouton ; un clic lance la vague et le cache ; « Vague terminée » passe à la manche suivante ; « Pause / reprise » grise le bouton. **Affichage de test** : `RoundPhaseDisplay` (scène `Test_Bastien`) affiche la manche et le nom technique de la phase pour les tests ; le HUD le remplace dans le jeu.

### Score et record, `ScoreHud`

**Rôle** : sur la racine du prefab `HUD`, en haut à droite, sur la plaque `ScorePanel` (`ScoreText` avec le sablier `TimeIcon`, `HighscoreText` avec la médaille `RecordIcon`). Passe par `ScoreManager.Instance` ([Score](Score.md#scoremanager)) et écoute `ScoreChanged`. Le record affiché est le plus grand entre le record enregistré et le score en cours : il monte en direct quand on le bat. **Temps de la partie** : affiché devant le score, sur la même ligne (« 03:12   Score : 375 », minutes:secondes), lu dans `ScoreManager.RunTime` et rafraîchi chaque seconde dans `Update` ; `ScoreText` élargi à 560 px.

**Réglages** : textes traduits par la table `UI` : champs `LocalizedString` Score Label (`hud.score`, « Score : {0} ») et Highscore Label (`hud.highscore`, « Record : {0} ») ; le nombre est passé dans `Arguments`, et l'event `StringChanged` du package écrit le texte (aussi au changement de langue).

### Barre d'armes, `WeaponBar`

**Rôle** : objet `WeaponBar` en bas au centre (Horizontal Layout Group), 4 cases `Slot1` à `Slot4` dans l'ordre des emplacements (1 = baguette). Chaque case (fond `UI_Slot`) a un `WeaponSlotView` (fond `Image`, icône `Icon` à gauche (`Weapon.Icon`, cachée pour une case vide) et texte `Name` sur deux lignes au plus, couleurs Active Color crème pour l'arme en main, Idle Color blanc sinon) ; l'arme en main est aussi entourée du cadre doré `ActiveFrame` (`UI_SlotActive`, champ Active Frame, affiché par `Show`). Le numéro de la touche (`Number`, 1 à 4) est dans un badge rond `NumberBadge` en haut à gauche de la case.

**API publique** :
- **Cooldown** : sur chaque case, un cadran sombre (`CooldownFill`, Image *Filled Radial 360*) posé sur l'icône se vide pendant la recharge, avec les secondes restantes au centre (`CooldownText` : une décimale sous 10 s) ; quand l'arme est prête, le cadran disparaît. Pas de composant `Outline` sur l'icône : il redessine l'image décalée sous elle, et une icône fine (baguette, bâton) apparaît alors en plusieurs exemplaires. `WeaponBar` relit `Weapon.CooldownRemaining` et `Cooldown` à chaque image (`Update`) et appelle `WeaponSlotView.ShowCooldown`. Le cooldown suit le temps du jeu : il est figé pendant la pause et le choix des cartes.
- `WeaponBar` écoute `WeaponAdded` et `ActiveWeaponChanged` de `WeaponInventory`, ainsi que `LocalizationSettings.SelectedLocaleChanged`, et relit tout au `Start` (la baguette est ajoutée dans l'`Awake` de l'inventaire, parfois avant l'abonnement).
- Noms traduits : clé `weapon.<type>` de la table `UI`, construite depuis `WeaponType` (`MagicWand` → `weapon.magic_wand`).

**Pièges** : une arme ajoutée à l'enum doit avoir sa clé, sinon la case affiche « No translation found ».

### Liste des défenses dans le HUD

`DefenseInventoryPanel` (`DefenseInventoryView`, voir [Cartes](Cards.md#liste-des-défenses)), en haut à droite sous le score (ancre top-right). Plaque de papier qui s'adapte au nombre de lignes (*Content Size Fitter*), avec le titre « Défenses » (`Title`, clé `hud.defenses`). Liste vide : la plaque et le titre sont cachés (champs Background et Hide When Empty de `DefenseInventoryView`). Chaque ligne (`DefenseInventoryEntry`) est une case `UI_Slot` : icône, nom, et compteur « ×2 » dans un badge rond (`CountBadge`), avec un cadre doré `ActiveFrame` (`UI_SlotActive`) et une teinte crème sur la ligne en cours de pose.

## Menu pause

**Rôle** : prefab `Prefabs/UI/PauseMenu`, code `Scripts/UI/PauseMenu.cs`. Un Canvas à part, posé dans la scène à côté du HUD : Screen Space - Overlay, Sort Order 100 (au-dessus du HUD et de l'écran de choix des cartes), Canvas Scaler comme le HUD (1920 × 1080, Match 0,5).

**API publique** :
- **Ouvrir / fermer** : l'action `Pause` (Échap, Start) appelle `GameManager.TogglePause()`. Après la fin de partie, `SetPaused` ne fait rien : le menu ne s'ouvre pas.
- **Affichage** : `PauseMenu` écoute `PauseChanged` et affiche ou cache l'enfant `Panel` (fond sombre plein écran qui bloque les clics vers le jeu, et la fenêtre). Il suit donc aussi une pause lancée ailleurs (clic droit « Pause / reprise » sur le `GameManager`). À l'ouverture, « Reprendre » est sélectionné pour la manette.
- **Reprendre** : `SetPaused(false)`. Pendant un tirage de cartes, le jeu reste figé jusqu'au choix ([Core](Core.md#le-gamemanager)).
- **Paramètres** : le bouton cache la fenêtre et ouvre le panneau `SettingsMenu` (prefab imbriqué, enfant de `Panel`, voir [« Paramètres »](#paramètres)) ; « Retour » ou Échap le ferment et réaffichent la fenêtre. Pendant l'attente d'une touche (onglet Commandes), Échap annule l'attente sans fermer le menu.
- **Retour au menu** : charge la scène *Main Menu Scene* (nom, à mettre dans les Build Settings). Champ vide : le bouton est caché (scènes de test). Dans `Game` et `Test_Game`, il vaut `MainMenu`. Le `GameManager` remet `Time.timeScale` à 1 quand la scène est déchargée.

**Réglages** :
- **Textes** : traduits par la table `UI` ([Conventions, section 13](../Conventions.md#13-textes-affichés-et-traduction)).
- **Graphismes** : `Sprites/UI_PausePanel` (papier) et `Sprites/UI_Button` (bois clair), même style crayonné que les sprites du jeu, 100 pixels par unité, bordures réglées pour le mode *Sliced* (le centre s'étire, les coins non). Textes en TextMeshPro, couleur de l'encre des dessins (#2A211E).

**À relier dans Unity** : glisser le prefab dans la Hierarchy. Il faut un EventSystem dont l'*Input System UI Input Module* pointe vers `GameInputActions` ([Conventions, section 7](../Conventions.md#7-contrôles-input-system)) ; `Test_Tristan` en a un.

**Tester** : dans `Test_Tristan`, en mode Play, Échap ouvre le menu (ennemis, tirs et sons figés), Échap ou « Reprendre » le ferme.

## Écran de fin de partie

**Rôle** : `GameOverMenu`, `Scripts/UI`, prefab `Prefabs/UI/GameOverMenu` (copie du menu pause, sans Paramètres), dans `Game` et `Test_Game` sous `--- UI ---`. Écoute `PhaseChanged` : en `Victory` ou `Defeat`, affiche son `Panel` avec « Victoire ! » ou « Défaite » (clés `end.victory`, `end.defeat` de la table `UI`) et deux boutons : « Rejouer » (`end.replay`, recharge la scène : la partie repart à la manche 1) et « Menu principal » (*Main Menu Scene*, `MainMenu`). Évite de rester bloqué sur le jeu figé en fin de partie. **Nom du joueur** : quand le score entre dans les 5 meilleurs (`ScoreSave.Submitted`), le champ `NameInput` (*Name Input*, `TMP_InputField`, 12 caractères au plus) apparaît au-dessus de « Rejouer », sélectionné et pré-rempli avec le dernier nom saisi (`ScoreSave.LastName`) ; texte d'aide « Ton nom » (*Name Placeholder*, clé `end.name_placeholder`). Le nom est enregistré (`ScoreSave.SetName`) à la fin de la saisie (Entrée ou clic ailleurs) et avant « Rejouer » ou « Menu principal ». Score hors des 5 ou tutoriel : pas de champ, et la fenêtre rétrécit de la place du champ (écart entre `NameInput` et `ReplayButton` dans le prefab, 140 px) : ce qui est au-dessus du champ descend, ce qui est en dessous remonte, sans trou, en victoire comme en défaite. Les positions du prefab sont lues dans `Awake` : on peut déplacer les éléments dans le prefab, le code suit.

**Tester** : clic droit sur le composant > « Test : afficher la victoire » ou « Test : afficher la défaite », en mode Play.

## Menu principal

**Rôle** : scène `Scenes/MainMenu`, première des Build Settings, puis la scène de jeu `Scenes/Game` ([Build](Build.md)).

- **Scène** : une caméra, un EventSystem (module branché sur `GameInputActions`), et le Canvas `MainMenu` (Screen Space - Overlay, 1920 × 1080, Match 0,5) : fond `Sprites/Menu_Background` (illustration peinte, sans effet crayon : duel de magie entre la sorcière, ses défenses derrière elle, et son ex devant la horde, la tour au centre ; `AspectRatioFitter` en *Envelope Parent* : il remplit l'écran quel que soit le format), titre `Sprites/Menu_Title` (« No Ex Allowed » : le O de « NO » est un panneau d'interdiction, chapeau de sorcière sur le N, « ALLOWED » sur une bannière) en haut, colonne de boutons sur un panneau papier à gauche, panneau des paramètres caché.
- **`MainMenu`** (`Scripts/UI`), sur le Canvas : « Nouvelle partie » charge *Game Scene* (`Game`) : la scène est rechargée de zéro, donc la partie repart à la manche 1. « Tutoriel » charge *Tutorial Scene* (`Tutorial`, voir [Tutoriel](Tutorial.md)). Cinq boutons dans le panneau : Nouvelle partie, Tutoriel, Paramètres, Crédits, Quitter. « Paramètres » cache les boutons et ouvre `SettingsMenu`. « Crédits » cache les boutons et ouvre `CreditsScreen` ([Écran de crédits](#écran-de-crédits)). « Quitter » ferme le jeu (`Application.Quit`), ou arrête le mode Play dans l'éditeur. Le premier bouton est sélectionné pour la manette.

- **Tableau des meilleurs scores, `HighscoreBoard`** (`Scripts/UI`), sur le panneau `Highscores` du Canvas, à droite, symétrique de la colonne de boutons : titre « Meilleurs scores » (`menu.highscores`), 5 lignes (médaille or, argent, bronze pour les 3 premières, rang, nom du joueur et score). Le nom est à gauche du texte du score, en plus petit (70 %), le score à droite, dans le même `TextMeshProUGUI` (balise `<line-height=0>` : les deux parties sur une seule ligne ; nom entre `<noparse>`, un chevron reste du texte) ; sans nom, seul le score s'affiche. Lit `ScoreSave.GetBestScores()` et `GetBestNames()` ([Score](Score.md#scoresave)) à l'affichage et quand la langue change : nombres au format de la langue (12 345 en français, 12,345 en anglais), place vide = « — ». Aucun score enregistré : les lignes sont cachées et « Aucun score pour l'instant » (`menu.no_score`) s'affiche. `MainMenu` le cache pendant les paramètres et les crédits, comme les boutons (*Highscores*, facultatif).

**Tester** : clic droit sur `ScoreManager` > « Test : effacer les meilleurs scores » puis ouvrir `MainMenu` : « Aucun score pour l'instant » ; finir une partie et revenir au menu : le score est à sa place dans le tableau. Puis, en mode Play : Paramètres (changer chaque réglage, la langue change tous les textes), Retour, Crédits, Retour, Nouvelle partie, Échap, Paramètres depuis la pause, Retour au menu, Quitter. Relancer le mode Play : les réglages sont gardés.

## Écran de crédits

**Rôle** : prefab `Prefabs/UI/CreditsScreen`, dans le Canvas du menu principal, caché au lancement. Ouvert par le bouton « Crédits » (`menu.credits`), entre Paramètres et Quitter : équipe et rôles, encadrement, graphismes, sons avec leurs sources et licences, outils et polices (exigé par le cahier des charges), puis remerciements spéciaux.

- **Contenu, `CreditsData`** (`Scripts/UI`, menu Create > UI > Credits Data) : l'asset `ScriptableObjects/Credits/Credits`. *Header* (lignes du haut), puis des sections : *Title Key* (clé de la table `UI` : `credits.team`, `credits.supervision`, `credits.art`, `credits.sound`, `credits.tools`, `credits.thanks`) et des lignes *Name* et *Detail* (rôle, source ou licence, en plus petit et en italique). Les titres de section sont traduits, les noms et les détails ne le sont pas. Accepte les balises de texte riche de TextMeshPro. Pour compléter les crédits, il suffit de modifier cet asset dans l'inspector.
- **`CreditsScreen`** (`Scripts/UI`), sur la racine du prefab : fenêtre papier comme les paramètres, titre « Crédits » (`credits.title`), zone `Viewport` (`RectMask2D`) où défile `Content` (ancré en haut, pivot en haut, hauteur recalculée selon le texte), bouton « Retour » (`settings.back`). Le texte part du bas de la zone et monte à *Scroll Speed* (70 px/s, en temps réel : indépendant de `Time.timeScale`). Quand le dernier texte sort par le haut, il recommence par le bas. Flèches ou stick vers le bas : *Fast Multiplier* fois plus vite (6) ; vers le haut : en arrière. Molette : *Wheel Step* pixels par cran (90). Échap ou B (`UI/Cancel`), ou Retour : ferme l'écran, `Closed` prévient `MainMenu`, qui réaffiche les boutons et sélectionne « Crédits ». Le texte est reconstruit à chaque ouverture et quand la langue change.

**À relier dans Unity** : *Cancel Action*, *Navigate Action* et *Scroll Action* sur `UI/Cancel`, `UI/Navigate` et `UI/ScrollWheel` de `GameInputActions` (déjà reliées dans le prefab). Sur `MainMenu` : *Credits Button* et *Credits Screen*.

**Pièges** : les rôles de l'équipe et les sources des sons sont encore « à compléter » dans `Credits`.

**Tester** : mode Play sur `MainMenu`, Crédits : le texte monte depuis le bas, flèche bas pour accélérer, flèche haut pour revenir, molette. Changer la langue dans Paramètres puis rouvrir : les titres de section changent. Échap ou Retour : retour au menu, « Crédits » sélectionné.

## Écran de chargement

**Rôle** : tout changement de scène passe par un écran de chargement : « Nouvelle partie » ([Menu principal](#menu-principal)), « Retour au menu » ([Menu pause](#menu-pause), [Écran de fin de partie](#écran-de-fin-de-partie)) et « Rejouer » (fin de partie).

- **`SceneLoader`** (`Scripts/UI`, classe statique) : `Load(nom de scène)` et `Reload()` (relance la scène en cours). Seul point d'entrée pour changer de scène : ne jamais appeler `SceneManager.LoadScene` directement ([Conventions](../Conventions.md), section 4). Au premier appel, crée le prefab `Resources/LoadingScreen` (`Resources.Load`) et le garde d'une scène à l'autre (`DontDestroyOnLoad`) : rien à poser dans les scènes. Un appel pendant un chargement est ignoré (`IsLoading`) : un double clic ne lance pas deux chargements. Scène absente des Build Settings : erreur dans la console, rien ne se passe.
- **`LoadingScreen`** (`Scripts/UI`), sur la racine du prefab (Canvas Screen Space - Overlay, Sort Order 1000, 1920 × 1080) :
  - Fondu d'entrée (*Fade Duration*, 0,3 s), chargement en arrière-plan (`LoadSceneAsync`, activation retenue) ; l'écran reste au moins *Min Display Time* (3 s), même si la scène est prête avant. La barre de progression avance au plus lent du chargement et du temps minimal. Activation de la scène, une image d'attente, puis fondu de sortie.
  - **Illustration** : une seule par chargement, tirée dans *Illustrations* (`Sprites/Loading_1` : la horde au coucher du soleil, `Loading_2` : les défenses en plein jour, `Loading_3` : la sorcière et ses armes la nuit ; même style peint que le fond du menu), jamais la même qu'au chargement précédent (l'écran garde la dernière en mémoire, car il survit au changement de scène). `AspectRatioFitter` en *Envelope Parent* : elle remplit l'écran.
  - **Astuce** : une clé tirée au hasard dans *Tip Keys* (`loading.tip.01` à `loading.tip.10` de la table `UI`), affichée en bas. Une nouvelle astuce = une clé de plus dans la table et dans la liste du prefab.
  - Texte « Chargement… » (`loading.text`) au-dessus de la barre ; la sorcière (*Runner*, images `Witch` et `Witch_Walk`) marche au bout de la partie remplie.
  - Tout compte en temps réel (`Time.unscaledDeltaTime`) : l'écran marche depuis la pause ou la fin de partie (jeu figé). Le `GameManager` et l'`AudioManager` de l'ancienne scène remettent `Time.timeScale` et le son à la normale quand ils sont détruits. L'écran bloque les clics pendant toute la transition (`CanvasGroup`).

**Tester** : ouvrir `MainMenu`, mode Play : « Nouvelle partie » (3 s d'écran, une illustration, une astuce), Échap > « Retour au menu » (une autre illustration), puis fin de partie dans `Test_Game` > « Rejouer » et « Menu ».

## Paramètres

**Rôle** : **`SettingsMenu`** (`Scripts/UI`), prefab `Prefabs/UI/SettingsMenu`, utilisé par le menu principal et le menu pause. Fond sombre plein écran, fenêtre papier, quatre onglets (boutons *Tab Buttons* et pages *Pages*, même ordre), bouton « Retour » (event `Closed`). Chaque changement est appliqué et enregistré tout de suite.

**API publique** :
- **Graphismes** : résolution (résolutions de l'écran, sans doublon), plein écran, qualité (niveaux de Project Settings > Quality), synchro verticale, et « Vague automatique » (`settings.auto_start_wave`, *Auto Start Wave Toggle*, cochée par défaut : la vague se lance seule quand il ne reste plus de défense à poser, voir [Cards](Cards.md#inventaire-des-défenses)). Cinq lignes espacées de 95.
- **Commandes** : une ligne `RebindRow` par action (déplacement haut, bas, gauche, droite ; attaquer ; interagir ; arme précédente, suivante ; armes 1 à 4 ; pause ; poser, annuler la pose), colonne clavier / souris et colonne manette. Clic sur une touche : « ... », puis la touche suivante devient la nouvelle (Échap annule). La ligne trouve la touche à changer par son chemin (`<Keyboard>`, `<Mouse>` ou `<Gamepad>`), car les groupes du fichier d'actions ne sont pas tous remplis ; pour le déplacement, c'est la touche de la partie du composite (`up`…), la première (ZQSD, pas les flèches). Sans touche pour un appareil (armes 1 à 4 à la manette, stick du déplacement), le bouton affiche « — » et reste grisé. « Réinitialiser » remet toutes les touches d'origine.
- **Langue** : liste des langues de la table (nom dans la langue elle-même : « Français », « English »).
- **Son** : Volume général, Musique, Effets (0 à 1), via l'`AudioManager` de la scène s'il y en a un (`SetVolume`), sinon enregistrés et appliqués directement au Mixer (champ Mixer du prefab, `AudioManager.SaveVolume` et `ApplyVolume`, voir [Audio](Audio.md)).

**Réglages** : **Graphismes de l'interface** : `UI_PausePanel` (papier), `UI_Button` (bois), `UI_Field` (fond des listes et des cases), `UI_Check` (coche), `UI_Knob` (poignée), `UI_SliderFill` (remplissage violet), même style crayonné, en mode *Sliced* pour ceux qui s'étirent.

**Pièges** : la résolution et le plein écran n'ont pas d'effet dans l'éditeur : à tester dans un build.

## Réglages enregistrés

**Rôle** : **`GameSettings`** (`Scripts/Core/Settings`, classe statique) : enregistre graphismes, touches et lancement automatique de la vague (`IsAutoStartWaveOn`, `SetAutoStartWave`, clé `Settings.AutoStartWave`, gardé en mémoire après la première lecture) dans les PlayerPrefs (`Settings.*`) et les réapplique au lancement, avant le chargement de la première scène (`RuntimeInitializeOnLoadMethod`).

**API publique** : les touches sont des *binding overrides* de `InputSystem.actions` (`SaveBindingOverridesAsJson`), le fichier d'actions n'est pas modifié. La langue est enregistrée par le package Localization (*PlayerPref Locale Selector*, clé `selected-locale`) ; sans langue enregistrée, le jeu démarre en français. Les volumes sont gardés par l'`AudioManager`.

## Traduction

**Rôle** : package Unity Localization, langues `fr` et `en`, table `UI` ([Conventions, section 13](../Conventions.md#13-textes-affichés-et-traduction)). *Initialize Synchronously* est coché : les textes sont dans la bonne langue dès la première image.

**Pièges** : **Build** : le package range les tables dans les Addressables. Avant un build, Window > Asset Management > Addressables > Groups > Build > New Build > Default Build Script (sinon les textes restent ceux de l'aperçu).
