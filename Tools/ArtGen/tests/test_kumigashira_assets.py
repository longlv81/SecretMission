"""Checks the exported Kumigashira (Yari corps squad leader) assets without Unity; run with unittest discover."""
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
import ashigaru_sprites as base
import kumigashira_sprites as art

W,H=art.W,art.H


def frames(folder,prefix,name):
    with Image.open(folder/f'{prefix}{name}.png') as sheet:
        return [sheet.convert('RGBA').crop((i*W,0,(i+1)*W,H)) for i in range(sheet.width//W)]


def count(frame,color):
    return sum(p==color for p in frame.get_flattened_data())


class KumigashiraAssetsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.folder=ROOT/art.ART
        cls.base_folder=ROOT/base.ART
        cls.manifest=json.loads((cls.folder/'Enemy_Kumigashira_Animations.json').read_text())
        cls.moves=json.loads((cls.folder/'Enemy_Kumigashira_Moveset.json').read_text())

    def elite(self,name):return frames(self.folder,art.PREFIX,name)

    def ashigaru(self,name):return frames(self.base_folder,base.PREFIX,name)

    def test_yari_corps_folders(self):
        for rel in (art.ART,art.ANIM,art.PREFAB,art.DATA,base.ART,base.ANIM):
            self.assertIn('/Yari/',rel.as_posix())
            self.assertTrue((ROOT/rel).exists(),rel)
        for folder in ('Art/Characters/Enemies','Animations/Enemies','Prefabs/Enemies','Data/Enemies'):
            self.assertTrue((ROOT/'Assets/_Project'/folder/'Yari.meta').exists(),folder)
        for rel in (art.DATA,art.BASE_DATA):
            self.assertIn('\n  _corps: 1\n',(ROOT/rel).read_text())

    def test_same_frame_format_as_ashigaru_and_all_enemy_states(self):
        self.assertEqual((self.manifest['frameWidth'],self.manifest['frameHeight'],self.manifest['pixelsPerUnit']),(320,192,48))
        names=[a['name'] for a in self.manifest['animations']]
        self.assertEqual(names,['Idle','Walk','Chase','Turn','Telegraph','Sandanzuki','Recover','HurtLight','HurtHeavy','Death'])
        for a in self.manifest['animations']:
            with self.subTest(a=a['name']):
                self.assertEqual(len(a['durationsMs']),len(art.CLIPS[a['name']]))
                with Image.open(self.folder/a['sheet']) as im:
                    self.assertEqual(im.mode,'RGBA')
                    self.assertEqual(im.size,(320*len(a['durationsMs']),192))
                meta=(self.folder/(a['sheet']+'.meta')).read_text()
                self.assertEqual(len(re.findall(r'^      name: Enemy_Kumigashira_',meta,re.M)),len(a['durationsMs']))
                self.assertIn('spritePixelsToUnits: 48',meta)
                self.assertIn('spritePivot: {x: 0.5, y: 0.00000000}',meta)
                for f in self.elite(a['name']):
                    self.assertEqual(set(f.getchannel('A').get_flattened_data()),{0,255})
                    box=f.getbbox()
                    self.assertGreater(box[0],0);self.assertLess(box[2],W);self.assertGreater(box[1],0)

    def test_feet_stay_planted_like_ashigaru(self):
        # Rank details never touch the ground line, except the fallen banner in settled Death.
        for name,spec in art.CLIPS.items():
            for i,(source,index,_) in enumerate(spec):
                if source=='Death' and index>=art.SETTLED_DEATH_FROM:continue
                e=self.elite(name)[i].getchannel('A').crop((0,H-3,W,H))
                b=self.ashigaru(source)[index].getchannel('A').crop((0,H-3,W,H))
                self.assertEqual(e.tobytes(),b.tobytes(),(name,i))

    def test_rank_details_are_on_every_standing_frame(self):
        for name in ('Idle','Walk','Chase','Turn','Telegraph','Recover','HurtLight','HurtHeavy'):
            for i,f in enumerate(self.elite(name)):
                with self.subTest(clip=name,frame=i):
                    self.assertGreater(count(f,art.FLAG[0])+count(f,art.FLAG[1]),150,'sashimono banner')
                    self.assertGreater(count(f,art.TASSEL[1]),5,'spear tassel')
                    self.assertGreater(count(f,art.STEEL[1]),15,'jumonji cross blades')
                    self.assertGreater(count(f,art.GOLD),20,'gold mon/finial')
        settled=self.elite('Death')[-1]
        self.assertGreater(count(settled,art.FLAG[0])+count(settled,art.FLAG[1]),40,'banner lies on the ground')

    def test_palette_stays_close_but_not_identical(self):
        e,b=self.elite('Idle')[0],self.ashigaru('Idle')[0]
        same_shape=[(p,q) for p,q in zip(e.get_flattened_data(),b.get_flattened_data()) if p[3] and q[3]]
        changed=sum(p!=q for p,q in same_shape)
        self.assertGreater(changed,1500)
        drift=sum(abs(p[i]-q[i]) for p,q in same_shape for i in range(3))/(3*len(same_shape))
        self.assertLess(drift,25,'reads as the same squad')

    def test_shared_transition_and_settled_poses_do_not_pop(self):
        idle=self.elite('Idle')[0].tobytes()
        for name in ('Recover','HurtLight','HurtHeavy'):
            self.assertEqual(self.elite(name)[-1].tobytes(),idle,name)
        self.assertEqual(self.elite('Telegraph')[0].tobytes(),idle)
        self.assertEqual(self.elite('Telegraph')[-1].tobytes(),self.elite('Sandanzuki')[0].tobytes())
        self.assertEqual(self.elite('Sandanzuki')[-1].tobytes(),self.elite('Recover')[0].tobytes())
        self.assertEqual(self.elite('Idle')[-1].tobytes(),idle)
        self.assertEqual(len({f.tobytes() for f in self.elite('Death')[3:]}),1,'Settled body must not wiggle')

    def test_advanced_timing_and_hit_windows(self):
        t={a['name']:a for a in self.manifest['animations']}
        b={a['name']:a['durationsMs'] for a in json.loads((self.base_folder/'Enemy_Ashigaru_Animations.json').read_text())['animations']}
        self.assertLess(sum(t['Telegraph']['durationsMs']),sum(b['Telegraph']))
        self.assertGreaterEqual(sum(t['Telegraph']['durationsMs']),500,'telegraph must stay readable')
        self.assertLess(sum(t['Recover']['durationsMs']),sum(b['Recover']))
        self.assertLess(sum(t['Turn']['durationsMs']),sum(b['Turn']))
        events=t['Sandanzuki']['events']
        opens=[e for e in events if e['fn']=='HitboxOpen'];closes=[e for e in events if e['fn']=='HitboxClose']
        self.assertEqual([e['intArg'] for e in opens],[1,1,1,2])
        self.assertEqual(len(closes),4)
        frames_=[e['frame'] for e in events]
        self.assertEqual(frames_,sorted(frames_))
        for o,c in zip(opens,closes):self.assertLess(o['frame'],c['frame'])
        windows=self.moves['primaryAttack']['windows']
        self.assertEqual([w['attackId'] for w in windows],[1,1,1,2])
        self.assertTrue(all(w['closeMs']>w['openMs'] for w in windows))

    def test_hitboxes_match_the_drawn_attacks(self):
        boxes=self.moves['primaryAttack']['hitboxLocalUnits']
        base_box=json.loads((self.base_folder/'Enemy_Ashigaru_Moveset.json').read_text())['primaryAttack']['hitboxLocalUnits']
        self.assertEqual(boxes['1'],base_box)
        finisher=boxes['2']
        # The rising sweep frames draw no stray arc (only the spear and its tip glint), and the raised
        # spear tip lies inside the finisher box.
        attack=self.elite('Sandanzuki')
        for index in (7,8):
            px=attack[index].load()
            self.assertFalse(any(px[x,y]==art.STREAK[1] for y in range(H) for x in range(W)))
            tx,ty=art.find_blade(attack[index])['tip']
            self.assertLessEqual(abs((tx+.5-160)/48-finisher['center']['x']),finisher['size']['x']/2+0.05)
            self.assertLessEqual(abs((192-ty-.5)/48-finisher['center']['y']),finisher['size']['y']/2+0.05)
        data=(ROOT/art.DATA).read_text()
        extra=data.split('_extraAttacks:')[1].split('_corpseLingerTime')[0]
        self.assertIn('_isHeavy: 1',extra)
        self.assertIn(f"_hitboxOffset: {{x: {finisher['center']['x']:g}, y: {finisher['center']['y']:g}}}",extra)

    def test_clips_controller_prefab_and_data_resolve(self):
        anim=ROOT/art.ANIM
        for a in self.manifest['animations']:
            text=(anim/f"Kumigashira_{a['name']}.anim").read_text()
            meta=(self.folder/(a['sheet']+'.meta')).read_text()
            refs=re.findall(r'fileID: (-?\d+), guid: (\w+)',text)
            self.assertEqual(len(refs),2*(len(a['durationsMs'])+1))
            for file_id,guid in refs:
                self.assertIn('guid: '+guid,meta)
                self.assertIn('internalID: '+file_id,meta)
            self.assertEqual(text.count('functionName:'),len(a['events']))
        self.assertFalse((anim/'Kumigashira_Thrust.anim').exists())
        controller=(anim/'Kumigashira_AC.controller').read_text()
        self.assertEqual(controller.count('\nAnimatorState:\n'),10)
        self.assertIn('m_Name: Attack\n',controller)
        prefab=(ROOT/art.PREFAB).read_text()
        self.assertIn('m_Name: Enemy_Kumigashira',prefab)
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
        scripts=lambda t:sorted(re.findall(r'm_Script: \{fileID: 11500000, guid: (\w+)',t))
        self.assertEqual(scripts(prefab),scripts((ROOT/art.BASE_PREFAB).read_text()))

    def test_elite_data_is_tougher_than_ashigaru(self):
        def values(rel):
            text=(ROOT/rel).read_text().split('_extraAttacks')[0]
            return {k:float(v) for k,v in re.findall(r'^\s+(_\w+): (-?[\d.]+)$',text,re.M)}
        elite,regular=values(art.DATA),values(art.BASE_DATA)
        self.assertEqual(set(elite),set(regular))
        for key in ('_maxHealth','_maxPoise','_chaseSpeed','_visionRange'):
            self.assertGreater(elite[key],regular[key],key)

    def test_regeneration_is_deterministic_and_preserves_designer_assets(self):
        with tempfile.TemporaryDirectory() as d:
            root=Path(d)
            run=lambda:subprocess.run([sys.executable,str(ROOT/'Tools/ArtGen/kumigashira_sprites.py'),'--output-root',d],check=True,stdout=subprocess.DEVNULL)
            run()
            hashes={p.relative_to(root):hashlib.sha256(p.read_bytes()).digest() for p in root.rglob('*') if p.is_file()}
            for rel,h in hashes.items():
                # Non-sprite .meta GUIDs are kept from when the asset was first made (assets moved into Yari/
                # keep theirs), so a fresh export only matches sprite metas (GUIDs from the sheet name) and files without asset refs.
                if rel.suffix in ('.png','.anim','.json','.asset') or rel.name.endswith('.png.meta'):
                    self.assertEqual(hashlib.sha256((ROOT/rel).read_bytes()).digest(),h,str(rel))
            owned=[root/art.PREFAB,root/art.DATA]
            for p in owned:p.write_text(p.read_text()+'# designer annotation\n')
            run()
            for p in owned:self.assertTrue(p.read_text().endswith('# designer annotation\n'))


if __name__=='__main__':unittest.main()
