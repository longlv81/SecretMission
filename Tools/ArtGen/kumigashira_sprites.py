#!/usr/bin/env python3
"""Export the Kumigashira (elite Ashigaru squad leader) sprites, slicing, clips, prefab and data.

The elite reuses Ashigaru's exported frames pose-for-pose (same 320x192 frame, PPU 48, pivot,
frame counts, timings and hitbox window) so the shared EnemyController AI and every hit/hurt contract
work unchanged. Only the look changes, in three deterministic passes per frame:

1. Palette swap: red-brown lacquer (armor, jingasa, spear shaft) -> black lacquer; indigo cloth ->
   deep crimson; gold trim slightly brighter. Skin, leg wraps, outline and steel stay as they are.
2. Gold mon (rank crest) painted on the jingasa. The hat is tracked frame to frame inside a clip;
   once it turns away (Death) the crest is dropped instead of jumping onto the armor.
3. A 1 px crimson rim around the silhouette so the elite reads at a glance in dark stages.

Run after ashigaru_sprites.py (it reads the exported Ashigaru sheets). --output-root writes elsewhere.
"""
from __future__ import annotations

import argparse
import colorsys
import hashlib
import json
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
PREFIX = f'Enemy_{NAME}_'
BASE_PREFIX = base.PREFIX
ART = Path(f'Assets/_Project/Art/Characters/Enemies/{NAME}')
ANIM = Path(f'Assets/_Project/Animations/Enemies/{NAME}')
PREVIEW = Path(f'Docs/Characters/img/{NAME}')
PREFAB = Path(f'Assets/_Project/Prefabs/Enemies/Enemy_{NAME}.prefab')
BASE_PREFAB = Path('Assets/_Project/Prefabs/Enemies/Enemy_Ashigaru.prefab')
DATA = Path(f'Assets/_Project/Data/Enemies/EnemyData_{NAME}.asset')
BASE_DATA = Path('Assets/_Project/Data/Enemies/EnemyData_Ashigaru.asset')
TIMINGS = base.TIMINGS

GOLD = (246, 196, 64, 255)
RIM = (150, 26, 44, 255)
HAT_MIN, HAT_MAX = 150, 800      # lacquer components outside this size are plates/shaft, never the hat
HAT_TRACK_OVERLAP = 30           # pixels shared with the previous frame's hat to count as the same hat

# Elite balance seeded into EnemyData_Kumigashira.asset on first export only (designers own it after).
DATA_OVERRIDES = {
    '_chaseSpeed': '5.2', '_visionRange': '8.5', '_visionHalfAngle': '40', '_loseSightTime': '3',
    '_maxChaseDistance': '18', '_attackCooldown': '0.5',
    '_maxHealth': '150', '_maxPoise': '60', '_poiseRegenDelay': '1', '_poiseRegenRate': '30',
    '_damage': '30', '_poiseDamage': '40', '_knockbackForce': '8', '_knockbackLift': '2.5',
}


def guid(name):
    return hashlib.md5(f'SecretMission/{NAME}/{name}'.encode()).hexdigest()


def meta_file(path, root, importer='DefaultImporter'):
    path, root = path.resolve(), root.resolve()
    dst = Path(str(path) + '.meta')
    if not dst.exists():
        folder = 'folderAsset: yes\n' if path.is_dir() else ''
        dst.write_text(f'fileFormatVersion: 2\nguid: {guid(path.relative_to(root).as_posix())}\n{folder}'
                       f'{importer}:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')


# ───────────────────────────── Art ─────────────────────────────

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
    r, g, b, a = pixel
    if not a:
        return pixel
    kind = classify(r, g, b)
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    if kind == 'lacquer':   # kuro-urushi: black lacquer keeps the plate shading
        return (*_hsv(235, 0.22, 0.10 + v * 0.62), a)
    if kind == 'cloth':     # deep crimson hood, hakama and tabi
        return (*_hsv(352, 0.68, 0.12 + v * 1.15), a)
    if kind == 'gold':
        return (*_hsv(h * 360 + 4, s * 1.05, v * 1.1), a)
    return pixel


