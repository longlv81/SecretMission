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
import unicodedata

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


# ───────────────────────── Tiếng Việt (dấu) ─────────────────────────
# Chữ có dấu = chữ gốc ASCII + dấu phụ (mũ, trăng, móc) + dấu thanh (huyền, sắc, hỏi, ngã, nặng), ghép trên lưới pixel.
# Tọa độ y tính từ baseline (0 = hàng sát baseline, 6 = đỉnh chữ hoa, 4 = đỉnh chữ thường, -1/-2 = đuôi chữ).
# Dấu nằm trên đỉnh chữ, cách 1 hàng trống; dấu thanh chồng trên mũ/trăng thì cao thêm 2 hàng — vượt ASCENT
# (font không đổi line height để bố cục UI cũ giữ nguyên; Text UI để Overflow nên dấu không bị cắt).
MARKS = {
    # dấu thanh
    "grave": "#./.#",
    "acute": ".#/#.",
    "hook": "##/.#",
    "tilde": ".#.#/#.#.",
    # dấu phụ (2 biến thể: chữ rộng chẵn / lẻ để mũ nằm giữa)
    "circumflex_even": ".##./#..#",
    "circumflex_odd": ".#./#.#",
    "breve_even": "#..#/.##.",
    "breve_odd": "#...#/.###.",
}
VIETNAMESE_BASES = "aăâeêioôơuưyAĂÂEÊIOÔƠUƯY"
TONES = ("", "\u0300", "\u0301", "\u0309", "\u0303", "\u0323")   # ngang, huyền, sắc, hỏi, ngã, nặng
TONE_MARKS = {"\u0300": "grave", "\u0301": "acute", "\u0309": "hook", "\u0303": "tilde"}
DOT_BELOW = "\u0323"
MODIFIERS = {"\u0302": "circumflex", "\u0306": "breve", "\u031B": "horn"}


def vietnamese_chars():
    """Mọi chữ cái tiếng Việt ngoài ASCII (dạng dựng sẵn NFC): 132 nguyên âm có dấu + đ Đ."""
    chars = []
    for base in VIETNAMESE_BASES:
        for tone in TONES:
            char = unicodedata.normalize("NFC", base + tone)
            if len(char) != 1:
                raise ValueError(f"Không dựng sẵn được {base!r} + U+{ord(tone):04X}")
            if ord(char) > 126:
                chars.append(char)
    return chars + ["đ", "Đ"]


def rows_of(char):
    """Hàng pixel của ký tự ASCII, đã kiểm tra: 7 hoặc 9 hàng, mọi hàng cùng độ rộng."""
    rows = GLYPHS[char].split("/")
    if len(rows) not in (CAP_ROWS, CAP_ROWS + 2):
        raise ValueError(f"'{char}': {len(rows)} hàng (cần 7 hoặc 9)")
    if len({len(row) for row in rows}) != 1:
        raise ValueError(f"'{char}': các hàng không cùng độ rộng {[len(r) for r in rows]}")
    return rows


def parse(pattern, top_y):
    """Chuỗi hàng "a/b" → tập pixel (x, y), hàng đầu ở y = top_y."""
    return {(x, top_y - r) for r, row in enumerate(pattern.split("/")) for x, c in enumerate(row) if c == "#"}


def ascii_pixels(char):
    rows = rows_of(char)
    return parse("/".join(rows), CAP_ROWS - 1), len(rows[0])


def place(pixels, mark, base_center, bottom_y):
    """Đặt dấu sao cho hàng dưới cùng ở bottom_y, tâm ngang trùng base_center."""
    rows = MARKS[mark].split("/")
    width = len(rows[0])
    dx = int(base_center - (width - 1) / 2 + 0.5 + 1e-6)   # .5 làm tròn sang phải: dấu lệch theo nét chữ nghiêng phải
    pixels |= {(x + dx, y) for x, y in parse(MARKS[mark], bottom_y + len(rows) - 1)}


