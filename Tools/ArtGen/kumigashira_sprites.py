#!/usr/bin/env python3
"""Export the Kumigashira (Yari corps squad leader) sprites, slicing, clips, prefab and data.

Kumigashira leads the Ashigaru spearmen of the yari-gumi. It is built from Ashigaru's exported
frames (same 320x192 frame, PPU 48, pivot and body poses), so the shared EnemyController AI drives it,
but it reads as a higher rank and fights like a veteran:

Look (every frame, deterministic):
  * Palette kept close to Ashigaru: deeper crimson lacquer, darker navy cloth, brighter gold trim.
  * Rank marks: sashimono banner on the back (crimson, gold mon), gold mon + finial on the jingasa,
    jumonji-yari (cross-bladed spear head) with a crimson tassel.
  * The hat is tracked inside each source clip; the banner follows the hat's tilt and lies on the
    ground once the body has settled in Death.

Moveset (veteran timing, same AI states):
  * Telegraph: shorter wind-up with a glint on the spear tip so the attack stays readable.
  * Attack = "Sandanzuki": three rapid thrusts (hit windows id 1) and a rising sweep finisher
    (window id 2 -> EnemyDataSO extra attack, heavy). Speed lines and the sweep arc are drawn in.
  * Recover and Turn are faster than Ashigaru's.

Run after ashigaru_sprites.py (it reads the exported Ashigaru sheets). --output-root writes elsewhere.
"""
from __future__ import annotations

import argparse
import colorsys
import hashlib
import json
import math
import re
from collections import deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import ashigaru_sprites as base
import ninja_sprites as ninja
from ashigaru_unity import write_native

ROOT = Path(__file__).resolve().parents[2]
W, H, PPU = base.W, base.H, base.PPU
NAME = 'Kumigashira'
CORPS = 'Yari'
PREFIX = f'Enemy_{NAME}_'
BASE_PREFIX = base.PREFIX
ART = Path(f'Assets/_Project/Art/Characters/Enemies/{CORPS}/{NAME}')
ANIM = Path(f'Assets/_Project/Animations/Enemies/{CORPS}/{NAME}')
PREVIEW = Path(f'Docs/Characters/img/{NAME}')
PREFAB = Path(f'Assets/_Project/Prefabs/Enemies/{CORPS}/Enemy_{NAME}.prefab')
BASE_PREFAB = Path(f'Assets/_Project/Prefabs/Enemies/{CORPS}/Enemy_Ashigaru.prefab')
DATA = Path(f'Assets/_Project/Data/Enemies/{CORPS}/EnemyData_{NAME}.asset')
BASE_DATA = Path(f'Assets/_Project/Data/Enemies/{CORPS}/EnemyData_Ashigaru.asset')

ATTACK = 'Sandanzuki'
THRUST_ID, FINISHER_ID = 1, 2

# Each elite clip = list of (source Ashigaru clip, source frame, effect). Effects are drawn on top of the
# rank-dressed source frame. Shared boundary poses (Telegraph end = attack start, attack end = Recover
# start, Recover/Hurt end = Idle) come from the same source frames, so clip changes never pop.
CLIPS = {
    'Idle': [('Idle', i, None) for i in range(6)],
    'Walk': [('Walk', i, None) for i in range(8)],
    'Chase': [('Chase', i, None) for i in range(8)],
    'Turn': [('Turn', i, None) for i in range(3)],
    'Telegraph': [('Telegraph', 0, None), ('Telegraph', 1, None), ('Telegraph', 2, 'glint'), ('Telegraph', 3, 'glint_big')],
    ATTACK: [('Thrust', 0, 'glint_big'), ('Thrust', 1, 'smear'), ('Thrust', 3, None), ('Thrust', 1, 'smear'),
             ('Thrust', 3, None), ('Thrust', 2, 'smear_big'), ('Thrust', 3, None),
             ('Turn', 1, 'arc'), ('Turn', 2, 'arc_big'), ('Thrust', 3, None)],
    'Recover': [('Recover', i, None) for i in range(4)],
    'HurtLight': [('HurtLight', i, None) for i in range(3)],
    'HurtHeavy': [('HurtHeavy', i, None) for i in range(4)],
    'Death': [('Death', i, None) for i in range(6)],
}
TIMINGS = {
    **base.TIMINGS,
    'Turn': [120, 120, 120],
    'Telegraph': [100, 120, 140, 200],
    ATTACK: [80, 70, 60, 70, 60, 80, 70, 90, 110, 150],
    'Recover': [110, 130, 150, 200],
}
TIMINGS = {name: TIMINGS[name] for name in CLIPS}
EVENTS = {ATTACK: [{'frame': 1, 'fn': 'HitboxOpen', 'intArg': THRUST_ID}, {'frame': 2, 'fn': 'HitboxClose'},
                   {'frame': 3, 'fn': 'HitboxOpen', 'intArg': THRUST_ID}, {'frame': 4, 'fn': 'HitboxClose'},
                   {'frame': 5, 'fn': 'HitboxOpen', 'intArg': THRUST_ID}, {'frame': 6, 'fn': 'HitboxClose'},
                   {'frame': 7, 'fn': 'HitboxOpen', 'intArg': FINISHER_ID}, {'frame': 9, 'fn': 'HitboxClose'}]}
