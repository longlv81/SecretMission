"""Checks the exported Kumigashira (elite Ashigaru) assets without Unity; run with unittest discover."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import unittest
from PIL import Image, ImageFilter

ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'Tools/ArtGen'))
import ashigaru_sprites as base
import kumigashira_sprites as art

W,H=art.W,art.H


def frames(folder,prefix,name):
    with Image.open(folder/f'{prefix}{name}.png') as sheet:
        return [sheet.convert('RGBA').crop((i*W,0,(i+1)*W,H)) for i in range(sheet.width//W)]


class KumigashiraAssetsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.folder=ROOT/art.ART
        cls.base_folder=ROOT/base.ART
        cls.manifest=json.loads((cls.folder/'Enemy_Kumigashira_Animations.json').read_text())
        cls.base_manifest=json.loads((cls.base_folder/'Enemy_Ashigaru_Animations.json').read_text())

    def elite(self,name):return frames(self.folder,art.PREFIX,name)

    def ashigaru(self,name):return frames(self.base_folder,base.PREFIX,name)

    def test_same_frame_size_counts_timings_and_events_as_ashigaru(self):
        strip=lambda m:[{k:v for k,v in a.items() if k!='sheet'} for a in m['animations']]
        self.assertEqual(strip(self.manifest),strip(self.base_manifest))
        self.assertEqual((self.manifest['frameWidth'],self.manifest['frameHeight'],self.manifest['pixelsPerUnit']),(320,192,48))
        for a in self.manifest['animations']:
            with self.subTest(a=a['name']):
                with Image.open(self.folder/a['sheet']) as im:
                    self.assertEqual(im.mode,'RGBA')
                    self.assertEqual(im.size,(320*len(a['durationsMs']),192))
                meta=(self.folder/(a['sheet']+'.meta')).read_text()
                self.assertEqual(len(re.findall(r'^      name: Enemy_Kumigashira_',meta,re.M)),len(a['durationsMs']))
                self.assertIn('spritePixelsToUnits: 48',meta)
                self.assertIn('spritePivot: {x: 0.5, y: 0.00000000}',meta)
                self.assertIn('filterMode: 0',meta)

    def test_poses_match_ashigaru_plus_one_pixel_rim(self):
        for a in self.manifest['animations']:
            for i,(e,b) in enumerate(zip(self.elite(a['name']),self.ashigaru(a['name']))):
                with self.subTest(clip=a['name'],frame=i):
                    ea,ba=e.getchannel('A'),b.getchannel('A')
                    self.assertEqual(set(ea.get_flattened_data()),{0,255})
                    # Every Ashigaru pixel is still there; new pixels are only the 1 px rim.
                    grown=ba.filter(ImageFilter.MaxFilter(3))
                    for v,old,near in zip(ea.get_flattened_data(),ba.get_flattened_data(),grown.get_flattened_data()):
                        self.assertTrue(v or not old)        # no Ashigaru pixel removed
                        self.assertTrue(not v or old or near) # added pixels hug the silhouette
                    bbox=e.getbbox()
                    self.assertGreater(bbox[0],0);self.assertLess(bbox[2],W);self.assertGreater(bbox[1],0)

    def test_reads_as_different_palette(self):
        e,b=self.elite('Idle')[0],self.ashigaru('Idle')[0]
        changed=sum(p!=q for p,q in zip(e.get_flattened_data(),b.get_flattened_data()) if q[3])
        self.assertGreater(changed,2000)
        colors={p[:3] for p in e.get_flattened_data() if p[3]}
        self.assertIn(art.GOLD[:3],colors)
        self.assertIn(art.RIM[:3],colors)

    def test_shared_transition_and_settled_poses_do_not_pop(self):
        idle=self.elite('Idle')[0].tobytes()
        for name in ('Recover','HurtLight','HurtHeavy'):
            self.assertEqual(self.elite(name)[-1].tobytes(),idle,name)
        self.assertEqual(self.elite('Telegraph')[0].tobytes(),idle)
        self.assertEqual(self.elite('Telegraph')[-1].tobytes(),self.elite('Thrust')[0].tobytes())
        self.assertEqual(self.elite('Thrust')[-1].tobytes(),self.elite('Recover')[0].tobytes())
        self.assertEqual(self.elite('Idle')[-1].tobytes(),idle)
        self.assertEqual(len({f.tobytes() for f in self.elite('Death')[3:]}),1,'Settled body must not wiggle')

    def test_hitbox_contract_is_unchanged(self):
        moves=json.loads((self.folder/'Enemy_Kumigashira_Moveset.json').read_text())
        base_moves=json.loads((self.base_folder/'Enemy_Ashigaru_Moveset.json').read_text())
        self.assertEqual(moves['primaryAttack'],base_moves['primaryAttack'])
        self.assertEqual(moves['variantOf'],'Ashigaru')

    def test_clips_controller_prefab_and_data_resolve(self):
        anim=ROOT/art.ANIM
        for a in self.manifest['animations']:
            text=(anim/f"Kumigashira_{a['name']}.anim").read_text()
            self.assertIn(f"m_Name: Kumigashira_{a['name']}",text)
            meta=(self.folder/(a['sheet']+'.meta')).read_text()
            refs=re.findall(r'fileID: (-?\d+), guid: (\w+)',text)
            self.assertEqual(len(refs),2*(len(a['durationsMs'])+1))
            for file_id,guid in refs:
                self.assertIn('guid: '+guid,meta)
                self.assertIn('internalID: '+file_id,meta)
            self.assertEqual(text.count('functionName:'),len(a['events']))
        controller=(anim/'Kumigashira_AC.controller').read_text()
        self.assertEqual(controller.count('\nAnimatorState:\n'),10)
        self.assertIn('m_Name: Attack\n',controller)
        prefab=(ROOT/art.PREFAB).read_text()
        self.assertIn('m_Name: Enemy_Kumigashira',prefab)
        self.assertNotIn('Enemy_Ashigaru',prefab)
        known={}
        for p in (ROOT/'Assets').rglob('*.meta'):
            m=re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)
            if m:known[m[1]]=p
        package_material='a97c105638bdf8b4a8650670310a4cd3'
        for ref in re.findall(r'guid: (\w+)',controller+prefab):
            self.assertTrue(ref in known or ref==package_material,ref)
        uses=lambda rel:re.search(r'^guid: (\w+)',(ROOT/(str(rel)+'.meta')).read_text(),re.M)[1]
        self.assertIn(uses(art.DATA),prefab)
        self.assertIn(uses(art.ANIM/'Kumigashira_AC.controller'),prefab)
        self.assertNotIn(uses(base.ANIM/'Ashigaru_AC.controller'),prefab)
        # Same AI components as the Ashigaru prefab (EnemyController, EnemyAnimator, event bridge).
        scripts=lambda t:sorted(re.findall(r'm_Script: \{fileID: 11500000, guid: (\w+)',t))
        self.assertEqual(scripts(prefab),scripts((ROOT/art.BASE_PREFAB).read_text()))

    def test_elite_data_is_tougher_than_ashigaru(self):
        def values(rel):
            return {k:float(v) for k,v in re.findall(r'^\s+(_\w+): (-?[\d.]+)$',(ROOT/rel).read_text(),re.M)}
        elite,regular=values(art.DATA),values(art.BASE_DATA)
        self.assertEqual(set(elite),set(regular))
        for key in ('_maxHealth','_maxPoise','_damage','_chaseSpeed','_visionRange'):
            self.assertGreater(elite[key],regular[key],key)
        self.assertLess(elite['_attackCooldown'],regular['_attackCooldown'])

    def test_regeneration_is_deterministic_and_preserves_designer_assets(self):
        with tempfile.TemporaryDirectory() as d:
            root=Path(d)
            run=lambda:subprocess.run([sys.executable,str(ROOT/'Tools/ArtGen/kumigashira_sprites.py'),'--output-root',d],check=True,stdout=subprocess.DEVNULL)
            run()
            hashes={p.relative_to(root):hashlib.sha256(p.read_bytes()).digest() for p in root.rglob('*') if p.is_file()}
            for rel,h in hashes.items():
                if rel.suffix in ('.png','.anim','.controller','.json','.meta','.prefab','.asset'):
                    self.assertEqual(hashlib.sha256((ROOT/rel).read_bytes()).digest(),h,str(rel))
            owned=[root/art.PREFAB,root/art.DATA]
            for p in owned:p.write_text(p.read_text()+'# designer annotation\n')
            run()
            for p in owned:self.assertTrue(p.read_text().endswith('# designer annotation\n'))


if __name__=='__main__':unittest.main()
