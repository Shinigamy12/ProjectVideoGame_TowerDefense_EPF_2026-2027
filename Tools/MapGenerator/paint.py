"""Peinture de la map V2, style crayonné des sprites. render(x0, z0, x1, z1) peint une fenêtre en cases."""
import math, sys
import numpy as np, cv2, cairocffi as cairo
from shapely.geometry import Point, Polygon, MultiPolygon, LineString
from shapely.ops import unary_union
from shapely import affinity
import layout as L

PPT = 64  # pixels par case
INK = (0.17, 0.12, 0.09)
R = np.random.default_rng(1234)

# ---------- outils ----------

def noise(h, w, scale, seed, octaves=3):
    r = np.random.default_rng(seed)
    out = np.zeros((h, w), np.float32); amp = 1.0; tot = 0
    for o in range(octaves):
        sh, sw = max(2, int(h / scale) + 2), max(2, int(w / scale) + 2)
        small = r.random((sh, sw)).astype(np.float32)
        out += amp * cv2.resize(small, (w, h), interpolation=cv2.INTER_CUBIC)
        tot += amp; amp *= 0.5; scale /= 2.2
    return out / tot

class Canvas:
    def __init__(self, x0, z0, x1, z1):
        self.x0, self.z0, self.x1, self.z1 = x0, z0, x1, z1
        self.w, self.h = int((x1 - x0) * PPT), int((z1 - z0) * PPT)
        self.surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, self.w, self.h)
        self.c = cairo.Context(self.surf)
        self.c.set_line_join(cairo.LINE_JOIN_ROUND); self.c.set_line_cap(cairo.LINE_CAP_ROUND)
        self.view = Polygon([(x0 - 2, z0 - 2), (x1 + 2, z0 - 2), (x1 + 2, z1 + 2), (x0 - 2, z1 + 2)])

    def px(self, x, z):
        return (x - self.x0) * PPT, (self.z1 - z) * PPT

    def visible(self, geom, margin=2):
        return geom.intersects(self.view.buffer(margin))

    # image numpy (h, w, 3 ou 4 float 0..1) -> motif cairo
    def image(self, tex, alpha=None):
        if not isinstance(tex, Tex): tex = Tex(tex, 0, 0, alpha)
        rgb = tex.rgb; h, w = rgb.shape[:2]
        a = np.ones((h, w), np.float32) if tex.alpha is None else tex.alpha
        arr = np.empty((h, w, 4), np.uint8)
        arr[..., 0] = np.clip(rgb[..., 2] * a * 255, 0, 255)
        arr[..., 1] = np.clip(rgb[..., 1] * a * 255, 0, 255)
        arr[..., 2] = np.clip(rgb[..., 0] * a * 255, 0, 255)
        arr[..., 3] = np.clip(a * 255, 0, 255)
        s = cairo.ImageSurface.create_for_data(memoryview(arr.reshape(-1)), cairo.FORMAT_ARGB32, w, h)
        self._keep = [arr, s]
        pat = cairo.SurfacePattern(s)
        pat.set_matrix(cairo.Matrix(x0=-tex.ox, y0=-tex.oy))
        return pat

    def path(self, geom, jitter=0.0, seed=0):
        r = np.random.default_rng(abs(int(seed)))
        polys = geom.geoms if hasattr(geom, 'geoms') else [geom]
        for p in polys:
            if p.is_empty or p.geom_type != 'Polygon': continue
            for ring in [p.exterior] + list(p.interiors):
                pts = np.array(ring.coords)
                if jitter:
                    pts = pts + r.normal(0, jitter, pts.shape)
                    pts[-1] = pts[0]
                x, y = self.px(*pts[0]); self.c.move_to(x, y)
                for q in pts[1:]: self.c.line_to(*self.px(*q))
                self.c.close_path()

    def fill(self, geom, source, jitter=0.0, seed=0):
        self.path(geom, jitter, seed)
        if isinstance(source, tuple): self.c.set_source_rgba(*source)
        else: self.c.set_source(source)
        self.c.fill()
        self._keep = []

    def ink(self, geom, width=3.2, rgba=None, seed=0, double=True):
        """Contour crayonné : un trait principal irrégulier et un second plus léger, décalé."""
        rgba = rgba or (*INK, 0.95)
        self.path(geom, 0.025, seed); self.c.set_source_rgba(*rgba); self.c.set_line_width(width); self.c.stroke()
        if double:
            self.path(geom, 0.04, seed + 99); self.c.set_source_rgba(rgba[0], rgba[1], rgba[2], rgba[3] * 0.35)
            self.c.set_line_width(width * 0.6); self.c.stroke()

    def line(self, pts, width, rgba):
        self.c.move_to(*self.px(*pts[0]))
        for q in pts[1:]: self.c.line_to(*self.px(*q))
        self.c.set_source_rgba(*rgba); self.c.set_line_width(width); self.c.stroke()

    def disc(self, x, z, r, rgba):
        self.c.arc(*self.px(x, z), r * PPT, 0, 2 * math.pi); self.c.set_source_rgba(*rgba); self.c.fill()

