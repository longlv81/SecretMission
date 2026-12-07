#!/usr/bin/env python3
"""Adapter: reviewed ninja redesign art -> gameplay animation manifest for Unity.

Reads the art package in ``Assets/_Project/Art/Characters/Player/Redesign`` (``Animations.json``,
``Combo123.json``, ``Ninjutsu.json``, ``DashSequence.json``) and writes
``Assets/_Project/Art/Characters/Player/Player_Ninja_Redesign_Gameplay.json``, the list-shaped manifest that
``PlayerArtSetup`` (menu SecretMission > Setup > Build Player Animations (5.1)) turns into clips, the
``Player_AC`` controller, VFX prefabs and the Gama / Kuji ninjutsu prefabs.

The art package itself is never modified. Gameplay-only data (hitbox windows, combo chain windows, ninjutsu
release cues) is added here, next to the PlayerAnimation enum mapping, because the art manifest deliberately
carries no gameplay events.

Usage:  python3 Tools/ArtGen/player_redesign_gameplay.py [--check]
Standard library only.
"""
import argparse
import hashlib
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PLAYER = ROOT / 'Assets/_Project/Art/Characters/Player'
ART = PLAYER / 'Redesign'
OUT = PLAYER / 'Player_Ninja_Redesign_Gameplay.json'

# Must match spritePixelsToUnits of the Redesign metas (package_player_moveset.PPU).
PPU = 43

# The katana draw is played at this speed before the first slash when the sword is sheathed, so the
# first cut lands ~0.5 s after the press instead of ~0.7 s. 1.0 = the reviewed art timing.
DRAW_TIME_SCALE = 0.5

# PlayerAnimation enum value -> redesign clip. Order = enum order (PlayerAnimation.cs).
# LedgeGrab has no redesigned art yet (MoveSet_Status.json "remainingCore"); it reuses LedgeHang.
ANIMATIONS = [
    ('Idle', 'Breath'),
    ('IdleCheck', 'KatanaCheck'),
    ('Run', 'Run'),
    ('Jump', 'JumpRise'),
    ('JumpApex', 'JumpApex'),
    ('DoubleJump', 'DoubleJump'),
    ('Fall', 'Fall'),
    ('Land', 'Land'),
    ('Dash', 'DashDepart'),
    ('DashBrake', 'DashBrake'),
    ('Draw', 'Draw'),
    ('Attack1', 'Attack1'),
    ('Attack2', 'Attack2'),
    ('Attack3', 'Attack3'),
    ('Sheathe', 'Sheathe'),
    ('ReturnIdle', 'ReturnIdle'),
    ('Hurt', 'HurtSheathed'),
    ('HurtDrawn', 'HurtDrawn'),
    ('Death', 'Death'),
    ('LedgeGrab', 'LedgeHang'),
    ('LedgeHang', 'LedgeHang'),
    ('LedgeClimb', 'LedgeClimb'),
    ('HandSealEnter', 'HandSealEnter'),
    ('HandSealHold', 'HandSealHold'),
    ('HandSealInput', 'HandSealInput'),
    ('HandSealExit', 'HandSealExit'),
    ('GamaCast', 'GamaCast'),
    ('KujiDraw', 'KujiDraw'),
    ('KujiSlash', 'KujiSlash'),
]

# HitboxOpen intArg: 1..3 = PlayerStatsSO combo step data, 4 = combo finisher (Attack3's last horizontal cut).
FINISHER_HIT = 4

# Gameplay events per enum animation: (frame, function, intArg). Frames come from the slash-effect frame maps
# in Animations.json (the frame where the main slash appears opens the hitbox, the fade frames close it).
EVENTS = {
    'Attack1': [(3, 'HitboxOpen', 1), (6, 'HitboxClose', 0), (6, 'ComboWindowOpen', 0)],
    'Attack2': [(2, 'HitboxOpen', 2), (5, 'HitboxClose', 0), (6, 'ComboWindowOpen', 0)],
    'Attack3': [(1, 'HitboxOpen', 3), (4, 'HitboxClose', 0),
                (5, 'HitboxOpen', 3), (8, 'HitboxClose', 0),
                (9, 'HitboxOpen', FINISHER_HIT), (11, 'HitboxClose', 0)],
}

