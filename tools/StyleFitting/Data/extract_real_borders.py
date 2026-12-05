# extract_real_borders.py
#
# WHAT: builds real-borders.json, the real coastlines, mountain borders,
# rivers and old political borders that the terrain styles (version 2) are
# fitted to (step 6b, part B). Each entry is a WINDOW: a piece of real line,
# with the rough "guide" a person would have drawn for it (13 positions on
# the real line, one ruler step apart; see below), both in kilometres.
#
# WHY: so anyone can check where the numbers come from, and rebuild them.
# Not part of the build. Run it with Python 3 and numpy:
#   python3 extract_real_borders.py <basemap_data folder> <historical folder> <natural earth folder> <output file>
#
# SOURCES AND LICENCES (all compatible with the app's GPL-3.0):
#   - GSHHG full-resolution shorelines and WDBII rivers and borders
#     (P. Wessel and W. H. F. Smith), as packaged in the Python package
#     "basemap-data-hires" 2.0.0 (LGPL-3.0-or-later): files gshhs_f.dat,
#     countries_f.dat, rivers_f.dat and their *meta_f.dat lists.
#   - Historical borders of 1783: "historical-basemaps" by A. Ourednik
#     (GPL-3.0), file world_1783.geojson. Drawn for world maps: coarse.
#   - Natural Earth 1:10m admin-1 lines (public domain), German states.
#
# HOW A WINDOW IS MADE: the real line is walked with a ruler (divider) of
# 1/12 of the window length; 12 ruler steps make one window. The guide is
# those 13 ruler positions: the line as a person would draw it at that
# scale, jumping across inlets narrower than the ruler. The real line is the
# piece between the guide's two ends, which lie on it.

import json
import math
import sys

import numpy as np

BASEMAP, HISTORICAL, NATURAL_EARTH, OUTPUT = sys.argv[1:5]
MAX_WINDOWS = 60  # per style, spread evenly over all the windows found