class Tex:
    def __init__(self, rgb, ox, oy, alpha=None):
        self.rgb, self.ox, self.oy, self.alpha = rgb, ox, oy, alpha

def bbox_px(cv, geom, margin=0.5):
    minx, minz, maxx, maxz = geom.bounds
    x0, y0 = cv.px(minx - margin, maxz + margin); x1, y1 = cv.px(maxx + margin, minz - margin)
    x0, y0 = max(0, int(x0)), max(0, int(y0)); x1, y1 = min(cv.w, int(x1) + 1), min(cv.h, int(y1) + 1)
    return x0, y0, max(x0 + 2, x1), max(y0 + 2, y1)

def texture(cv, base, dark, light, scale=3.0, seed=0, hatch=0.06, grain=0.05, geom=None):
    """Couleur peinte : deux tons mélangés par un bruit, grain fin et hachures diagonales de crayon."""
    ox, oy, ex, ey = (0, 0, cv.w, cv.h) if geom is None else bbox_px(cv, geom)
    h, w = ey - oy, ex - ox
    n = noise(h, w, scale * PPT, seed)
    n2 = noise(h, w, 0.35 * PPT, seed + 1, 2)
    base, dark, light = map(np.array, (base, dark, light))
    t = np.clip((n - 0.5) * 2.2 + 0.5, 0, 1)[..., None]
    rgb = dark * (1 - t) + base * t
    rgb = rgb + (light - base) * np.clip(n2 - 0.62, 0, 1)[..., None] * 2.0
    yy, xx = np.mgrid[0:h, 0:w]
    hat = (np.sin((xx + yy) * 0.55 + noise(h, w, 0.6 * PPT, seed + 2, 1) * 9) > 0.86).astype(np.float32)
    hat *= noise(h, w, 1.2 * PPT, seed + 3, 2) > 0.5
    rgb = rgb * (1 - hatch * hat[..., None])
    rgb = rgb * (1 + grain * (np.random.default_rng(seed).random((h, w, 1)) - 0.5))
    return Tex(np.clip(rgb, 0, 1).astype(np.float32), ox, oy)

def scatter(geom, count_per_tile, seed, min_dist=0.0, avoid=None):
    """Points au hasard dans une forme (en cases)."""
    r = np.random.default_rng(abs(int(seed)))
    minx, minz, maxx, maxz = geom.bounds
    n = int(geom.area * count_per_tile)
    pts = []
    from shapely.prepared import prep
    g = prep(geom); a = prep(avoid) if avoid is not None else None
    tries = 0
    while len(pts) < n and tries < n * 8:
        tries += 1
        x, z = r.uniform(minx, maxx), r.uniform(minz, maxz)
        if not g.contains(Point(x, z)): continue
        if a and a.contains(Point(x, z)): continue
        if min_dist and any((x - p[0]) ** 2 + (z - p[1]) ** 2 < min_dist ** 2 for p in pts[-60:]): continue
        pts.append((x, z))
    return pts

# ---------- les couches ----------