def lacquer_components(frame):
    px = frame.load()
    pixels = {(x, y) for y in range(H) for x in range(W) if px[x, y][3] and classify(*px[x, y][:3]) == 'lacquer'}
    done, components = set(), []
    for seed in sorted(pixels, key=lambda p: (p[1], p[0])):
        if seed in done:
            continue
        seen, queue = {seed}, deque([seed])
        while queue:
            x, y = queue.popleft()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n in pixels and n not in seen:
                    seen.add(n)
                    queue.append(n)
        done |= seen
        if HAT_MIN <= len(seen) <= HAT_MAX:
            components.append(frozenset(seen))
    return components


def find_hat(frame, previous):
    """previous: None = first frame of the clip, a set = last hat, False = hat lost earlier in the clip."""
    if previous is False:
        return False
    components = lacquer_components(frame)
    if previous:
        best = max(components, key=lambda c: len(c & previous), default=None)
        return best if best and len(best & previous) >= HAT_TRACK_OVERLAP else False
    # Every clip starts upright: the jingasa is the highest lacquer piece.
    return min(components, key=lambda c: (sum(y for _, y in c) / len(c), min(c)), default=False)


def elite_frame(src, previous_hat=None):
    hat = find_hat(src, previous_hat)
    out = Image.new('RGBA', src.size)
    out.putdata([recolor(p) for p in src.get_flattened_data()])
    px = out.load()
    if hat:
        cx = round(sum(x for x, _ in hat) / len(hat))
        cy = round(sum(y for _, y in hat) / len(hat))
        for dx in range(-2, 3):
            for dy in range(-2, 3):
                ring = max(abs(dx), abs(dy)) == 2 and abs(dx) + abs(dy) < 4
                if ring or (dx, dy) == (0, 0):
                    px[cx + dx, cy + dy] = GOLD
    alpha = out.getchannel('A').load()
    rim = [(x, y) for y in range(1, H - 1) for x in range(1, W - 1)
           if not alpha[x, y] and (alpha[x + 1, y] or alpha[x - 1, y] or alpha[x, y + 1] or alpha[x, y - 1])]
    for p in rim:
        px[p] = RIM
    return out, hat


