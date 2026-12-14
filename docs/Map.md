# Map unique (SCRUM-138)

Design de l'unique carte du jeu. Ce document sert de référence pour la construction dans Unity (SCRUM-139), le décor (SCRUM-81) et la composition des vagues (SCRUM-141).

![Plan de la map](map_design.png)

---

## 1. Principe

- **Plateau** : 92 × 60 cases, dont une bordure cachée de 4 cases (apparition des ennemis). Zone visible et jouable : 84 × 52 cases. Tour au centre, base de 4 × 4 cases (cases 44 à 47 en x, 28 à 31 en z).
- **Repère** : les cases sont numérotées depuis le coin bas-gauche, x de 0 à 91 (colonnes), z de 0 à 59 (lignes). Le bas du plan (z petit) est le côté caméra.
- **Apparition de tous les côtés (SCRUM-141)** : les ennemis apparaissent n'importe où sur le bord du plateau, sud compris (voir Architecture §12, « Gestionnaire de vagues »). Le §3 décrit les trois entrées du design d'origine (ouest, est, nord).
- **Quatre goulets** : le centre est fermé par deux crêtes rocheuses (ouest et est) et une rivière (nord). On n'y entre que par un col de chaque côté et deux ponts sur la rivière. Les tours posées autour d'un goulet couvrent toute une entrée.
- **Ponts et cols non constructibles** : on ne peut pas y poser de mur, ils restent toujours ouverts. Un mur posé ailleurs force un détour mais ne ferme jamais une entrée.
- **Le nord arrive plus tard** : les ennemis du nord font le détour par un pont (63 cases contre 42 pour l'ouest et l'est). Utile pour décaler les groupes d'une vague mélangée.
- **Plaine du sud** : grande zone libre côté caméra, où la sorcière se déplace et où passent peu d'ennemis.
- **Obstacles de la plaine** : deux gros rochers au nord de la tour, une mare, un bosquet et deux tas de cailloux. Ils cassent les lignes droites et laissent de la place aux défenses.

## 2. Zones bloquées

À saisir dans l'Inspector de la grille (`GridComponent`, *Blocked Zones*, SCRUM-180). Position = case du coin bas-gauche (x, z), taille en cases. Aucune zone ne se superpose.

| Zone | Rôle | Position (x, z) | Taille | Type |
|---|---|---|---|---|
| Rivière O1 | Rivière | (4, 44) | 12 × 3 | Impassable |
| Rivière O2 | Rivière | (20, 44) | 11 × 3 | Impassable |
| Rivière C | Rivière | (31, 42) | 30 × 3 | Impassable |
| Rivière E1 | Rivière | (61, 44) | 11 × 3 | Impassable |
| Rivière E2 | Rivière | (76, 44) | 12 × 3 | Impassable |
| Pont ouest | Pont | (16, 44) | 4 × 3 | NotBuildable |
| Pont est | Pont | (72, 44) | 4 × 3 | NotBuildable |
| Crête ouest bas | Rochers | (14, 4) | 3 × 21 | Impassable |
| Crête ouest haut | Rochers | (14, 33) | 3 × 11 | Impassable |
| Col ouest | Col | (14, 25) | 3 × 8 | NotBuildable |
| Crête est bas | Rochers | (75, 4) | 3 × 21 | Impassable |
| Crête est haut | Rochers | (75, 33) | 3 × 11 | Impassable |
| Col est | Col | (75, 25) | 3 × 8 | NotBuildable |
| Gros rocher nord-ouest | Rochers | (32, 35) | 4 × 3 | Impassable |
| Gros rocher nord-est | Rochers | (56, 35) | 4 × 3 | Impassable |
| Mare | Mare | (63, 8) | 7 × 5 | Impassable |
| Bosquet | Arbres | (22, 9) | 4 × 4 | Impassable |
| Cailloux ouest | Cailloux | (28, 20) | 3 × 3 | NotBuildable |
| Cailloux est | Cailloux | (61, 22) | 3 × 3 | NotBuildable |

## 3. Entrées des ennemis (design d'origine, remplacé par l'apparition sur tout le bord, SCRUM-141)

Points d'apparition du gestionnaire de vagues (`WaveManager`, *Spawn Points*), dans la bordure cachée. Position monde = case − (46, 30) + 0,5.

| Entrée | Case (x, z) | Position monde (x, y, z) |
|---|---|---|
| Ouest | (1, 29) | (-44.5, 0, -0.5) |
| Est | (90, 29) | (44.5, 0, -0.5) |
| Nord | (46, 58) | (0.5, 0, 28.5) |

## 4. Vérification des chemins

Calculée avec la même règle que `EnemyPathfinder` (8 directions, diagonale à 1,41, pas de passage en coin entre deux cases bloquées), sans défense posée :

- Ouest : 42 cases, par le col ouest. Est : 42 cases, par le col est. Nord : 63 cases, par un des deux ponts (même longueur).
- Les trois entrées mènent à la tour. Aucune case jouable n'est isolée.
- 3767 cases constructibles sur 4368 cases jouables.

## 5. Pour la suite

- **SCRUM-139 (construction)** : fait dans `Test_Tristan` (la scène de jeu `SampleScene` est encore vide). Zones du §2 saisies dans la grille, points d'apparition du §3 placés sous `EnemySpawner`, et sol `MapGround` : le sprite `Sprites/Map_Ground` (le plan sans texte, 16 px par case, 1472 × 960 px), posé à plat sur le sol (rotation X 90°, Y = 0,02, *Order in Layer* −100, pour passer sous les ennemis et les défenses). À reporter dans la scène de jeu quand elle sera montée.
- **SCRUM-81 (décor)** : le sol `Map_Ground` est le décor définitif de la map, peint d'après le plan (Conventions §11 : décor peint sur le sol, le moins de sprites possible). Pas de post-processing (abandonné). Si un élément qui bloque bouge, mettre à jour le §2 et l'image du sol ensemble.
- **SCRUM-141 (vagues)** : les ennemis rapides (serpents, araignées, sapeurs) par l'ouest et l'est arrivent vite ; le nord sert à décaler une partie de la vague. Fait : voir Architecture §12, « Progression des 20 manches ». Finalement, chaque groupe apparaît à un endroit tiré au hasard sur tout le bord, sud compris : les ennemis du sud entrent directement dans la plaine du sud, sans passer par un col ni un pont.