def obstacles():
    return unary_union([L.water, L.pond, L.cliffs, L.rocks, L.trees, L.passes, L.bridges, L.gravel])

def sand_shape():
    wet = unary_union([L.water, L.pond])
    beach = wet.buffer(0.85, quad_segs=8)
    # plages plus larges par endroits
    r = np.random.default_rng(5)
    lobes = [Point(p).buffer(r.uniform(0.8, 1.6)) for p in np.array(LineString(L.river_line).coords)[::14]]
    lobes += [Point(L.pond.centroid.x + r.uniform(-4, 4), L.pond.centroid.y + r.uniform(-3, 3)).buffer(1.2) for _ in range(3)]
    return unary_union([beach] + lobes).difference(L.cliffs)

def paint_ground(cv):
    grass = texture(cv, (0.76, 0.60, 0.28), (0.62, 0.50, 0.22), (0.88, 0.70, 0.36), 3.5, 10, hatch=0.07)
    # grandes nuances de prairie
    big = noise(cv.h, cv.w, 14 * PPT, 77, 2)[..., None]
    grass.rgb = np.clip(grass.rgb * (0.9 + 0.22 * big), 0, 1)
    # plaques d'herbe sèche, ocre
    dry = np.clip((noise(cv.h, cv.w, 6 * PPT, 78, 2) - 0.55) * 3, 0, 1)[..., None]
    grass.rgb = grass.rgb * (1 - 0.55 * dry) + np.array((0.90, 0.52, 0.20)) * 0.55 * dry
    cv.c.set_source(cv.image(grass)); cv.c.paint()

def paint_trails(cv):
    trail = unary_union([LineString(L.catmull(t, 12)).buffer(0.75 + 0.1 * i, quad_segs=6) for i, t in enumerate(L.TRAILS)])
    trail = trail.difference(L.cliffs)
    # bord irrégulier
    trail = trail.buffer(0.15).simplify(0.05)
    dirt = texture(cv, (0.56, 0.44, 0.32), (0.47, 0.36, 0.26), (0.66, 0.55, 0.42), 2.0, 20, hatch=0.08, geom=trail)
    cv.fill(trail, (0.56, 0.42, 0.20, 0.35), jitter=0.06, seed=3)                     # herbe tassée autour
    cv.fill(trail.buffer(-0.18), cv.image(dirt), jitter=0.05, seed=4)
    for x, z in scatter(trail.buffer(-0.2), 3.0, 21):
        cv.disc(x, z, R.uniform(0.03, 0.07), (0.45, 0.36, 0.26, 0.7))
    plaza = Point(46, 30).buffer(4.2, quad_segs=24)
    stone = texture(cv, (0.70, 0.67, 0.62), (0.58, 0.55, 0.51), (0.80, 0.78, 0.74), 1.5, 22, hatch=0.05, geom=plaza)
    cv.fill(plaza, cv.image(stone), jitter=0.03, seed=5)
    # pavés en cercles
    for ring_r in np.arange(1.2, 4.2, 0.7):
        n = int(2 * math.pi * ring_r / 0.7)
        for k in range(n):
            a = 2 * math.pi * (k + (ring_r * 3) % 1) / n
            cx, cz = 46 + ring_r * math.cos(a), 30 + ring_r * math.sin(a)
            p = affinity.rotate(Polygon([(-0.3, -0.27), (0.3, -0.27), (0.3, 0.27), (-0.3, 0.27)]), math.degrees(a)).buffer(0.05)
            p = affinity.translate(p, cx, cz)
            tone = R.uniform(-0.05, 0.05)
            cv.fill(p, (0.74 + tone, 0.71 + tone, 0.66 + tone, 1), jitter=0.01, seed=k)
            cv.ink(p, 1.4, (*INK, 0.55), seed=k, double=False)
    cv.ink(plaza, 3.0, seed=6)

