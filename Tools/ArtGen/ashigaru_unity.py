"""Native Unity asset export, based on the project's Unity 6 serialized formats.

Unity's AshigaruArtSetup menu can rebuild clips from the same JSON manifest.
The prefab is seeded once, preserving later designer changes on regeneration.
"""
from pathlib import Path
from itertools import accumulate
import re

TEMPLATES=Path(__file__).parent/'templates/ashigaru'
ANIM=Path('Assets/_Project/Animations/Enemies/Yari/Ashigaru')
PREFAB=Path('Assets/_Project/Prefabs/Enemies/Yari/Enemy_Ashigaru.prefab')
# Art names its spear attack 'Thrust'; the shared EnemyAnimator state is 'Attack' (EnemyAnimation enum).
STATE_NAMES={'Thrust':'Attack','Sandanzuki':'Attack'}


def expand(name,**values):
    text=(TEMPLATES/name).read_text()
    for k,v in values.items():text=text.replace('@'+k+'@',str(v))
    if re.search(r'@[A-Z_]+@',text):raise ValueError(f'Unresolved token in {name}')
    return text


def write_native(root, manifest, guid, stable_id, meta_file, sheet_prefix='Enemy_Ashigaru_', anim_dir=ANIM,
                 clip_prefix='Ashigaru_', prefab=PREFAB):
    """Clips + controller for one enemy art set. Variants (e.g. Kumigashira) pass their own names;
    prefab=None skips seeding the template prefab (the variant copies the live Ashigaru prefab instead)."""
    folder=root/anim_dir;folder.mkdir(parents=True,exist_ok=True);meta_file(folder,root)
    def asset_guid(rel):
        meta=Path(str(root/rel)+'.meta')
        return re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1] if meta.exists() else guid(rel.as_posix())
    def write_asset(rel,text,importer='NativeFormatImporter',once=False):
        dst=root/rel;dst.parent.mkdir(parents=True,exist_ok=True)
        if not once or not dst.exists():dst.write_text(text)
        meta_file(dst,root,importer)
    states=[];children=[]
    for i,anim in enumerate(manifest['animations']):
        name=anim['name'];sheet=sheet_prefix+name
        starts=list(accumulate(anim['durationsMs'],initial=0))
        refs=[f'{{fileID: {stable_id(sheet+"_"+str(j))}, guid: {guid(sheet)}, type: 3}}' for j in range(len(starts)-1)]
        refs.append(refs[-1])
        keys=''.join(f'    - time: {ms/1000:g}\n      value: {ref}\n' for ms,ref in zip(starts,refs))
        mapping=''.join('    - '+r+'\n' for r in refs)
        events='  m_Events: []\n' if not anim['events'] else '  m_Events:\n'
        for e in anim['events']:
            # Optional absolute time permits events inside a held sprite frame.
            events+=f'''  - time: {e.get('timeMs', starts[e['frame']])/1000:g}
    functionName: {e['fn']}
    data:
    objectReferenceParameter: {{fileID: 0}}
    floatParameter: 0
    intParameter: {e.get('intArg',0)}
    messageOptions: 0
'''
        rel=anim_dir/(clip_prefix+name+'.anim')
        write_asset(rel,expand('clip.txt',CLIP_PREFIX=clip_prefix,NAME=name,KEYS=keys,MAPPING=mapping,DURATION=f'{starts[-1]/1000:g}',LOOP=int(anim['loop']),EVENTS=events))
        state_id=11020000+i
        states.append(expand('state.txt',STATE_ID=state_id,NAME=STATE_NAMES.get(name,name),CLIP_GUID=asset_guid(rel)))
        children.append(f'  - serializedVersion: 1\n    m_State: {{fileID: {state_id}}}\n    m_Position: {{x: {300+i%4*220}, y: {i//4*80}, z: 0}}\n')
    controller=anim_dir/(clip_prefix+'AC.controller')
    write_asset(controller,'%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join(states)+expand('controller.txt',CONTROLLER_NAME=clip_prefix+'AC')+expand('machine.txt',STATES=''.join(children)))
    if prefab is None:
        return
    # Script metadata is created independently of the art output location.
    script_dir=Path('Assets/_Project/Scripts/Gameplay/Enemies')
    anim_guid=asset_guid(script_dir/'EnemyAnimator.cs')
    events_guid=asset_guid(script_dir/'EnemyAnimationEvents.cs')
    write_asset(prefab,expand('prefab.txt',IDLE_ID=stable_id(sheet_prefix+'Idle_0'),IDLE_GUID=guid(sheet_prefix+'Idle'),
        CONTROLLER_GUID=asset_guid(controller),ANIMATOR_GUID=anim_guid,ANIMATIONEVENTS_GUID=events_guid), 'PrefabImporter',once=True)
