#!/usr/bin/env python3
"""Package the reviewed ninja export, or validate the checked-in art package.

Requires Pillow. Does not modify the live player controller, clips or prefab.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import subprocess

from PIL import Image
import ninja_sprites

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/_Project/Art/Characters/Player/Redesign'
# 43 PPU (not the art's suggested 52): the ninja stands ~2.6 u tall, a bit shorter than Kagemusha (~2.9 u).
PPU = 43
DOC = ROOT / 'Docs/Characters/PlayerNinjaRedesign'
DATA = ['Combo123.json', 'HandSeal_State.json', 'Ninjutsu.json',
        'JumpSequence.json', 'DashSequence.json', 'DoubleJumpSequence.json',
        'MoveSet_Status.json']


def write_json(path, value):
    path.write_text(json.dumps(value, indent=2) + '\n')


def dimensions(manifest, clip):
    w = clip.get('frameWidth', manifest['frameWidth'])
    h = clip.get('frameHeight', manifest['frameHeight'])
    pivot = clip.get('unityPivot', clip.get('pivot', manifest['pivot']))
    if isinstance(pivot, dict):
        pivot = [pivot['x'], pivot['y']]
    return w, h, pivot


def texture_meta(path, w, h, count, pivot):
    # Reuse the project's established Unity13 TextureImporter serialization.
    ninja_sprites.W, ninja_sprites.H = w, h
    name = 'PlayerNinjaRedesign_' + '_'.join(path.relative_to(ART).with_suffix('').parts)
    text = ninja_sprites.sprite_meta(name, count)
    text = text.replace('x: 0.5, y: 0.00000000', f'x: {pivot[0]:.10f}, y: {pivot[1]:.10f}')
    text = text.replace('spritePixelsToUnits: 16', f'spritePixelsToUnits: {PPU}')
    limit = max(2048, 2 ** math.ceil(math.log2(max(w * count, h))))
    text = text.replace('maxTextureSize: 2048', f'maxTextureSize: {limit}')
    path.with_suffix(path.suffix + '.meta').write_text(text)


def auxiliary_meta(path):
    key = path.relative_to(ROOT).as_posix()
    guid = hashlib.md5(('SecretMission/PlayerNinjaRedesign/' + key).encode()).hexdigest()
    folder = 'folderAsset: yes\n' if path.is_dir() else ''
    importer = 'DefaultImporter' if path.is_dir() else 'TextScriptImporter'
    Path(str(path) + '.meta').write_text(
        f'fileFormatVersion: 2\nguid: {guid}\n{folder}{importer}:\n'
        '  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')


def package(source):
    if ART.exists():
        raise SystemExit('Redesign already exists; use --check or a fresh checkout to package.')
    ART.mkdir(parents=True)
    DOC.mkdir(parents=True, exist_ok=True)
    manifest = json.loads((source / 'Animations.json').read_text())
    excluded = [n for n, c in manifest['clips'].items() if c.get('supersededBy')]
    manifest['clips'] = {n: c for n, c in manifest['clips'].items() if n not in excluded}
    manifest['packageVersion'] = 'PlayerNinjaRedesign_DoubleJump_v2'
    manifest['logicalMoves'] = {'Dash': {'sequence': 'DashSequence.json'}}
    copied = set()

    def copy(rel):
        if rel in copied:
            return
        dest = ART / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source / rel, dest)
        copied.add(rel)

    for name, clip in manifest['clips'].items():
        w, h, pivot = dimensions(manifest, clip)
        copy(clip['sheet'])
        texture_meta(ART / clip['sheet'], w, h, clip['frames'], pivot)
        folder = clip.get('frameDirectory', 'frames')
        for i in range(clip['frames']):
            rel = f'{folder}/{name}_{i:02d}.png'
            if (source / rel).exists():
                copy(rel)
            else:
                # Earlier loop exports store only unique poses; materialize each
                # repeated slot directly from its authoritative sheet pixels.
                (ART / rel).parent.mkdir(parents=True, exist_ok=True)
                subprocess.run(['magick', str(source / clip['sheet']), '-crop',
                                f'{w}x{h}+{i*w}+0', '+repage', str(ART / rel)], check=True)
            texture_meta(ART / rel, w, h, 1, pivot)
        for key in ['frontSheet', 'backSheet']:
            rel = clip.get('effects', {}).get(key)
            if rel:
                copy(rel)
                texture_meta(ART / rel, w, h, clip['frames'], pivot)
    for rel in DATA:
        copy(rel)
    ninjutsu = json.loads((ART / 'Ninjutsu.json').read_text())
    for part in ninjutsu['projectileParts']:
        copy(part['sprite'])
        texture_meta(ART / part['sprite'], 160, 160, 1, part['pivot'])
    copy('effects/DashSilhouette.png')
    texture_meta(ART / 'effects/DashSilhouette.png', 192, 144, 1, [.5, .0625])
    copy('reference/IdlePalette.png')
    with Image.open(ART / 'reference/IdlePalette.png') as im:
        texture_meta(ART / 'reference/IdlePalette.png', *im.size, 1, [.5, .5])
    seals = json.loads((ART / 'HandSeal_State.json').read_text())
    seals['earlierSkillConcepts'] = seals.pop('skillFamilies')
    seals['authoredNinjutsu'] = ['Gama no Jutsu', 'Kuji-kiri']
    write_json(ART / 'HandSeal_State.json', seals)
    write_json(ART / 'Animations.json', manifest)
    for path in [ART, *ART.rglob('*')]:
        if path.is_dir() or path.suffix == '.json':
            auxiliary_meta(path)

    pages = ['Preview.html', 'Jump_Preview.html', 'Dash_Preview.html',
             'Ninjutsu_Preview.html', 'Combo_Preview.html', 'HandSeal_Preview.html']
    reviews = set(pages + ['DoubleJump_Preview.gif', 'DoubleJump_Slow_Preview.gif',
                          'Jump_Preview.gif', 'Dash_Preview.gif', 'Gama_Preview.gif',
                          'Kuji_Preview.gif', 'LandingSmoke_Preview.gif'])
    for page in pages:
        for rel in re.findall(r'href=[\"\']([^\"\']+)[\"\']', (source / page).read_text()):
            if (source / rel).is_file():
                reviews.add(rel)
    for rel in reviews:
        dest = DOC / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source / rel, dest)
    write_json(ART / 'DeliveryHashes.json', {
        p.relative_to(ART).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
        for p in sorted(ART.rglob('*.png'))})
    auxiliary_meta(ART / 'DeliveryHashes.json')
    print(f'Packaged {len(manifest["clips"])} current clips; excluded superseded {excluded}.')


def update_ledges(source):
    """Replace only reviewed ledge art; retain the current gameplay scale and other moves."""
    manifest = json.loads((ART / 'Animations.json').read_text())
    incoming = json.loads((source / 'Animations.json').read_text())
    # The controller root stays at the collider feet while the art is grip-anchored.
    # Match PlayerArtSetup.BodySize.x / 2 and LedgeGeometry.WallGap / HandHeight.
    grip_from_feet = [(0.45 + 0.01) * PPU, 125]
    for name in ('LedgeHang', 'LedgeClimb'):
        clip = incoming['clips'][name]
        w, h = clip['frameWidth'], clip['frameHeight']
        gx, gy = clip['rootPixel']
        root = [gx - grip_from_feet[0], gy + grip_from_feet[1]]
        clip['unityPivot'] = [root[0] / w, 1 - root[1] / h]
        clip['unityRootPixel'] = root
        clip['unityPivotNote'] = 'Collider-feet pivot for 0.9-unit body width, 0.01-unit wall gap, 43 PPU; art pivot remains the shared grip.'
        manifest['clips'][name] = clip
        for rel, count in [(clip['sheet'], clip['frames'])] + [
                (f'frames/{name}_{i:02d}.png', 1) for i in range(clip['frames'])]:
            dest = ART / rel
            meta = Path(str(dest) + '.meta')
            old_guid = re.search(r'^guid: (\w+)', meta.read_text(), re.M).group(1) if meta.exists() else None
            shutil.copy2(source / rel, dest)
            texture_meta(dest, w, h, count, clip['unityPivot'])
            if old_guid:
                assert re.search(r'^guid: (\w+)', meta.read_text(), re.M).group(1) == old_guid
    for key in ('ledgePreview', 'ledgeHangPreview'):
        manifest[key] = incoming[key]
    manifest['packageVersion'] = 'PlayerNinjaRedesign_LedgeSequence_v1'
    manifest.setdefault('logicalMoves', {})['Ledge'] = {'sequence': 'LedgeSequence.json'}
    write_json(ART / 'Animations.json', manifest)
    sequence = json.loads((source / 'LedgeSequence.json').read_text())
    sequence['scope'] = 'Reviewed art and timing; Unity uses clip unityPivot for the collider-feet root. Rebuild player animation clips after importing.'
    write_json(ART / 'LedgeSequence.json', sequence)
    auxiliary_meta(ART / 'LedgeSequence.json')
    status = json.loads((ART / 'MoveSet_Status.json').read_text())
    status['latestMove'] = 'LedgeSequence_v1: shared-grip side-facing hang, eleven-frame climb and exact idle exit'
    status['integrationNotes'] = ['Ledge imports use unityPivot at 43 PPU. Rebuild Player Animations (5.1) after importing; Play Mode validation remains pending.']
    write_json(ART / 'MoveSet_Status.json', status)
    pages = {'Preview.html': 'LedgeSequence_Preview.html',
             'LedgeHang_Preview.html': 'LedgeHang_Preview.html',
             'DoubleJump_Preview.html': 'DoubleJump_Preview.html'}
    for src, dest in pages.items():
        text = (source / src).read_text().replace('See the full ledge sequence in Preview.html.',
                                                'See the full ledge sequence in LedgeSequence_Preview.html.')
        (DOC / dest).write_text(text)
        for rel in re.findall(r'href=[\"\']([^\"\']+)[\"\']', text):
            if (source / rel).is_file() and not rel.endswith('.html'):
                shutil.copy2(source / rel, DOC / rel)
    for rel in ('LedgeSequence_Preview.gif', 'LedgeClimb_ContactSheet.png',
                'LedgeHang_Preview.gif', 'LedgeHang_ContactSheet.png', 'LedgeSequence_Validation.json'):
        shutil.copy2(source / rel, DOC / rel)
    write_json(ART / 'DeliveryHashes.json', {
        p.relative_to(ART).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
        for p in sorted(ART.rglob('*.png'))})


def check():
    m = json.loads((ART / 'Animations.json').read_text())
    count = 0
    for name, c in m['clips'].items():
        w, h, pivot = dimensions(m, c)
        assert len(c['durationsMs']) == c['frames'] and sum(c['durationsMs']) == c['durationMs'], name
        sheet = Image.open(ART / c['sheet']).convert('RGBA')
        assert sheet.size == (w * c['frames'], h), name
        meta = (ART / (c['sheet'] + '.meta')).read_text()
        assert f'spritePixelsToUnits: {PPU}' in meta and 'filterMode: 0' in meta
        assert 'enableMipMap: 0' in meta and 'textureCompression: 0' in meta
        assert len(re.findall(r'^      name:', meta, re.M)) == c['frames'], name
        assert min(map(int, re.findall(r'maxTextureSize: (\d+)', meta))) >= max(sheet.size), name
        for i in range(c['frames']):
            path = ART / c.get('frameDirectory', 'frames') / f'{name}_{i:02d}.png'
            im = Image.open(path).convert('RGBA')
            assert im.size == (w, h) and im.getbbox(), str(path)
            assert im.tobytes() == sheet.crop((i*w, 0, (i+1)*w, h)).tobytes(), str(path)
            count += 1
        for rel in c.get('effects', {}).values():
            if isinstance(rel, str) and rel.endswith('.png'):
                assert Image.open(ART / rel).size == sheet.size, rel
    for path in [ART, *ART.rglob('*')]:
        if path.suffix != '.meta':
            assert Path(str(path) + '.meta').is_file(), str(path)
    guids = []
    for p in ART.rglob('*.meta'):
        guids.append(re.search(r'^guid: (\w+)$', p.read_text(), re.M).group(1))
    assert len(guids) == len(set(guids)), 'Duplicate Unity GUID'
    for rel, digest in json.loads((ART / 'DeliveryHashes.json').read_text()).items():
        assert hashlib.sha256((ART / rel).read_bytes()).hexdigest() == digest, rel
    parts = json.loads((ART / 'Ninjutsu.json').read_text())['projectileParts']
    assert len(parts) == 9 and sum(p['orientation'] == 'vertical' for p in parts) == 5
    for p in parts:
        assert Image.open(ART / p['sprite']).size == (160, 160)
    assert m['clips']['DoubleJump']['frames'] == 10
    assert [n for n in m['clips'] if re.fullmatch(r'Attack\d+', n)] == ['Attack1', 'Attack2', 'Attack3']
    for page in DOC.glob('*.html'):
        for rel in re.findall(r'href=[\"\']([^\"\']+)[\"\']', page.read_text()):
            if not rel.startswith(('http', '#', 'data:')):
                assert (page.parent / rel).exists(), (page.name, rel)
    print(f'PASS: {len(m["clips"])} clips, {count} frames; sheet/frame parity, hashes, Unity metadata, 9 cuts and preview links.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path)
    parser.add_argument('--update-ledges', type=Path, help='update ledge art from an authored review export')
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    if args.source:
        package(args.source)
    if args.update_ledges:
        update_ledges(args.update_ledges)
    check()