def base_frames(root, name):
    with Image.open(root / base.ART / f'{BASE_PREFIX}{name}.png') as sheet:
        sheet = sheet.convert('RGBA')
        return [sheet.crop((i * W, 0, (i + 1) * W, H)) for i in range(sheet.width // W)]


def build_frames(root):
    # Ashigaru reuses identical poses at clip boundaries (Idle -> Telegraph, Recover/Hurt -> Idle...).
    # Cache by source pixels so a shared pose always gets the identical elite frame (and hat crest).
    frames, cache = {}, {}
    for name in TIMINGS:
        hat, clip = None, []
        for src in base_frames(root, name):
            key = src.tobytes()
            if key in cache:
                frame, hat = cache[key]
            else:
                frame, hat = cache[key] = elite_frame(src, hat)
            clip.append(frame)
        assert len(clip) == len(TIMINGS[name]), name
        frames[name] = clip
    return frames


# ───────────────────────────── Data ─────────────────────────────

def sprite_meta(sheet, count):
    text = base.sprite_meta(sheet, count)
    return re.sub(r'^guid: \w+$', f'guid: {guid(sheet)}', text, count=1, flags=re.M)


def manifest():
    data = base.manifest()
    for anim in data['animations']:
        anim['sheet'] = PREFIX + anim['name'] + '.png'
    return data


def moveset():
    # Same poses as Ashigaru, so the attack contract (incl. measured blade hitbox) is copied, not re-measured:
    # the crimson rim would otherwise widen the measured blade by a pixel.
    data = json.loads((ROOT / base.ART / f'{BASE_PREFIX}Moveset.json').read_text())
    data['animationManifest'] = f'{PREFIX}Animations.json'
    data['variantOf'] = 'Ashigaru'
    data['implementation'] = ('Elite Ashigaru squad leader. Same poses, timings and hit window as Ashigaru; '
                              'reuses EnemyController unchanged. Stronger numbers live in EnemyData_Kumigashira.')
    data['balancing'] = 'HP, poise, damage and speeds: Data/Enemies/EnemyData_Kumigashira.asset.'
    return data


def asset_guid(root, rel):
    return re.search(r'^guid: (\w+)', (root / (str(rel) + '.meta')).read_text(), re.M)[1]


def replace_once(text, pattern, repl):
    text, n = re.subn(pattern, repl, text, flags=re.M)
    if n != 1:
        raise ValueError(f'Expected one match for {pattern!r}, got {n}')
    return text


def write_data(root):
    """Seeded once from the live Ashigaru data so new EnemyDataSO fields are carried over."""
    dst = root / DATA
    if not dst.exists():
        text = replace_once((ROOT / BASE_DATA).read_text(), r'^  m_Name: .*$', f'  m_Name: EnemyData_{NAME}')
        for key, value in DATA_OVERRIDES.items():
            text = replace_once(text, rf'^(\s+){key}: .*$', rf'\g<1>{key}: {value}')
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


def write_previews(root, frames, base_root):
    docs = root / PREVIEW
    docs.mkdir(parents=True, exist_ok=True)
    font = ImageFont.load_default(size=16)
    contact = Image.new('RGB', (8 * W + 170, len(frames) * (H + 28)), (20, 18, 30))
    draw = ImageDraw.Draw(contact)
    for row, (name, clip) in enumerate(frames.items()):
        previews = [preview(im) for im in clip]
        loop = {'loop': 0} if name in ('Idle', 'Walk', 'Chase') else {}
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
    # Side by side with the regular Ashigaru, same scale, for the art review.
    left, right = preview(base_frames(base_root, 'Idle')[0], 3), preview(frames['Idle'][0], 3)
    pair = Image.new('RGB', (left.width * 2, left.height))
    pair.paste(left, (0, 0))
    pair.paste(right, (left.width, 0))
    pair.save(docs / f'{PREFIX}VsAshigaru.png')
    seq = ['Telegraph', 'Thrust', 'Recover']
    cycle = [preview(im) for n in seq for im in frames[n]]
    cycle[0].save(docs / f'{PREFIX}AttackCycle.gif', save_all=True, append_images=cycle[1:],
                  duration=[t for n in seq for t in TIMINGS[n]], disposal=2)


# ───────────────────────────── Export ─────────────────────────────

def write_outputs(root):
    art = root / ART
    art.mkdir(parents=True, exist_ok=True)
    meta_file(art, root)
    frames = build_frames(ROOT)
    for name, clip in frames.items():
        sheet = Image.new('RGBA', (W * len(clip), H))
        for i, im in enumerate(clip):
            sheet.alpha_composite(im, (W * i, 0))
        sheet.save(art / f'{PREFIX}{name}.png', optimize=True)
        (art / f'{PREFIX}{name}.png.meta').write_text(sprite_meta(PREFIX + name, len(clip)))
    for label, obj in [('Animations', manifest()), ('Moveset', moveset())]:
        path = art / f'{PREFIX}{label}.json'
        path.write_text(json.dumps(obj, indent=2) + '\n')
        meta_file(path, root, 'TextScriptImporter')
    write_native(root, manifest(), guid, ninja.stable_id, meta_file,
                 sheet_prefix=PREFIX, anim_dir=ANIM, clip_prefix=f'{NAME}_', prefab=None)
    write_data(root)
    write_prefab(root)
    write_previews(root, frames, ROOT)
    print(f'{NAME}: {len(frames)} animations, {sum(map(len, frames.values()))} frames → {art}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--output-root', type=Path, default=ROOT)
    write_outputs(parser.parse_args().output_root.resolve())