def compose(char):
    """Ghép pixel một chữ tiếng Việt từ chữ gốc ASCII. Trả về (pixels, độ rộng)."""
    if char == "đ":
        pixels, _ = ascii_pixels("d")
        pixels = {(x, y) for x, y in pixels if y < 6} | {(3, 7), (3, 6), (2, 6), (4, 6), (3, 5)}
        return pixels, 5
    if char == "Đ":
        pixels, width = ascii_pixels("D")
        return {(x + 1, y) for x, y in pixels} | {(0, 3), (2, 3)}, width + 1

    parts = unicodedata.normalize("NFD", char)
    base, marks = parts[0], parts[1:]
    is_upper = base.isupper()
    top = CAP_ROWS - 1 if is_upper else 4             # hàng trên cùng của thân chữ
    tone = next((m for m in marks if m in TONES and m), "")
    modifier = next((MODIFIERS[m] for m in marks if m in MODIFIERS), None)

    if base == "i" and tone and tone != DOT_BELOW:
        pixels, width = {(0, y) for y in range(0, 5)}, 1  # i không chấm khi có dấu thanh phía trên
    else:
        pixels, width = ascii_pixels(base)
    center = (width - 1) / 2

    mark_bottom = top + 2                             # chừa 1 hàng trống trên đỉnh chữ
    if modifier == "horn":
        # Móc của ơ/ư: nét chéo lên ở góc phải trên, chữ rộng thêm 1 cột.
        corner_filled = (width - 1, top) in pixels
        pixels |= {(width, top + 1)} if corner_filled else {(width, top), (width, top + 1)}
        width += 1
    elif modifier in ("circumflex", "breve"):
        variant = "even" if width % 2 == 0 else "odd"
        if modifier == "breve" and variant == "odd" and width < 5:
            raise ValueError(f"Chưa có dấu trăng cho chữ rộng {width}")
        place(pixels, f"{modifier}_{variant}", center, mark_bottom)
        mark_bottom += 2                              # dấu thanh chồng ngay trên mũ / trăng

    if tone == DOT_BELOW:
        # Chấm dưới cách chân chữ 1 hàng; ỵ có đuôi nên chấm nằm dưới đuôi.
        bottom = min(0, min(y for _, y in pixels))
        pixels |= {(int(center + 0.5), bottom - 2)}
    elif tone:
        place(pixels, TONE_MARKS[tone], center, mark_bottom)

    # Dấu rộng hơn chữ (vd. ì, ĩ): dời cả glyph sang phải để không có pixel âm, nới bề rộng.
    min_x = min(x for x, _ in pixels)
    if min_x < 0:
        pixels = {(x - min_x, y) for x, y in pixels}
    width = max(width - min(min_x, 0), max(x for x, _ in pixels) + 1)
    return pixels, width


def glyph_pixels(char):
    """(pixels, độ rộng) của mọi ký tự font hỗ trợ."""
    if char in GLYPHS:
        return ascii_pixels(char)
    return compose(char)


def supported_chars():
    return [chr(c) for c in range(32, 127)] + vietnamese_chars()


def advance_px(char):
    width = SPACE_WIDTH if char == " " else glyph_pixels(char)[1]
    return width + LETTER_SPACING


def glyph_name(char):
    return "space" if char == " " else f"uni{ord(char):04X}"


def draw_glyph(char):
    pen = TTGlyphPen(None)
    if char != " ":
        pixels, _ = glyph_pixels(char)
        for y in sorted({y for _, y in pixels}, reverse=True):
            y0 = y * PIXEL
            y1 = y0 + PIXEL
            xs = sorted(x for x, py in pixels if py == y)
            i = 0
            while i < len(xs):
                start = xs[i]
                while i + 1 < len(xs) and xs[i + 1] == xs[i] + 1:
                    i += 1
                end = xs[i] + 1
                i += 1
                # Một đoạn pixel liền trong hàng = một hình chữ nhật, chiều kim đồng hồ (contour ngoài TrueType).
                pen.moveTo((start * PIXEL, y0))
                pen.lineTo((start * PIXEL, y1))
                pen.lineTo((end * PIXEL, y1))
                pen.lineTo((end * PIXEL, y0))
                pen.closePath()
    return pen.glyph()


def build_font(path):
    ascii_chars = [chr(c) for c in range(32, 127)]
    missing = [c for c in ascii_chars if c != " " and c not in GLYPHS]
    if missing:
        raise ValueError(f"Thiếu glyph: {missing}")
    chars = supported_chars()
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
        "".join(vietnamese_chars()[:67]),
        "".join(vietnamese_chars()[67:]),
        "Tiếp tục  Chơi mới  Chọn màn  Cài đặt  Ngôn ngữ: Tiếng Việt",
        "TẠM DỪNG  QUA MÀN  NHIỆM VỤ BÍ MẬT  Cuộn thư thời Edo",
    ]
    scale, pad, line_h = 4, 8, 13
    width = max(text_width(line) for line in lines) * scale + 2 * pad
    height = len(lines) * line_h * scale + 2 * pad
    sheet = Image.new("RGB", (width, height), (24, 20, 36))
    draw = ImageDraw.Draw(sheet)
    # Vẽ qua chính file TTF vừa sinh (kiểm tra font đọc được), cỡ 8 px × scale.
    font = ImageFont.truetype(font_path, 8 * scale)
    for i, line in enumerate(lines):
        draw.text((pad, pad + (i * line_h + 2) * scale), line, font=font, fill=(232, 220, 186))
    sheet.save(path)


def main():
    os.makedirs(UI_DIR, exist_ok=True)
    os.makedirs(DOC_IMG_DIR, exist_ok=True)
    font_path = os.path.join(UI_DIR, FONT_NAME + ".ttf")
    build_font(font_path)
    with open(font_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(font_meta())
    print(f"{FONT_NAME}.ttf  {len(supported_chars())} glyph (ASCII + tiếng Việt), 1 em = 8 px")
    preview(os.path.join(DOC_IMG_DIR, FONT_NAME + "_Preview.png"), font_path)
    print(f"✔ Docs/UI/img/{FONT_NAME}_Preview.png")


if __name__ == "__main__":
    sys.exit(main())
