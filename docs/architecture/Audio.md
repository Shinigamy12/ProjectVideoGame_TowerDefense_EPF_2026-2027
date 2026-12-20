# Audio

Le code est dans `Scripts/Audio`, le Mixer dans `Audio/MainMixer` et les sons dans `Audio/Music` et `Audio/Sfx`. Toute la musique et tous les effets passent par ce Mixer, ce qui permet de régler les volumes depuis le menu d'options. La musique suit les phases (`AudioManager`) ; les effets passent tous par un lecteur unique (`SfxPlayer`), déclenché par les events des objets et du jeu.

## Mixer

**Rôle** : groupe Master, avec deux enfants, Music et SFX. Leurs volumes sont exposés sous les noms `MasterVolume`, `MusicVolume` et `SfxVolume`.

**Pièges** : toute Audio Source du jeu a son Output réglé sur le groupe Music ou SFX. Sinon, elle ignore les réglages de volume.

## AudioManager

**Rôle** : objet unique de la scène, sans Singleton. Ceux qui en ont besoin reçoivent une référence dans l'inspector. Il gère la musique, la pause du son et les volumes.

**API publique** :
- **Musique** : suit `PhaseChanged`. Musique calme pendant le tirage et la pose (elle ne redémarre pas entre les deux), musique de vague pendant `WaveDefense`, jingle joué une fois à la victoire et à la défaite. Un champ laissé vide coupe la musique.
- **Pause** : suit `PauseChanged`. `AudioListener.pause` fige les effets, la musique continue (`ignoreListenerPause`).
- **`PlaySfx(AudioClip)`** : joue un effet global sur la source SFX. Un clip null est ignoré. Pour les effets du jeu, préférer `SfxPlayer` (limite des répétitions, variantes).
- **Volumes** : `SetVolume(AudioChannel, float)` et `GetVolume(AudioChannel)`, avec une valeur de 0 à 1 (`AudioChannel` : `Master`, `Music`, `Sfx`). La valeur est convertie en décibels, enregistrée dans les PlayerPrefs et réappliquée au lancement, dans `Start`, car le Mixer ignore les réglages faits dans `Awake`. Le menu d'options n'a qu'à appeler ces deux méthodes. Sans AudioManager dans la scène (menu principal), les méthodes statiques `SaveVolume` et `LoadVolume` lisent et enregistrent la valeur sans l'appliquer.

**Réglages** : Calm Music (`Music_Calm`), Wave Music (`Music_Wave`), Victory Jingle (`Jingle_Victory`), Defeat Jingle (`Sfx_Game_Over` en attendant un jingle).

**Pièges** : `AudioListener.pause` est global : l'AudioManager le remet à `false` quand il est détruit, comme le GameManager pour `Time.timeScale`.

**Tester** : clic droit sur le composant `AudioManager` (« Test : musique à 20 % », « Test : volumes au max », « Test : jouer un effet »). À lancer en mode Play.

## SoundEffect

**Rôle** : un son réglable dans l'inspector (classe `[Serializable]`, pas un composant) : ses variantes et son volume. Tous les champs de son des composants ci-dessous sont des `SoundEffect`.

