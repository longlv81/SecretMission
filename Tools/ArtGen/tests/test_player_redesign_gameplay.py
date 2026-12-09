"""Checks the redesign gameplay manifest is current and matches the C# PlayerAnimation enum; run with unittest discover."""
import json
import re
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SCRIPT = ROOT / 'Tools/ArtGen/player_redesign_gameplay.py'
MANIFEST = ROOT / 'Assets/_Project/Art/Characters/Player/Player_Ninja_Redesign_Gameplay.json'
ENUM = ROOT / 'Assets/_Project/Scripts/Gameplay/Player/PlayerAnimation.cs'


def enum_names():
    body = ENUM.read_text(encoding='utf-8')
    body = body[body.index('enum PlayerAnimation'):]
    body = body[body.index('{') + 1:body.index('}')]
    body = re.sub(r'///.*', '', body)
    return [name.strip() for name in body.split(',') if name.strip()]


class PlayerRedesignGameplayTests(unittest.TestCase):
    def test_manifest_is_current(self):
        result = subprocess.run([sys.executable, str(SCRIPT), '--check'], capture_output=True, text=True)
        assert result.returncode == 0, result.stdout + result.stderr

    def test_manifest_covers_enum_in_order(self):
        manifest = json.loads(MANIFEST.read_text(encoding='utf-8'))
        assert [a['name'] for a in manifest['animations']] == enum_names()

    def test_three_hit_combo_and_ninjutsu_events(self):
        manifest = json.loads(MANIFEST.read_text(encoding='utf-8'))
        anims = {a['name']: a for a in manifest['animations']}
        assert 'Attack4' not in anims and 'Attack5' not in anims
        for name in ('Attack1', 'Attack2', 'Attack3'):
            fns = [e['fn'] for e in anims[name]['events']]
            assert fns.count('HitboxOpen') == fns.count('HitboxClose') >= 1
        assert any(e['fn'] == 'HitboxOpen' and e['intArg'] == 4 for e in anims['Attack3']['events'])
        for name in ('GamaCast', 'KujiSlash'):
            assert [e['fn'] for e in anims[name]['events']] == ['NinjutsuRelease']

    def test_motion_keys_are_objects_for_jsonutility(self):
        manifest = json.loads(MANIFEST.read_text(encoding='utf-8'))
        for layer in manifest['gama']['layers']:
            assert all(isinstance(k, dict) for k in layer['motion'])
        assert len(manifest['kuji']['cuts']) == 9


if __name__ == '__main__':
    unittest.main()
