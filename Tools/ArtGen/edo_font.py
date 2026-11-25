#!/usr/bin/env python3
"""
SecretMission – font pixel "Edo Pixel" cho chữ UI (Phase 6, thay LegacyRuntime.ttf).

Mỗi ký tự ASCII 32–126 vẽ tay trên lưới pixel (chữ hoa / số cao 7 px, chữ thường cao 5 px, đuôi g j p q y
xuống 2 px), dựng thành TrueType bằng fontTools: mỗi pixel = 125 đơn vị, 1 em = 8 px.
→ Text cỡ 8 = 1 pixel font / 1 pixel tham chiếu (480×270), cỡ 12 = 1.5 (6 px màn hình ở 1080p), cỡ 16 = 2.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_font.py
    → Assets/_Project/Art/UI/Font_EdoPixel.ttf (+ .meta: Dynamic, Hinted Raster — nét pixel không nhòe)
    → Docs/UI/img/Font_EdoPixel_Preview.png

Font tự làm cho dự án (không lấy từ nguồn ngoài). GUID .meta cố định → sinh lại không mất tham chiếu.
Cần fontTools + Pillow:  pip install fonttools pillow
"""
import hashlib
import os
import sys

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
UI_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "UI")
DOC_IMG_DIR = os.path.join(ROOT, "Docs", "UI", "img")
FONT_NAME = "Font_EdoPixel"
FAMILY = "Edo Pixel"

PIXEL = 125              # đơn vị font / pixel
UNITS_PER_EM = 1000      # 8 px
CAP_ROWS = 7             # hàng 0..6 trên baseline, 7..8 là đuôi chữ
ASCENT = 8 * PIXEL       # 1 px chừa trên chữ hoa
DESCENT = 2 * PIXEL
LETTER_SPACING = 1       # px giữa hai ký tự
SPACE_WIDTH = 3

