"""Edo Pixel font covers every character the UI shows (ASCII + Vietnamese); run with unittest discover."""
import json
from pathlib import Path
import sys
import unicodedata
import unittest

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'Tools/ArtGen'))
import edo_font as font

STRINGS = ROOT / 'Assets/_Project/Data/Localization/Resources/Localization'
FONT_FILE = ROOT / 'Assets/_Project/Art/UI/Font_EdoPixel.ttf'


class EdoFontTests(unittest.TestCase):
    def test_every_vietnamese_letter_is_composed(self):
        letters = font.vietnamese_chars()
        self.assertEqual(len(letters), 132 + 2)   # 12 nguyên âm × 6 thanh × 2 hoa/thường − 12 ASCII, + đ Đ
        for char in letters:
            pixels, width = font.glyph_pixels(char)
            self.assertTrue(pixels, char)
            self.assertTrue(all(0 <= x < width for x, _ in pixels), f'{char}: pixel outside advance')

    def test_accented_letters_differ_from_each_other(self):
        shapes = {}
        for char in font.vietnamese_chars():
            key = frozenset(font.glyph_pixels(char)[0])
            self.assertNotIn(key, shapes, f'{char} looks the same as {shapes.get(key)}')
            shapes[key] = char

    def test_translation_tables_only_use_font_glyphs(self):
        supported = set(font.supported_chars()) | {'\n'}
        for path in STRINGS.glob('Strings_*.json'):
            data = json.loads(path.read_text(encoding='utf-8'))
            for entry in data['entries']:
                text = entry['text']
                self.assertEqual(text, unicodedata.normalize('NFC', text), f'{path.name}: not NFC: {text}')
                missing = sorted({c for c in text if c not in supported})
                self.assertFalse(missing, f'{path.name}: no glyph for {missing} in "{text}"')

    def test_built_font_maps_vietnamese(self):
        from fontTools.ttLib import TTFont
        if FONT_FILE.read_bytes().startswith(b'version https://git-lfs'):
            self.skipTest('font is a Git LFS pointer (run git lfs pull)')
        cmap = TTFont(str(FONT_FILE)).getBestCmap()
        for char in font.supported_chars():
            self.assertIn(ord(char), cmap, char)


if __name__ == '__main__':
    unittest.main()
