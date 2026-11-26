"""Contract checks for the delivered boss art; no Unity/gameplay simulation."""
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import unittest

from PIL import Image, ImageSequence

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'Tools/ArtGen'))
import kagemusha_moveset as exporter
import ninja_sprites as ninja

ART = ROOT / exporter.ART
ANIM = ROOT / exporter.ANIM
DOC = ROOT / exporter.DOC
ARENA_ART=ROOT/exporter.ARENA_ART
ARENA_ANIM=ROOT/exporter.ARENA_ANIM
W,H=exporter.W,exporter.H

def art(a):return ARENA_ART if a['kind']=='arenaEffect' else ART
def sheet_prefix(a):return exporter.ARENA_PREFIX if a['kind']=='arenaEffect' else exporter.PREFIX
def anim_path(a):
    if a['kind']=='arenaEffect':return ARENA_ANIM/('KagemushaArena_'+a['name']+'.anim')
    if a['kind']=='effect':return ANIM/'Effects'/('KagemushaFX_'+a['name']+'.anim')
    return ANIM/('Kagemusha_'+a['name']+'.anim')


class KagemushaAssets(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manifest = json.loads((ART / 'Boss_Kagemusha_Animations.json').read_text())
        cls.moves = json.loads((ART / 'Boss_Kagemusha_Moveset.json').read_text())
        cls.arena_manifest=json.loads((ARENA_ART/'Arena_Kagemusha_Animations.json').read_text())
        cls.clips = {a['name']: a for a in cls.manifest['animations']+cls.arena_manifest['animations']}

    def frame(self, name, index):
        a = self.clips[name]
        with Image.open(art(a) / a['sheet']) as im:
            return im.crop((index * W, 0, (index + 1) * W, H))

    def test_sheets_and_import_settings(self):
        self.assertEqual(len(self.clips), 44)
        self.assertEqual(sum(len(a['durationsMs']) for a in self.clips.values()), 178)
        for name, a in self.clips.items():
            with self.subTest(clip=name), Image.open(art(a) / a['sheet']) as im:
                self.assertEqual(im.mode, 'RGBA')
                self.assertEqual(im.size, (W * len(a['durationsMs']), H))
                meta = Path(str(art(a) / a['sheet']) + '.meta').read_text()
                self.assertTrue(all(int(n) >= im.width for n in re.findall(r'maxTextureSize: (\d+)', meta)))
                for setting in ['spritePixelsToUnits: 48', 'filterMode: 0',
                                'enableMipMap: 0', 'textureCompression: 0',
                                f'spritePivot: {{x: 0.5, y: {exporter.PIVOT_Y:.8f}}}']:
                    self.assertIn(setting, meta)
                self.assertEqual(len(re.findall(rf'        width: {W}', meta)), len(a['durationsMs']))
                for i in range(len(a['durationsMs'])):
                    bb = self.frame(name, i).getbbox()
                    if name == 'SmokeTeleportHidden':
                        self.assertIsNone(bb)
                        continue
                    self.assertIsNotNone(bb)
                    self.assertGreater(bb[0], 0)
                    self.assertGreater(bb[1], 0)
                    self.assertLess(bb[2], W)
                    self.assertLessEqual(bb[3], H)

    def test_idle_feet_and_recovery_pose(self):
        for idle in ['ArmoredIdle', 'UnarmoredIdle']:
            first = self.frame(idle, 0)
            self.assertEqual(len(self.clips[idle]['durationsMs']), 1)
            self.assertEqual(first.getbbox()[3], 256)
        for name, idle in [('WideSweep', 'ArmoredIdle'), ('LungeRecover', 'ArmoredIdle'),
                           ('LungeWhiff', 'ArmoredIdle'), ('SmokeBomb', 'ArmoredIdle'),
                           ('ArmorBreak', 'UnarmoredIdle'), ('FastSweep', 'UnarmoredIdle'),
                           ('RisingIai', 'UnarmoredIdle')]:
            with self.subTest(clip=name):
                last = self.frame(name, len(self.clips[name]['durationsMs']) - 1)
                self.assertEqual(last.tobytes(), self.frame(idle, 0).tobytes())

    def test_attack_keyposes_are_reduced_and_release_is_fast(self):
        expected = {'HeavyCut1': (5, 1250), 'HeavyCut2': (5, 1100),
                    'WideSweep': (6, 1920), 'Lunge': (5, 1140),
                    'FastCut1': (5, 780), 'FastCut2': (5, 720),
                    'FastSweep': (6, 1260)}
        for name, (count, duration) in expected.items():
            with self.subTest(clip=name):
                a = self.clips[name]
                self.assertEqual(len(a['durationsMs']), count)
                self.assertEqual(sum(a['durationsMs']), duration)
                unique = {hashlib.sha256(self.frame(name, i).tobytes()).digest()
                          for i in range(count)}
                for i in range(count-1):
                    self.assertNotEqual(self.frame(name,i).tobytes(),self.frame(name,i+1).tobytes(), 'Consecutive duplicate pose')
                swing=a['swingFrameIndices']
                self.assertEqual(len({self.frame(name,i).tobytes() for i in swing}),len(swing))
                self.assertEqual(len(a['swingFrameIndices']),3)
                self.assertLessEqual(a['motionWindowMs'][1]-a['motionWindowMs'][0],80)
                self.assertEqual(a['trace']['keys'][0]['timeMs'],a['motionWindowMs'][0])
        for first, second in [('HeavyCut1', 'HeavyCut2'), ('HeavyCut2', 'WideSweep'),
                              ('FastCut1', 'FastCut2'), ('FastCut2', 'FastSweep')]:
            self.assertEqual(self.frame(first, len(self.clips[first]['durationsMs']) - 1).tobytes(),
                             self.frame(second, 0).tobytes(), 'Combo junction must share a pose')

    def test_damage_windows_and_native_events(self):
        windows = {}
        for name, a in self.clips.items():
            prefix = 'KagemushaFX_' if a['kind'] == 'effect' else 'Kagemusha_'
            folder = ANIM / 'Effects' if a['kind'] == 'effect' else ANIM
            native = anim_path(a).read_text()
            self.assertIn(f"m_StopTime: {sum(a['durationsMs']) / 1000:g}", native)
            self.assertIn(f"m_LoopTime: {int(a['loop'])}", native)
            opened = None
            for event in a['events']:
                ms = event.get('timeMs',sum(a['durationsMs'][:event['frame']]))
                self.assertIn(f"  - time: {ms / 1000:g}\n    functionName: {event['fn']}", native)
                if event['fn'] == 'HitboxOpen':
                    self.assertIsNone(opened)
                    opened = (event['intArg'], ms)
                elif event['fn'] == 'HitboxClose':
                    self.assertIsNotNone(opened)
                    windows[opened[0]] = [opened[1], ms]
                    opened = None
                elif event['fn'] == 'BossCue':
                    self.assertEqual(self.manifest['cues'][event['cue']], event['intArg'])
            self.assertIsNone(opened, name)
        self.assertEqual(windows, {a['id']: a['activeWindowMs'] for a in self.moves['attacks']})
        self.assertLess(windows[103][1] - windows[103][0], 200)
        self.assertGreater(windows[302][0] - windows[301][1], 0)
        self.assertGreater(windows[302][0] - windows[301][0], 200)
        self.assertEqual(sum(self.clips['LungeWhiff']['durationsMs']), 1600)
        self.assertTrue(self.moves['lunge']['phaseChangeCannotCancelWhiff'])
        self.assertEqual(self.moves['phaseThree']['tempestBarrage']['releaseEscapeAtClipCompletionMs'],
                         sum(self.clips['RisingIai']['durationsMs']))

    def test_native_references_and_unique_guids(self):
        all_guids = {}
        paths = [ART, ANIM, ARENA_ART, ARENA_ANIM, ROOT / 'Assets/_Project/Scripts/Gameplay/Enemies/Bosses']
        for folder in paths:
            for p in folder.rglob('*'):
                if p.suffix == '.meta':
                    guid = re.search(r'^guid: (\w+)', p.read_text(), re.M)[1]
                    self.assertNotIn(guid, all_guids, p)
                    all_guids[guid] = p
                else:
                    self.assertTrue(Path(str(p) + '.meta').exists(), p)
        for name, a in self.clips.items():
            folder = ANIM / 'Effects' if a['kind'] == 'effect' else ANIM
            prefix = 'KagemushaFX_' if a['kind'] == 'effect' else 'Kagemusha_'
            native = anim_path(a).read_text()
            refs = re.findall(r'fileID: (-?\d+), guid: (\w+), type: 3', native)
            expected = {str(ninja.stable_id(sheet_prefix(a) + name + '_' + str(i)))
                        for i in range(len(a['durationsMs']))}
            own=exporter.guid(sheet_prefix(a)+name)
            self.assertEqual({r[0] for r in refs if r[1]==own},expected)
            for _,ref_guid in refs:self.assertIn(ref_guid,all_guids)
            allowed={own}
            for field in ('trace','aura'):
                if field in a:
                    track=a[field]
                    allowed.update(exporter.guid(exporter.PREFIX+k.get('clip',track['clip'])) for k in track['keys'] if k['frame'] is not None)
            self.assertEqual({r[1] for r in refs},allowed)
        for p in list(ANIM.rglob('*.controller'))+list(ARENA_ANIM.rglob('*.controller')):
            native = p.read_text()
            for guid in re.findall(r'guid: (\w+), type: 2', native):
                self.assertIn(guid, all_guids)
            expected_count = 5 if p.parent==ARENA_ANIM else 14 if p.parent.name=='Effects' else 25
            self.assertEqual(native.count('AnimatorState:'), expected_count)
            self.assertNotIn('@', native)

    def test_gif_timing_and_loop_policy(self):
        for name, a in self.clips.items():
            with self.subTest(clip=name), Image.open((ROOT/exporter.ARENA_DOC if a['kind']=='arenaEffect' else DOC) / (sheet_prefix(a) + name + '.gif')) as im:
                self.assertEqual(im.info.get('loop'), 0 if a['loop'] else None)
                self.assertEqual(sum(f.info['duration'] for f in ImageSequence.Iterator(im)),
                                 sum(a['durationsMs']))

    def test_phase_and_effect_safety_contract(self):
        self.assertEqual(self.moves['phasePolicy']['entryComparisons'], 'strictly below')
        self.assertEqual(self.moves['phasePolicy']['phase2BelowHpFraction'], .5)
        self.assertEqual(self.moves['phasePolicy']['phase3BelowHpFraction'], .2)
        d = self.moves['decoys']
        self.assertEqual((d['minCount'], d['maxCount'], d['hitToBurst']), (2, 3, 1))
        self.assertTrue(d['onlyRealHasFloorShadow'])
        self.assertEqual(d['decoyAttackDamage'], 0)
        self.assertFalse(d['affectsBossHealth'])
        self.assertTrue(self.moves['lanterns']['excludeTempestRefugesAndTheirAccessRoutes'])
        self.assertTrue(self.moves['lanterns']['clearOnBossDeathOrReset'])
        self.assertTrue(self.moves['phaseThree']['attacksAllowedOnlyAfterTransitionCompletion'])
        self.assertEqual(self.clips['FireOut']['events'][0]['frame'], 0)

    def test_arena_assets_are_not_boss_sprites(self):
        names={'LanternWarning','LanternDrop','FireIgnite','FireLoop','FireOut'}
        self.assertTrue(names.isdisjoint(a['name'] for a in self.manifest['animations']))
        self.assertEqual(names,{a['name'] for a in self.arena_manifest['animations']})
        self.assertEqual(len(self.manifest['animations']),39)
        for name in names:
            self.assertFalse(list(ART.rglob('*'+name+'*')))
            self.assertFalse(list(ANIM.rglob('*'+name+'*')))
            self.assertTrue((ARENA_ART/(exporter.ARENA_PREFIX+name+'.png')).exists())
        self.assertNotIn('arenaRisingWave',{a['geometry']['kind'] for a in self.moves['attacks']})

    def test_trace_bindings_follow_attack_clock_and_clear(self):
        for a in self.manifest['animations']:
            native=anim_path(a).read_text()
            curve=native.split('  m_PPtrCurves:')[1].split('  m_SampleRate:')[0]
            mapping=native.split('    pptrCurveMapping:')[1].split('  m_AnimationClipSettings:')[0]
            self.assertEqual(curve.count('    - time:'),mapping.count('    - {fileID:'))
            if a['kind']=='body':
                for field,path in [('trace','SlashTrace'),('aura','PowerAura')]:
                    overlay=next(part for part in curve.split('  - serializedVersion: 2') if f'    path: {path}\n' in part)
                    if field in a:
                        track=a[field]
                        for key in track['keys']:
                            self.assertIn(f"    - time: {key['timeMs']/1000:g}\n",overlay)
                            if key['frame'] is None:
                                self.assertIn(f"    - time: {key['timeMs']/1000:g}\n      value: {{fileID: 0}}",overlay)
                        self.assertIn(f"    - time: {track['clearAtMs']/1000:g}\n      value: {{fileID: 0}}",overlay)
                        self.assertLessEqual(track['clearAtMs'],sum(a['durationsMs']))
                    else:
                        self.assertIn('    - time: 0\n      value: {fileID: 0}',overlay)
                        self.assertNotIn('guid:',overlay)
            if a.get('clearAtEnd'):
                self.assertIn(f"    - time: {sum(a['durationsMs'])/1000:g}\n      value: {{fileID: 0}}",curve)
        self.assertTrue(self.moves['presentation']['traceIsCosmetic'])

    def test_movement_phase_contact_and_reveal_contract(self):
        movement=self.moves['movement']
        self.assertFalse(movement['rootMotion'])
        self.assertTrue(movement['speedsIncludePhaseMultiplier'])
        for gait in movement['locomotion']:
            a=self.clips[gait['clip']]
            self.assertTrue(a['loop'])
            self.assertEqual(len(a['durationsMs']),8)
            self.assertEqual(a['allowedPhases'],gait['allowedPhases'])
            self.assertAlmostEqual(gait['strideUnits'],gait['speedUnitsPerSecond']*sum(a['durationsMs'])/1000)
            self.assertEqual(a['events'],[])
            # Eight authored silhouettes; looping does not recycle a held pose.
            self.assertEqual(len({self.frame(a['name'],i).tobytes() for i in range(8)}),8)
        j=movement['jumpStomp'];t=movement['smokeTeleport']
        self.assertEqual(j['allowedPhases'],[1,2])
        self.assertEqual(t['allowedPhases'],[3])
        self.assertTrue(j['landRequiresGroundContact'])
        self.assertEqual(j['airborneDamage'],0)
        self.assertTrue(self.clips['JumpStompFall']['loop'])
        self.assertIn('ground contact',self.clips['JumpStompFall']['exitCondition'])
        for name in j['sequence'][:-1]+t['sequence']:
            self.assertFalse(any(e['fn'].startswith('Hitbox') for e in self.clips[name]['events']))
        impact=next(a for a in self.moves['attacks'] if a['id']==105)
        self.assertTrue(impact['requiresValidatedGroundContact'])
        self.assertEqual(impact['activeWindowMs'],[0,120])
        self.assertEqual(self.frame('JumpStompLand',2).tobytes(),self.frame('ArmoredIdle',0).tobytes())
        # Hidden is genuinely transparent, non-looping, and emits one relocation.
        self.assertIsNone(self.frame('SmokeTeleportHidden',0).getbbox())
        self.assertFalse(self.clips['SmokeTeleportHidden']['loop'])
        self.assertEqual(len(self.clips['SmokeTeleportHidden']['events']),1)
        self.assertTrue(t['revalidateBeforeRelocate'])
        self.assertTrue(t['attacksAllowedAfterInComplete'])
        self.assertEqual(t['minReadTimeAfterRevealMs'],t['inMs']-t['revealAtInMs'])
        self.assertEqual(t['totalMs'],sum(sum(self.clips[n]['durationsMs']) for n in t['sequence']))
        self.assertFalse(t['exitAttack'])
        for name in ['StompDust','TeleportSmoke']:
            self.assertEqual(self.clips[name]['kind'],'effect')
            self.assertTrue(self.clips[name]['clearAtEnd'])

    def test_fast_sweep_recovery_does_not_jump_off_floor(self):
        # v5 frame 4 moved ~80 px left and 10 px above the floor.
        recovery=self.frame('FastSweep',4)
        bb=recovery.getbbox()
        self.assertEqual(bb[3],exporter.GROUND)
        self.assertGreaterEqual(bb[0],168)
        self.assertLessEqual(bb[0],178)
        boots=recovery.crop((150,245,285,258)).getbbox()
        self.assertIsNotNone(boots)
        self.assertEqual(boots[3]+245,exporter.GROUND)

    def test_tempest_charge_three_slashes_and_projectile_contract(self):
        a=self.clips['RisingIai'];b=self.moves['phaseThree']['tempestBarrage'];p=self.moves['projectiles']['windSlash']
        self.assertEqual(len(a['durationsMs']),13)
        self.assertEqual(sum(a['durationsMs']),3840)
        self.assertEqual(len(a['motionWindowsMs']),3)
        self.assertEqual(b['projectileLaunchMs'],[1700,2160,2620])
        self.assertEqual(b['chargeAuraWindowMs'],[0,a['aura']['clearAtMs']])
        self.assertFalse(b['invulnerabilityDuringPowerUp'])
        self.assertEqual(b['recoveryMs'],1000)
        self.assertEqual(b['releaseEscapeAtClipCompletionMs'],3840)
        for i,ms in enumerate(b['projectileLaunchMs']):
            hit=next(e for e in a['events'] if e['fn']=='HitboxOpen' and e['intArg']==301+i)
            launch=next(e for e in a['events'] if e.get('cue')==p['launchCues'][i])
            self.assertEqual(hit['timeMs'],ms)
            self.assertEqual(launch['timeMs'],ms)
            self.assertEqual(next(at for at in self.moves['attacks'] if at['id']==301+i)['sharedHitGroup'],p['sharedHitGroups'][i])
            trio=a['swingFrameIndices'][i*3:i*3+3]
            self.assertEqual(len({self.frame('RisingIai',f).tobytes() for f in trio}),3)
        self.assertEqual([k['timeMs'] for k in a['trace']['keys'] if k['frame'] is None],[1840,2300,2760])
        self.assertTrue(self.clips[p['clip']]['loop'])
        self.assertEqual(p['allowedPhases'],[3])
        self.assertTrue(p['deduplicateWithMeleePerCastAndStrike'])
        self.assertTrue(p['stopOnWorldCollision'])
        self.assertTrue(p['excludeReservedRefugeVolumes'])
        self.assertTrue(p['despawnOnBossDeathResetDisableInterrupt'])
        self.assertFalse(p['impactColliderEnabled'])
        self.assertFalse(p['runtimeConsumerImplemented'])
        self.assertLessEqual(max(p['launchTimesMs'])+p['lifetimeMs'],b['releaseEscapeAtClipCompletionMs'])
        self.assertEqual(sum(self.clips[p['impactClip']]['durationsMs']),p['impactDurationMs'])

    def test_repeatable_export(self):
        with tempfile.TemporaryDirectory() as tmp:
            # This folder already existed for the accepted concept. Regeneration
            # preserves its GUID rather than replacing it with the moveset hash.
            existing = Path(str(exporter.ART) + '.meta')
            target = Path(tmp) / existing
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(ROOT / existing, target)
            for parent in [exporter.ARENA_ART.parent,exporter.ARENA_ANIM.parent]:
                rel=Path(str(parent)+'.meta');dst=Path(tmp)/rel
                dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(ROOT/rel,dst)
            subprocess.run([sys.executable, str(ROOT / 'Tools/ArtGen/kagemusha_moveset.py'),
                            '--output-root', tmp], check=True, capture_output=True)
            for p in Path(tmp).rglob('*'):
                if not p.is_file():
                    continue
                rel = p.relative_to(tmp)
                original = ROOT / rel
                self.assertTrue(original.exists(), rel)
                self.assertEqual(hashlib.sha256(p.read_bytes()).digest(),
                                 hashlib.sha256(original.read_bytes()).digest(), str(rel))


if __name__ == '__main__':
    unittest.main()
