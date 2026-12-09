#!/usr/bin/env python3
"""Export Ashigaru's detailed 320x192 sprites, Unity slicing and timed moveset.

Artwork is authored in image-generated source atlases matching the selected reference.
Run from any directory. --output-root allows validation without touching assets.
Rebuilds slice the saved source atlases; they never restore the earlier procedural model.
"""
from __future__ import annotations
import argparse
from collections import deque
import hashlib
import json
import re
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import ninja_sprites as ninja

ROOT = Path(__file__).resolve().parents[2]
W, H, PPU = 320, 192, 48
PREFIX = 'Enemy_Ashigaru_'
ART = Path('Assets/_Project/Art/Characters/Enemies/Yari/Ashigaru')
ANIM = Path('Assets/_Project/Animations/Enemies/Yari/Ashigaru')
PREVIEW = Path('Docs/Characters/img/Ashigaru')
SOURCE = Path(__file__).parent / 'Source/Ashigaru'


def guid(name):
    return hashlib.md5(('SecretMission/Ashigaru/' + name).encode()).hexdigest()


def meta_file(path, root, importer='DefaultImporter'):
    """Preserve established GUIDs; create metadata only for new assets/folders."""
    path, root = path.resolve(), root.resolve()
    dst = Path(str(path) + '.meta')
    if not dst.exists():
        folder = 'folderAsset: yes\n' if path.is_dir() else ''
        dst.write_text(f'fileFormatVersion: 2\nguid: {guid(path.relative_to(root).as_posix())}\n{folder}'
                       f'{importer}:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')


def extract_frame(source, spec, threshold):
    """Technical atlas slicing: isolate one pose, discard the transparent matte, anchor its feet.

    Artwork/poses are provided by the image tool. Flood fill excludes the neighboring
    spear tip where source bounding rectangles overlap; it does not redraw the pose.
    """
    x0, y0, x1, y1 = spec['rect']
    crop = source.crop((x0, y0, x1, y1))
    width, height = crop.size
    rgba = list(crop.get_flattened_data())
    available = bytearray(px[3] > threshold for px in rgba)
    largest = []
    for seed in range(len(available)):
        if not available[seed]:
            continue
        available[seed] = 0
        component = [seed]
        queue = deque([seed])
        while queue:
            index = queue.popleft()
            x, y = index % width, index // width
            for other in ((index - 1 if x else -1), (index + 1 if x + 1 < width else -1),
                          (index - width if y else -1), (index + width if y + 1 < height else -1)):
                if other >= 0 and available[other]:
                    available[other] = 0
                    component.append(other)
                    queue.append(other)
        if len(component) > len(largest):
            largest = component
    if len(largest) < 500:
        raise ValueError('Missing source pose')
    pixels = [(0, 0, 0, 0)] * len(rgba)
    for index in largest:
        pixels[index] = (*rgba[index][:3], 255)
    isolated = Image.new('RGBA', crop.size)
    isolated.putdata(pixels)
    scale = spec['scale']
    resized = isolated.resize((round(width * scale), round(height * scale)), Image.Resampling.NEAREST)
    dx = W // 2 - round((spec['anchor'][0] - x0) * scale)
    dy = H - round((spec['anchor'][1] - y0) * scale)
    if dx <= 0 or dx + resized.width >= W or dy <= 0 or dy + resized.height > H:
        raise ValueError(f'Pose exceeds frame: {spec}')
    output = Image.new('RGBA', (W, H))
    output.alpha_composite(resized, (dx, dy))
    return output


def load_frames():
    layout = json.loads((SOURCE / 'layout.json').read_text())
    sources = {name: Image.open(SOURCE / name).convert('RGBA') for name in layout['sources']}
    frames = {name: [extract_frame(sources[source], layout['sources'][source][i], layout['alphaThreshold'])
                    for i in indices]
              for name, (source, indices) in layout['clips'].items()}
    # Cutout animation from one image-authored master avoids six independently
    # redrawn stances. Reuse the lower-body layer; move the upper layer by <=1px.
    # The 2px belt overlap keeps the join closed throughout the breathing cycle.
    rig = layout['idleRig']
    master = frames['Idle'][0]
    upper = master.crop((0, 0, W, rig['upperThroughY']))
    lower = master.crop((0, rig['lowerFromY'], W, H))
    idle = []
    for dy in rig['upperOffsetsY']:
        frame = Image.new('RGBA', (W, H))
        frame.alpha_composite(lower, (0, rig['lowerFromY']))
        frame.alpha_composite(upper, (0, dy))
        idle.append(frame)
    frames['Idle'] = idle
    # Shared ready/transition poses prevent a pop at animation boundaries.
    for override in layout['frameOverrides']:
        frames[override['clip']][override['frame']] = frames[override['fromClip']][override['fromFrame']].copy()
    return frames