**API publique** : `PickClip()` (une variante au hasard), `Volume`, `HasClips`, `Key` (la première variante : sert à limiter les répétitions, toutes les variantes d'un son comptent comme un seul son).

**Réglages** : Clips (les variantes, une tirée au hasard à chaque lecture), Volume (0 à 1, multiplié par les volumes Effets et Général du joueur). Repère : 0,4 pour les sons très fréquents (survol, tirs répétés, pics), 0,8 à 1 pour les autres.

## SfxPlayer

**Rôle** : le lecteur unique des effets de la scène. Tous les effets du jeu passent par lui, sans Audio Source sur les prefabs : la caméra est fixe et vue de dessus, les sons n'ont pas besoin d'être placés dans l'espace, et des centaines d'ennemis ne créent pas des centaines de sources. Il limite les répétitions d'un même son.

**API publique** :
- `SfxPlayer.Play(SoundEffect)` (statique) : joue un effet du jeu, figé pendant la pause.
- `SfxPlayer.PlayUi(SoundEffect)` (statique) : joue un effet d'interface, qui joue aussi pendant la pause (menu pause, écran de choix des cartes qui fige le jeu).
- Sans `SfxPlayer` dans la scène, les deux méthodes ne font rien, sans erreur.

**Réglages** : Game Source et Ui Source (deux Audio Sources enfants, Output = SFX, Play On Awake décoché ; la source d'interface reçoit `ignoreListenerPause` au lancement), Min Repeat Delay (0,05 s : délai minimal avant de rejouer le même son, soit au plus 20 lectures par seconde quand beaucoup d'ennemis meurent ensemble).

**À relier dans Unity** : le prefab `Prefabs/Audio/GameAudio` (objet `GameAudio` sous `--- Managers ---`, Transform à zéro) porte `SfxPlayer`, ses deux sources et `GameEventSfx`.

**Pièges** : singleton (`[DefaultExecutionOrder(-80)]`) pour que les objets créés pendant la partie (ennemis, défenses, projectiles) jouent un son sans référence dans l'inspector. Un second `SfxPlayer` dans la scène se détruit.

## SfxOnEvents

**Rôle** : composant à poser sur la racine d'un prefab. Il joue un son sur les events d'instance de l'objet : `Attacked` de son `AttackComponent`, `DamageTaken` et `Died` de son `HealthComponent`, ainsi qu'à son apparition et à sa disparition. Le même composant sert aux armes (pas de PV), au mur (pas d'attaque) et aux ennemis (les deux).

**Réglages** : Attack, Damage (pas joué sur un coup mortel : le son de mort suit), Death, Appear (dans `Start`), Disappear (dans `OnDestroy` : fin d'un effet ou impact d'un projectile).

**À relier dans Unity** :

| Prefab | Champ | Sons |
|---|---|---|
| `Tower` | Damage | `Sfx_Tower_Hit_1` à `3` |
| `Defense_Cannon` | Attack | `Sfx_Cannon_Shot` |
| `Defense_Wizard` | Attack | `Sfx_Wizard_Shot` |
| `Projectile_Wizard` | Disappear | `Sfx_Explosion` |
| `Defense_Laser` | Attack | `Sfx_Laser_Shot_1`, `2` |
| `Defense_Spikes` | Attack | `Sfx_Spikes_Hit_1` à `3` |
| `Defense_Bomb` | Attack (l'attaque est l'explosion) | `Sfx_Explosion` |
| `Defense_Wall` | Death | `Sfx_Wall_Break` |
| `Weapon_MagicWand` | Attack | `Sfx_Weapon_MagicWand_1` à `5` |
| `Weapon_DesertEagle` | Attack | `Sfx_Weapon_DesertEagle` |
| `Weapon_MagicStaff` | Attack | `Sfx_Weapon_MagicStaff` |
| `Weapon_MagicSword` | Attack | `Sfx_Weapon_MagicSword_1`, `2` |

**Pièges** : `OnDestroy` ne joue pas le son de disparition quand la scène se ferme (`scene.isLoaded`), ni sur l'aperçu du mode construction, dont les scripts sont désactivés (`enabled`).

## GameEventSfx

**Rôle** : objet de la scène (sur `GameAudio`) qui joue les sons des events globaux.

**Réglages** :

| Event | Champ | Sons |
|---|---|---|
| `PhaseChanged` → `WaveDefense` | Wave Start | `Sfx_Wave_Start` |
| `WaveCleared` | Wave Cleared | `Sfx_Wave_Cleared` |
| `DamageTaken` de la tour, passage sous Danger Threshold (30 %) | Tower Danger | `Sfx_Tower_Danger` (une fois par passage sous le seuil) |
| `CardsDrawn` | Cards Drawn | `Sfx_Card_Draw_1` à `3` (source d'interface) |
| `CardPicked` | Card Picked | `Sfx_Card_Pick_1`, `2` (source d'interface) |
| `DefenseBuilt` | Defense Built | `Sfx_Defense_Build_1` à `3` |
| `BuildCancelled` | Build Cancelled | `Sfx_Defense_Cancel` |
| `WeaponAdded` / `ActiveWeaponChanged` | Weapon Added / Weapon Switched | à remplir |

**À relier dans Unity** (dans chaque scène, objets de la scène, tous facultatifs) : Wave Manager (`WaveManager`), Building Placer (`Grid`), Card Drawer (`CardDrawer`), Card Choice Screen (`CardChoiceScreen`), Weapon Inventory (l'objet qui porte l'inventaire d'armes), Tower Health (`Tower`). Le `GameManager` est lu par `GameManager.Instance`. Ces champs sont typés : on peut glisser l'objet entier, Unity prend le bon composant.

**Pièges** : la baguette est ajoutée dans l'`Awake` de l'inventaire, avant l'abonnement : pas de son « nouvelle arme » au lancement, c'est voulu.

## UiButtonSfx

**Rôle** : composant à poser sur un bouton (ou tout objet cliquable de l'interface) : un son au survol et un au clic gauche, joués sur la source d'interface. Il s'ajoute au comportement du bouton sans le remplacer. Un bouton non interactif (grisé) ne fait pas de son.

**Réglages** : Hover (`Sfx_Ui_Hover_1` à `5`, volume 0,4), Click (`Sfx_Ui_Click_1` à `3`, ou `Sfx_Ui_Back_1`, `2` pour Retour et Reprendre).

**À relier dans Unity** : sur les boutons des prefabs `PauseMenu`, `GameOverMenu`, `SettingsMenu` et `HUD`, et des scènes `MainMenu` et `Game`. Pour tous les boutons d'un prefab d'un coup : taper `t:Button` dans la recherche de la Hierarchy, tout sélectionner, puis Add Component. Sur le prefab `CardView`, Hover seulement (le choix d'une carte a déjà son son par `CardPicked`).

## Liste des sons

Rangement : `Audio/Music` (groupe Music) et `Audio/Sfx/<Domaine>` (groupe SFX), domaines `Ui`, `Cards`, `Game`, `Defenses`, `Enemies`, `Weapons`. Nommage : voir Conventions, section 4. Sources : packs Kenney (CC0, crédit facultatif), musiques CC0 ; tout son sous une autre licence est noté pour l'écran de crédits.

| Domaine | Sons | Déclencheur |
|---|---|---|
| Musique | `Music_Menu`, `Music_Calm`, `Music_Wave`, `Jingle_Victory`, `Jingle_Defeat` | menu principal, `PhaseChanged` (tirage et pose, vague, victoire, défaite) |
| Ui | `Sfx_Ui_Hover`, `Sfx_Ui_Click`, `Sfx_Ui_Back` | `UiButtonSfx` |
| Cards | `Sfx_Card_Draw`, `Sfx_Card_Pick` (bonus : `Sfx_Card_Hover`, `Sfx_Card_Legendary`) | `CardsDrawn`, `CardPicked` |
| Game | `Sfx_Wave_Start`, `Sfx_Wave_Cleared`, `Sfx_Tower_Hit`, `Sfx_Tower_Danger`, `Sfx_Game_Over` | `PhaseChanged`, `WaveCleared`, `DamageTaken` de la tour |
| Defenses | `Sfx_Defense_Build`, `Sfx_Defense_Cancel`, `Sfx_Cannon_Shot`, `Sfx_Archer_Shot`, `Sfx_Wizard_Shot`, `Sfx_Explosion`, `Sfx_Laser_Shot`, `Sfx_Spikes_Hit`, `Sfx_Wall_Hit`, `Sfx_Wall_Break` | `DefenseBuilt`, `BuildCancelled`, `Attacked`, `DamageTaken`, `Died` |
| Enemies | `Sfx_Enemy_Hit`, `Sfx_Enemy_Death`, `Sfx_Enemy_Attack`, `Sfx_Sapper_Explode`, `Sfx_Necro_Summon`, `Sfx_Boss_Death` (bonus : `Sfx_Enemy_Spawn`, `Sfx_BigEnemy_Death`) | `DamageTaken`, `Died`, `Attacked`, `Exploded`, `Summoned` |
| Weapons | `Sfx_Weapon_<Arme>` (une par arme), `Sfx_Weapon_Pickup`, `Sfx_Weapon_Switch` (bonus : `Sfx_Wand_Variation`, `Sfx_Witch_Step`) | `Attacked` de chaque arme, `WeaponAdded`, `ActiveWeaponChanged` |

**Effets à durée variable** (trou noir, tornade, rayon du bâton) : une Audio Source sur le prefab de l'effet, Loop et Play On Awake cochés, Output = SFX, avec un son qui boucle ; elle s'arrête avec l'objet, quelle que soit sa durée. Le son de fin se règle dans Disappear d'un `SfxOnEvents`.

**Pièges** : un son qui commence par un silence part en retard : couper le silence du début (Audacity, Effet > Tronquer le silence) et réexporter avec le même nom et la même extension, pour garder le `.meta` et les références.

**Tester** : dans `Test_Game`, poser le prefab `GameAudio` sous `--- Managers ---` et relier `GameEventSfx`, puis jouer une partie : tirage, survol et choix des cartes, pose et annulation, « Lancer la vague », tirs des défenses et des armes, tour touchée puis en danger, fin de vague, menu pause (les boutons sonnent, jeu figé), défaite.