def paint_grass_details(cv, blocked):
    area = cv.view.difference(blocked.buffer(0.3))
    # touffes d'herbe
    for i, (x, z) in enumerate(scatter(area, 2.2, 31)):
        s = R.uniform(0.12, 0.22); tone = R.uniform(0.75, 0.9)
        for k in range(R.integers(3, 6)):
            ang = math.radians(R.uniform(-35, 35))
            bx = x + R.uniform(-0.08, 0.08)
            cv.line([(bx, z), (bx + math.sin(ang) * s * 0.6, z + math.cos(ang) * s)], 2.2, (0.56 * tone, 0.40 * tone, 0.16 * tone, 0.85))
    # fleurs
    for x, z in scatter(area, 0.12, 33):  # champignons
        n = R.integers(1, 4)
        for k in range(n):
            mx, mz = x + R.uniform(-0.15, 0.15), z + R.uniform(-0.15, 0.15)
            rr = R.uniform(0.07, 0.12)
            red = R.random() < 0.5
            cap = Point(mx, mz).buffer(rr)
            cv.fill(affinity.translate(cap, 0.03, -0.03), (0, 0, 0, 0.2))
            cv.fill(cap, (0.80, 0.22, 0.15, 1) if red else (0.66, 0.46, 0.28, 1)); cv.ink(cap, 1.4, seed=k, double=False)
            if red:
                for d in range(3): cv.disc(mx + R.uniform(-0.5, 0.5) * rr, mz + R.uniform(-0.5, 0.5) * rr, rr * 0.18, (1, 0.97, 0.9, 1))
    paint_leaves(cv, area, 3.0, 34)
    # petits cailloux
    for x, z in scatter(area, 0.35, 35):
        p = L.blob(x, z, R.uniform(0.08, 0.16), R.uniform(0.06, 0.12), 0.2, 12, seed=int(x * 100 + z))
        cv.fill(affinity.translate(p, 0.03, -0.03), (0, 0, 0, 0.18))
        cv.fill(p, (0.70, 0.68, 0.63, 1)); cv.ink(p, 1.6, seed=int(x), double=False)
    # buissons décoratifs
    for x, z in scatter(area, 0.03, 37, min_dist=2.0):
        paint_canopy(cv, [(x, z, R.uniform(0.3, 0.45))], seed=int(x * 10 + z), bush=True)

def paint_sand(cv, sand):
    tex = texture(cv, (0.91, 0.82, 0.60), (0.84, 0.73, 0.50), (0.96, 0.90, 0.72), 1.8, 40, hatch=0.05, grain=0.12, geom=sand)
    cv.fill(sand.buffer(0.12), (0.70, 0.56, 0.30, 0.5), jitter=0.05, seed=8)
    cv.fill(sand, cv.image(tex), jitter=0.04, seed=9)
    for x, z in scatter(sand, 4.0, 41):
        cv.disc(x, z, R.uniform(0.015, 0.035), (0.62, 0.52, 0.36, 0.6))
    for x, z in scatter(sand, 0.25, 43):  # galets
        p = L.blob(x, z, R.uniform(0.1, 0.2), R.uniform(0.07, 0.13), 0.2, 12, seed=int(x * 7 + z * 3))
        cv.fill(p, (0.72, 0.70, 0.66, 1)); cv.ink(p, 1.5, seed=int(z), double=False)

