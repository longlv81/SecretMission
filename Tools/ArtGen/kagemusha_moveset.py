#!/usr/bin/env python3
"""Export image-authored Kagemusha move clips and a three-phase integration contract.

No boss AI or arena is installed. Source poses, registration and timing are saved
under Source/Kagemusha. Python performs atlas extraction and asset packaging only.
"""
from __future__ import annotations
import argparse
from collections import deque
import hashlib
import json
from pathlib import Path
import re
from PIL import Image, ImageDraw, ImageFont
import ninja_sprites as ninja
from ashigaru_unity import write_native
from kagemusha_traces import preview_frames, bind_traces, write_visual

ROOT=Path(__file__).resolve().parents[2]
SOURCE=Path(__file__).parent/'Source/Kagemusha'
ART=Path('Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha')
ANIM=Path('Assets/_Project/Animations/Enemies/Katana/Kagemusha')
DOC=Path('Docs/Characters/img/Kagemusha')
PREFIX='Boss_Kagemusha_'
ARENA_PREFIX='Arena_Kagemusha_'
ARENA_ART=Path('Assets/_Project/Art/Environment/KagemushaArena')
ARENA_ANIM=Path('Assets/_Project/Animations/Environment/KagemushaArena')
ARENA_DOC=Path('Docs/Characters/img/KagemushaArena')
W,H,PPU=416,272,48
GROUND=256
PIVOT_Y=(H-GROUND)/H


def guid(name):
    return hashlib.md5(('SecretMission/KagemushaMoves/'+name).encode()).hexdigest()


def meta_file(path,root,importer='DefaultImporter'):
    path=path.resolve();root=root.resolve();dst=Path(str(path)+'.meta')
    if dst.exists():return
    folder='folderAsset: yes\n' if path.is_dir() else ''
    dst.write_text(f'fileFormatVersion: 2\nguid: {guid(path.relative_to(root).as_posix())}\n{folder}'
                   f'{importer}:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')


def largest_component(mask,width,height):
    available=bytearray(mask);largest=[]
    for seed in range(len(available)):
        if not available[seed]:continue
        q=deque([seed]);available[seed]=0;component=[]
        while q:
            p=q.popleft();component.append(p);x,y=p%width,p//width
            for n in (p-1 if x else -1,p+1 if x+1<width else -1,p-width if y else -1,p+width if y+1<height else -1):
                if n>=0 and available[n]:available[n]=0;q.append(n)
        if len(component)>len(largest):largest=component
    result=bytearray(len(available))
    for p in largest:result[p]=1
    return result


def extract(source,spec):
    x0,y0,x1,y1=spec['rect'];crop=source.crop((x0,y0,x1,y1))
    rgba=list(crop.get_flattened_data())
    mask=bytearray(p[3]>spec['alphaThreshold'] for p in rgba)
    if spec['largestComponent']:mask=largest_component(mask,crop.width,crop.height)
    isolated=Image.new('RGBA',crop.size)
    # Remove generation matte; preserve semi-transparent authored smoke/effects.
    isolated.putdata([(*p[:3],255 if spec['largestComponent'] else p[3]) if mask[i] else (0,0,0,0) for i,p in enumerate(rgba)])
    factor=spec['scale']
    scaled=isolated.resize((round(crop.width*factor),round(crop.height*factor)),Image.Resampling.NEAREST)
    dx=W//2-round((spec['anchor'][0]-x0)*factor)
    dy=GROUND-round((spec['anchor'][1]-y0)*factor)
    bb=scaled.getbbox()
    if bb is None:raise ValueError(f'Empty source pose: {spec}')
    # Source-to-output rounding can place the last sole row one pixel below its
    # integer ground anchor. Snap that rounding error, never crop a boot pixel.
    if dy+bb[3]==GROUND+1:dy-=1
    if not (0<dx+bb[0] and dx+bb[2]<W and 0<dy+bb[1] and dy+bb[3]<=H):
        raise ValueError(f'Pose exceeds frame: {spec}; translated bounds {(dx+bb[0],dy+bb[1],dx+bb[2],dy+bb[3])}')
    canvas=Image.new('RGBA',(W,H));canvas.alpha_composite(scaled,(dx,dy));return canvas