LOOPING = ('Idle', 'Walk', 'Chase')

# Hat seeds where tracking cannot follow the hat between frames (it whips 70 px in HurtHeavy).
HAT_SEEDS = {('HurtHeavy', 1): (185, 110)}
SETTLED_DEATH_FROM = 3   # Death frames from here on show the banner lying on the ground

HAT_MIN, HAT_MAX = 150, 800
HAT_TRACK_OVERLAP = 30
HAT_JUMP_LIMIT = 80

# Balance seeded into EnemyData_Kumigashira.asset on first export only (designers own it after).
DATA_OVERRIDES = {
    '_chaseSpeed': '5.2', '_visionRange': '8.5', '_visionHalfAngle': '40', '_loseSightTime': '3',
    '_maxChaseDistance': '18', '_attackCooldown': '0.7',
    '_maxHealth': '150', '_maxPoise': '60', '_poiseRegenDelay': '1', '_poiseRegenRate': '30',
    '_damage': '18', '_poiseDamage': '20', '_knockbackForce': '5', '_knockbackLift': '1.5',
}
FINISHER = {'_damage': 30, '_poiseDamage': 60, '_isHeavy': 1, '_knockbackForce': 9, '_knockbackLift': 5}

# ───────────────────────────── Palette ─────────────────────────────
OUTLINE = (14, 10, 16, 255)
GOLD = (246, 196, 64, 255)
GOLD_DARK = (176, 116, 24, 255)
STEEL = [(120, 124, 140, 255), (176, 182, 198, 255), (222, 226, 236, 255)]
TASSEL = [(122, 22, 34, 255), (178, 38, 48, 255)]
FLAG = [(118, 20, 32, 255), (164, 30, 44, 255)]
POLE = (46, 32, 30, 255)
STREAK = [(150, 160, 196, 255), (226, 232, 244, 255)]
GLINT = (255, 252, 236, 255)
INK = {'o': OUTLINE, 'a': STEEL[0], 'b': STEEL[1], 'c': STEEL[2], 'r': TASSEL[0], 'R': TASSEL[1],
       'g': GOLD, 'G': GOLD_DARK, 'f': FLAG[0], 'F': FLAG[1], 'k': POLE}


def guid(name):
    return hashlib.md5(f'SecretMission/{NAME}/{name}'.encode()).hexdigest()


def meta_file(path, root, importer='DefaultImporter'):
    path, root = path.resolve(), root.resolve()
    dst = Path(str(path) + '.meta')
    if not dst.exists():
        folder = 'folderAsset: yes\n' if path.is_dir() else ''
        dst.write_text(f'fileFormatVersion: 2\nguid: {guid(path.relative_to(root).as_posix())}\n{folder}'
                       f'{importer}:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')


# ───────────────────────────── Colour ─────────────────────────────

def classify(r, g, b):
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    h *= 360
    if v < 0.13:
        return 'outline'
    if 195 <= h <= 270 and v < 0.55 and (s > 0.28 or (s > 0.16 and v < 0.45)):
        return 'cloth'
    if 28 <= h <= 60 and s >= 0.6:
        return 'gold'
    if s < 0.22:
        return 'neutral'
    if (h >= 330 or h < 25) and s >= 0.3 and (v < 0.75 or h < 20 or h >= 330):
        return 'lacquer'
    return 'other'


def _hsv(h, s, v):
    r, g, b = colorsys.hsv_to_rgb((h % 360) / 360, min(1, max(0, s)), min(1, max(0, v)))
    return round(r * 255), round(g * 255), round(b * 255)