def paint_water(cv, water, seed=0):
    # sable mouillé en bord d'eau
    cv.fill(water.buffer(0.25), (0.70, 0.62, 0.45, 0.9), jitter=0.04, seed=seed + 1)
    # eau : plus foncée loin des berges
    ox, oy, ex, ey = bbox_px(cv, water)
    h, w = ey - oy, ex - ox
    mask = np.zeros((h, w), np.uint8)
    cv2.fillPoly(mask, [np.int32([np.subtract(cv.px(*q), (ox, oy)) for q in (p.exterior.coords)]) for p in (water.geoms if hasattr(water, 'geoms') else [water])], 255)
    dist = cv2.distanceTransform(mask, cv2.DIST_L2, 5) / PPT
    depth = np.clip(dist / 1.4, 0, 1)[..., None]
    shallow, deep = np.array((0.45, 0.70, 0.78)), np.array((0.17, 0.40, 0.62))
    rgb = shallow * (1 - depth) + deep * depth
    n = noise(h, w, 2.5 * PPT, seed + 50)[..., None]
    rgb = rgb * (0.92 + 0.16 * n)
    yy, xx = np.mgrid[0:h, 0:w]
    hat = (np.sin(xx * 0.07 + np.sin(yy * 0.05) * 2 + noise(h, w, PPT, seed + 51, 1) * 6) > 0.92)
    rgb = rgb * (1 - 0.05 * hat[..., None])
    cv.fill(water, cv.image(Tex(np.clip(rgb, 0, 1).astype(np.float32), ox, oy)))
    # reflets et remous
    for x, z in scatter(water.buffer(-0.35), 1.2, seed + 52):
        L_ = R.uniform(0.25, 0.6)
        pts = [(x + t * L_, z + 0.05 * math.sin(t * 6)) for t in np.linspace(0, 1, 8)]
        cv.line(pts, 2.4, (0.92, 0.98, 1.0, R.uniform(0.45, 0.8)))
    for x, z in scatter(water.buffer(-0.25), 0.8, seed + 53):
        cv.disc(x, z, 0.03, (1, 1, 1, 0.8))
    paint_leaves(cv, water.buffer(-0.3), 0.6, seed + 56, floating=True)
    # écume le long de la berge
    foam = water.buffer(-0.12)
    cv.path(foam, 0.03, seed + 54); cv.c.set_source_rgba(0.95, 0.99, 1, 0.7); cv.c.set_line_width(4.5)
    cv.c.set_dash([18, 10, 6, 12]); cv.c.stroke(); cv.c.set_dash([])
    cv.ink(water, 3.4, (0.10, 0.20, 0.30, 0.95), seed=seed + 55)

def paint_pond_details(cv):
    for x, z in scatter(L.pond.buffer(-0.6), 0.45, 61, min_dist=0.7):  # nénuphars
        r = R.uniform(0.18, 0.3); a = R.uniform(0, 360)
        p = Point(x, z).buffer(r).difference(affinity.rotate(Polygon([(x, z), (x + r * 2, z - r * 0.4), (x + r * 2, z + r * 0.4)]), a, origin=(x, z)))
        cv.fill(p, (0.52, 0.58, 0.26, 1)); cv.ink(p, 1.8, seed=int(x * 10), double=False)
        if R.random() < 0.35: cv.disc(x + r * 0.2, z + r * 0.2, 0.08, (0.98, 0.75, 0.85, 1))
    ring = L.pond.exterior
    for t in np.linspace(0, 1, 40):  # roseaux
        if R.random() < 0.45: continue
        p = ring.interpolate(t, normalized=True)
        for k in range(R.integers(2, 5)):
            bx, bz = p.x + R.uniform(-0.25, 0.25), p.y + R.uniform(-0.25, 0.25)
            hgt = R.uniform(0.35, 0.6)
            cv.line([(bx, bz), (bx + R.uniform(-0.08, 0.08), bz + hgt)], 2.4, (0.58, 0.52, 0.26, 1))
            if R.random() < 0.5:
                cv.line([(bx, bz + hgt * 0.7), (bx, bz + hgt)], 5, (0.45, 0.30, 0.18, 1))