def blade_box(frames):
    """Union of the visible steel blade in active Thrust frames, in local world units."""
    points = []
    for im in frames[1:3]:
        edge = im.getbbox()[2]
        for y in range(H):
            for x in range(edge - 35, edge):
                r, g, b, a = im.getpixel((x, y))
                if a and r > 100 and g > 100 and b >= r and max(r,g,b) - min(r,g,b) < 65:
                    points.append((x, y))
    if not points:
        raise ValueError('Cannot locate the spear blade')
    left = min(x for x, y in points) - 1
    right = max(x for x, y in points) + 2
    top = min(y for x, y in points) - 1
    bottom = max(y for x, y in points) + 2
    return {'center': {'x': ((left + right) / 2 - W / 2) / PPU, 'y': (H - (top + bottom) / 2) / PPU},
            'size': {'x': (right - left) / PPU, 'y': (bottom - top) / PPU}}


def sprite_meta(sheet, count):
    text = ninja.sprite_meta(sheet, count).replace(ninja.stable_guid(sheet), guid(sheet))
    text = re.sub(r'^        x: (\d+)$', lambda m: f'        x: {int(m[1]) // 96 * W}', text, flags=re.M)
    return (text.replace('width: 96', f'width: {W}').replace('height: 64', f'height: {H}')
            .replace('spritePixelsToUnits: 16', f'spritePixelsToUnits: {PPU}').replace('maxTextureSize: 2048', 'maxTextureSize: 4096'))


TIMINGS = {
    'Idle':[400]*6,'Walk':[200,160,160,200,200,160,160,200], 'Chase':[130,110,110,130,130,110,110,130],
    'Turn':[160,160,160], 'Telegraph':[120,140,160,220], 'Thrust':[80,80,80,120],
    'Recover':[160,180,200,260], 'HurtLight':[100,140,210], 'HurtHeavy':[120,180,220,280],
    'Death':[140,180,220,260,400,600],
}
EVENTS = {'Thrust':[{'frame':1,'fn':'HitboxOpen','intArg':1},{'frame':3,'fn':'HitboxClose'}]}


def manifest():
    return {'frameWidth':W,'frameHeight':H,'pixelsPerUnit':PPU,'pivot':{'x':0.5,'y':0},
            'animations':[{'name':name,'sheet':PREFIX+name+'.png','loop':name in ('Idle','Walk','Chase'),
                           'durationsMs':timing,'events':EVENTS.get(name,[])} for name,timing in TIMINGS.items()]}


def moveset(frames):
    return {'schemaVersion':1,'animationManifest':'Enemy_Ashigaru_Animations.json',
            'implementation':'Animation assets and event bridge; enemy AI and damage integration are separate.',
            'primaryAttack':{'name':'YariThrust','sequence':['Telegraph','Thrust','Recover'],
                'lockFacingUntil':'Recover completes',
                'telegraphMs':sum(TIMINGS['Telegraph']),'attackMs':sum(TIMINGS['Thrust']),
                'recoveryMs':sum(TIMINGS['Recover']),
                'activeWindowMs':[sum(TIMINGS['Thrust'][:e['frame']]) for e in EVENTS['Thrust']],
                'damageApplicationsPerTargetPerWindow':1,
                'hitboxLocalUnits':blade_box(frames['Thrust']),
                'mirrorHitboxWithFacing':True,'disableHitboxOnInterrupt':True},
            'movement':{'patrol':'Walk','pursuit':'Chase','reorient':'Turn',
                        'turnFlip':'Apply new facing exactly once after Turn completes',
                        'stopAtLedges':True,'requireSameReachableSurface':True,'rootMotion':False},
            'reactions':{'light':'HurtLight','heavy':'HurtHeavy','lethal':'Death',
                         'future':['Launched','GroundRecover']},
            'playerComboContract':{'deduplicateBy':'attack instance + hit window + target',
                'attack3':'Allow both distinct hit windows',
                'attack5':'Allow pass-through; keep attack direction locked; turn after recovery; support delayed burst'},
            'balancing':'HP, damage and speeds belong in EnemyDataSO when combat/AI is implemented.'}


