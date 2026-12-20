# Équilibrage

Les vraies valeurs sont dans les ScriptableObjects (`ScriptableObjects/Buildings`, `ScriptableObjects/Enemies`, `ScriptableObjects/Waves`, `ScriptableObjects/Cards`) et, pour les armes, dans leurs prefabs (`Prefabs/Weapons`). Ce document les recopie pour discuter de l'équilibrage : après un changement dans un asset, mettre à jour le tableau ici.

## Bâtiments

Assets `BuildingData` ([Défenses](architecture/Defenses.md#types-de-bâtiments-en-données)) :

| Asset | Empreinte | Dégâts | Cadence | Portée | Autre |
|---|---|---|---|---|---|
| `Building_Cannon` | 3 × 3 | 40 | 1,5 s | 8 | |
| `Building_Archer` | 3 × 3 | 14 | 0,6 s | 12 | |
| `Building_Wizard` | 3 × 3 | 30 | 1,5 s | 8 | explosion de 2 cases (sur `Projectile_Wizard`) |
| `Building_Laser` | 3 × 3 | 30 | 6 s | 120 (tout le plateau) | 10 cibles par salve (sur `LaserShooter`) ; carte à partir de la manche 10, une seule par partie (Max Owned 1 sur `Card_Building_Laser`) |
| `Building_Spikes` | 3 × 3 | 8 | 0,5 s | — | visuel agrandi × 1,5 |
| `Building_Bomb` | 2 × 2 | 40 | 5 s (réapparition de la bombe) | — | explosion de 2 cases (sur `BombTrap`) |
| `Building_Wall` | 1 × 1 | — | — | — | bloque, 100 PV |

Dégâts par seconde visés : canon (~27) > archer (~23) > sorcier (20 par ennemi, mais en zone). Pics : 16 par seconde à chaque ennemi dessus. La portée « illimitée » de la tour laser est une portée de 120 : aucune distance du plateau (92 × 60) ne la dépasse.

## Armes

Prefabs `Weapon_<Nom>` ([Armes](architecture/Weapons.md)) : dégâts et cooldown dans leur `AttackComponent`, zone sur le composant de l'arme (ou sur le prefab du tir). Distances en cases.

| Prefab | Dégâts | Cooldown | Zone, portée | Stats améliorables |
|---|---|---|---|---|
| `Weapon_MagicWand` | 15 | 0,4 s | tir de vitesse 15, s'arrête au premier ennemi | dégâts, cadence, nombre de tirs (éventail de 10°), vitesse du tir |
| `Weapon_DesertEagle` | 40 | 1,5 s | balle de vitesse 40, traverse 5 ennemis, 120 de portée | dégâts, cadence, nombre de balles (éventail de 10°), vitesse du tir |
| `Weapon_Fireball` | 25 | 1 s | boule de vitesse 12, explosion de 2 de rayon | dégâts, cadence, rayon d'explosion, nombre de boules (éventail de 15°), vitesse du tir |
| `Weapon_IceAxe` | 30 | 1,5 s | cercle de 3,5 de rayon autour de la sorcière | dégâts, cadence, rayon |
| `Weapon_ElectricMace` | 50 | 1,8 s | cercle de 2,2 de rayon, à 2 de la sorcière | dégâts, cadence, rayon |
| `Weapon_MagicSword` | 30 | 1 s | cône de 120°, 2,5 de long | dégâts, cadence, longueur |
| `Weapon_MagicStaff` | 120 | 8 s | rayon de 120 × 6 | dégâts, cadence, largeur |
| `Weapon_MagicBook` | 20 par salve (toutes les 0,5 s) | 9 s | trou noir de 4 de rayon pendant 5 s | dégâts, cadence, rayon |
| `Weapon_Tornado` | — | 10 s | attire les ennemis dans 4,5 de rayon pendant 2 s | cadence, rayon |
| `Weapon_InfinityGauntlet` | — | 45 s | tue la moitié des ennemis en vie, sauf les boss | cadence |

Variations de la baguette (multiplicateurs de ses dégâts et de son cooldown) : foudre × 0,5 et × 0,25, lumière × 0,3 et × 0,25, ombre × 1 et × 4, eau × 1,5 et × 2,5. Le nombre de tirs s'applique à toutes : éclairs, vagues, zones d'ombre ou rayons de lumière en éventail de 10° ([Variations de la baguette](architecture/Weapons.md#variations-de-la-baguette)). Une carte d'amélioration donne +10 % (commune) à +50 % (légendaire) par stat, ou +1 tir pour le nombre de tirs.

## Ennemis

Assets `EnemyData` ([Ennemis](architecture/Enemies.md#types-dennemis-en-données)). Les valeurs sont des valeurs de départ, réglées dans les données des ennemis et équilibrées plus tard.

| Ennemi | Vitesse (cases/s) | PV | Délai entre 2 attaques (s) | Dégâts | Particularité |
|---|---|---|---|---|---|
| Gobelin | 3 | 25 | 1 | 5 | Arrive seul |
| Serpent | 4 | 25 | 1 | 5 | Arrive en groupe |
| Blob | 1,5 | 120 | 2 | 10 | — |
| Squelette | 1,5 | 180 | 2 | 25 | Invoqué par la nécromancienne |
| Araignée | 4 | 60 | 1 | 15 | Invoquée par l'ex de la sorcière |
| Sapeur | 4 | 10 | — | 50 (explosion sur la tour) | Voir [Sapeur](architecture/Enemies.md#sapeur) |
| **Araignée géante** (gros mob, vague 5) | 4 | 300 | 1 | 15 | Version renforcée de l'araignée |
| **Troll** (gros mob, vague 15) | 1,5 | 600 | 2 | 50 | Invoqué ensuite par l'ex de la sorcière |
| **Nécromancienne** (boss, vague 10) | 1 | 2000 | — | — | N'attaque pas, plus lente que ses squelettes. Voir [Nécromancienne](architecture/Enemies.md#nécromancienne) |
| **Ex de la sorcière** (boss, vague 20) | 1 | 6000 | 4 | 150 | Voir [Ex de la sorcière](architecture/Enemies.md#ex-de-la-sorcière) |

## Progression des 20 manches

Assets `Wave_01` à `Wave_20` ([Vagues](architecture/Waves.md#progression-des-20-manches)). Beaucoup d'ennemis : 13 de deux types à la manche 1, 300 et le boss à la manche 20. Difficulté voulue : facile de 1 à 5 (manches 1 à 3 très légères), montée plus rapide de 5 à 10, une run moyenne souffre de 10 à 15, difficile sans une bonne run de 15 à 20 (nombre d'ennemis des manches 15 à 20 réduit de 20 à 40 %). Chaque type normal est vu avant sa version renforcée : araignées à la manche 4 avant l'araignée géante (5), squelettes à la manche 8 avant la nécromancienne (10). Les PV totaux (boss compris, sans ses invocations) servent de repère. Valeurs à équilibrer.

G gobelin, S serpent, B blob, K squelette, P araignée, A sapeur, X araignée géante, T troll.

| Manche | Composition | Ennemis | PV totaux |
|---|---|---|---|
| 1 | G8 S5 | 13 | 325 |
| 2 | G5 S10 | 15 | 375 |
| 3 | G10 S5 B2 (premiers blobs) | 17 | 615 |
| 4 | S16 B2 G10 P4 (premières araignées) | 32 | 1 130 |
| **5** | **Araignée géante** S26 B2 | 29 | 1 190 |
| 6 | G52 B6 A4 (premiers sapeurs) | 62 | 2 060 |
| 7 | P19 S36 B6 | 61 | 2 760 |
| 8 | B20 G46 A8 K5 (premiers squelettes) | 79 | 4 530 |
| 9 | S50 P33 B16 A10 K8 | 117 | 6 690 |
| **10** | **Nécromancienne** G65 S38 P19 | 123 | 5 715 |
| 11 | K26 B26 G52 | 104 | 9 100 |
| 12 | P91 S100 A19 X8 | 218 | 10 550 |
| 13 | G120 B35 K20 A10 | 185 | 10 900 |
| 14 | K40 P50 S80 X5 A20 | 195 | 13 900 |
| **15** | **Troll** B48 G113 S60 K19 A16 | 257 | 14 265 |
| 16 | P82 X11 S104 K30 | 227 | 16 220 |
| 17 | T6 B56 G105 A21 K30 | 218 | 18 555 |
| 18 | S140 P78 X12 A25 K32 T4 | 291 | 20 190 |
| 19 | G108 B60 K48 T8 X8 A18 | 250 | 25 920 |
| **20** | **Ex de la sorcière** G72 S79 P48 B36 K30 T9 X9 A18 | 302 | 30 655 |