# Mỗi glyph: các hàng cách nhau bởi "/", "#" = pixel. 7 hàng (đứng trên baseline) hoặc 9 hàng (2 hàng cuối dưới baseline).
GLYPHS = {
    "A": ".###./#...#/#...#/#####/#...#/#...#/#...#",
    "B": "####./#...#/#...#/####./#...#/#...#/####.",
    "C": ".###./#...#/#..../#..../#..../#...#/.###.",
    "D": "####./#...#/#...#/#...#/#...#/#...#/####.",
    "E": "#####/#..../#..../####./#..../#..../#####",
    "F": "#####/#..../#..../####./#..../#..../#....",
    "G": ".###./#...#/#..../#.###/#...#/#...#/.####",
    "H": "#...#/#...#/#...#/#####/#...#/#...#/#...#",
    "I": "###/.#./.#./.#./.#./.#./###",
    "J": "..###/...#./...#./...#./#..#./#..#./.##..",
    "K": "#...#/#..#./#.#../##.../#.#../#..#./#...#",
    "L": "#..../#..../#..../#..../#..../#..../#####",
    "M": "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#",
    "N": "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#",
    "O": ".###./#...#/#...#/#...#/#...#/#...#/.###.",
    "P": "####./#...#/#...#/####./#..../#..../#....",
    "Q": ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#",
    "R": "####./#...#/#...#/####./#.#../#..#./#...#",
    "S": ".###./#...#/#..../.###./....#/#...#/.###.",
    "T": "#####/..#../..#../..#../..#../..#../..#..",
    "U": "#...#/#...#/#...#/#...#/#...#/#...#/.###.",
    "V": "#...#/#...#/#...#/#...#/#...#/.#.#./..#..",
    "W": "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#",
    "X": "#...#/#...#/.#.#./..#../.#.#./#...#/#...#",
    "Y": "#...#/#...#/.#.#./..#../..#../..#../..#..",
    "Z": "#####/....#/...#./..#../.#.../#..../#####",
    "a": "..../..../.###/...#/.###/#..#/.###",
    "b": "#.../#.../###./#..#/#..#/#..#/###.",
    "c": "..../..../.###/#.../#.../#.../.###",
    "d": "...#/...#/.###/#..#/#..#/#..#/.###",
    "e": "..../..../.##./#..#/####/#.../.###",
    "f": ".##/#../###/#../#../#../#..",
    "g": "..../..../.###/#..#/#..#/#..#/.###/...#/###.",
    "h": "#.../#.../###./#..#/#..#/#..#/#..#",
    "i": "#/./#/#/#/#/#",
    "j": "..#/.../..#/..#/..#/..#/..#/..#/##.",
    "k": "#.../#.../#..#/#.#./##../#.#./#..#",
    "l": "#./#./#./#./#./#./.#",
    "m": "...../...../##.#./#.#.#/#.#.#/#.#.#/#.#.#",
    "n": "..../..../###./#..#/#..#/#..#/#..#",
    "o": "..../..../.##./#..#/#..#/#..#/.##.",
    "p": "..../..../###./#..#/#..#/#..#/###./#.../#...",
    "q": "..../..../.###/#..#/#..#/#..#/.###/...#/...#",
    "r": "..../..../#.##/##../#.../#.../#...",
    "s": "..../..../.###/#.../.##./...#/###.",
    "t": ".#../.#../###./.#../.#../.#../..##",
    "u": "..../..../#..#/#..#/#..#/#..#/.###",
    "v": "...../...../#...#/#...#/.#.#./.#.#./..#..",
    "w": "...../...../#...#/#...#/#.#.#/#.#.#/.#.#.",
    "x": "..../..../#..#/#..#/.##./#..#/#..#",
    "y": "..../..../#..#/#..#/#..#/#..#/.###/...#/###.",
    "z": "..../..../####/...#/.##./#.../####",
    "0": ".###./#...#/#..##/#.#.#/##..#/#...#/.###.",
    "1": ".#./##./.#./.#./.#./.#./###",
    "2": ".###./#...#/....#/...#./..#../.#.../#####",
    "3": ".###./#...#/....#/..##./....#/#...#/.###.",
    "4": "...#./..##./.#.#./#..#./#####/...#./...#.",
    "5": "#####/#..../####./....#/....#/#...#/.###.",
    "6": ".###./#..../#..../####./#...#/#...#/.###.",
    "7": "#####/....#/...#./..#../..#../..#../..#..",
    "8": ".###./#...#/#...#/.###./#...#/#...#/.###.",
    "9": ".###./#...#/#...#/.####/....#/....#/.###.",
    "!": "#/#/#/#/#/./#",
    '"': "#.#/#.#/.../.../.../.../...",
    "#": "...../.#.#./#####/.#.#./#####/.#.#./.....",
    "$": "..#../.####/#.#../.###./..#.#/####./..#..",
    "%": "##..#/##.#./...#./..#../.#.../.#.##/#..##",
    "&": ".##../#..#./#.#../.#.../#.#.#/#..#./.##.#",
    "'": "#/#/././././.",
    "(": ".#/#./#./#./#./#./.#",
    ")": "#./.#/.#/.#/.#/.#/#.",
    "*": "...../..#../#.#.#/.###./#.#.#/..#../.....",
    "+": "...../..#../..#../#####/..#../..#../.....",
    ",": "././././././#/#/.",
    "-": "..../..../..../####/..../..../....",
    ".": "././././././#",
    "/": "....#/...#./...#./..#../.#.../.#.../#....",
    ":": "././#/./././#",
    ";": "././#/./././#/#/.",
    "<": "...#/..#./.#../#.../.#../..#./...#",
    "=": "..../..../####/..../####/..../....",
    ">": "#.../.#../..#./...#/..#./.#../#...",
    "?": ".###./#...#/....#/...#./..#../...../..#..",
    "@": ".###./#...#/#.###/#.#.#/#.###/#..../.###.",
    "[": "##/#./#./#./#./#./##",
    "\\": "#..../.#.../.#.../..#../...#./...#./....#",
    "]": "##/.#/.#/.#/.#/.#/##",
    "^": "..#../.#.#./#...#/...../...../...../.....",
    "_": "..../..../..../..../..../..../####",
    "`": "#./.#/../../../../..",
    "{": "..#/.#./.#./#../.#./.#./..#",
    "|": "#/#/#/#/#/#/#",
    "}": "#../.#./.#./..#/.#./.#./#..",
    "~": "...../...../.#..#/#.#.#/#..#./...../.....",
}


def rows_of(char):
    """Hàng pixel của ký tự, đã kiểm tra: 7 hoặc 9 hàng, mọi hàng cùng độ rộng."""
    rows = GLYPHS[char].split("/")
    if len(rows) not in (CAP_ROWS, CAP_ROWS + 2):
        raise ValueError(f"'{char}': {len(rows)} hàng (cần 7 hoặc 9)")
    if len({len(row) for row in rows}) != 1:
        raise ValueError(f"'{char}': các hàng không cùng độ rộng {[len(r) for r in rows]}")
    return rows


def advance_px(char):
    width = SPACE_WIDTH if char == " " else len(rows_of(char)[0])
    return width + LETTER_SPACING


def glyph_name(char):
    return "space" if char == " " else f"uni{ord(char):04X}"


