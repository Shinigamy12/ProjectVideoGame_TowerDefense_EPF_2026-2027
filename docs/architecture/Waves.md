# Vagues

Le code est dans `Scripts/Enemies`, les données dans `ScriptableObjects/Waves`. Les ennemis eux-mêmes sont décrits dans [Ennemis](Enemies.md).

## Vagues en données

**Rôle** : `WaveData` (ScriptableObject, menu Create > Enemies > Wave Data, code dans `Scripts/Enemies`), un asset par vague dans `ScriptableObjects/Waves`, nommé `Wave_<numéro>` (les vagues du tutoriel : `Wave_Tuto_<numéro>`). Il décrit la composition d'une vague sans rien faire apparaître : c'est le gestionnaire de vagues qui le lit.

**API publique** :
- **À lire** : `TotalEnemyCount` (ennemis prévus, sans les invocations) ; `WaveGroup.LastSpawnTime` (moment où apparaît le dernier ennemi du groupe).
- **Pas dans les données** : l'endroit d'apparition, tiré au hasard par le gestionnaire de vagues, et la liste des vagues par manche (réglée sur le gestionnaire de vagues).

**Réglages** : **Groupes** (`Groups`, liste de `WaveGroup`) : un groupe = des ennemis du même type. Champs : le type (`Enemy`, un `EnemyData`), le nombre (`Count`, au moins 1), le délai avant le premier ennemi depuis le début de la vague (`StartDelay`, en secondes) et le délai entre deux ennemis du groupe (`SpawnInterval`, en secondes ; 0 = tout le groupe arrive en même temps, comme les serpents) et le regroupement (`IsGrouped` : coché, tout le groupe arrive du même endroit du bord, comme les serpents ; décoché, chaque ennemi arrive d'un endroit différent, comme les gobelins). Les groupes démarrent chacun à leur délai : ils peuvent se chevaucher.

**Pièges** : **Vérification** : un groupe sans type d'ennemi écrit un avertissement dans la console.

**Tester** : **Exemple et test** : `Wave_01` à `Wave_20`. Clic droit sur l'asset dans l'inspector > « Afficher la composition » écrit chaque groupe et le moment de la dernière apparition dans la console.

## Gestionnaire de vagues

**Rôle** : `WaveManager` (code dans `Scripts/Enemies`), objet unique de la scène, sans Singleton.

**API publique** :
- **Début** : à `PhaseChanged` vers `WaveDefense`, il lance la vague de `CurrentRound`, une image plus tard. Chaque groupe suit son `StartDelay` et son `SpawnInterval` avec le temps du jeu : la pause et le choix des cartes figent les apparitions.
- **Apparition** : pas de point d'apparition fixe. Chaque groupe groupé (`IsGrouped`) tire une case au hasard sur le bord du plateau, sur les quatre côtés (chaque case du pourtour a la même chance), dans les `Spawn Band Width` cases les plus au bord de la bordure cachée, d'où un chemin mène à la tour (`HasPath`) ou, si la tour est entièrement murée, à un mur (`HasPathToWall`) : les ennemis apparaissent alors quand même au bord et vont casser le mur le plus proche ([Enemies, « Chemin bloqué »](Enemies.md#chemin-bloqué--attaque-du-mur-le-plus-proche)). Ses ennemis apparaissent dans un rayon de `Group Spread` cases autour. Un groupe non groupé tire une case pour chaque ennemi. Deux groupes d'une même vague arrivent donc de deux endroits différents, et le tirage change à chaque partie. **Côté sud (caméra)** : seulement sur la dernière rangée, et le groupe s'étale le long du bord sans remonter ([Conventions, section 10](../Conventions.md#10-plateau-et-caméra)). Si aucune case ne convient après 30 essais : avertissement, apparition sur l'objet `WaveManager`.
- **Manche sans vague** : une manche au-delà de la liste reprend la dernière vague, avec un avertissement. Liste vide : la vague se termine sans ennemi.
- **Création d'un ennemi** : `Instantiate` du prefab du type (`data.Prefab`), `SetData`, puis `Initialize(pathfinder)` (voir [« Ennemi, PV et mort »](Enemies.md#ennemi-pv-et-mort)).
- **Comptage** : il s'abonne au `Died` de chaque ennemi créé, et au `Summoned` des boss qui invoquent (`EnemySummoner` : nécromancienne, ex de la sorcière) pour compter aussi leurs invocations. À chaque mort, il émet `EnemyKilled`.
- **Fin** : quand tous les ennemis de la vague sont apparus et qu'aucun n'est plus en vie, il émet `WaveCleared` puis appelle `EndWave()`.
- **Sortie de phase** (raccourci F11, défaite) : les apparitions s'arrêtent, les ennemis déjà là restent.
- **À lire** : `IsWaveRunning`, `AliveCount`.

**Réglages** : le calcul du chemin (`EnemyPathfinder`), la grille (`GridComponent`), la largeur de la bande d'apparition (`Spawn Band Width`, 2 cases) et l'étalement d'un groupe (`Group Spread`, 1,5 case) et la liste des vagues (`WaveData`, l'élément 0 est la manche 1).

**Tester** : **Exemple et test** : dans `Test_Bastien` (objet `WaveManager`, avec la grille et `Wave_01` à `Wave_20`), en mode Play : F11 jusqu'à la vague, les ennemis apparaissent ; clic droit sur le composant > « Test : tuer les ennemis en vie » termine la vague et passe à la manche suivante. Clic droit > « Afficher la progression » écrit pour chaque manche le nombre d'ennemis, le total de leurs PV et le moment de la dernière apparition.

## Progression des 20 manches

**Rôle** : assets `Wave_01` à `Wave_20`, une vague par manche. La composition de chaque manche et la difficulté voulue sont dans [Équilibrage](../Equilibrage.md#progression-des-20-manches).

- **Chaque vague est différente** : elle ne contient qu'une partie des types (aucun type n'est présent partout, les gobelins disparaissent de certaines vagues à partir de la 5) . Le nombre d'ennemis varie d'une vague à l'autre (une vague de gros ennemis en a moins), mais les PV totaux augmentent toujours.
- **Rythme** : les apparitions s'étalent sur environ 5 s à la manche 1 et 31 s à la manche 20 (délais divisés par 3). La seconde moitié de chaque vague est resserrée (temps après le milieu × 0,6) : les derniers groupes suivent de près, on n'attend pas longtemps un dernier groupe. Chaque type est réparti en 1 à 3 groupes, avec des départs décalés : chaque groupe arrive d'un endroit différent du bord. Gobelins et sapeurs ne sont pas groupés (chacun arrive d'ailleurs) ; tous les autres types arrivent groupés. Les serpents arrivent par paquets de 10 au plus, ensemble. Les sapeurs arrivent après le premier tiers de la vague. Les types lents (blobs, squelettes, trolls, boss) apparaissent en début de vague, plus serrés : ils ont fini d'apparaître assez tôt pour atteindre la tour à peu près en même temps que les derniers rapides (environ 40 cases de trajet), au lieu d'arriver seuls longtemps après.
- **Performances** : jusqu'à 560 ennemis en vie avant l'équilibrage (environ 350 depuis) aux dernières manches. La séparation des ennemis, qui coûtait 71 ms par image à ce nombre, passe par une grille de voisinage (voir [« Écart entre les ennemis »](Enemies.md#écart-entre-les-ennemis)).