def recolor(pixel):
    """Close to Ashigaru on purpose: same materials, a richer officer's finish."""
    r, g, b, a = pixel
    if not a:
        return pixel
    kind = classify(r, g, b)
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    if kind == 'lacquer':   # deeper shu-urushi crimson
        return (*_hsv(354, s * 1.08, v * 0.88), a)
    if kind == 'cloth':     # darker navy
        return (*_hsv(h * 360 + 4, s * 0.9, v * 0.8), a)
    if kind == 'gold':
        return (*_hsv(h * 360 + 4, s * 1.05, v * 1.12), a)
    return pixel


# ───────────────────────────── Geometry ─────────────────────────────

def components(pixels, diagonal=False):
    steps = ((1, 0), (-1, 0), (0, 1), (0, -1)) + (((1, 1), (-1, -1), (1, -1), (-1, 1)) if diagonal else ())
    done, result = set(), []
    for seed in sorted(pixels, key=lambda p: (p[1], p[0])):
        if seed in done:
            continue
        seen, queue = {seed}, deque([seed])
        while queue:
            x, y = queue.popleft()
            for dx, dy in steps:
                n = (x + dx, y + dy)
                if n in pixels and n not in seen:
                    seen.add(n)
                    queue.append(n)
        done |= seen
        result.append(frozenset(seen))
    return result


def opaque_of(frame, kind):
    px = frame.load()
    return {(x, y) for y in range(H) for x in range(W) if px[x, y][3] and classify(*px[x, y][:3]) == kind}


def centroid(points):
    return sum(x for x, _ in points) / len(points), sum(y for _, y in points) / len(points)


def find_hat(frame, previous, seed=None):
    """The jingasa: a mid-sized lacquer piece. Seeded, tracked by overlap, or the highest one."""
    hats = [c for c in components(opaque_of(frame, 'lacquer')) if HAT_MIN <= len(c) <= HAT_MAX]
    if not hats:
        return None
    if seed:
        return next(c for c in hats if seed in c)
    if previous:
        best = max(hats, key=lambda c: len(c & previous))
        if len(best & previous) >= HAT_TRACK_OVERLAP:
            return best
        px_, py_ = centroid(previous)
        near = [c for c in hats if 0.6 <= len(c) / len(previous) <= 1.6
                and math.dist(centroid(c), (px_, py_)) <= HAT_JUMP_LIMIT]
        return min(near, key=lambda c: math.dist(centroid(c), (px_, py_))) if near else None
    return min(hats, key=lambda c: (centroid(c)[1], min(c)))


def hat_geometry(frame, hat):
    """Brim line (gold rim) and the cone's 'up' normal, so details follow the hat when it tilts."""
    px = frame.load()
    rim = set()
    for x, y in hat:
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1), (x, y + 2), (x + 2, y), (x - 2, y)):
            if n not in hat and 0 <= n[0] < W and 0 <= n[1] < H and px[n][3] and classify(*px[n][:3]) == 'gold':
                rim.add(n)
    cx, cy = centroid(hat)
    if len(rim) >= 8:
        rx, ry = centroid(rim)
        sxx = sum((x - rx) ** 2 for x, _ in rim)
        syy = sum((y - ry) ** 2 for _, y in rim)
        sxy = sum((x - rx) * (y - ry) for x, y in rim)
        angle = 0.5 * math.atan2(2 * sxy, sxx - syy)
        nx, ny = -math.sin(angle), math.cos(angle)
        if (cx - rx) * nx + (cy - ry) * ny < 0:
            nx, ny = -nx, -ny
    else:
        rx, ry, nx, ny = cx, cy + 6, 0.0, -1.0
    apex = max(hat, key=lambda p: ((p[0] - rx) * nx + (p[1] - ry) * ny, -abs((p[0] - rx) * ny - (p[1] - ry) * nx)))
    return {'centre': (cx, cy), 'rim': (rx, ry), 'apex': apex, 'up': (nx, ny), 'pixels': hat}


def is_steel(p):
    r, g, b, a = p
    return a and b >= r and max(r, g, b) > 120 and max(r, g, b) - min(r, g, b) < 70