def load_frames(spec):
    layout=json.loads((SOURCE/'layout.json').read_text())
    images={name:Image.open(SOURCE/name).convert('RGBA') for name in layout['sources']}
    cached={}
    frames={}
    for clip in spec['clips']:
        sequence=[]
        for pose in clip['frames']:
            if pose.get('empty'):
                sequence.append(Image.new('RGBA',(W,H)))
                continue
            key=(pose['source'],pose['pose'])
            if key not in cached:cached[key]=extract(images[key[0]],layout['sources'][key[0]][key[1]])
            sequence.append(cached[key])
        frames[clip['name']]=sequence
    return frames


def sprite_meta(name,count):
    text=ninja.sprite_meta(name,count).replace(ninja.stable_guid(name),guid(name))
    text=re.sub(r'^        x: (\d+)$',lambda m:f'        x: {int(m[1])//96*W}',text,flags=re.M)
    return (text.replace('width: 96',f'width: {W}').replace('height: 64',f'height: {H}')
            .replace('spritePixelsToUnits: 16',f'spritePixelsToUnits: {PPU}')
            .replace('maxTextureSize: 2048','maxTextureSize: 8192')
            .replace('y: 0.00000000}',f'y: {PIVOT_Y:.8f}}}'))


def preview(im):
    bg=Image.new('RGBA',(W,H),(32,31,42,255));bg.alpha_composite(im)
    return bg.convert('RGB')


def write_receiver(root,spec):
    folder=root/'Assets/_Project/Scripts/Gameplay/Enemies/Bosses';folder.mkdir(parents=True,exist_ok=True);meta_file(folder,root)
    enum='\n'.join(f'        {name} = {n},' for name,n in spec['cues'].items())
    text='''// Animation event bridge only; a boss/arena consumer supplies gameplay behavior.
using System;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses
{
    public enum KagemushaCue
    {
@ENUM@
    }

    /// <summary>Place beside the Animator; cancels open damage windows on interruption/disable.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class KagemushaAnimationEvents : MonoBehaviour
    {
        public bool IsHitboxOpen { get; private set; }
        public event Action<int> HitboxOpened;
        public event Action HitboxClosed;
        public event Action<KagemushaCue> CueRaised;

        public void CancelAttack()
        {
            CloseWindow();
            GetComponent<KagemushaTraceVisual>()?.Clear();
        }

        private void CloseWindow()
        {
            if (!IsHitboxOpen) return;
            IsHitboxOpen = false;
            HitboxClosed?.Invoke();
        }

        private void OnDisable() => CancelAttack();

        private void HitboxOpen(int attackId)
        {
            CloseWindow();
            IsHitboxOpen = true;
            HitboxOpened?.Invoke(attackId);
        }

        private void HitboxClose() => CloseWindow();

        private void BossCue(int cueId)
        {
            if (Enum.IsDefined(typeof(KagemushaCue), cueId))
                CueRaised?.Invoke((KagemushaCue)cueId);
        }
    }
}
'''.replace('@ENUM@',enum)
    p=folder/'KagemushaAnimationEvents.cs';p.write_text(text);meta_file(p,root,'MonoImporter')