# Gameplay cue = the art event that releases a ninjutsu (GamaCast palm_contact, KujiSlash release_nine_cuts).
RELEASE_EVENTS = {'GamaCast': 'palm_contact', 'KujiSlash': 'release_nine_cuts'}

VFX = [
    # name, sheet (relative to Player/), startAlpha, fadeOut
    ('LandingSmoke', 'LandingSmoke_Sheet.png', 1.0, False),
    ('DashFootSmoke', 'DashFootSmoke_Sheet.png', 1.0, False),
]


def load(name):
    return json.loads((ART / name).read_text())


def frame_at(durations, time_ms):
    """Index of the frame shown at ``time_ms`` (events land on frame starts)."""
    start = 0
    for index, duration in enumerate(durations):
        if time_ms < start + duration:
            return index
        start += duration
    return len(durations) - 1


def frame_start(durations, frame):
    return sum(durations[:frame])


def rel(path):
    return (ART / path).relative_to(PLAYER).as_posix()


def build_animation(name, clip_name, clips):
    clip = clips[clip_name]
    durations = list(clip['durationsMs'])
    if name == 'Draw':
        durations = [max(1, round(ms * DRAW_TIME_SCALE)) for ms in durations]
    events = [{'frame': f, 'fn': fn, 'intArg': arg} for f, fn, arg in EVENTS.get(name, [])]
    release = RELEASE_EVENTS.get(clip_name)
    if release:
        for art_event in clip.get('events', []):
            if art_event.get('event') == release:
                frame = frame_at(durations, art_event['timeMs'])
                if frame_start(durations, frame) != art_event['timeMs']:
                    raise SystemExit(f'{clip_name}: {release} at {art_event["timeMs"]} ms is not on a frame start')
                events.append({'frame': frame, 'fn': 'NinjutsuRelease', 'intArg': 0})
        if not any(e['fn'] == 'NinjutsuRelease' for e in events):
            raise SystemExit(f'{clip_name}: art event {release} missing')
    for event in events:
        if not 0 <= event['frame'] < len(durations):
            raise SystemExit(f'{name}: event frame {event["frame"]} outside {len(durations)} frames')
    effects = clip.get('effects', {})
    return {
        'name': name,
        'clip': clip_name,
        'sheet': rel(clip['sheet']),
        'loop': bool(clip.get('loop', False)),
        'durationsMs': durations,
        'fxFront': rel(effects['frontSheet']) if 'frontSheet' in effects else '',
        'fxBack': rel(effects['backSheet']) if 'backSheet' in effects else '',
        'events': events,
    }


def px(x, y):
    """Art pixels (x right, y down) -> Unity units (x forward, y up)."""
    return [round(x / PPU, 5), round(-y / PPU, 5)]


def key(ms, x, y):
    """Motion key: time in ms + art-pixel position converted to units."""
    ux, uy = px(x, y)
    return {'ms': ms, 'x': ux, 'y': uy}


def build_gama(ninjutsu, clips):
    gama = ninjutsu['gama']
    # The summon is spawned on the cast's palm contact, so the art timeline is shifted to start there.
    origin_ms = next(e['timeMs'] for e in clips['GamaCast']['events'] if e['event'] == 'palm_contact')
    toad = clips['GamaToad']
    smoke = clips['SummonSmoke']
    impact = clips['GroundImpact']

    def layer(name, clip_name, clip, start_ms, order, keys=()):
        return {
            'name': name,
            'sheet': rel(clip['sheet']),
            'startMs': start_ms - origin_ms,
            'durationsMs': list(clip['durationsMs']),
            'sortingOrder': order,
            # Time (ms from spawn) + position (units) relative to the summon point. Objects, not nested arrays,
            # because Unity's JsonUtility cannot read arrays of arrays.
            'motion': [key(t - origin_ms, x, y) for t, x, y in keys],
        }

    # Layer order from Ninjutsu.json: arrival_smoke, toad, ninja, impact, departure_smoke (ninja = order 0).
    layers = [
        layer('ArrivalSmoke', 'SummonSmoke', smoke, gama['smokeInStartMs'], -2),
        layer('Toad', 'GamaToad', toad, gama['toadStartMs'], -1, gama['toadMotionKeys']),
        layer('Impact', 'GroundImpact', impact, gama['impactStartMs'], 1),
        layer('DepartureSmoke', 'SummonSmoke', smoke, gama['smokeOutStartMs'], 2),
    ]
    return {
        'summonOffset': px(*gama['summonOffsetPixels']),
        'durationMs': gama['durationMs'] - origin_ms,
        'impactMs': gama['impactStartMs'] - origin_ms,
        'layers': layers,
    }


