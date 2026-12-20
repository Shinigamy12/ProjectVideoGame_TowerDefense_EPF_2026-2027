# Map unique

Design de l'unique carte du jeu. Ce document sert de référence pour le décor, les zones bloquées de la grille et la composition des vagues.

![Plan de la map](map_design.png)

Le plan ci-dessus montre la grille, les cases bloquées (brun : infranchissable, jaune : non constructible) et le chemin le plus court vers la tour depuis quelques points du bord (rose, longueur en cases). Il est produit par le générateur de la map (§5).

---

## 1. Principe

- **Plateau** : 92 × 60 cases, dont une bordure cachée de 4 cases (apparition des ennemis). Zone visible et jouable : 84 × 52 cases. Tour au centre, base de 4 × 4 cases (cases 44 à 47 en x, 28 à 31 en z), sur une place pavée.
- **Repère** : les cases sont numérotées depuis le coin bas-gauche, x de 0 à 91 (colonnes), z de 0 à 59 (lignes). Le bas du plan (z petit) est le côté caméra. Position monde d'une case = case − (46, 30) + 0,5.
- **Apparition de tous les côtés** : les ennemis apparaissent n'importe où sur le bord du plateau, sud compris (voir [Vagues, « Gestionnaire de vagues »](architecture/Waves.md#gestionnaire-de-vagues)).
- **Formes libres** : le décor (rivière, falaises, bois…) est dessiné en formes libres. Une case est bloquée si la forme couvre son centre ; à l'écran on voit la forme, la grille la suit en escalier.
- **Le nord fermé par la rivière** : une rivière serpente d'ouest en est dans le nord, avec un affluent qui descend du bord nord. On la traverse par 3 ponts.
- **Deux falaises** : à l'ouest et à l'est, des falaises irrégulières montent jusqu'à la rivière. Chacune est coupée par 2 cols.
- **Ponts et cols non constructibles** : on ne peut pas y poser de mur, ils restent toujours ouverts. Un mur posé ailleurs force un détour mais ne ferme jamais un passage.
- **Plaine du sud** : grande zone libre côté caméra, où la sorcière se déplace. Les ennemis du sud y entrent directement.
- **Obstacles de la plaine** : 7 rochers, une mare, des bosquets, 3 tas de gravier. Ils cassent les lignes droites et laissent de la place aux défenses.

## 2. Éléments et zones bloquées

| Élément | Où | Type de ses cases |
|---|---|---|
| Rivière et affluent | Nord, d'ouest en est ; l'affluent descend du bord nord vers x = 53 | Infranchissable |
| 3 ponts | Sur la rivière, vers x = 15, 34 et 77 | Non constructible |
| Falaise ouest | x ≈ 13 à 18, de la rivière (z ≈ 42) au sud (z ≈ 5) | Infranchissable |
| Cols ouest | z ≈ 31 à 36 et z ≈ 17 à 23 | Non constructible |
| Falaise est | x ≈ 74 à 80, de la rivière (z ≈ 42) au sud (z ≈ 5) | Infranchissable |
| Cols est | z ≈ 23 à 30 et z ≈ 11 à 17 | Non constructible |
| Rochers | 2 au nord de la tour (vers (33, 37) et (58, 36)), 5 épars | Infranchissable |
| Mare | Vers (65, 10), au pied de la falaise est | Infranchissable |
| Bois et bosquets | Forêt au nord-est, bois au nord, au nord-ouest, à l'ouest et à l'est, bosquets au sud et dans les coins | Infranchissable |
| Tas de gravier | Vers (29, 21), (62, 23) et (46, 40) | Non constructible |

Purement décoratifs (on peut construire dessus) : sentiers de terre des cols vers la tour, place pavée, plages de sable le long de l'eau, buissons, feuilles mortes, champignons, cailloux.

**Zones de la grille** : 191 zones rectangulaires (`GridComponent`, *Blocked Zones*), produites par le générateur (§5) et saisies dans les scènes `Game`, `Test_Game` et `Tutorial`. Elles ne se superposent pas. On ne les modifie pas à la main : on change le plan dans le générateur, puis on réexporte.