def read_basemap(name):
    """Lines of a basemap data set: list of (meta fields, N x 2 lon/lat array)."""
    lines = []
    data = open(f"{BASEMAP}/{name}_f.dat", "rb").read()
    for row in open(f"{BASEMAP}/{name}meta_f.dat"):
        f = row.split()
        offset, size = int(f[-3]), int(f[-2])
        pts = np.frombuffer(data, dtype="<f4", count=size // 4, offset=offset).reshape(-1, 2).astype(float)
        lines.append((f, pts))
    return lines


def runs_in_box(lines, box, levels=None):
    """The pieces of lines that stay inside a lon/lat box (lon0, lat0, lon1, lat1)."""
    out = []
    for meta, pts in lines:
        if levels is not None and meta[0] not in levels:
            continue
        inside = (pts[:, 0] >= box[0]) & (pts[:, 0] <= box[2]) & (pts[:, 1] >= box[1]) & (pts[:, 1] <= box[3])
        start = None
        for i, flag in enumerate(list(inside) + [False]):
            if flag and start is None:
                start = i
            elif not flag and start is not None:
                if i - start > 12:
                    out.append(pts[start:i])
                start = None
    return out


def to_km(pts):
    lat0 = float(np.mean(pts[:, 1]))
    lon0 = float(np.mean(pts[:, 0]))
    c = math.cos(math.radians(lat0))
    return np.column_stack(((pts[:, 0] - lon0) * 111.32 * c, (pts[:, 1] - lat0) * 110.57))


def divider(p, ruler):
    """Walks a ruler of fixed length along the line (L. F. Richardson's
    divider): from the current position, the next one is where the line
    first gets `ruler` away. Returns the positions and, for each, the index
    of the real line's segment it lies on."""
    points = [p[0]]
    where = [0]
    current = p[0]
    i = 0
    t0 = 0.0
    while i < len(p) - 1:
        a, b = p[i], p[i + 1]
        d = b - a
        f = a - current
        qa = d @ d
        qb = 2 * (f @ d)
        qc = f @ f - ruler * ruler
        disc = qb * qb - 4 * qa * qc
        if qa > 0 and disc >= 0:
            t = (-qb + math.sqrt(disc)) / (2 * qa)
            if t0 + 1e-12 < t <= 1:
                current = a + t * d
                points.append(current)
                where.append(i)
                t0 = t
                continue
        i += 1
        t0 = 0.0
    return np.array(points), where


GUIDE_STEPS = 12


def windows(run_km, window_km, source):
    """Windows of GUIDE_STEPS ruler steps. The ruler is window_km / GUIDE_STEPS:
    the guide is the line as drawn with that ruler (it jumps across inlets
    narrower than the ruler, as a person drawing at that scale would)."""
    p = run_km[np.concatenate(([True], np.hypot(*np.diff(run_km, axis=0).T) > 1e-6))]
    if len(p) < 12:
        return []
    steps, where = divider(p, window_km / GUIDE_STEPS)
    out = []
    for first in range(0, len(steps) - GUIDE_STEPS, GUIDE_STEPS):
        last = first + GUIDE_STEPS
        guide = steps[first:last + 1]
        real = np.vstack(([guide[0]], p[where[first] + 1:where[last] + 1], [guide[-1]]))
        if len(real) < 12:
            continue
        origin = guide[0].copy()
        out.append({
            "source": source,
            "windowKm": window_km,
            "real": np.round(real - origin, 3).tolist(),
            "guide": np.round(guide - origin, 3).tolist(),
        })
    return out


def pick(found, count=MAX_WINDOWS):
    if len(found) <= count:
        return found
    idx = np.linspace(0, len(found) - 1, count).round().astype(int)
    return [found[i] for i in idx]


def from_basemap(name, box, window_km, source, levels=None):
    found = []
    for run in runs_in_box(read_basemap(name), box, levels):
        found += windows(to_km(run), window_km, source)
    return found


def historical_lines(box):
    """Every ring of the 1783 map that lies in the box, as lines (shared edges appear twice; harmless for statistics)."""
    d = json.load(open(f"{HISTORICAL}/world_1783.geojson"))
    out = []
    for f in d["features"]:
        g = f["geometry"]
        if not g:
            continue
        polys = g["coordinates"] if g["type"] == "MultiPolygon" else [g["coordinates"]]
        for poly in polys:
            ring = np.array(poly[0], dtype=float)
            out += runs_in_box([(["x"], ring)], box)
    return out


def chain(parts):
    """Joins line pieces that meet end to end into longer lines."""
    key = lambda q: (round(q[0], 6), round(q[1], 6))
    pieces = [list(map(tuple, part)) for part in parts]
    out = []
    while pieces:
        line = pieces.pop()
        grown = True
        while grown:
            grown = False
            for i, other in enumerate(pieces):
                if key(other[0]) == key(line[-1]):
                    line += other[1:]
                elif key(other[-1]) == key(line[-1]):
                    line += other[::-1][1:]
                elif key(other[-1]) == key(line[0]):
                    line = other[:-1] + line
                elif key(other[0]) == key(line[0]):
                    line = other[::-1][:-1] + line
                else:
                    continue
                pieces.pop(i)
                grown = True
                break
        out.append(np.array(line, dtype=float))
    return out


def natural_earth_german_states():
    """The borders between German states (each border's pieces joined)."""
    d = json.load(open(f"{NATURAL_EARTH}/ne_10m_admin_1_states_provinces_lines.geojson"))
    by_name = {}
    for f in d["features"]:
        if f["properties"].get("ADM0_NAME") != "Germany" or not f["properties"].get("NAME"):
            continue
        g = f["geometry"]
        parts = [g["coordinates"]] if g["type"] == "LineString" else g["coordinates"]
        by_name.setdefault(f["properties"]["NAME"], []).extend(parts)
    return [line for parts in by_name.values() for line in chain(parts) if len(line) > 12]


styles = {}
# Fjord coast: western Norway; Canadian islands: Baffin Island's east coast, Vancouver Island's west coast.
styles["fjord-coast"] = pick(
    from_basemap("gshhs", (4.5, 58.5, 16.0, 70.0), 80, "GSHHG full, Norway west coast", {"1"})
    + from_basemap("gshhs", (-80.0, 64.0, -61.0, 73.0), 80, "GSHHG full, Baffin Island east coast", {"1"})
    + from_basemap("gshhs", (-128.5, 48.3, -124.5, 50.8), 80, "GSHHG full, Vancouver Island west coast", {"1"}))
# Rocky coast: Brittany (rias, headlands, small bays).
styles["rocky-coast"] = pick(from_basemap("gshhs", (-5.2, 47.2, -1.5, 48.95), 30, "GSHHG full, Brittany", {"1"}))
# Mountain borders: Pyrenees, Alps, Andes (WDBII country borders).
styles["mountain"] = pick(
    from_basemap("countries", (-1.8, 42.3, 3.3, 43.4), 100, "WDBII, Pyrenees (France and Spain)")
    + from_basemap("countries", (6.6, 45.7, 12.5, 47.2), 100, "WDBII, Alps (Italy and its neighbours)")
    + from_basemap("countries", (-71.8, -38.0, -68.0, -27.0), 100, "WDBII, Andes (Chile and Argentina)"))
# Rivers: lowland meandering rivers (WDBII rivers).
styles["river"] = pick(
    from_basemap("rivers", (-92.0, 30.0, -89.0, 36.0), 60, "WDBII, lower Mississippi")
    + from_basemap("rivers", (-73.0, -10.0, -64.0, -3.0), 60, "WDBII, Jurua and Purus (Amazon basin)")
    + from_basemap("rivers", (18.0, 43.5, 28.0, 46.5), 60, "WDBII, lower Danube"))
# Fragmented political borders: the Holy Roman Empire in 1783 (coarse) and today's German states (finer).
hre = [w for run in historical_lines((5.0, 46.0, 17.0, 55.0)) for w in windows(to_km(run), 100, "historical-basemaps 1783, Holy Roman Empire")]
german = [w for line in natural_earth_german_states() for w in windows(to_km(line), 60, "Natural Earth 10m, German states")]
styles["fragmented-political"] = pick(hre, MAX_WINDOWS // 2) + pick(german, MAX_WINDOWS // 2)

for name, found in styles.items():
    sources = sorted(set(w["source"] for w in found))
    print(name, len(found), "windows from", sources, file=sys.stderr)

json.dump({"windows": styles}, open(OUTPUT, "w"), separators=(",", ":"))
