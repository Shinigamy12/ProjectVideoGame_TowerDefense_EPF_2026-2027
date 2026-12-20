import math, numpy as np, cairocffi as cairo
import layout as L
S = 12  # px par case
g = L.rasterize(); d = L.distances(g); rects = L.rectangles(g)
Wp, Hp = L.W * S, L.H * S
surf = cairo.ImageSurface(cairo.FORMAT_RGB24, Wp, Hp + 70); c = cairo.Context(surf)
def X(x): return x * S
def Y(z): return (L.H - z) * S
c.set_source_rgb(0.62, 0.78, 0.45); c.paint()
# cases bloquées
col = {L.IMPASS: (0.55, 0.45, 0.42), L.NOTBUILD: (0.93, 0.80, 0.45)}
for x in range(L.W):
    for z in range(L.H):
        if g[x, z]:
            c.set_source_rgba(*col[g[x, z]], 0.55); c.rectangle(X(x), Y(z + 1), S, S); c.fill()
def poly(p, rgb, a=1, stroke=None):
    geoms = getattr(p, 'geoms', [p])
    for q in geoms:
        if q.is_empty: continue
        pts = list(q.exterior.coords); c.move_to(X(pts[0][0]), Y(pts[0][1]))
        for px, pz in pts[1:]: c.line_to(X(px), Y(pz))
        c.close_path()
    c.set_source_rgba(*rgb, a); c.fill_preserve() if stroke else c.fill()
    if stroke: c.set_source_rgb(*stroke); c.set_line_width(1.5); c.stroke()
poly(L.water, (0.35, 0.62, 0.90), 0.85, (0.15, 0.3, 0.5))
poly(L.pond, (0.35, 0.62, 0.90), 0.85, (0.15, 0.3, 0.5))
poly(L.cliffs, (0.48, 0.44, 0.42), 0.85, (0.2, 0.18, 0.16))
poly(L.rocks, (0.55, 0.52, 0.50), 0.9, (0.2, 0.18, 0.16))
poly(L.trees, (0.20, 0.50, 0.22), 0.9, (0.08, 0.25, 0.1))
poly(L.gravel, (0.85, 0.80, 0.70), 0.9, (0.4, 0.35, 0.3))
poly(L.passes, (0.85, 0.70, 0.45), 0.9, (0.4, 0.3, 0.2))
poly(L.bridges, (0.62, 0.42, 0.25), 0.95, (0.3, 0.2, 0.1))
# sentiers
c.set_source_rgba(0.6, 0.45, 0.28, 0.6); c.set_line_width(S * 0.9); c.set_line_cap(cairo.LINE_CAP_ROUND)
for t in L.TRAILS:
    pts = L.catmull(t)
    c.move_to(X(pts[0][0]), Y(pts[0][1]))
    for px, pz in pts[1:]: c.line_to(X(px), Y(pz))
    c.stroke()
# grille
c.set_line_width(0.5); c.set_source_rgba(0, 0, 0, 0.12)
for x in range(L.W + 1): c.move_to(X(x), 0); c.line_to(X(x), Hp)
for z in range(L.H + 1): c.move_to(0, Y(z)); c.line_to(Wp, Y(z))
c.stroke()
# bordure cachée
c.set_source_rgba(0, 0, 0, 0.25)
for r in [(0, 0, Wp, 4 * S), (0, Hp - 4 * S, Wp, 4 * S), (0, 0, 4 * S, Hp), (Wp - 4 * S, 0, 4 * S, Hp)]:
    c.rectangle(*r); c.fill()
# tour
tx, tz, ts = L.TOWER
c.set_source_rgb(0.8, 0.2, 0.2); c.rectangle(X(tx), Y(tz + ts), ts * S, ts * S); c.fill()
# chemins depuis quelques points du bord
def trace(x, z):
    path = [(x, z)]
    while d[x, z] > 0:
        best = None
        for dx in (-1, 0, 1):
            for dz in (-1, 0, 1):
                nx, nz = x + dx, z + dz
                if (dx or dz) and 0 <= nx < L.W and 0 <= nz < L.H and d[nx, nz] < d[x, z]:
                    if best is None or d[nx, nz] < d[best]: best = (nx, nz)
        x, z = best; path.append(best)
    return path
starts = {'O': (1, 29), 'E': (90, 29), 'N': (46, 58), 'NO': (10, 58), 'NE': (80, 58), 'SO': (1, 3), 'SE': (90, 3), 'S': (46, 1)}
c.set_line_width(2.2)
for name, (x, z) in starts.items():
    p = trace(x, z)
    c.set_source_rgb(0.9, 0.1, 0.5); c.move_to(X(p[0][0] + .5), Y(p[0][1] + .5))
    for px, pz in p[1:]: c.line_to(X(px + .5), Y(pz + .5))
    c.stroke()
    c.select_font_face('DejaVu Sans', 0, 1); c.set_font_size(13); c.set_source_rgb(1, 1, 1)
    c.move_to(X(x) + (4 if x < 46 else -40), Y(z) + (14 if z > 30 else -4)); c.show_text(f'{name} {d[x, z]:.0f}')
# légende
c.set_source_rgb(1, 1, 1); c.rectangle(0, Hp, Wp, 70); c.fill()
c.set_source_rgb(0, 0, 0); c.set_font_size(15)
c.move_to(10, Hp + 25); c.show_text(f'Map V2 - plan. Cases : brun = infranchissable, jaune = non constructible. {len(rects)} zones rectangulaires.')
c.move_to(10, Hp + 50); c.show_text('Rose : chemin le plus court vers la tour depuis le bord (longueur en cases). Bande sombre : bordure cachée.')
surf.write_to_png('plan_v2.png')