def find_blade(frame):
    """Spear head: largest steel piece; axis by PCA, oriented away from the body."""
    px = frame.load()
    steel = {(x, y) for y in range(H) for x in range(W) if is_steel(px[x, y])}
    pieces = components(steel, diagonal=True)
    if not pieces or len(max(pieces, key=len)) < 40:
        return None
    blade = max(pieces, key=len)
    cx, cy = centroid(blade)
    sxx = sum((x - cx) ** 2 for x, _ in blade)
    syy = sum((y - cy) ** 2 for _, y in blade)
    sxy = sum((x - cx) * (y - cy) for x, y in blade)
    angle = 0.5 * math.atan2(2 * sxy, sxx - syy)
    dx, dy = math.cos(angle), math.sin(angle)
    alpha = frame.getchannel('A')
    body = [(x, y) for y in range(0, H, 2) for x in range(0, W, 2) if alpha.getpixel((x, y))]
    bx, by = centroid(body)
    proj = [(x - cx) * dx + (y - cy) * dy for x, y in blade]
    lo, hi = min(proj), max(proj)
    if (bx - cx) * dx + (by - cy) * dy > 0:
        dx, dy, lo, hi = -dx, -dy, -hi, -lo
    return {'base': (cx + dx * lo, cy + dy * lo), 'tip': (cx + dx * hi, cy + dy * hi), 'dir': (dx, dy)}


# ───────────────────────────── Drawing ─────────────────────────────

def stamp(frame, art, origin, col_dir=(1, 0), row_dir=(0, 1), behind=False, ink=INK):
    """Paint a character grid with its columns along col_dir and rows along row_dir (nearest sampling).
    Outline cells never cover existing pixels; behind=True paints only into transparent pixels."""
    px = frame.load()
    ox, oy = origin
    (ax, ay), (bx, by) = col_dir, row_dir
    det = ax * by - ay * bx
    reach = len(art) + len(art[0]) + 2
    for y in range(max(0, int(oy - reach)), min(H, int(oy + reach) + 1)):
        for x in range(max(0, int(ox - reach)), min(W, int(ox + reach) + 1)):
            rx, ry = x - ox, y - oy
            col = round((rx * by - ry * bx) / det)
            row = round((ax * ry - ay * rx) / det)
            if 0 <= row < len(art) and 0 <= col < len(art[0]) and art[row][col] != '.':
                cell = art[row][col]
                if px[x, y][3] and (behind or cell == 'o'):
                    continue
                px[x, y] = ink[cell]


CROSS_UPPER = ["......ooo..",
               ".....occco.",
               "....obcco..",
               "...obbco...",
               "..obbbo....",
               "..obbo.....",
               "..obbo.....",
               "..obbo.....",
               "..obbo.....",
               "..oabo.....",
               "..oabo....."]
CROSS = CROSS_UPPER + ["..oabo....."] + [r.replace('c', 'b').replace('bb', 'ab') for r in CROSS_UPPER[::-1]]
TASSEL_ART = [".oooo.", "orRRro", "orRRro", "orRrro", "oRRrro", "orRRro", "orRrRo", "oRrRro", "orRrro", ".oRro.", "..oo.."]
FINIAL = [".ooo.", "ogggo", "oGggo", ".ooo."]
MON = ["..ggg..", ".g...g.", "g..g..g", "g.ggg.g", "g..g..g", ".g...g.", "..ggg.."]


def banner_art(width=14, flag_rows=30, pole_rows=40):
    """Sashimono seen from the side: column 0-3 = pole, then the flag hanging toward the back."""
    rows = ['o' * (width + 1), 'okk' + 'k' * (width - 3) + 'o', 'o' * (width + 1)]
    for r in range(flag_rows):
        if r == flag_rows - 1:
            rows.append('okko' + 'o' * (width - 3))
            continue
        rows.append('okko' + ''.join('o' if c == width - 4 else ('F' if c < 3 else 'f') for c in range(width - 3)))
    grid = [list(r) for r in rows]
    my, mx = 3 + flag_rows // 2 - 4, 4 + (width - 4) // 2 - 3
    for dy, line in enumerate(MON):
        for dx, cell in enumerate(line):
            if cell == 'g':
                grid[my + dy][mx + dx] = 'g'
    rows = [''.join(r) for r in grid] + ['okko' + '.' * (width - 3)] * pole_rows + ['oooo' + '.' * (width - 3)]
    return rows