def build_kuji(ninjutsu, clips):
    kuji = ninjutsu['kuji']
    slash = clips['KujiSlash']
    release_ms = next(e['timeMs'] for e in slash['events'] if e['event'] == 'release_nine_cuts')
    return {
        'originOffset': px(*kuji['projectileOriginOffsetFromActorAtRelease']),
        'travel': px(*kuji['projectileTravelPixels']),
        'lifetimeMs': kuji['projectileLifetimeMs'],
        'fadeInMs': kuji['projectileFadeInMs'],
        'fadeOutStartMs': kuji['projectileFadeOutStartMs'],
        'releaseMs': release_ms,
        'cuts': [{'name': p['id'], 'sprite': rel(p['sprite']), 'offset': px(*p['localOffsetPixels'])}
                 for p in sorted(ninjutsu['projectileParts'], key=lambda p: p['index'])],
        # KujiSlash backward hop: (seconds, x, y) units, x is forward (negative = backward).
        'recoilKeys': [key(t, x, y) for t, x, y in slash['motionTrack']['keys']],
    }


def build_dash(clips):
    dash = load('DashSequence.json')
    silhouette = dash['silhouette']
    keys = silhouette['alphaKeys']
    return {
        'hiddenFromMs': dash['ninjaHiddenIntervalMs'][0],
        'hiddenToMs': dash['ninjaHiddenIntervalMs'][1],
        'silhouette': {
            'name': 'DashSilhouette',
            'sheet': rel(silhouette['sprite']),
            'durationsMs': [silhouette['endMs'] - silhouette['startMs']],
            'startAlpha': keys[0][1],
            'fadeOut': True,
        },
        'footSmokeOffset': px(*dash['footSmoke']['offsetFromDestinationPixels']),
    }


def build():
    manifest = json.loads((ART / 'Animations.json').read_text())
    clips = manifest['clips']
    ninjutsu = load('Ninjutsu.json')
    combo = load('Combo123.json')
    combo_clips = [step['clip'] for step in combo['steps']]
    if [c for c in combo_clips if c.startswith('Attack')] != ['Attack1', 'Attack2', 'Attack3']:
        raise SystemExit(f'Combo123.json no longer describes a 3-hit combo: {combo_clips}')

    vfx = [{'name': name, 'sheet': rel(sheet), 'durationsMs': list(clips[name]['durationsMs']),
            'startAlpha': alpha, 'fadeOut': fade} for name, sheet, alpha, fade in VFX]
    dash = build_dash(clips)
    vfx.append(dash['silhouette'])
    return {
        'generatedBy': 'Tools/ArtGen/player_redesign_gameplay.py',
        'source': 'Redesign/Animations.json ' + manifest.get('packageVersion', ''),
        'pixelsPerUnit': PPU,
        'animations': [build_animation(name, clip, clips) for name, clip in ANIMATIONS],
        'vfx': vfx,
        'dash': {k: v for k, v in dash.items() if k != 'silhouette'},
        'gama': build_gama(ninjutsu, clips),
        'kuji': build_kuji(ninjutsu, clips),
    }


def text_meta(path):
    guid = hashlib.md5(('SecretMission/' + path.relative_to(ROOT).as_posix()).encode()).hexdigest()
    return (f'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n'
            '  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--check', action='store_true', help='fail if the committed manifest is stale')
    args = parser.parse_args()
    text = json.dumps(build(), indent=2, ensure_ascii=False) + '\n'
    meta = Path(str(OUT) + '.meta')
    if args.check:
        stale = not OUT.exists() or OUT.read_text() != text or not meta.exists() or meta.read_text() != text_meta(OUT)
        if stale:
            print(f'{OUT.relative_to(ROOT)} is stale: run python3 Tools/ArtGen/player_redesign_gameplay.py')
            return 1
        print('ok')
        return 0
    OUT.write_text(text)
    meta.write_text(text_meta(OUT))
    print(f'wrote {OUT.relative_to(ROOT)}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