def draw_glyph(char):
    pen = TTGlyphPen(None)
    if char != " ":
        for r, row in enumerate(rows_of(char)):
            y0 = (CAP_ROWS - 1 - r) * PIXEL
            y1 = y0 + PIXEL
            x = 0
            while x < len(row):
                if row[x] != "#":
                    x += 1
                    continue
                start = x
                while x < len(row) and row[x] == "#":
                    x += 1
                # Một đoạn pixel liền trong hàng = một hình chữ nhật, chiều kim đồng hồ (contour ngoài TrueType).
                pen.moveTo((start * PIXEL, y0))
                pen.lineTo((start * PIXEL, y1))
                pen.lineTo((x * PIXEL, y1))
                pen.lineTo((x * PIXEL, y0))
                pen.closePath()
    return pen.glyph()


def build_font(path):
    chars = [chr(c) for c in range(32, 127)]
    missing = [c for c in chars if c != " " and c not in GLYPHS]
    if missing:
        raise ValueError(f"Thiếu glyph: {missing}")
    order = [".notdef"] + [glyph_name(c) for c in chars]

    fb = FontBuilder(UNITS_PER_EM, isTTF=True)
    fb.setupGlyphOrder(order)
    fb.setupCharacterMap({ord(c): glyph_name(c) for c in chars})

    notdef = TTGlyphPen(None)
    for x0, y0, x1, y1 in ((0, 0, 4, 1), (0, 6, 4, 7), (0, 1, 1, 6), (3, 1, 4, 6)):   # khung rỗng 4×7
        notdef.moveTo((x0 * PIXEL, y0 * PIXEL))
        notdef.lineTo((x0 * PIXEL, y1 * PIXEL))
        notdef.lineTo((x1 * PIXEL, y1 * PIXEL))
        notdef.lineTo((x1 * PIXEL, y0 * PIXEL))
        notdef.closePath()
    glyphs = {".notdef": notdef.glyph()}
    metrics = {".notdef": (5 * PIXEL, 0)}
    for c in chars:
        glyphs[glyph_name(c)] = draw_glyph(c)
        metrics[glyph_name(c)] = (advance_px(c) * PIXEL, 0)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=ASCENT, descent=-DESCENT)
    fb.setupNameTable({"familyName": FAMILY, "styleName": "Regular"})
    fb.setupOS2(sTypoAscender=ASCENT, sTypoDescender=-DESCENT, sTypoLineGap=0,
                usWinAscent=ASCENT, usWinDescent=DESCENT, sxHeight=5 * PIXEL, sCapHeight=7 * PIXEL)
    fb.setupPost()
    fb.save(path)


def font_meta():
    guid = hashlib.md5(f"SecretMission/Art/UI/{FONT_NAME}".encode()).hexdigest()
    # fontRenderingMode 2 = Hinted Raster: raster đen trắng, ô pixel trùng lưới màn hình → không nhòe.
    return f"""fileFormatVersion: 2
guid: {guid}
TrueTypeFontImporter:
  externalObjects: {{}}
  serializedVersion: 4
  fontSize: 16
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontNames:
  - {FAMILY}
  fallbackFontReferences: []
  customCharacters:
  fontRenderingMode: 2
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 1
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def text_width(text):
    """Bề rộng chuỗi (pixel tham chiếu ở cỡ 8, bỏ khoảng cách sau ký tự cuối)."""
    return max(0, sum(advance_px(c) for c in text) - LETTER_SPACING)


def preview(path, font_path):
    lines = [
        "SECRET MISSION  STAGE CLEAR  GAME OVER",
        "ABCDEFGHIJKLMNOPQRSTUVWXYZ",
        "abcdefghijklmnopqrstuvwxyz",
        "0123456789 !\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~",
        "Continue  New Game  Stage Select  Settings  Controls",
        "Press a key or button (Esc to cancel)   x3   1250   7 / 11",
    ]
    scale, pad, line_h = 4, 8, 11
    width = max(text_width(line) for line in lines) * scale + 2 * pad
    height = len(lines) * line_h * scale + 2 * pad
    sheet = Image.new("RGB", (width, height), (24, 20, 36))
    draw = ImageDraw.Draw(sheet)
    # Vẽ qua chính file TTF vừa sinh (kiểm tra font đọc được), cỡ 8 px × scale.
    font = ImageFont.truetype(font_path, 8 * scale)
    for i, line in enumerate(lines):
        draw.text((pad, pad + i * line_h * scale), line, font=font, fill=(232, 220, 186))
    sheet.save(path)


def main():
    os.makedirs(UI_DIR, exist_ok=True)
    os.makedirs(DOC_IMG_DIR, exist_ok=True)
    font_path = os.path.join(UI_DIR, FONT_NAME + ".ttf")
    build_font(font_path)
    with open(font_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(font_meta())
    print(f"{FONT_NAME}.ttf  {len(GLYPHS) + 1} glyph, 1 em = 8 px")
    preview(os.path.join(DOC_IMG_DIR, FONT_NAME + "_Preview.png"), font_path)
    print(f"✔ Docs/UI/img/{FONT_NAME}_Preview.png")


if __name__ == "__main__":
    sys.exit(main())