BANNER = banner_art()
FALLEN_BANNER = ["oooooooooooooooooooooooooooooooooooooooooooooooo",
                 "okkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkko",
                 "oooooooooooooooooooooooooooooooooooooooooooooooo"]
FALLEN_FLAG = ["oooooooooooooooooooooooooooooo",
               "oFFfffffffffgggffffffffffffffo",
               "oFffffffffffgfgffffffffffffffo",
               "oFFfffffffffgggffffffffffffffo",
               "oooooooooooooooooooooooooooooo"]


def dress_spear(frame, blade):
    (bx, by), (dx, dy) = blade['base'], blade['dir']
    # Columns run along the blade from 2 px behind its socket; rows across it, centred on the axis.
    ox = bx - dx * 2 + dy * 11
    oy = by - dy * 2 - dx * 11
    stamp(frame, CROSS, (ox, oy), col_dir=(dx, dy), row_dir=(-dy, dx))
    stamp(frame, TASSEL_ART, (round(bx - dx * 5) - 3, round(by - dy * 5) + 1))


def dress_hat(frame, geo):
    (ux, uy), (ax, ay) = geo['up'], geo['apex']
    side = (-uy, ux)
    stamp(frame, FINIAL, (ax + ux * 3 - side[0] * 2, ay + uy * 3 - side[1] * 2), col_dir=side, row_dir=(-ux, -uy))
    cx, cy = geo['centre']
    stamp(frame, MON, (cx - side[0] * 3 + ux * 3, cy - side[1] * 3 + uy * 3), col_dir=side, row_dir=(-ux, -uy))


def add_banner(frame, geo):
    """Sashimono behind the figure: pole along the hat's up axis, flag toward the back (facing right)."""
    (ux, uy), (rx, ry) = geo['up'], geo['rim']
    back = (uy, -ux)
    top = (rx + ux * 44 + back[0] * 16 - back[0] * 1.5, ry + uy * 44 + back[1] * 16 - back[1] * 1.5)
    layer = Image.new('RGBA', frame.size)
    stamp(layer, BANNER, top, col_dir=back, row_dir=(-ux, -uy))
    layer.alpha_composite(frame)
    return layer


def add_fallen_banner(frame):
    """Settled Death: the banner has fallen and lies across the dropped spear, behind the body."""
    alpha = frame.getchannel('A')
    body_left = min(x for x in range(W) if any(alpha.getpixel((x, y)) for y in range(H - 40, H - 12)))
    x0 = max(2, body_left - 40)
    out = frame.copy()
    stamp(out, FALLEN_BANNER, (x0, H - 7))
    stamp(out, FALLEN_FLAG, (x0 + 2, H - 12))
    out.alpha_composite(frame.crop((body_left, 0, W, H)), (body_left, 0))
    return out


def draw_behind(frame, points, color):
    px = frame.load()
    for x, y in points:
        x, y = round(x), round(y)
        if 0 <= x < W and 0 <= y < H and not px[x, y][3]:
            px[x, y] = color


def thrust_smear(frame, blade, big):
    (tx, ty), (dx, dy) = blade['tip'], blade['dir']
    nx, ny = -dy, dx
    # Air streaks just outside the cross blades, trailing back from the tip.
    lanes = [(-14, 2, 34, 1), (14, 6, 28, 1), (-18, 10, 20, 0), (18, 14, 16, 0)]
    if big:
        lanes += [(-22, 4, 40, 0), (22, 8, 34, 0)]
    for offset, start, length, shade in lanes:
        pts = [(tx - dx * t + nx * offset, ty - dy * t + ny * offset) for t in range(start, start + length)]
        draw_behind(frame, pts, STREAK[shade])


def glint(frame, blade, big):
    (tx, ty), (dx, dy) = blade['tip'], blade['dir']
    cx, cy = round(tx + dx * 2), round(ty + dy * 2)
    reach = 6 if big else 4
    px = frame.load()
    cells = [(cx + i, cy) for i in range(-reach, reach + 1)] + [(cx, cy + i) for i in range(-reach, reach + 1)]
    if big:
        cells += [(cx + i, cy + i) for i in (-2, -1, 1, 2)] + [(cx + i, cy - i) for i in (-2, -1, 1, 2)]
    for x, y in cells:
        if 0 <= x < W and 0 <= y < H:
            px[x, y] = GLINT
    if 0 <= cx < W and 0 <= cy < H:
        px[cx, cy] = GOLD


