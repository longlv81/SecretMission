"""Checks exported assets without a Unity installation; run with unittest discover."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import unittest
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'Tools/ArtGen'))
import ashigaru_sprites as art


class AshigaruAssetsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.folder=ROOT/art.ART
        cls.manifest=json.loads((cls.folder/'Enemy_Ashigaru_Animations.json').read_text())

    def test_all_ten_animations_have_fifty_sliced_frames(self):
        animations=self.manifest['animations']
        self.assertEqual(len(animations),10)
        self.assertEqual(sum(len(a['durationsMs']) for a in animations),50)
        for a in animations:
            with self.subTest(a=a['name']):
                with Image.open(self.folder/a['sheet']) as im:
                    self.assertEqual(im.mode,'RGBA')
                    self.assertEqual(im.size,(320*len(a['durationsMs']),192))
                meta=(self.folder/(a['sheet']+'.meta')).read_text()
                self.assertEqual(len(re.findall(r'^      name:',meta,re.M)),len(a['durationsMs']))
                self.assertIn('spritePixelsToUnits: 48',meta)
                self.assertIn('spritePivot: {x: 0.5, y: 0.00000000}',meta)
                self.assertIn('filterMode: 0',meta)
                self.assertIn('enableMipMap: 0',meta)
                self.assertTrue(all(t>0 for t in a['durationsMs']))

    def test_transparency_and_no_spear_clipping(self):
        for a in self.manifest['animations']:
            with Image.open(self.folder/a['sheet']) as sheet:
                for i in range(len(a['durationsMs'])):
                    f=sheet.crop((i*320,0,(i+1)*320,192))
                    bbox=f.getbbox()
                    self.assertIsNotNone(bbox)
                    self.assertGreater(bbox[0],0,(a['name'],i))
                    self.assertLess(bbox[2],320,(a['name'],i))
                    self.assertGreater(bbox[1],0,(a['name'],i))
                    self.assertEqual(set(f.getchannel('A').get_flattened_data()),{0,255})
                    self.assertGreater(sum(v > 0 for v in f.getchannel('A').get_flattened_data()),40)

    def frames(self, name):
        with Image.open(self.folder/f'Enemy_Ashigaru_{name}.png') as sheet:
            return [sheet.crop((i*320,0,(i+1)*320,192)) for i in range(sheet.width//320)]

    def test_idle_feet_are_pixel_identical_with_subtle_looping_breath(self):
        frames=self.frames('Idle')
        legs=frames[0].crop((0,150,320,192)).tobytes()
        for f in frames:
            self.assertEqual(f.crop((0,150,320,192)).tobytes(),legs)
        tops=[f.getbbox()[1] for f in frames]
        self.assertEqual(max(tops)-min(tops),1)
        self.assertEqual(frames[0].tobytes(),frames[-1].tobytes())
        self.assertGreater(len({f.tobytes() for f in frames}),1,'Idle must still breathe')
        self.assertEqual(sum(art.TIMINGS['Idle']),2400)

    def test_locomotion_body_does_not_follow_the_foot_span(self):
        for name,max_vertical,max_horizontal in [('Walk',6,2),('Chase',1,1)]:
            frames=self.frames(name)
            tops=[f.getbbox()[1] for f in frames]
            centers=[]
            for f,top in zip(frames,tops):
                hat=f.crop((0,top,320,top+20)).getbbox()
                centers.append((hat[0]+hat[2])/2)
            self.assertLessEqual(max(tops)-min(tops),max_vertical,name)
            self.assertLessEqual(max(centers)-min(centers),max_horizontal,name)

    def test_shared_transition_and_settled_poses_do_not_pop(self):
        idle=self.frames('Idle')[0].tobytes()
        for name in ('Recover','HurtLight','HurtHeavy'):
            self.assertEqual(self.frames(name)[-1].tobytes(),idle,name)
        self.assertEqual(self.frames('Telegraph')[0].tobytes(),idle)
        self.assertEqual(self.frames('Telegraph')[-1].tobytes(),self.frames('Thrust')[0].tobytes())
        self.assertEqual(self.frames('Thrust')[-1].tobytes(),self.frames('Recover')[0].tobytes())
        self.assertEqual(self.frames('Thrust')[1].tobytes(),self.frames('Thrust')[2].tobytes())
        death=self.frames('Death')
        self.assertEqual(len({f.tobytes() for f in death[3:]}),1,'Settled body must not wiggle')

    def test_hitbox_window_matches_visible_blade(self):
        moves=json.loads((self.folder/'Enemy_Ashigaru_Moveset.json').read_text())['primaryAttack']
        a=next(a for a in self.manifest['animations'] if a['name']=='Thrust')
        times=[sum(a['durationsMs'][:e['frame']]) for e in a['events']]
        self.assertEqual(times,moves['activeWindowMs'])
        self.assertEqual(times,[80,240])
        center=moves['hitboxLocalUnits']['center'];size=moves['hitboxLocalUnits']['size']
        with Image.open(self.folder/'Enemy_Ashigaru_Thrust.png') as sheet:
            for index in (1,2):
                frame=sheet.crop((index*320,0,(index+1)*320,192))
                edge=frame.getbbox()[2]
                blade=[]
                for y in range(192):
                    for x in range(edge-12,edge):
                        r,g,b,alpha=frame.getpixel((x,y))
                        if alpha and r>100 and g>100 and b>=r:
                            blade.append((x,y))
                self.assertGreater(len(blade),5)
                for x,y in blade:
                    self.assertLessEqual(abs((x+.5-160)/48-center['x']),size['x']/2)
                    self.assertLessEqual(abs((192-y-.5)/48-center['y']),size['y']/2)
        for name,key in [('Telegraph','telegraphMs'),('Thrust','attackMs'),('Recover','recoveryMs')]:
            self.assertEqual(sum(art.TIMINGS[name]),moves[key])

    def test_clip_timelines_and_sprite_references(self):
        for a in self.manifest['animations']:
            text=(ROOT/art.ANIM/('Ashigaru_'+a['name']+'.anim')).read_text()
            keys=text.split('    curve:\n')[1].split('    attribute:')[0]
            times=[float(v) for v in re.findall(r'- time: ([\d.]+)',keys)]
            expected=[sum(a['durationsMs'][:i])/1000 for i in range(len(a['durationsMs'])+1)]
            self.assertEqual(times,expected)
            self.assertIn(f"m_LoopTime: {int(a['loop'])}",text)
            self.assertAlmostEqual(float(re.search(r'm_StopTime: ([\d.]+)',text)[1]),expected[-1])
            refs=re.findall(r'fileID: (-?\d+), guid: (\w+)',keys)
            meta=(self.folder/(a['sheet']+'.meta')).read_text()
            for file_id,guid in refs:
                self.assertIn('guid: '+guid,meta)
                self.assertIn('internalID: '+file_id,meta)

    def test_controller_and_prefab_resolve_without_player_scripts(self):
        controller=(ROOT/art.ANIM/'Ashigaru_AC.controller').read_text()
        self.assertEqual(controller.count('\nAnimatorState:\n'),10)
        self.assertEqual(controller.count('m_Transitions: []'),10)
        self.assertIn('m_DefaultState: {fileID: 11020000}',controller)
        prefab=(ROOT/'Assets/_Project/Prefabs/Enemies/Yari/Enemy_Ashigaru.prefab').read_text()
        self.assertNotIn('PlayerController',prefab)
        self.assertNotIn('Gameplay.Player',prefab)
        self.assertIn('EnemyAnimationEvents',prefab)
        self.assertIn('m_Layer: 7',prefab)
        self.assertIn('m_ApplyRootMotion: 0',prefab)
        for text in [controller,prefab]:
            ids=set(re.findall(r'^--- !u!\d+ &(-?\d+)',text,re.M))
            for ref in re.findall(r'\{fileID: (-?\d+)\}',text):
                self.assertTrue(ref=='0' or ref in ids,ref)
        known={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1] for p in (ROOT/'Assets').rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
        # The SpriteRenderer material is the same URP package material as Player.prefab.
        package_material='a97c105638bdf8b4a8650670310a4cd3'
        for ref in re.findall(r'guid: (\w+)',controller+prefab):
            self.assertTrue(ref in known or ref==package_material,ref)

    def test_event_names_exist_on_receiver(self):
        source=(ROOT/'Assets/_Project/Scripts/Gameplay/Enemies/EnemyAnimationEvents.cs').read_text()
        for a in self.manifest['animations']:
            for e in a['events']:
                self.assertRegex(source,r'void '+e['fn']+r'\(')
                self.assertLess(e['frame'],len(a['durationsMs']))
        wrapper=(ROOT/'Assets/_Project/Scripts/Gameplay/Enemies/EnemyAnimator.cs').read_text()
        self.assertIn('_animationEvents.CancelAttack();',wrapper)

    def test_gif_preview_durations_match_runtime(self):
        for a in self.manifest['animations']:
            with Image.open(ROOT/art.PREVIEW/('Enemy_Ashigaru_'+a['name']+'.gif')) as im:
                self.assertEqual('loop' in im.info,a['loop'],a['name'])
                duration=0
                for i in range(im.n_frames):
                    im.seek(i);im.load();duration+=im.info['duration']
                self.assertEqual(duration,sum(a['durationsMs']))
        with Image.open(ROOT/art.PREVIEW/'Enemy_Ashigaru_AttackCycle.gif') as im:
            duration=0
            for i in range(im.n_frames):im.seek(i);duration+=im.info['duration']
            self.assertEqual(duration,1800)

    def test_regeneration_is_deterministic_and_preserves_custom_prefab(self):
        with tempfile.TemporaryDirectory() as d:
            root=Path(d)
            subprocess.run([sys.executable,str(ROOT/'Tools/ArtGen/ashigaru_sprites.py'),'--output-root',d],check=True,stdout=subprocess.DEVNULL)
            paths=[p for p in root.rglob('*') if p.is_file()]
            hashes={p.relative_to(root):hashlib.sha256(p.read_bytes()).digest() for p in paths}
            prefab=root/'Assets/_Project/Prefabs/Enemies/Yari/Enemy_Ashigaru.prefab'
            prefab.write_text(prefab.read_text()+'# designer annotation\n')
            subprocess.run([sys.executable,str(ROOT/'Tools/ArtGen/ashigaru_sprites.py'),'--output-root',d],check=True,stdout=subprocess.DEVNULL)
            for rel,h in hashes.items():
                if root/rel!=prefab:self.assertEqual(hashlib.sha256((root/rel).read_bytes()).digest(),h,str(rel))
            self.assertTrue(prefab.read_text().endswith('# designer annotation\n'))


if __name__=='__main__':unittest.main()
