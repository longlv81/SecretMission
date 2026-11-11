"""Checks the exported HD ninja sheets without Unity; run with: python3 -m unittest discover Tools/ArtGen/tests"""
import json
import re
import sys
import unittest
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'Tools/ArtGen'))
import ninja_sprites as art  # noqa: E402

PLAYER = ROOT / 'Assets/_Project/Art/Characters/Player'
LEDGE_CS = ROOT / 'Assets/_Project/Scripts/Gameplay/Player/LedgeGeometry.cs'
ART_SETUP_CS = ROOT / 'Assets/_Project/Scripts/Editor/Setup/PlayerArtSetup.cs'


class NinjaAssetsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manifest = json.loads((PLAYER / 'Player_Ninja_Animations.json').read_text())

    def test_frame_size_and_ppu_keep_world_scale(self):
        self.assertEqual((art.W, art.H, art.PPU), (256, 192, 48))
        self.assertLessEqual(max(art.W, art.H), 256)
        # 1 đơn vị thiết kế = 1/16 unit như bản cũ → collider / hitbox không đổi
        self.assertEqual(art.PPU / art.SCALE, 16)
        self.assertEqual(self.manifest['frameWidth'], art.W)
        self.assertEqual(self.manifest['frameHeight'], art.H)
        self.assertEqual(self.manifest['pixelsPerUnit'], art.PPU)

    def test_sheets_match_manifest_and_meta(self):
        for anim in self.manifest['animations']:
            sheet = PLAYER / anim['sheet']
            with Image.open(sheet) as im:
                self.assertEqual(im.size, (art.W * len(anim['durationsMs']), art.H), anim['name'])
            meta = (PLAYER / (anim['sheet'] + '.meta')).read_text()
            self.assertIn(f'spritePixelsToUnits: {art.PPU}', meta)
            self.assertEqual(meta.count(f'width: {art.W}'), len(anim['durationsMs']))

    def test_character_stays_inside_frame(self):
        for anim in self.manifest['animations']:
            with Image.open(PLAYER / anim['sheet']) as im:
                im = im.convert('RGBA')
                for i in range(im.width // art.W):
                    a = im.crop((i * art.W, 0, (i + 1) * art.W, art.H)).getchannel('A')
                    edges = [a.getpixel((0, y)) for y in range(art.H)] + \
                            [a.getpixel((art.W - 1, y)) for y in range(art.H)] + \
                            [a.getpixel((x, 0)) for x in range(art.W)]
                    self.assertEqual(max(edges), 0, f"{anim['name']}[{i}] chạm mép frame")

    def test_ledge_constants_match_csharp(self):
        cs = LEDGE_CS.read_text()
        ppu = float(re.search(r'PixelsPerUnit = ([\d.]+)f', cs).group(1))
        hand = float(re.search(r'HandHeight = ([\d.]+)f', cs).group(1))
        climb = float(re.search(r'ClimbForward = ([\d.]+)f', cs).group(1))
        self.assertEqual(ppu, art.PPU)
        self.assertEqual(hand, art.LEDGE_TOP_Y * art.SCALE)
        self.assertEqual(climb, (art.CLIMB_END_X - art.LEDGE_FACE_X) * art.SCALE)
        self.assertEqual(hand / ppu, 2.0)   # cùng tầm tay bám như bản 32 px @ PPU 16

    def test_body_collider_unchanged_in_world_units(self):
        cs = ART_SETUP_CS.read_text()
        w, h = map(float, re.search(r'BodySize = new Vector2\(([\d.]+)f, ([\d.]+)f\)', cs).groups())
        self.assertEqual((w / art.PPU, h / art.PPU), (12 / 16, 30 / 16))

    def test_every_face_and_head_variant_renders(self):
        for face in art.FACES:
            for turn in (0.0, 1.0):
                img = art.render_figure(art.P(face=face, turn=turn))
                self.assertIsNotNone(img.getbbox())


if __name__ == '__main__':
    unittest.main()
