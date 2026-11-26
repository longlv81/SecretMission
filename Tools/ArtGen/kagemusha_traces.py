"""Package image-authored slash layers and bind them to the body clip clock."""
from itertools import accumulate
from pathlib import Path
import zlib


def preview_frames(clip, frames):
    """Composite authored layers for GIF delivery, preserving both timelines."""
    if 'trace' not in clip:
        return frames[clip['name']], clip['durationsMs']
    starts=list(accumulate(clip['durationsMs'],initial=0))
    trace=clip['trace']
    boundaries=sorted(set(starts+[k['timeMs'] for k in trace['keys']]+[trace['clearAtMs']]))
    result=[]
    for ms in boundaries[:-1]:
        body_index=max(i for i,t in enumerate(starts[:-1]) if t<=ms)
        body=frames[clip['name']][body_index].copy()
        keys=[k for k in trace['keys'] if k['timeMs']<=ms]
        if keys and ms<trace['clearAtMs']:
            body.alpha_composite(frames[trace['clip']][keys[-1]['frame']])
        result.append(body)
    return result,[b-a for a,b in zip(boundaries,boundaries[1:])]


def bind_traces(root,manifest,anim_dir,prefix,guid,stable_id):
    """Add an independent SpriteRenderer curve at child path SlashTrace.

    Unity's serialized transform-path binding uses CRC32. Null start/end keys
    clear the overlay on every state, including an interrupted attack -> Idle.
    """
    def ref(name,index):
        sheet=prefix+name
        return f'{{fileID: {stable_id(sheet+"_"+str(index))}, guid: {guid(sheet)}, type: 3}}'
    for a in manifest['animations']:
        total=sum(a['durationsMs'])
        if a.get('clearAtEnd'):
            p=root/anim_dir/'Effects'/('KagemushaFX_'+a['name']+'.anim')
            text=p.read_text();last=ref(a['name'],len(a['durationsMs'])-1)
            text=text.replace(f'    - time: {total/1000:g}\n      value: {last}',f'    - time: {total/1000:g}\n      value: {{fileID: 0}}')
            end=text.index('  m_AnimationClipSettings:')
            at=text.rfind('    - '+last,0,end)
            text=text[:at]+text[at:].replace('    - '+last,'    - {fileID: 0}',1)
            p.write_text(text)
        if a['kind']!='body':continue
        keys={0:'{fileID: 0}',total:'{fileID: 0}'}
        trace=a.get('trace')
        if trace:
            keys.update({k['timeMs']:ref(trace['clip'],k['frame']) for k in trace['keys']})
            keys[trace['clearAtMs']]='{fileID: 0}'
        entries=sorted(keys.items())
        curve='  - serializedVersion: 2\n    curve:\n'+''.join(f'    - time: {ms/1000:g}\n      value: {value}\n' for ms,value in entries)
        curve+='    attribute: m_Sprite\n    path: SlashTrace\n    classID: 212\n    script: {fileID: 0}\n    flags: 2\n'
        binding=f'''    - serializedVersion: 2
      path: {zlib.crc32(b'SlashTrace')}
      attribute: 0
      script: {{fileID: 0}}
      typeID: 212
      customType: 23
      isPPtrCurve: 1
      isIntCurve: 0
      isSerializeReferenceCurve: 0
      metaData: 0
'''
        p=root/anim_dir/('Kagemusha_'+a['name']+'.anim');text=p.read_text()
        text=text.replace('  m_SampleRate:',curve+'  m_SampleRate:',1)
        text=text.replace('    pptrCurveMapping:',binding+'    pptrCurveMapping:',1)
        text=text.replace('  m_AnimationClipSettings:',''.join('    - '+value+'\n' for ms,value in entries)+'  m_AnimationClipSettings:',1)
        p.write_text(text)


def write_visual(root,meta_file):
    target=root/'Assets/_Project/Scripts/Gameplay/Enemies/Bosses/KagemushaTraceVisual.cs'
    source=Path(__file__).parent/'templates/kagemusha/KagemushaTraceVisual.cs.txt'
    target.write_text(source.read_text())
    meta_file(target,root,'MonoImporter')