def paint_bridge(cv, poly, info, seed):
    x, z, ang = info
    a = math.radians(ang)
    ux, uz = math.cos(a), math.sin(a)       # le long de la rivière (largeur du pont)
    vx, vz = -uz, ux                         # en travers de la rivière (longueur du pont)
    length, width = 4.6, 3.4
    cv.fill(affinity.translate(poly, 0.18, -0.22), (0, 0, 0, 0.28), jitter=0.02)   # ombre sur l'eau
    # planches perpendiculaires au trajet
    n = 11
    for k in range(n):
        t = -length / 2 + (k + 0.5) * length / n
        w2 = width / 2 * 0.92 + R.uniform(-0.05, 0.05)
        cxk, czk = x + vx * t, z + vz * t
        hw = length / n / 2 * 0.92
        corners = [(cxk + ux * sx * w2 + vx * sy * hw, czk + uz * sx * w2 + vz * sy * hw) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        p = Polygon(corners)
        tone = R.uniform(-0.05, 0.05)
        cv.fill(p, (0.66 + tone, 0.45 + tone, 0.27 + tone, 1))
        for g in range(2):  # veines du bois
            o = R.uniform(-0.4, 0.4) * hw
            cv.line([(cxk - ux * w2 * 0.8 + vx * o, czk - uz * w2 * 0.8 + vz * o), (cxk + ux * w2 * 0.6 + vx * o, czk + uz * w2 * 0.6 + vz * o)], 1.3, (0.40, 0.26, 0.15, 0.6))
        cv.ink(p, 2.0, seed=seed + k, double=False)
    # rambardes et poteaux
    for side in (-1, 1):
        ox, oz = ux * side * width / 2 * 0.95, uz * side * width / 2 * 0.95
        rail = LineString([(x + ox - vx * length / 2, z + oz - vz * length / 2), (x + ox + vx * length / 2, z + oz + vz * length / 2)]).buffer(0.13, cap_style=2)
        cv.fill(rail, (0.55, 0.36, 0.20, 1)); cv.ink(rail, 2.2, seed=seed + 30 + side)
        for t in np.linspace(-length / 2, length / 2, 4):
            post = Point(x + ox + vx * t, z + oz + vz * t).buffer(0.2)
            cv.fill(post, (0.48, 0.31, 0.18, 1)); cv.ink(post, 2.0, seed=seed + int(t * 10), double=False)
            cv.disc(x + ox + vx * t - 0.05, z + oz + vz * t + 0.05, 0.07, (0.70, 0.52, 0.34, 1))

def boulders_in(cv, geom, seed, size=(0.6, 1.3), density=0.7, moss=True):
    """Remplit une forme de rochers ombrés qui se chevauchent."""
    r = np.random.default_rng(abs(int(seed)))
    cv.fill(affinity.translate(geom, 0.25, -0.3), (0, 0, 0, 0.30), jitter=0.04, seed=seed)   # ombre portée
    base = texture(cv, (0.50, 0.46, 0.42), (0.38, 0.35, 0.32), (0.60, 0.57, 0.52), 1.2, seed + 3, hatch=0.1, geom=geom)
    cv.fill(geom, cv.image(base), jitter=0.02, seed=seed)
    # face sud de la falaise, dans l'ombre
    cv.fill(geom.difference(affinity.translate(geom, 0, -0.45)), (0.22, 0.19, 0.17, 0.45))
    pts = scatter(geom, density, seed + 1)
    pts.sort(key=lambda p: -p[1])  # du nord vers le sud : ceux du sud passent devant
    for i, (x, z) in enumerate(pts):
        rx = r.uniform(*size) / 2; rz = rx * r.uniform(0.7, 1.0)
        b = L.blob(x, z, rx, rz, 0.22, 18, seed=seed * 100 + i, rot=r.uniform(0, 180)).intersection(geom.buffer(-0.04))
        if b.is_empty or b.area < 0.05: continue
        tone = r.uniform(-0.06, 0.06)
        cv.fill(b, (0.57 + tone, 0.53 + tone, 0.49 + tone, 1))
        # ombre en bas à droite, lumière en haut à gauche
        cv.fill(b.difference(affinity.translate(b, -rx * 0.3, rz * 0.35)), (0.28, 0.25, 0.23, 0.45))
        hi = affinity.scale(b, 0.55, 0.45, origin=(x - rx * 0.25, z + rz * 0.3))
        cv.fill(hi.intersection(b), (0.80, 0.78, 0.73, 0.45))
        if r.random() < 0.4:  # fissure
            cv.line([(x - rx * 0.3, z + rz * 0.2), (x, z - rz * 0.1), (x + rx * 0.15, z - rz * 0.4)], 1.4, (*INK, 0.7))
        if moss and r.random() < 0.35:
            m = L.blob(x - rx * 0.2, z + rz * 0.35, rx * 0.45, rz * 0.3, 0.3, 14, seed=i).intersection(b)
            cv.fill(m, (0.55, 0.56, 0.26, 0.9))
        cv.ink(b, 2.2, seed=seed + i, double=False)
    cv.ink(geom, 3.6, seed=seed + 7)

def paint_pass(cv, geom, seed):
    dirt = texture(cv, (0.58, 0.48, 0.36), (0.49, 0.40, 0.30), (0.68, 0.59, 0.47), 1.2, seed, hatch=0.08, grain=0.1, geom=geom)
    cv.fill(geom, cv.image(dirt), jitter=0.03, seed=seed)
    for x, z in scatter(geom, 3.5, seed + 1):
        p = L.blob(x, z, R.uniform(0.05, 0.13), R.uniform(0.04, 0.1), 0.2, 10, seed=int(x * 50 + z * 7))
        cv.fill(p, (0.66, 0.63, 0.58, 1)); cv.ink(p, 1.2, seed=int(x), double=False)

def paint_gravel(cv, geom, seed):
    cv.fill(geom.buffer(0.15), (0.62, 0.58, 0.48, 0.5), jitter=0.05)
    base = texture(cv, (0.78, 0.74, 0.66), (0.68, 0.64, 0.57), (0.86, 0.84, 0.78), 0.8, seed, grain=0.15, geom=geom)
    cv.fill(geom, cv.image(base), jitter=0.04, seed=seed)
    for x, z in scatter(geom, 9, seed + 1):
        p = L.blob(x, z, R.uniform(0.06, 0.14), R.uniform(0.05, 0.11), 0.2, 10, seed=int(x * 31 + z * 17))
        tone = R.uniform(-0.08, 0.08)
        cv.fill(p, (0.66 + tone, 0.64 + tone, 0.60 + tone, 1)); cv.ink(p, 1.2, seed=int(z), double=False)
    cv.ink(geom, 2.4, (*INK, 0.6), seed=seed)

def paint_canopy(cv, trees, seed, bush=False):
    r = np.random.default_rng(abs(int(seed)))
    shapes = []
    for x, z, rad in trees:
        lobes = [Point(x + rad * 0.55 * math.cos(a), z + rad * 0.55 * math.sin(a)).buffer(rad * r.uniform(0.5, 0.65)) for a in np.linspace(0, 2 * math.pi, 7, endpoint=False) + r.uniform(0, 1)]
        shapes.append((x, z, rad, unary_union(lobes + [Point(x, z).buffer(rad * 0.7)])))
    shapes.sort(key=lambda s: -s[1])
    for x, z, rad, s in shapes:  # ombres
        cv.fill(affinity.translate(s, rad * 0.35, -rad * 0.45), (0.12, 0.08, 0.03, 0.30))
    for i, (x, z, rad, s) in enumerate(shapes):
        base, shade, light = AUTUMN[r.integers(len(AUTUMN))]
        cv.fill(s, (*base, 1), jitter=0.01)
        dark = s.difference(affinity.translate(s, -rad * 0.18, rad * 0.22))
        cv.fill(dark, (*shade, 0.6))
        for k in range(int(5 + rad * 6)):  # touffes de feuilles claires
            a = r.uniform(0, 2 * math.pi); d = r.uniform(0, rad * 0.6)
            lx, lz = x - rad * 0.15 + d * math.cos(a), z + rad * 0.15 + d * math.sin(a)
            leaf = Point(lx, lz).buffer(rad * r.uniform(0.18, 0.3)).intersection(s)
            cv.fill(leaf, (*light, 0.75))
            cv.ink(leaf, 1.3, (*shade, 0.6), seed=k, double=False)
        if not bush:
            cv.disc(x - rad * 0.2, z + rad * 0.25, rad * 0.12, (min(1, light[0] + 0.1), min(1, light[1] + 0.1), min(1, light[2] + 0.1), 0.8))
        cv.ink(s, 2.8 if not bush else 2.2, seed=seed + i)

# base, ombre, lumière
AUTUMN = [
    ((0.88, 0.50, 0.16), (0.55, 0.25, 0.08), (0.97, 0.70, 0.30)),   # orange
    ((0.78, 0.24, 0.14), (0.46, 0.12, 0.07), (0.92, 0.42, 0.24)),   # rouge
    ((0.90, 0.72, 0.22), (0.58, 0.42, 0.10), (0.98, 0.86, 0.42)),   # jaune
    ((0.62, 0.42, 0.20), (0.36, 0.22, 0.10), (0.80, 0.58, 0.32)),   # brun
    ((0.50, 0.56, 0.24), (0.28, 0.34, 0.12), (0.66, 0.70, 0.34)),   # encore vert
]
LEAF_COLORS = [(0.90, 0.48, 0.14), (0.80, 0.24, 0.12), (0.92, 0.72, 0.22), (0.62, 0.40, 0.18), (0.86, 0.36, 0.12)]

def paint_leaves(cv, area, per_tile, seed, floating=False):
    """Feuilles mortes éparpillées : une petite amande avec sa nervure."""
    r = np.random.default_rng(abs(int(seed)))
    for x, z in scatter(area, per_tile, seed):
        size = r.uniform(0.07, 0.13); a = r.uniform(0, 180)
        leaf = affinity.rotate(affinity.scale(Point(x, z).buffer(size), 1.0, 0.5), a, origin=(x, z))
        col = LEAF_COLORS[r.integers(len(LEAF_COLORS))]
        if floating:
            cv.fill(affinity.translate(leaf, 0.04, -0.04), (0.05, 0.15, 0.25, 0.3))
        cv.fill(leaf, (*col, 0.95))
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        cv.line([(x - ca * size * 0.8, z - sa * size * 0.8), (x + ca * size * 0.8, z + sa * size * 0.8)], 1.0, (*INK, 0.45))

def tree_groups():
    """Regroupe les arbres qui se touchent : chaque bois est peint d'un bloc."""
    groups = []
    for t in L.TREES:
        for g in groups:
            if any(math.hypot(t[0] - o[0], t[1] - o[1]) < t[2] + o[2] + 0.6 for o in g):
                g.append(t); break
        else:
            groups.append([t])
    return groups

def render(x0, z0, x1, z1):
    cv = Canvas(x0, z0, x1, z1)
    blocked = obstacles()
    sand = sand_shape()
    paint_ground(cv)
    paint_trails(cv)
    paint_grass_details(cv, unary_union([blocked, sand]))
    paint_sand(cv, sand)
    paint_water(cv, L.water, 0)
    paint_water(cv, L.pond, 100)
    paint_pond_details(cv)
    for i, (poly, info) in enumerate(L.BRIDGES):
        if cv.visible(poly): paint_bridge(cv, poly, info, 200 + i * 10)
    for i, g in enumerate(L.passes.geoms if hasattr(L.passes, 'geoms') else [L.passes]):
        if cv.visible(g): paint_pass(cv, g, 300 + i)
    for i, g in enumerate(L.gravel.geoms if hasattr(L.gravel, 'geoms') else [L.gravel]):
        if cv.visible(g): paint_gravel(cv, g, 400 + i)
    for i, g in enumerate(L.cliffs.geoms if hasattr(L.cliffs, 'geoms') else [L.cliffs]):
        if cv.visible(g): boulders_in(cv, g, 500 + i, size=(0.9, 1.9), density=1.5)
    for i, g in enumerate(L.ROCKS):
        if cv.visible(g): boulders_in(cv, g, 600 + i, size=(1.2, 2.4), density=0.5)
    under = unary_union([Point(x, z).buffer(r + 1.2) for x, z, r in L.TREES]).difference(obstacles().buffer(0.1))
    paint_leaves(cv, under.intersection(cv.view), 9.0, 801)
    for i, grp in enumerate(tree_groups()):
        if any(cv.visible(Point(x, z).buffer(r)) for x, z, r in grp): paint_canopy(cv, grp, 700 + i)
    return cv

if __name__ == '__main__':
    x0, z0, x1, z1 = map(float, sys.argv[1:5])
    cv = render(x0, z0, x1, z1)
    cv.surf.write_to_png(sys.argv[5])
