"""Écrit la liste des zones bloquées (rectangles) en JSON, pour la saisir dans la grille."""
import json
import layout as L

if __name__ == '__main__':
    rects = L.rectangles(L.rasterize())
    zones = [{'position': [x, z], 'size': [w, h], 'type': 'Impassable' if k == L.IMPASS else 'NotBuildable'} for x, z, w, h, k in rects]
    json.dump(zones, open('zones.json', 'w'), indent=1)
    print(len(zones), 'zones écrites dans zones.json')