**Chiffres** : 4 368 cases jouables, dont 769 infranchissables, 199 non constructibles et 3 384 constructibles.

## 3. Chemins

Calculés avec la même règle que `EnemyPathfinder` (8 directions, diagonale à 1,41, pas de passage en coin entre deux cases bloquées), sans défense posée. Longueur du chemin le plus court jusqu'à la tour :

| Départ (case du bord) | Longueur | Par |
|---|---|---|
| Ouest (1, 29) | 44 cases | un col ouest |
| Est (90, 29) | 43 cases | un col est |
| Nord (46, 58) | 40 cases | le pont central |
| Nord-ouest (10, 58) | 48 cases | le pont ouest |
| Nord-est (80, 58) | 49 cases | le pont est |
| Coins sud (1, 3) et (90, 3) | 55 cases | le bout sud des falaises |
| Sud (46, 1) | 27 cases | la plaine |

- Toutes les cases franchissables mènent à la tour : aucune poche fermée.
- Les ennemis du nord, de l'ouest et de l'est passent obligatoirement par un pont ou un col : les tours posées autour couvrent tout un passage.

## 4. Construction dans Unity

- **Sol** `MapGround` : le sprite `Sprites/Map_Ground_V2` (5 888 × 3 840 px, 64 px par case comme les sprites des ennemis et des défenses, *Max Size* 8192), posé à plat sur le sol (rotation X 90°, Y = 0,02, *Order in Layer* −100, pour passer sous les ennemis et les défenses). Même taille dans le monde que l'ancien sol (92 × 60 unités) : rien d'autre à régler.
- **Décor** : ambiance d'automne (arbres orange, rouges, jaunes et bruns, herbe orangée avec des plaques sèches plus vives, sentiers et cols en terre brune pour rester lisibles, feuilles mortes au sol et sur l'eau, champignons). Tout est peint sur ce sol, dans le style crayonné des sprites (contour encré, hachures, ombres portées vers le bas à droite), sans sprite de décor ([Conventions, section 11](Conventions.md#11-zones-bloquées)). Pas de post-processing.
- **Ancien sol** : `Sprites/Map_Ground` (plan en aplats, 16 px par case) reste dans le projet, mais ses zones bloquées ne correspondent plus à la grille.

## 5. Modifier la map : le générateur

Le plan, la peinture et les zones viennent de scripts Python dans `Tools/MapGenerator` (hors de `Assets` : Unity les ignore). Ils demandent Python 3 avec `numpy`, `opencv-python`, `shapely` et `cairocffi` (`requirements.txt`).

- `layout.py` : le plan. Chaque élément est une forme en cases (rivière et affluent : courbes à largeur variable ; falaises ; cols ; ponts placés sur la rivière ; rochers ; mare ; arbres ; gravier ; sentiers). Il convertit les formes en cases, les cases en rectangles, et calcule les chemins. `python layout.py` affiche le nombre de zones, les cases inaccessibles (doit être 0) et les longueurs de chemin.
- `plan.py` : écrit `plan_v2.png`, le plan du haut de ce document.
- `paint.py` : peint le sol. Les couleurs d'automne sont regroupées en haut des fonctions (`AUTUMN` pour les feuillages, `LEAF_COLORS` pour les feuilles mortes, textures de l'herbe dans `paint_ground`). `python paint.py 0 0 92 60 Map_Ground_V2.png` pour la map entière (environ 15 s), ou une fenêtre en cases pour essayer un réglage.
- `export_zones.py` : écrit `zones.json`, la liste des zones (position, taille, type) à saisir dans la grille des trois scènes.

**Après un changement du plan** : relancer `layout.py` (0 case inaccessible), `plan.py`, `paint.py` et `export_zones.py`, remplacer `Sprites/Map_Ground_V2.png` et `docs/map_design.png`, saisir les nouvelles zones dans `Game`, `Test_Game` et `Tutorial`, et mettre à jour ce document. L'image du sol et les zones doivent toujours changer ensemble.
