# Audio

Le code est dans `Scripts/Audio`, le Mixer dans `Audio/MainMixer` et les sons dans `Audio/Music` et `Audio/Sfx`. Toute la musique et tous les effets passent par ce Mixer, ce qui permet de régler les volumes depuis le menu d'options. La musique suit les phases (`AudioManager`) ; les effets passent tous par un lecteur unique (`SfxPlayer`), déclenché par les events des objets et du jeu.

## Mixer

**Rôle** : groupe Master, avec deux enfants, Music et SFX. Leurs volumes sont exposés sous les noms `MasterVolume`, `MusicVolume` et `SfxVolume`.

**Pièges** : toute Audio Source du jeu a son Output réglé sur le groupe Music ou SFX. Sinon, elle ignore les réglages de volume.

## AudioManager

**Rôle** : objet unique de la scène, sans Singleton. Ceux qui en ont besoin reçoivent une référence dans l'inspector. Il gère la musique, la pause du son et les volumes.

**API publique** :
- **Musique** : suit `PhaseChanged`. Musique calme pendant le tirage et la pose (elle ne redémarre pas entre les deux), musique de vague pendant `WaveDefense`, jingle joué une fois à la victoire et à la défaite. Un champ laissé vide coupe la musique.
- **Intro de la musique de vague** : si Wave Music Intro et Music Loop Source sont remplis, l'intro est jouée une fois sur la source de musique, puis Wave Music boucle sur la seconde source, enchaînée sans coupure (`PlayScheduled` sur l'horloge de la carte son, `AudioSettings.dspTime`, au début de la vague + la durée exacte de l'intro). Sinon, Wave Music boucle dès le début. Tout changement de musique arrête aussi la seconde source, même si sa boucle n'a pas encore démarré.
- **Pause** : suit `PauseChanged`. `AudioListener.pause` fige les effets, la musique continue (`ignoreListenerPause`), plus bas : le volume de ses deux sources est multiplié par Pause Music Volume (0,3) pendant la pause.
- **`PlaySfx(AudioClip)`** : joue un effet global sur la source SFX. Un clip null est ignoré. Pour les effets du jeu, préférer `SfxPlayer` (limite des répétitions, variantes).
- **Volumes** : `SetVolume(AudioChannel, float)` et `GetVolume(AudioChannel)`, avec une valeur de 0 à 1 (`AudioChannel` : `Master`, `Music`, `Sfx`). La valeur est convertie en décibels, enregistrée dans les PlayerPrefs et réappliquée au lancement, dans `Start`, car le Mixer ignore les réglages faits dans `Awake`. Le menu d'options n'a qu'à appeler ces deux méthodes. Sans AudioManager dans la scène (menu principal), les méthodes statiques `SaveVolume`, `LoadVolume`, `ApplyVolume(AudioMixer, AudioChannel, float)` et `ApplySavedVolumes(AudioMixer)` enregistrent, lisent et appliquent les volumes directement sur le Mixer.

**Réglages** : Calm Music (`Music_Calm_Birds`), Wave Music Intro (`Music_Wave_Intro`), Wave Music (`Music_Wave_Loop`), Victory Jingle (`Music_Victory`), Defeat Jingle (`Sfx_Game_Over`). Music Source et Music Loop Source : deux Audio Sources sur l'objet `AudioManager`, Output = Music, Play On Awake décoché. Les musiques sont en *Load Type* Streaming (lues au fil de l'eau, sans être chargées en entier en mémoire).

**À relier dans Unity** : objet `AudioManager` des scènes `Game` et `Tutorial`. Le menu principal n'a pas d'AudioManager : sa musique (`Music_Menu`) est jouée par l'objet `MenuMusic`, enfant de `GameAudio` dans la scène `MainMenu` (Audio Source, Loop et Play On Awake cochés, Output = Music).

**Pièges** : `AudioListener.pause` est global : l'AudioManager le remet à `false` quand il est détruit, comme le GameManager pour `Time.timeScale`. Le format MP3 ajoute souvent un court silence au début et à la fin du fichier : si un trou s'entend entre l'intro et la boucle, ou à chaque tour de boucle, convertir les deux fichiers en WAV ou OGG sans silence. 

**Tester** : clic droit sur le composant `AudioManager` (« Test : musique à 20 % », « Test : volumes au max », « Test : jouer un effet »). À lancer en mode Play.

## SavedVolumes

**Rôle** : applique les volumes enregistrés du joueur au Mixer au lancement de la scène (`Start`), y compris sans AudioManager (menu principal).

**Réglages** : Mixer (`MainMixer`).

**À relier dans Unity** : sur le prefab `GameAudio`, présent dans toutes les scènes.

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

