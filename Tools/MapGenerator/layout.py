"""Plan de la map V2 : formes libres (en cases), conversion en cases bloquées, zones rectangulaires, chemins."""
import heapq, math
import numpy as np
from shapely.geometry import LineString, Polygon, Point
from shapely.ops import unary_union
from shapely import affinity

W, H, BORDER = 92, 60, 4
TOWER = (44, 28, 4)  # x, z, taille
FREE, NOTBUILD, IMPASS = 0, 1, 2

rng = np.random.default_rng(7)

def catmull(points, n=16):
    pts = [points[0]] + list(points) + [points[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = map(np.array, pts[i - 1:i + 3])
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(np.array(points[-1]))
    return np.array(out)

def ribbon(points, widths, n=16):
    """Bande de largeur variable le long d'une courbe lisse."""
    c = catmull(points, n)
    w = np.interp(np.linspace(0, 1, len(c)), np.linspace(0, 1, len(widths)), widths)
    d = np.gradient(c, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]
    nrm = np.stack([-d[:, 1], d[:, 0]], 1)
    left = c + nrm * (w / 2)[:, None]; right = c - nrm * (w / 2)[:, None]
    return Polygon(np.vstack([left, right[::-1]])).buffer(0), c

def blob(cx, cz, rx, rz, wobble=0.18, n=40, seed=None, rot=0):
    r = np.random.default_rng(None if seed is None else abs(int(seed)))
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    k = 1 + wobble * (np.sin(3 * a + r.uniform(0, 6)) * 0.5 + np.sin(5 * a + r.uniform(0, 6)) * 0.3 + r.uniform(-0.3, 0.3, n) * 0.4)
    k = np.convolve(np.r_[k[-2:], k, k[:2]], np.ones(5) / 5, 'valid')
    p = Polygon(np.stack([cx + rx * k * np.cos(a), cz + rz * k * np.sin(a)], 1))
    return affinity.rotate(p, rot, origin=(cx, cz)) if rot else p

# ---------- Les éléments ----------

# Rivière : traverse le nord d'ouest en est, en méandres
RIVER_PTS = [(-2, 46.5), (6, 48.5), (13, 47.0), (19, 44.2), (26, 43.6), (33, 45.8), (39, 47.6), (45, 46.4),
             (51, 43.4), (58, 42.6), (64, 44.4), (70, 47.4), (77, 47.2), (84, 44.6), (94, 45.5)]
RIVER_W = [3.2, 3.0, 3.4, 3.6, 3.2, 3.0, 3.4, 3.8, 3.4, 3.2, 3.0, 3.4, 3.2, 3.0, 3.2]
river, river_line = ribbon(RIVER_PTS, RIVER_W)

# Affluent : descend du nord et rejoint la rivière
TRIB_PTS = [(55, 62), (56.5, 56.5), (54.5, 51.5), (53.6, 46.5), (53.0, 44.0)]
trib, trib_line = ribbon(TRIB_PTS, [2.0, 2.2, 2.4, 2.6, 3.0])
water = unary_union([river, trib]).buffer(0.8, quad_segs=12).buffer(-0.8, quad_segs=12)

def bridge_at(line, frac, length=4.6, width=3.4):
    """Pont perpendiculaire à la courbe, au point frac (0..1) de sa longueur."""
    ls = LineString(line)
    p = ls.interpolate(frac, normalized=True)
    q = ls.interpolate(min(frac + 0.01, 1), normalized=True)
    ang = math.degrees(math.atan2(q.y - p.y, q.x - p.x))
    rect = Polygon([(-width / 2, -length / 2), (width / 2, -length / 2), (width / 2, length / 2), (-width / 2, length / 2)])
    return affinity.translate(affinity.rotate(rect, ang), p.x, p.y), (p.x, p.y, ang)

BRIDGES = []
for frac in (0.18, 0.37, 0.82):
    poly, info = bridge_at(river_line, frac)
    BRIDGES.append((poly, info))
bridges = unary_union([b[0] for b in BRIDGES])

# Falaises : deux massifs irréguliers, chacun coupé par deux cols
def cliff(points, widths, seed):
    poly, line = ribbon(points, widths, n=10)
    r = np.random.default_rng(seed)
    bumps = [blob(x + r.uniform(-0.6, 0.6), z, r.uniform(1.6, 2.6), r.uniform(1.4, 2.2), 0.25, seed=int(r.integers(1e6))) for x, z in line[::5]]
    return unary_union([poly] + bumps).buffer(0.3).buffer(-0.3), line

cliff_w, cliff_w_line = cliff([(15.5, 41.5), (14.2, 36), (15.8, 30), (14.5, 24), (16.2, 17), (15.0, 11), (16.0, 6.5)], [3, 3.6, 3.2, 3.8, 3.4, 3.2, 2.6], 11)
cliff_e, cliff_e_line = cliff([(76.5, 41.0), (77.8, 35.5), (76.2, 29.5), (77.6, 23), (75.8, 17), (77.2, 11.5), (76.4, 6.5)], [3, 3.4, 3.8, 3.2, 3.6, 3.2, 2.6], 23)

def pass_cut(cx, cz, half=2.6, wide=5.5):
    # Entaille arrondie : le col s'ouvre en entonnoir des deux côtés de la falaise
    core = affinity.scale(Point(cx, cz).buffer(1), wide, half)
    return core

PASSES = [pass_cut(15.2, 33.5, 2.8), pass_cut(15.4, 20.0, 3.3), pass_cut(77.0, 26.5, 3.3), pass_cut(76.6, 14.0, 2.8)]
passes_raw = unary_union(PASSES)
cliffs = unary_union([cliff_w, cliff_e]).difference(passes_raw)
passes = passes_raw.intersection(unary_union([cliff_w, cliff_e]).buffer(0.6))

# Plaine : rochers, mare, bois, cailloux
ROCKS = [blob(33.5, 37.0, 2.3, 1.7, 0.22, seed=3, rot=15), blob(58.5, 36.5, 2.0, 1.6, 0.22, seed=5, rot=-20),
         blob(40.0, 14.0, 1.2, 1.0, 0.2, seed=9), blob(68.5, 31.5, 1.3, 1.1, 0.2, seed=13), blob(8.0, 26.0, 1.6, 1.3, 0.2, seed=17),
         blob(85.0, 20.0, 1.5, 1.2, 0.2, seed=19), blob(28.0, 52.5, 1.8, 1.4, 0.2, seed=21)]
rocks = unary_union(ROCKS)
pond = blob(65.5, 10.5, 4.0, 2.8, 0.14, seed=31, rot=-10)
TREES = [  # (x, z, rayon) : chaque arbre est un disque, les bois sont des groupes
    (22.5, 11.5, 1.5), (24.5, 12.8, 1.4), (23.2, 9.6, 1.3), (25.6, 10.4, 1.2),       # bosquet sud-ouest
    (53.5, 8.0, 1.3), (55.2, 9.2, 1.2),                                                 # petit bosquet sud
    (61.0, 52.5, 1.6), (63.4, 53.8, 1.5), (65.8, 52.8, 1.6), (62.6, 55.6, 1.4), (66.4, 55.4, 1.5), (68.6, 54.0, 1.4),  # forêt nord-est
    (9.0, 52.5, 1.5), (11.2, 54.0, 1.4), (7.6, 55.0, 1.3),                              # bois nord-ouest
    (86.0, 9.0, 1.4), (84.4, 7.4, 1.3),                                                 # coin sud-est
    (6.5, 10.0, 1.3), (8.3, 8.8, 1.2),                                                  # coin sud-ouest
    (35.5, 7.5, 1.4), (37.4, 6.4, 1.2), (34.2, 5.8, 1.1),                               # bosquet sud-centre
    (5.5, 38.5, 1.4), (7.2, 40.0, 1.3), (4.6, 41.2, 1.2),                               # bois ouest
    (87.0, 37.0, 1.4), (85.4, 38.6, 1.3), (87.6, 39.6, 1.2),                            # bois est
    (40.0, 54.0, 1.5), (42.2, 55.4, 1.4), (38.4, 56.0, 1.3), (44.0, 53.8, 1.2),         # bois nord
    (84.0, 53.5, 1.5), (86.4, 54.6, 1.4), (82.2, 55.6, 1.3),                            # bois nord-est
    (71.0, 37.5, 1.2), (72.4, 36.2, 1.0),                                               # bosquet est
    (20.0, 38.5, 1.2), (21.4, 37.2, 1.0),                                               # bosquet ouest
]
trees = unary_union([Point(x, z).buffer(r) for x, z, r in TREES])
GRAVEL = [blob(29.0, 21.5, 1.8, 1.5, 0.25, seed=41), blob(62.0, 23.0, 1.8, 1.5, 0.25, seed=43), blob(46.0, 40.0, 1.6, 1.2, 0.25, seed=47)]
gravel = unary_union(GRAVEL)

# Sentiers décoratifs : des ponts et des cols vers la tour
TRAILS = [
    [(15.2, 33.5), (22, 33.5), (30, 31.5), (38, 30.5), (44, 30)],
    [(15.4, 20.0), (22, 21.5), (30, 25.5), (38, 28.2), (44, 29)],
    [(77.0, 26.5), (70, 27.5), (60, 29.0), (52, 29.6), (48, 30)],
    [(76.6, 14.0), (70, 16.5), (61, 21.0), (53, 26.5), (48, 28.5)],
]

ELEMENTS = [  # (forme, type) : l'ordre compte, les derniers écrasent les premiers
    (water, IMPASS), (cliffs, IMPASS), (rocks, IMPASS), (pond, IMPASS), (trees, IMPASS),
    (gravel, NOTBUILD), (passes, NOTBUILD), (bridges, NOTBUILD),
]

def rasterize():
    grid = np.zeros((W, H), np.int8)
    for poly, kind in ELEMENTS:
        for x in range(W):
            for z in range(H):
                if poly.contains(Point(x + 0.5, z + 0.5)):
                    grid[x, z] = kind
    tx, tz, ts = TOWER
    assert not grid[tx - 2:tx + ts + 2, tz - 2:tz + ts + 2].any(), "zone sur la tour"
    return grid

def rectangles(grid):
    """Regroupe les cases bloquées en rectangles (par type) : passes horizontales puis fusion verticale."""
    rects = []
    done = np.zeros_like(grid, bool)
    for z in range(H):
        x = 0
        while x < W:
            k = grid[x, z]
            if k == FREE or done[x, z]:
                x += 1; continue
            x2 = x
            while x2 + 1 < W and grid[x2 + 1, z] == k and not done[x2 + 1, z]:
                x2 += 1
            z2 = z
            while z2 + 1 < H and all(grid[i, z2 + 1] == k and not done[i, z2 + 1] for i in range(x, x2 + 1)):
                z2 += 1
            done[x:x2 + 1, z:z2 + 1] = True
            rects.append((x, z, x2 - x + 1, z2 - z + 1, int(k)))
            x = x2 + 1
    return rects

def distances(grid, extra_blocked=None):
    """Distance de chaque case à la tour, avec la règle d'EnemyPathfinder."""
    walk = grid != IMPASS
    if extra_blocked is not None:
        walk &= ~extra_blocked
    tx, tz, ts = TOWER
    base = np.zeros_like(walk); base[tx:tx + ts, tz:tz + ts] = True
    dist = np.full((W, H), np.inf)
    pq = []
    for x in range(tx, tx + ts):
        for z in range(tz, tz + ts):
            dist[x, z] = 0; heapq.heappush(pq, (0.0, x, z))
    while pq:
        d, x, z = heapq.heappop(pq)
        if d > dist[x, z]: continue
        for dx in (-1, 0, 1):
            for dz in (-1, 0, 1):
                if not dx and not dz: continue
                nx, nz = x + dx, z + dz
                if not (0 <= nx < W and 0 <= nz < H) or not walk[nx, nz] or base[nx, nz]: continue
                if dx and dz and not (walk[x + dx, z] and walk[x, z + dz]): continue
                nd = d + (1.41421356 if dx and dz else 1.0)
                if nd < dist[nx, nz]:
                    dist[nx, nz] = nd; heapq.heappush(pq, (nd, nx, nz))
    return dist

if __name__ == '__main__':
    g = rasterize()
    r = rectangles(g)
    d = distances(g)
    walk = g != IMPASS
    unreachable = np.argwhere(walk & np.isinf(d))
    edge = [(x, z) for x in range(W) for z in range(H) if (x in (0, W - 1) or z in (0, H - 1)) and walk[x, z]]
    print('zones', len(r), 'impassables', int((g == IMPASS).sum()), 'non constructibles', int((g == NOTBUILD).sum()))
    print('cases franchissables inaccessibles', len(unreachable), unreachable[:10].tolist())
    for name, (x, z) in {'Ouest': (1, 29), 'Est': (90, 29), 'Nord': (46, 58), 'Nord-ouest': (10, 58), 'Nord-est': (80, 58), 'Sud': (46, 1)}.items():
        print(name, round(float(d[x, z]), 1))