SWEEP_RADIUS = 64


def sweep_arc(frame, blade, big):
    """Rising sweep: arc traced by the spear tip from level (thrust) up to the current angle.
    The arc is only measured (it sizes the finisher hitbox), not drawn: drawn, it read as a stray second
    blade beside the spear head. The tip glint on the top frame carries the hit instead."""
    (tx, ty), (dx, dy) = blade['tip'], blade['dir']
    px_, py_ = tx - dx * SWEEP_RADIUS, ty - dy * SWEEP_RADIUS
    end = math.atan2(dy, dx)
    steps = 120
    width = 9 if big else 6
    points = []
    # Crescent: thickest mid-swing, a light leading edge over a darker body.
    for i in range(steps + 1):
        f = i / steps
        a = end * f
        thick = 1 + round(width * math.sin(math.pi * min(1.0, f * 1.15)))
        for k in range(thick + 1):
            radius = SWEEP_RADIUS + 1 - k
            pt = (px_ + math.cos(a) * radius, py_ + math.sin(a) * radius)
            points.append(pt)
    if big:
        glint(frame, blade, True)
    return points


# ───────────────────────────── Frames ─────────────────────────────

def base_frames(root, name):
    with Image.open(root / base.ART / f'{BASE_PREFIX}{name}.png') as sheet:
        sheet = sheet.convert('RGBA')
        return [sheet.crop((i * W, 0, (i + 1) * W, H)) for i in range(sheet.width // W)]


def dress_source(root):
    """Rank-dressed version of every Ashigaru source frame, keyed by (clip, index).
    Hats are tracked along each source clip; identical source poses get one identical result."""
    dressed, by_pixels, blades = {}, {}, {}
    for clip in base.TIMINGS:
        hat = None
        for index, src in enumerate(base_frames(root, clip)):
            key = src.tobytes()
            if key in by_pixels:
                dressed[clip, index], blades[clip, index], hat = by_pixels[key]
                continue
            settled = clip == 'Death' and index >= SETTLED_DEATH_FROM
            hat = find_hat(src, hat, HAT_SEEDS.get((clip, index)))
            blade = find_blade(src)
            frame = Image.new('RGBA', src.size)
            frame.putdata([recolor(p) for p in src.get_flattened_data()])
            if hat:
                geo = hat_geometry(src, hat)
                dress_hat(frame, geo)
            if blade:
                dress_spear(frame, blade)
            if settled:
                frame = add_fallen_banner(frame)
            elif hat:
                frame = add_banner(frame, geo)
            dressed[clip, index], blades[clip, index] = frame, blade
            by_pixels[key] = (frame, blade, hat)
    return dressed, blades


def build_frames(root):
    dressed, blades = dress_source(root)
    frames, arcs = {}, []
    for name, spec in CLIPS.items():
        clip = []
        for source, index, effect in spec:
            frame = dressed[source, index].copy()
            blade = blades[source, index]
            if effect in ('smear', 'smear_big'):
                thrust_smear(frame, blade, effect == 'smear_big')
                if effect == 'smear_big':
                    glint(frame, blade, False)
            elif effect in ('glint', 'glint_big'):
                glint(frame, blade, effect == 'glint_big')
            elif effect in ('arc', 'arc_big'):
                arcs += sweep_arc(frame, blade, effect == 'arc_big')
                arcs += [blade['tip'], blade['base']]
            clip.append(frame)
        assert len(clip) == len(TIMINGS[name]), name
        frames[name] = clip
    return frames, arcs


def units_box(points, pad=8):
    left = min(x for x, _ in points) - pad
    right = max(x for x, _ in points) + pad
    top = min(y for _, y in points) - pad
    bottom = max(y for _, y in points) + pad
    return {'center': {'x': round(((left + right) / 2 - W / 2) / PPU, 4), 'y': round((H - (top + bottom) / 2) / PPU, 4)},
            'size': {'x': round((right - left) / PPU, 4), 'y': round((bottom - top) / PPU, 4)}}


# ───────────────────────────── Data ─────────────────────────────

def sprite_meta(sheet, count):
    text = base.sprite_meta(sheet, count)
    return re.sub(r'^guid: \w+$', f'guid: {guid(sheet)}', text, count=1, flags=re.M)


def manifest():
    return {'frameWidth': W, 'frameHeight': H, 'pixelsPerUnit': PPU, 'pivot': {'x': 0.5, 'y': 0},
            'animations': [{'name': name, 'sheet': PREFIX + name + '.png', 'loop': name in LOOPING,
                            'durationsMs': timing, 'events': EVENTS.get(name, [])} for name, timing in TIMINGS.items()]}


def hit_windows():
    starts = [sum(TIMINGS[ATTACK][:e['frame']]) for e in EVENTS[ATTACK]]
    return [{'attackId': EVENTS[ATTACK][i]['intArg'], 'openMs': starts[i], 'closeMs': starts[i + 1]}
            for i in range(0, len(starts), 2)]


def moveset(arc_points):
    thrust_box = json.loads((ROOT / base.ART / f'{BASE_PREFIX}Moveset.json').read_text())['primaryAttack']['hitboxLocalUnits']
    return {
        'schemaVersion': 1, 'animationManifest': f'{PREFIX}Animations.json', 'corps': CORPS, 'squadOf': 'Ashigaru',
        'implementation': 'Yari corps squad leader on the shared EnemyController; HitboxOpen(id) picks EnemyDataSO.GetAttack(id).',
        'primaryAttack': {
            'name': ATTACK, 'sequence': ['Telegraph', ATTACK, 'Recover'], 'lockFacingUntil': 'Recover completes',
            'telegraphMs': sum(TIMINGS['Telegraph']), 'attackMs': sum(TIMINGS[ATTACK]), 'recoveryMs': sum(TIMINGS['Recover']),
            'windows': hit_windows(),
            'hitboxLocalUnits': {str(THRUST_ID): thrust_box, str(FINISHER_ID): units_box(arc_points)},
            'damageApplicationsPerTargetPerWindow': 1, 'mirrorHitboxWithFacing': True, 'disableHitboxOnInterrupt': True,
            'finisher': 'Rising sweep (kiri-age) after three thrusts; heavy hit, knocks the target down.'},
        'movement': {'patrol': 'Walk', 'pursuit': 'Chase', 'reorient': 'Turn', 'rootMotion': False},
        'reactions': {'light': 'HurtLight', 'heavy': 'HurtHeavy', 'lethal': 'Death'},
        'balancing': f'HP, poise, damage, both attacks and speeds: {DATA.as_posix()}.'}


def asset_guid(root, rel):
    return re.search(r'^guid: (\w+)', (root / (str(rel) + '.meta')).read_text(), re.M)[1]


def replace_once(text, pattern, repl):
    text, n = re.subn(pattern, repl, text, flags=re.M)
    if n != 1:
        raise ValueError(f'Expected one match for {pattern!r}, got {n}')
    return text


def write_data(root, finisher_box):
    """Seeded once from the live Ashigaru data so new EnemyDataSO fields are carried over."""
    dst = root / DATA
    if not dst.exists():
        text = replace_once((ROOT / BASE_DATA).read_text(), r'^  m_Name: .*$', f'  m_Name: EnemyData_{NAME}')
        text = replace_once(text, r'^  _corps: .*$', '  _corps: 1')
        for key, value in DATA_OVERRIDES.items():
            text = replace_once(text, rf'^(\s+){key}: .*$', rf'\g<1>{key}: {value}')
        c, s = finisher_box['center'], finisher_box['size']
        extra = ('  _extraAttacks:\n  - ' + '\n    '.join(f'{k}: {v}' for k, v in FINISHER.items())
                 + f"\n    _hitboxOffset: {{x: {c['x']:g}, y: {c['y']:g}}}\n    _hitboxSize: {{x: {s['x']:g}, y: {s['y']:g}}}")
        text = replace_once(text, r'^  _extraAttacks: \[\]$', extra)
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_text(text)
    meta_file(dst, root, 'NativeFormatImporter')


def write_prefab(root):
    """Seeded once from the live Ashigaru prefab: same body, layers and AI components, elite art + data."""
    dst = root / PREFAB
    if not dst.exists():
        text = (ROOT / BASE_PREFAB).read_text()
        text = replace_once(text, r'^  m_Name: Enemy_Ashigaru$', f'  m_Name: Enemy_{NAME}')
        idle = f'{PREFIX}Idle'
        text = replace_once(text, r'^  m_Sprite: \{.*\}$',
                            f'  m_Sprite: {{fileID: {ninja.stable_id(idle + "_0")}, guid: {guid(idle)}, type: 3}}')
        text = replace_once(text, r'^  m_Controller: \{.*\}$',
                            f'  m_Controller: {{fileID: 9100000, guid: {asset_guid(root, ANIM / f"{NAME}_AC.controller")}, type: 2}}')
        text = replace_once(text, r'^  _data: \{.*\}$',
                            f'  _data: {{fileID: 11400000, guid: {asset_guid(root, DATA)}, type: 2}}')
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_text(text)
    meta_file(dst, root, 'PrefabImporter')


# ───────────────────────────── Previews ─────────────────────────────

def preview(im, scale=2):
    return base.preview(im, scale)


def write_previews(root, frames):
    docs = root / PREVIEW
    docs.mkdir(parents=True, exist_ok=True)
    for stale in docs.glob(f'{PREFIX}*.gif'):
        if stale.stem[len(PREFIX):] not in frames and stale.stem != f'{PREFIX}AttackCycle':
            stale.unlink()
    font = ImageFont.load_default(size=16)
    columns = max(map(len, frames.values()))
    contact = Image.new('RGB', (columns * W + 170, len(frames) * (H + 28)), (20, 18, 30))
    draw = ImageDraw.Draw(contact)
    for row, (name, clip) in enumerate(frames.items()):
        previews = [preview(im) for im in clip]
        loop = {'loop': 0} if name in LOOPING else {}
        previews[0].save(docs / f'{PREFIX}{name}.gif', save_all=True, append_images=previews[1:],
                         duration=TIMINGS[name], disposal=2, **loop)
        y = row * (H + 28)
        draw.text((12, y + 42), name, fill='#dfbc70', font=font)
        draw.text((12, y + 65), f'{len(clip)}f / {sum(TIMINGS[name])}ms', fill='#a8b2c3', font=font)
        for i, im in enumerate(clip):
            contact.paste(preview(im, 1), (170 + i * W, y))
        for i, ms in enumerate(TIMINGS[name]):
            draw.text((176 + i * W, y + H + 3), f'{i}: {ms}ms', fill='#a8b2c3', font=font)
    contact.save(docs / f'{PREFIX}ContactSheet.png')
    preview(frames['Idle'][0], 4).save(docs / f'{PREFIX}Design.png')
    left, right = preview(base_frames(ROOT, 'Idle')[0], 3), preview(frames['Idle'][0], 3)
    pair = Image.new('RGB', (left.width * 2, left.height))
    pair.paste(left, (0, 0))
    pair.paste(right, (left.width, 0))
    pair.save(docs / f'{PREFIX}VsAshigaru.png')
    seq = ['Telegraph', ATTACK, 'Recover']
    cycle = [preview(im) for n in seq for im in frames[n]]
    cycle[0].save(docs / f'{PREFIX}AttackCycle.gif', save_all=True, append_images=cycle[1:],
                  duration=[t for n in seq for t in TIMINGS[n]], disposal=2)


# ───────────────────────────── Export ─────────────────────────────

def write_outputs(root):
    art = root / ART
    art.mkdir(parents=True, exist_ok=True)
    meta_file(art, root)
    frames, arc_points = build_frames(ROOT)
    for name, clip in frames.items():
        sheet = Image.new('RGBA', (W * len(clip), H))
        for i, im in enumerate(clip):
            sheet.alpha_composite(im, (W * i, 0))
        sheet.save(art / f'{PREFIX}{name}.png', optimize=True)
        (art / f'{PREFIX}{name}.png.meta').write_text(sprite_meta(PREFIX + name, len(clip)))
    moves = moveset(arc_points)
    for label, obj in [('Animations', manifest()), ('Moveset', moves)]:
        path = art / f'{PREFIX}{label}.json'
        path.write_text(json.dumps(obj, indent=2) + '\n')
        meta_file(path, root, 'TextScriptImporter')
    write_native(root, manifest(), guid, ninja.stable_id, meta_file,
                 sheet_prefix=PREFIX, anim_dir=ANIM, clip_prefix=f'{NAME}_', prefab=None)
    write_data(root, moves['primaryAttack']['hitboxLocalUnits'][str(FINISHER_ID)])
    write_prefab(root)
    write_previews(root, frames)
    print(f'{NAME}: {len(frames)} animations, {sum(map(len, frames.values()))} frames → {art}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--output-root', type=Path, default=ROOT)
    write_outputs(parser.parse_args().output_root.resolve())