**Rôle** : composant à poser sur la racine d'un prefab. Il joue un son sur les events d'instance de l'objet : `Attacked` de son `AttackComponent`, `DamageTaken` et `Died` de son `HealthComponent`, `Summoned` de son `EnemySummoner`, ainsi qu'à son apparition et à sa disparition. Le même composant sert aux armes (pas de PV), au mur (pas d'attaque) et aux ennemis (les deux). Chaque composant absent est simplement ignoré.

**Réglages** : Attack, Damage (pas joué sur un coup mortel : le son de mort suit), Death, Appear (dans `Start`), Disappear (dans `OnDestroy` : fin d'un effet ou impact d'un projectile), Summon (`Summoned` part une fois par ennemi invoqué, dans la même image : le délai anti-répétition du `SfxPlayer` n'en laisse jouer qu'un).

**À relier dans Unity** :

| Prefab | Champ | Sons |
|---|---|---|
| `Tower` | Damage | `Sfx_Tower_Hit_1` à `3` |
| `Defense_Cannon` | Attack | `Sfx_Cannon_Shot` |
| `Defense_Archer` | Attack | `Sfx_Archer_Shot` |
| `Defense_Wizard` | Attack | `Sfx_Wizard_Shot` |
| `Projectile_Wizard` | Disappear | `Sfx_Explosion` |
| `Defense_Laser` | Attack | `Sfx_Laser_Shot` |
| `Defense_Spikes` | Attack | `Sfx_Spikes_Hit_1` à `3` |
| `Defense_Bomb` | Attack (l'attaque est l'explosion) | `Sfx_Explosion` |
| `Defense_Wall` | Damage / Death | `Sfx_Defense_Build_1` à `3` (volume 0,5) / `Sfx_Wall_Break` |
| Les 11 prefabs `Enemy_<Nom>` | Damage / Death | `Sfx_Enemy_Hit_1` à `5` (volume 0,4) / `Sfx_Enemy_Death_1` à `3` (volume 0,6) |
| `Enemy_Sapper` | Death (sa mort est son explosion) | `Sfx_Explosion` |
| `Enemy_Necromancer` | Death / Summon | `Sfx_Boss_Death` / `Sfx_Necro_Summon` |
| `Enemy_WitchEx` | Death | `Sfx_Ex_Defeated` |
| `Weapon_MagicWand` | Attack | `Sfx_Weapon_MagicWand_1` à `5` |
| `Weapon_DesertEagle` | Attack | `Sfx_Weapon_DesertEagle` |
| `Weapon_MagicStaff` | Attack | `Sfx_Weapon_MagicStaff` |
| `Weapon_MagicSword` | Attack | `Sfx_Weapon_MagicSword_1`, `2` |
| `Weapon_Fireball` | Attack | `Sfx_Weapon_Fireball` |
| `Explosion_Fireball` | Appear | `Sfx_Explosion` |
| `Weapon_IceAxe` | Attack | `Sfx_Weapon_IceAxe` |
| `Weapon_ElectricMace` | Attack | `Sfx_Weapon_ElectricMace` |
| `Weapon_InfinityGauntlet` | Attack | `Sfx_Weapon_InfinityGauntlet` |
| `Effect_MagicBook` | Appear / Disappear (+ boucle, voir « Effets à durée variable ») | `Sfx_Weapon_MagicBook` / `Sfx_Weapon_MagicBook_End` |
| `Effect_Tornado` | Appear / Disappear (+ boucle) | `Sfx_Weapon_Tornado` / `Sfx_Weapon_Tornado_End` |

Pas de son d'attaque des ennemis : il doublerait `Sfx_Tower_Hit`. Les ennemis qui frappent un mur le signalent par le son du mur touché.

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
| `WeaponAdded` / `ActiveWeaponChanged` | Weapon Added / Weapon Switched | `Sfx_Weapon_Pickup` / `Sfx_Weapon_Switch` |

**À relier dans Unity** (dans chaque scène, objets de la scène, tous facultatifs) : Wave Manager (`WaveManager`), Building Placer (`Grid`), Card Drawer (`CardDrawer`), Card Choice Screen (`CardChoiceScreen`), Weapon Inventory (l'objet qui porte l'inventaire d'armes), Tower Health (`Tower`). Le `GameManager` est lu par `GameManager.Instance`. Ces champs sont typés : on peut glisser l'objet entier, Unity prend le bon composant.

**Pièges** : la baguette est ajoutée dans l'`Awake` de l'inventaire, avant l'abonnement : pas de son « nouvelle arme » au lancement, c'est voulu.

## UiButtonSfx

**Rôle** : composant à poser sur un bouton (ou tout objet cliquable de l'interface) : un son au survol et un au clic gauche, joués sur la source d'interface. Il s'ajoute au comportement du bouton sans le remplacer. Un bouton non interactif (grisé) ne fait pas de son.

**Réglages** : Hover (`Sfx_Ui_Hover_1` à `5`, volume 0,4), Click (`Sfx_Ui_Click_1` à `3`, ou `Sfx_Ui_Back_1`, `2` pour Retour et Reprendre).

**À relier dans Unity** : sur les boutons des prefabs `PauseMenu`, `GameOverMenu`, `SettingsMenu` et `HUD`, et des scènes `MainMenu` et `Game`. Pour tous les boutons d'un prefab d'un coup : taper `t:Button` dans la recherche de la Hierarchy, tout sélectionner, puis Add Component. Sur le prefab `CardView`, Hover seulement (le choix d'une carte a déjà son son par `CardPicked`).

## Liste des sons

Rangement : `Audio/Music` (groupe Music) et `Audio/Sfx/<Domaine>` (groupe SFX), domaines `Ui`, `Cards`, `Game`, `Defenses`, `Enemies`, `Weapons`. Nommage : voir Conventions, section 4. Sources : packs Kenney (CC0, crédit facultatif), musiques de RandomMind (CC0), chants d'oiseaux de BigSoundBank (CC0, montés dans CapCut), sons de Pixabay (licence Pixabay, crédit facultatif), trou noir et tornade synthétisés pour le jeu. Chaque auteur est crédité dans l'asset `ScriptableObjects/Credits/Credits` : un nouveau son d'une autre source y ajoute sa ligne.

| Domaine | Sons | Déclencheur |
|---|---|---|
| Musique | `Music_Menu`, `Music_Calm_Birds`, `Music_Wave_Intro` puis `Music_Wave_Loop`, `Music_Victory` ; défaite : `Sfx_Game_Over` | menu principal (`MenuMusic`), `PhaseChanged` (tirage et pose, vague, victoire, défaite) |
| Ui | `Sfx_Ui_Hover_1` à `5`, `Sfx_Ui_Click_1` à `3`, `Sfx_Ui_Back_1`, `2` | `UiButtonSfx` |
| Cards | `Sfx_Card_Draw_1` à `3`, `Sfx_Card_Pick_1`, `2` | `CardsDrawn`, `CardPicked` |
| Game | `Sfx_Wave_Start`, `Sfx_Wave_Cleared`, `Sfx_Tower_Hit_1` à `3`, `Sfx_Tower_Danger`, `Sfx_Game_Over` (`Sfx_Tower_Damage_Level_Passed` : pas encore branché) | `PhaseChanged`, `WaveCleared`, `DamageTaken` de la tour |
| Defenses | `Sfx_Defense_Build_1` à `3` (aussi mur touché), `Sfx_Defense_Cancel`, `Sfx_Cannon_Shot`, `Sfx_Archer_Shot`, `Sfx_Wizard_Shot`, `Sfx_Explosion` (aussi sapeur et boule de feu), `Sfx_Laser_Shot`, `Sfx_Spikes_Hit_1` à `3`, `Sfx_Wall_Break` | `DefenseBuilt`, `BuildCancelled`, `Attacked`, `DamageTaken`, `Died` |
| Enemies | `Sfx_Enemy_Hit_1` à `5`, `Sfx_Enemy_Death_1` à `3`, `Sfx_Boss_Death` (nécromancienne), `Sfx_Ex_Defeated` (ex de la sorcière), `Sfx_Necro_Summon` | `DamageTaken`, `Died`, `Summoned` |
| Weapons | `Sfx_Weapon_<Arme>` (une par arme ; `MagicWand_1` à `5`, `MagicSword_1`, `2`), `Sfx_Weapon_MagicBook` / `_Loop` / `_End`, `Sfx_Weapon_Tornado` / `_Loop` / `_End`, `Sfx_Weapon_Pickup`, `Sfx_Weapon_Switch` | `Attacked` de chaque arme, apparition et disparition des effets, `WeaponAdded`, `ActiveWeaponChanged` |

**Effets à durée variable** (trou noir `Effect_MagicBook`, tornade `Effect_Tornado`) : un son de début (Appear d'un `SfxOnEvents`), une Audio Source sur le prefab de l'effet qui joue la boucle (`…_Loop`, Loop et Play On Awake cochés, Output = SFX, volume 0,6) et s'arrête avec l'objet quelle que soit sa durée, puis un son de fin (Disappear). Les boucles sont faites pour se raccorder sans clic : les recouper change ce raccord.

**Pièges** : un son qui commence par un silence part en retard : couper le silence du début (CapCut, Effet > Tronquer le silence) et réexporter avec le même nom et la même extension, pour garder le `.meta` et les références.

**Pièges** (remplacer un son) : écraser le fichier dans l'explorateur, avec le même nom et la même extension. Supprimer l'ancien puis importer le nouveau crée un nouveau `.meta` (nouvel identifiant) : toutes les références au son sont perdues et il faut le reglisser partout.

**Tester** : dans `Test_Game`, poser le prefab `GameAudio` sous `--- Managers ---` et relier `GameEventSfx`, puis jouer une partie : tirage (musique calme), survol et choix des cartes, pose et annulation, « Lancer la vague » (intro puis boucle sans trou), tirs des défenses et des armes, ennemis touchés et tués, sapeur, nécromancienne (invocation), boss, trou noir et tornade (début, boucle, fin), tour touchée puis en danger, fin de vague, menu pause (les boutons sonnent, jeu figé), victoire et défaite.
