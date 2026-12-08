"""Verify authored ledge contacts survive Unity pivot conversion and controller handoff."""
import json
from pathlib import Path
import re
import unittest

from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / 'Assets/_Project/Art/Characters/Player/Redesign'


class PlayerLedgeArtTests(unittest.TestCase):
    def setUp(self):
        self.clips = json.loads((ART / 'Animations.json').read_text())['clips']

    def test_boundary_pixels_and_pivots_match(self):
        hang = Image.open(ART / 'frames/LedgeHang_00.png').convert('RGBA')
        first = Image.open(ART / 'frames/LedgeClimb_00.png').convert('RGBA')
        idle = Image.open(ART / 'frames/Breath_00.png').convert('RGBA')
        last = Image.open(ART / 'frames/LedgeClimb_10.png').convert('RGBA')
        self.assertEqual(hang.tobytes(), first.crop((28,134,156,278)).tobytes())
        self.assertEqual(idle.tobytes(), last.crop((86,9,214,153)).tobytes())
        a, b = [self.clips[n]['unityRootPixel'] for n in ('LedgeHang', 'LedgeClimb')]
        self.assertAlmostEqual(a[0] + 28, b[0])
        self.assertAlmostEqual(a[1] + 134, b[1])

    def test_grip_and_idle_handoff_match_physics_in_both_directions(self):
        geometry = (ROOT / 'Assets/_Project/Scripts/Gameplay/Player/LedgeGeometry.cs').read_text()
        ppu = float(re.search(r'PixelsPerUnit = (\d+)f', geometry).group(1))
        height = float(re.search(r'HandHeight = (\d+)f', geometry).group(1))
        forward = float(re.search(r'ClimbForward = (\d+)f', geometry).group(1))
        for direction in (-1, 1):
            feet_x = 10 - direction * (.45 + .01)
            feet_y = 5 - height / ppu
            for name in ('LedgeHang', 'LedgeClimb'):
                c = self.clips[name]
                gx, gy = c['rootPixel']; rx, ry = c['unityRootPixel']
                self.assertAlmostEqual(feet_x + direction * (gx-rx)/ppu, 10)
                self.assertAlmostEqual(feet_y + (ry-gy)/ppu, 5)
            rx, ry = self.clips['LedgeClimb']['unityRootPixel']
            self.assertAlmostEqual(feet_x + direction * (150-rx)/ppu, 10 + direction*forward/ppu)
            self.assertAlmostEqual(feet_y + (ry-144)/ppu, 5)

    def test_texture_pivots_and_gameplay_timing_use_new_export(self):
        gameplay = json.loads((ART.parent / 'Player_Ninja_Redesign_Gameplay.json').read_text())
        by_name = {a['name']: a for a in gameplay['animations']}
        for name in ('LedgeHang', 'LedgeClimb'):
            c = self.clips[name]
            self.assertEqual(by_name[name]['durationsMs'], c['durationsMs'])
            meta = (ART / (c['sheet']+'.meta')).read_text()
            pivots = re.findall(r'(?:spritePivot|pivot): \{x: ([\d.]+), y: ([\d.]+)\}', meta)
            self.assertEqual(len(pivots), c['frames']+1)
            for x, y in pivots:
                self.assertAlmostEqual(float(x), c['unityPivot'][0])
                self.assertAlmostEqual(float(y), c['unityPivot'][1])
        self.assertEqual(by_name['LedgeGrab']['durationsMs'], self.clips['LedgeHang']['durationsMs'])


if __name__ == '__main__':
    unittest.main()
