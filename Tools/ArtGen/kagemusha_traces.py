"""Bind authored slash/aura layers to the body clock; package composite GIFs."""
from itertools import accumulate
from pathlib import Path
import zlib
from PIL import Image


def track_frame(track, ms):
    if not track or ms >= track['clearAtMs']:
        return None
    keys = [k for k in track['keys'] if k['timeMs'] <= ms]
    if not keys or keys[-1]['frame'] is None:
        return None
    key = keys[-1]
    return key.get('clip', track['clip']), key['frame']


def preview_frames(clip, frames):
    tracks = [clip[k] for k in ('aura', 'trace') if k in clip]
    if not tracks:
        return frames[clip['name']], clip['durationsMs']
    starts = list(accumulate(clip['durationsMs'], initial=0))
    boundaries = sorted(set(starts + [t for track in tracks for t in
                                     [*(k['timeMs'] for k in track['keys']), track['clearAtMs']]]))
    result = []
    for ms in boundaries[:-1]:
        index = max(i for i, t in enumerate(starts[:-1]) if t <= ms)
        body = frames[clip['name']][index]
        composite = Image.new('RGBA', body.size)
        aura = track_frame(clip.get('aura'), ms)
        if aura:
            composite.alpha_composite(frames[aura[0]][aura[1]])
        composite.alpha_composite(body)
        trace = track_frame(clip.get('trace'), ms)
        if trace:
            composite.alpha_composite(frames[trace[0]][trace[1]])
        result.append(composite)
    return result, [b-a for a, b in zip(boundaries, boundaries[1:])]


def bind_traces(root, manifest, anim_dir, prefix, guid, stable_id):
    """Bind both cosmetic child renderers; every body state clears unused layers."""
    def ref(name, index):
        sheet = prefix + name
        return f'{{fileID: {stable_id(sheet+"_"+str(index))}, guid: {guid(sheet)}, type: 3}}'
    for a in manifest['animations']:
        total = sum(a['durationsMs'])
        if a.get('clearAtEnd'):
            p = root/anim_dir/'Effects'/('KagemushaFX_'+a['name']+'.anim')
            text = p.read_text(); last = ref(a['name'], len(a['durationsMs'])-1)
            text = text.replace(f'    - time: {total/1000:g}\n      value: {last}',
                                f'    - time: {total/1000:g}\n      value: {{fileID: 0}}')
            at = text.rfind('    - '+last, 0, text.index('  m_AnimationClipSettings:'))
            text = text[:at]+text[at:].replace('    - '+last, '    - {fileID: 0}', 1)
            p.write_text(text)
        if a['kind'] != 'body':
            continue
        p = root/anim_dir/('Kagemusha_'+a['name']+'.anim'); text = p.read_text()
        for field, path in [('trace', 'SlashTrace'), ('aura', 'PowerAura')]:
            keys = {0: '{fileID: 0}', total: '{fileID: 0}'}
            track = a.get(field)
            if track:
                for k in track['keys']:
                    keys[k['timeMs']] = '{fileID: 0}' if k['frame'] is None else ref(k.get('clip', track['clip']), k['frame'])
                keys[track['clearAtMs']] = '{fileID: 0}'
            entries = sorted(keys.items())
            curve = '  - serializedVersion: 2\n    curve:\n' + ''.join(
                f'    - time: {ms/1000:g}\n      value: {value}\n' for ms, value in entries)
            curve += f'    attribute: m_Sprite\n    path: {path}\n    classID: 212\n    script: {{fileID: 0}}\n    flags: 2\n'
            binding = f'''    - serializedVersion: 2
      path: {zlib.crc32(path.encode())}
      attribute: 0
      script: {{fileID: 0}}
      typeID: 212
      customType: 23
      isPPtrCurve: 1
      isIntCurve: 0
      isSerializeReferenceCurve: 0
      metaData: 0
'''
            text = text.replace('  m_SampleRate:', curve+'  m_SampleRate:', 1)
            text = text.replace('    pptrCurveMapping:', binding+'    pptrCurveMapping:', 1)
            text = text.replace('  m_AnimationClipSettings:', ''.join('    - '+value+'\n' for _, value in entries)+'  m_AnimationClipSettings:', 1)
        p.write_text(text)


def write_visual(root, meta_file):
    target = root/'Assets/_Project/Scripts/Gameplay/Enemies/Bosses/KagemushaTraceVisual.cs'
    source = Path(__file__).parent/'templates/kagemusha/KagemushaTraceVisual.cs.txt'
    target.write_text(source.read_text())
    meta_file(target, root, 'MonoImporter')
