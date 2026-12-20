# Équilibrage

Les vraies valeurs sont dans les ScriptableObjects (`ScriptableObjects/Buildings`, `ScriptableObjects/Enemies`, `ScriptableObjects/Waves`, `ScriptableObjects/Cards`). Ce document les recopie pour discuter de l'équilibrage : après un changement dans un asset, mettre à jour le tableau ici.

## Bâtiments

Assets `BuildingData` ([Défenses](architecture/Defenses.md#types-de-bâtiments-en-données)) :

| Asset | Empreinte | Dégâts | Cadence | Portée | Autre |
|---|---|---|---|---|---|
| `Building_Cannon` | 3 × 3 | 24 | 1,5 s | 8 | |
| `Building_Archer` | 3 × 3 | 10 | 0,6 s | 12 | |
| `Building_Wizard` | 3 × 3 | 14 | 1,5 s | 8 | explosion de 1,5 case (sur `Projectile_Wizard`) |
| `Building_Laser` | 3 × 3 | 30 | 3 s | 120 (tout le plateau) | 20 cibles par salve (sur `LaserShooter`) |
| `Building_Spikes` | 3 × 3 | 3 | 0,5 s | — | visuel agrandi × 1,5 |
| `Building_Bomb` | 2 × 2 | 40 | 5 s (réapparition de la bombe) | — | explosion de 2 cases (sur `BombTrap`) |
| `Building_Wall` | 1 × 1 | — | — | — | bloque, 100 PV |

Dégâts des tours canon, archer et sorcier augmentés d'environ 20 %. La portée « illimitée » de la tour laser est une portée de 120 : aucune distance du plateau (92 × 60) ne la dépasse.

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
| **Ex de la sorcière** (boss, vague 20) | 1,5 | 6000 | 4 | 150 | Voir [Ex de la sorcière](architecture/Enemies.md#ex-de-la-sorcière) |

## Progression des 20 manches

Assets `Wave_01` à `Wave_20` ([Vagues](architecture/Waves.md#progression-des-20-manches)). Beaucoup d'ennemis : 20 de deux types à la manche 1, 300 et le boss à la manche 20. Difficulté voulue : facile de 1 à 5, montée plus rapide de 5 à 10, une run moyenne souffre de 10 à 15, difficile sans une bonne run de 15 à 20 (nombre d'ennemis des manches 15 à 20 réduit de 20 à 40 %). Les PV totaux (sans les invocations des boss) servent de repère. Valeurs à équilibrer.

G gobelin, S serpent, B blob, K squelette, P araignée, A sapeur, X araignée géante, T troll.

| Manche | Composition | Ennemis | PV totaux |
|---|---|---|---|
| 1 | G12 S8 | 20 | 500 |
| 2 | G7 S16 | 23 | 575 |
| 3 | G14 S8 B2 (premiers blobs) | 24 | 790 |
| 4 | S16 B2 G10 | 28 | 890 |
| **5** | **Araignée géante** S26 B2 | 29 | 1 190 |
| 6 | G40 B4 A3 (premiers sapeurs) | 47 | 1 510 |
| 7 | P15 S28 B4 (premières araignées) | 47 | 2 080 |
| 8 | B16 G35 A6 | 57 | 2 855 |
| 9 | S40 P25 B12 A8 | 85 | 4 020 |
| **10** | **Nécromancienne** G50 S30 P15 | 96 | 5 900 |
| 11 | K20 B20 G40 (premiers squelettes) | 80 | 7 000 |
| 12 | P70 S80 A15 X6 | 171 | 8 150 |
| 13 | G120 B35 K20 A10 | 185 | 10 900 |
| 14 | K40 P50 S80 X5 A20 | 195 | 13 900 |
| **15** | **Troll** B48 G113 S60 K19 A16 | 257 | 14 265 |
| 16 | P82 X11 S104 K30 | 227 | 16 220 |
| 17 | T6 B56 G105 A21 K30 | 218 | 18 555 |
| 18 | S140 P78 X12 A25 K32 T4 | 291 | 20 190 |
| 19 | G108 B60 K48 T8 X8 A18 | 250 | 25 920 |
| **20** | **Ex de la sorcière** G72 S79 P48 B36 K30 T9 X9 A18 | 302 | 30 655 |