def preview(im,scale=2):
    bg=Image.new('RGBA',(W,H),(26,24,40,255))
    ImageDraw.Draw(bg).line([(0,H-1),(W-1,H-1)],fill=(75,65,58))
    bg.alpha_composite(im)
    return bg.convert('RGB').resize((W*scale,H*scale),Image.Resampling.NEAREST)


def write_outputs(root):
    art=root/ART; docs=root/PREVIEW
    art.mkdir(parents=True,exist_ok=True);docs.mkdir(parents=True,exist_ok=True)
    for p in [art.parent,art]:meta_file(p,root)
    loaded = load_frames()
    all_frames = {name: loaded[name] for name in TIMINGS}
    contact=Image.new('RGB',(8*W+170,10*(H+28)),(20,18,30))
    draw=ImageDraw.Draw(contact)
    font=ImageFont.load_default(size=16)
    for row,(name,frames) in enumerate(all_frames.items()):
        assert len(frames)==len(TIMINGS[name])
        sheet=Image.new('RGBA',(W*len(frames),H))
        for i,im in enumerate(frames):sheet.alpha_composite(im,(W*i,0))
        sheet.save(art/(PREFIX+name+'.png'),optimize=True)
        meta=sprite_meta(PREFIX+name,len(frames))
        (art/(PREFIX+name+'.png.meta')).write_text(meta)
        previews=[preview(im) for im in frames]
        # One-shot GIFs omit the loop extension so hurt/death do not keep restarting.
        loop_options = {'loop': 0} if name in ('Idle', 'Walk', 'Chase') else {}
        previews[0].save(docs/(PREFIX+name+'.gif'),save_all=True,append_images=previews[1:],
                         duration=TIMINGS[name],disposal=2,**loop_options)
        sheet.resize((sheet.width*3,H*3),Image.Resampling.NEAREST).save(docs/(PREFIX+name+'_Strip.png'))
        y=row*(H+28)
        draw.text((12,y+42),name,fill='#dfbc70',font=font)
        draw.text((12,y+65),f'{len(frames)}f / {sum(TIMINGS[name])}ms',fill='#a8b2c3',font=font)
        for i,im in enumerate(frames):contact.paste(preview(im,1),(170+i*W,y))
        for i,ms in enumerate(TIMINGS[name]):draw.text((176+i*W,y+H+3),f'{i}: {ms}ms',fill='#a8b2c3',font=font)
    contact.save(docs/'Enemy_Ashigaru_ContactSheet.png')
    preview(all_frames['Idle'][0],4).save(docs/'Enemy_Ashigaru_Design.png')
    seq=['Telegraph','Thrust','Recover'];frames=[preview(im,2) for n in seq for im in all_frames[n]]
    times=[t for n in seq for t in TIMINGS[n]]
    frames[0].save(docs/'Enemy_Ashigaru_AttackCycle.gif',save_all=True,append_images=frames[1:],duration=times,disposal=2)
    for name,obj in [('Animations',manifest()),('Moveset',moveset(all_frames))]:
        p=art/(PREFIX+name+'.json');p.write_text(json.dumps(obj,indent=2)+'\n');meta_file(p,root,'TextScriptImporter')
    from ashigaru_preview import write_preview
    write_preview(root, manifest())
    from ashigaru_unity import write_native
    write_native(root, manifest(), guid, ninja.stable_id, meta_file)
    print(f'Ashigaru: {len(all_frames)} animations, {sum(map(len,all_frames.values()))} frames → {art}')


if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--output-root',type=Path,default=ROOT)
    args=ap.parse_args();write_outputs(args.output_root.resolve())