def write(root):
    spec=json.loads((SOURCE/'animation_spec.json').read_text())
    moves=json.loads((SOURCE/'moveset.json').read_text())
    all_frames=load_frames(spec)
    art=root/ART;doc=root/DOC;art.mkdir(parents=True,exist_ok=True);doc.mkdir(parents=True,exist_ok=True)
    (art/'Effects').mkdir(exist_ok=True);meta_file(art,root);meta_file(art/'Effects',root)
    for folder in [ARENA_ART.parent,ARENA_ART,ARENA_ANIM.parent,ARENA_ANIM]:
        (root/folder).mkdir(parents=True,exist_ok=True);meta_file(root/folder,root)
    (root/ARENA_DOC).mkdir(parents=True,exist_ok=True)
    manifest={'schemaVersion':1,'frameWidth':W,'frameHeight':H,'pixelsPerUnit':PPU,'pivot':{'x':.5,'y':PIVOT_Y},'rootMotion':False,'cues':spec['cues'],'animations':[]}
    arena_manifest=dict(manifest,animations=[])
    for clip in spec['clips']:
        is_arena=clip['kind']=='arenaEffect'
        prefix=ARENA_PREFIX if is_arena else PREFIX
        output_art=root/ARENA_ART if is_arena else art
        output_doc=root/ARENA_DOC if is_arena else doc
        name=clip['name'];frames=all_frames[name];times=clip['durationsMs'];assert len(frames)==len(times)
        sub=Path('Effects') if clip['kind']=='effect' else Path('.')
        sheet=Image.new('RGBA',(W*len(frames),H))
        for i,frame in enumerate(frames):sheet.alpha_composite(frame,(W*i,0))
        p=output_art/sub/(prefix+name+'.png');sheet.save(p,optimize=True)
        Path(str(p)+'.meta').write_text(sprite_meta(prefix+name,len(frames)))
        a={k:clip[k] for k in ('name','kind','loop','durationsMs','events')};a['sheet']=(sub/p.name).as_posix();(arena_manifest if is_arena else manifest)['animations'].append(a)
        for key in ('swingFrameIndices','motionWindowMs','motionWindowsMs','trace','aura','displayName','clearAtEnd','allowedPhases','movementRole','exitCondition'):
            if key in clip:a[key]=clip[key]
        preview_sequence,preview_times=preview_frames(clip,all_frames)
        previews=[preview(f) for f in preview_sequence]
        options={'loop':0} if clip['loop'] else {}
        previews[0].save(output_doc/(prefix+name+'.gif'),save_all=True,append_images=previews[1:],duration=preview_times,disposal=2,**options)
    for name,data in [('Animations',manifest),('Moveset',moves)]:
        p=art/(PREFIX+name+'.json');p.write_text(json.dumps(data,indent=2)+'\n');meta_file(p,root,'TextScriptImporter')
    p=root/ARENA_ART/(ARENA_PREFIX+'Animations.json');p.write_text(json.dumps(arena_manifest,indent=2)+'\n');meta_file(p,root,'TextScriptImporter')
    groups={
        'Phase1':['ArmoredIdle','HeavyCut1','HeavyCut2','WideSweep','Lunge','LungeWhiff'],
        'Phase2':['SmokeBomb','DecoyBurst'],
        'Phase3':['ArmorBreak','UnarmoredIdle','FastCut1','FastCut2','FastSweep','RisingIai'],
        'Movement':['ArmoredWalk','JumpStompWindup','JumpStompRise','JumpStompFall','JumpStompLand','UnarmoredWalk','UnarmoredRun','SmokeTeleportOut','SmokeTeleportHidden','SmokeTeleportIn'],
        'Effects':[c['name'] for c in spec['clips'] if c['kind']=='effect'],
        'ArenaEffects':[c['name'] for c in spec['clips'] if c['kind']=='arenaEffect'],
    }
    font=ImageFont.load_default(size=18)
    for group,names in groups.items():
        width=max(len(all_frames[n]) for n in names)*W+180
        panel=Image.new('RGB',(width,len(names)*(H+32)),(22,21,30));draw=ImageDraw.Draw(panel)
        for row,name in enumerate(names):
            y=row*(H+32);clip=next(c for c in spec['clips'] if c['name']==name)
            draw.text((12,y+70),name,fill='#dbc18a',font=font)
            draw.text((12,y+98),f"{sum(clip['durationsMs'])} ms",fill='#aaaabd',font=font)
            for i,f in enumerate(all_frames[name]):
                panel.paste(preview(f),(180+i*W,y));draw.text((185+i*W,y+H+3),f"{i}: {clip['durationsMs'][i]} ms",fill='#b7b8c7',font=font)
        panel.save((root/ARENA_DOC if group=='ArenaEffects' else doc)/((ARENA_PREFIX if group=='ArenaEffects' else PREFIX)+group+'_ContactSheet.png'))
    # Keep effects in a separate controller so selecting them cannot replace the boss body.
    for kind,prefix,directory in [('body','Kagemusha_',ANIM),('effect','KagemushaFX_',ANIM/'Effects')]:
        filtered=dict(manifest,animations=[a for a in manifest['animations'] if a['kind']==kind])
        write_native(root,filtered,guid,ninja.stable_id,meta_file,sheet_prefix=PREFIX,anim_dir=directory,clip_prefix=prefix,prefab=None)
    write_native(root,arena_manifest,guid,ninja.stable_id,meta_file,sheet_prefix=ARENA_PREFIX,anim_dir=ARENA_ANIM,clip_prefix='KagemushaArena_',prefab=None)
    bind_traces(root,manifest,ANIM,PREFIX,guid,ninja.stable_id)
    write_receiver(root,spec)
    write_visual(root,meta_file)
    from kagemusha_preview import write_preview
    write_preview(root,manifest,moves)
    print(f"Kagemusha: {len(manifest['animations'])} clips / {sum(len(a['durationsMs']) for a in manifest['animations'])} frame slots → {art}")


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--output-root',type=Path,default=ROOT)
    write(parser.parse_args().output_root.resolve())
