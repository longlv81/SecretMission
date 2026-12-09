#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art generator cho địa hình (tileset) và nền parallax thời Edo.

Cùng triết lý với ninja_sprites.py: mọi pixel sinh từ code → bảng màu thống nhất, chỉnh tham số
rồi build lại toàn bộ chỉ bằng một lệnh. Bảng màu "đêm trăng" lạnh để khớp với ninja.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_environment.py
    → Assets/_Project/Art/Environment/Tilesets/Tileset_<Name>.png (+ .meta)   tile 16×16, cắt sẵn
    → Assets/_Project/Art/Environment/Backgrounds/BG_<Layer>.png (+ .meta)    rộng 480, nối liền ngang
    → Assets/_Project/Art/Environment/Environment_Edo.json                   rule auto-tile + thông số parallax
    → Docs/Environment/img/*                                                  preview phóng to

Tileset địa hình dùng bộ "blob 47": mỗi tile ứng với một tổ hợp 8 ô láng giềng (góc chỉ tính khi
hai cạnh kề đều liền) → RuleTile nối khớp mọi hình dạng. Mỗi tile được vẽ bằng cách dựng vùng
3×3 tile quanh nó rồi tính khoảng cách tới khoảng trống → viền, mặt cỏ, bóng đổ tự liền mạch.
Mỗi tile có viền đệm 1 px (lặp pixel mép) để không rỉ màu/hở khe khi render tilemap.

Sau khi chạy: mở Unity → SecretMission ▸ Setup ▸ Build Edo Tiles + Palette (5.2) rồi
SecretMission ▸ Setup ▸ Add Edo Background To Scene (5.3).
GUID & internalID cố định theo tên → build lại không làm mất tham chiếu.
Cần Pillow: pip install pillow
"""
import hashlib
import json
import math
import os
import sys

from PIL import Image

# ──────────────────────────────────────────────────────────────────────────────
# Hằng số chung
# ──────────────────────────────────────────────────────────────────────────────
TILE = 16
PAD = 1                      # viền đệm quanh mỗi tile trong sheet
CELL = TILE + 2 * PAD
SHEET_COLS = 7
PPU = 16

BG_W = 480                   # = Reference Resolution 480×270 (CLAUDE.md 5.4)
BG_VIEW_H = 270
BG_TALL_H = 360              # lớp gần có thêm 90 px đáy để không hở khi camera đi xuống

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ENV_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Environment")
TILESET_DIR = os.path.join(ENV_DIR, "Tilesets")
BG_DIR = os.path.join(ENV_DIR, "Backgrounds")
DOC_IMG_DIR = os.path.join(ROOT, "Docs", "Environment", "img")
PLAYER_IDLE = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Player", "Player_Ninja_Idle.png")

OUTLINE = (20, 17, 28)       # trùng viền của ninja

# ──────────────────────────────────────────────────────────────────────────────
# Tiện ích
# ──────────────────────────────────────────────────────────────────────────────
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ihash(x, y, seed=0):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return (n ^ (n >> 16)) & 0xFFFFFFFF


def rand01(x, y, seed=0):
    return ihash(x, y, seed) / 4294967296.0


def dither(x, y, t):
    """True với tỉ lệ t (0..1) theo ma trận Bayer 4×4 – chuyển màu kiểu pixel art, không dùng alpha."""
    return t * 16 > BAYER[y % 4][x % 4] + 0.5


def lerp(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def ramp(colors, t, x, y):
    """Chọn 1 màu trong dải `colors` theo t (0..1), hoà 2 bậc kề nhau bằng dither."""
    p = max(0.0, min(1.0, t)) * (len(colors) - 1)
    i = min(int(p), len(colors) - 2)
    return colors[i + 1] if dither(x, y, p - i) else colors[i]


def periodic(x, terms, width=BG_W):
    """Tổng sin có chu kỳ là ước của `width` → nối liền khi lặp ngang."""
    return sum(a * math.sin(2 * math.pi * k * x / width + ph) for a, k, ph in terms)


def wrap_dx(x, xc, width=BG_W):
    return (x - xc + width / 2) % width - width / 2


# ──────────────────────────────────────────────────────────────────────────────
# Blob 47 – tổ hợp láng giềng
# ──────────────────────────────────────────────────────────────────────────────
N, NE, E, SE, S, SW, W, NW = 1, 2, 4, 8, 16, 32, 64, 128
# Thứ tự láng giềng mặc định của RuleTile.TilingRule.m_NeighborPositions:
# (-1,1) (0,1) (1,1) (-1,0) (1,0) (-1,-1) (0,-1) (1,-1)
RULE_ORDER = [NW, N, NE, W, E, SW, S, SE]
DIAG_SIDES = {NE: (N, E), SE: (S, E), SW: (S, W), NW: (N, W)}
TILE_OFFSET = {N: (1, 0), NE: (2, 0), E: (2, 1), SE: (2, 2), S: (1, 2), SW: (0, 2), W: (0, 1), NW: (0, 0)}
THIS, NOT_THIS, DONT_CARE = 1, 2, 0


def canonical(mask):
    for diag, (a, b) in DIAG_SIDES.items():
        if not (mask & a and mask & b):
            mask &= ~diag
    return mask


BLOB_MASKS = sorted({canonical(m) for m in range(256)})
assert len(BLOB_MASKS) == 47


def rule_neighbors(mask):
    out = []
    for bit in RULE_ORDER:
        if bit in DIAG_SIDES:
            a, b = DIAG_SIDES[bit]
            out.append((THIS if mask & bit else NOT_THIS) if (mask & a and mask & b) else DONT_CARE)
        else:
            out.append(THIS if mask & bit else NOT_THIS)
    return out


class Field:
    """Vùng 3×3 tile (48×48 px) quanh tile đang vẽ: rắn/rỗng + khoảng cách tới khoảng trống."""

    REACH = 10

    def __init__(self, solid):
        self.solid = solid

    @classmethod
    def from_mask(cls, mask):
        cells = [[False] * 3 for _ in range(3)]
        cells[1][1] = True
        for bit, (tx, ty) in TILE_OFFSET.items():
            cells[ty][tx] = bool(mask & bit)
        size = 3 * TILE
        return cls([[cells[y // TILE][x // TILE] for x in range(size)] for y in range(size)])

    def at(self, x, y):
        if 0 <= x < len(self.solid) and 0 <= y < len(self.solid):
            return self.solid[y][x]
        return True

    def dist(self, x, y, dx, dy):
        for k in range(1, self.REACH + 1):
            if not self.at(x + dx * k, y + dy * k):
                return k
        return 99

    def features(self, x, y):
        f = {
            "up": self.dist(x, y, 0, -1), "down": self.dist(x, y, 0, 1),
            "left": self.dist(x, y, -1, 0), "right": self.dist(x, y, 1, 0),
        }
        f["edge8"] = any(not self.at(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1))
        f["side"] = min(f["left"], f["right"])
        return f

    def carved(self, theme):
        size = len(self.solid)
        out = [row[:] for row in self.solid]
        for y in range(size):
            for x in range(size):
                if self.solid[y][x] and theme.carve(x % TILE, y % TILE, self.features(x, y)):
                    out[y][x] = False
        return Field(out)


def convex(f, r):
    """Bo góc lồi bán kính r (pixel nằm gần khoảng trống theo cả 2 trục)."""
    for a, b in (("up", "left"), ("up", "right"), ("down", "left"), ("down", "right")):
        if f[a] <= r and f[b] <= r and f[a] + f[b] <= r + 1:
            return True
    return False


# ──────────────────────────────────────────────────────────────────────────────
# Chủ đề địa hình
# ──────────────────────────────────────────────────────────────────────────────
class EarthTheme:
    """Đất rừng tre / làng: mặt rêu cỏ, đất nâu sẫm lẫn sỏi."""
    name = "Earth"
    title = "Đất rừng tre (cỏ rêu)"
    grass = [(132, 166, 96), (92, 132, 78), (64, 104, 68), (44, 76, 58)]
    soil = [(56, 40, 40), (78, 56, 48), (100, 74, 58)]
    stone = [(76, 74, 92), (118, 116, 132), (160, 158, 172)]
    # cột có ngọn cỏ nhô lên hàng trên cùng
    BLADES = {1, 2, 5, 8, 9, 12, 14}
    # biến thể 0 (cũng là nền của mọi tile mép) để trơn → sỏi không lặp thành lưới
    PEBBLES = [
        [],
        [(9, 9, 4, 3)],
        [(4, 11, 3, 2), (12, 6, 2, 1)],
    ]

    def carve(self, u, v, f):
        if convex(f, 2):
            return True
        return f["up"] == 1 and u not in self.BLADES

    def grass_depth(self, u):
        return 4 + ihash(u, 0, 7) % 3

    def color(self, u, v, f, variant):
        g = self.grass_depth(u)
        if f["up"] <= g:
            if f["side"] == 1:
                return self.grass[3]
            if f["up"] == 1:
                return self.grass[0]
            if f["up"] == g:
                return self.grass[3]
            return self.grass[1] if f["up"] <= 2 or rand01(u, v, 3) > 0.25 else self.grass[2]
        if f["side"] == 1 or f["down"] == 1 or f["edge8"]:
            return OUTLINE
        if f["up"] == g + 1:
            return self.soil[0]                     # bóng dưới lớp cỏ
        for px, py, w, h in self.PEBBLES[variant]:
            if px <= u < px + w and py <= v < py + h:
                if v == py and u < px + w - 1:
                    return self.stone[2]
                return self.stone[0] if v == py + h - 1 else self.stone[1]
        if f["down"] <= 3 or f["side"] <= 2:
            return self.soil[0] if dither(u, v, 0.6) else self.soil[1]
        r = rand01(u, v, 11 + variant)
        return self.soil[0] if r < 0.14 else self.soil[2] if r > 0.9 else self.soil[1]


class IshigakiTheme:
    """Tường đá thành (ishigaki): đá đẽo xếp chặt, đỉnh lát đá phẳng."""
    name = "Ishigaki"
    title = "Tường đá thành ishigaki"
    mortar = (34, 32, 46)
    stones = [[(86, 88, 108), (110, 112, 132), (138, 140, 158)],
              [(80, 80, 98), (102, 102, 120), (128, 128, 146)],
              [(92, 88, 104), (118, 114, 128), (146, 142, 156)]]
    cap = [(196, 196, 210), (152, 152, 170), (108, 108, 128)]
    moss = (80, 110, 76)
    # (v0, v1, joints u) – mỗi hàng đá, nối liền chu kỳ 16
    ROWS = [(0, 3, (2, 9)), (5, 9, (6, 13)), (11, 14, (3, 11))]
    MORTAR_V = {4, 10, 15}

    def carve(self, u, v, f):
        return convex(f, 1)

    def stone_at(self, u, v):
        if v in self.MORTAR_V:
            return None
        for row, (v0, v1, joints) in enumerate(self.ROWS):
            if v0 <= v <= v1:
                if u in joints:
                    return None
                j0, j1 = joints
                seg = 1 if j0 < u < j1 else 0
                start = (j0 if seg == 1 else j1) + 1
                width = (j1 - j0 - 1) if seg == 1 else (TILE - (j1 - j0) - 1)
                su = (u - start) % TILE
                return row, seg, su, v - v0, width, v1 - v0 + 1, seg == 1
        return None

    def color(self, u, v, f, variant):
        if f["up"] <= 4 and not (f["side"] == 1 and f["up"] > 1):
            if u in (0, 9) and f["up"] > 1:
                return self.mortar
            return self.cap[0] if f["up"] == 1 else self.cap[1] if f["up"] <= 3 else self.cap[2]
        if f["up"] == 5:
            return self.mortar
        if f["side"] == 1 or f["down"] == 1 or f["edge8"]:
            return OUTLINE
        st = self.stone_at(u, v)
        if st is None:
            return self.mortar
        row, seg, su, sv, w, h, inner = st
        shade = self.stones[(row * 2 + seg) % 3]
        c = shade[1]
        if sv == 0 or su == 0:
            c = shade[2]
        elif sv == h - 1 or su == w - 1:
            c = shade[0]
        # chi tiết theo biến thể chỉ vẽ trên viên đá nằm trọn trong tile → không lệch mép
        if inner and variant == 1 and sv <= 1 and 1 <= su <= w - 2:
            c = self.moss if sv == 0 or dither(u, v, 0.5) else c
        if inner and variant == 2 and row == 1 and su == sv + 1:
            c = self.mortar
        if f["down"] <= 2 or f["side"] <= 2:
            c = shade[0] if c != shade[0] else self.mortar
        return c


class KawaraTheme:
    """Mái ngói kawara: các rãnh ngói tròn chạy dọc, đỉnh nóc (munagawara), mép hiên có đầu ngói tròn."""
    name = "Kawara"
    title = "Mái ngói kawara (đi trên mái nhà)"
    ridge = [(116, 122, 154), (80, 84, 112), (46, 48, 68)]
    rib = [(34, 36, 52), (108, 114, 144), (78, 84, 112), (56, 60, 84)]
    cap = [(132, 138, 166), (96, 102, 132), (60, 64, 88)]

    def carve(self, u, v, f):
        return convex(f, 1)

    def color(self, u, v, f, variant):
        if f["up"] <= 4 and not (f["side"] == 1 and f["up"] > 1):
            return self.ridge[0] if f["up"] == 1 else self.ridge[1] if f["up"] == 2 else self.ridge[2]
        if f["side"] == 1 or f["down"] == 1 or f["edge8"] or f["up"] == 5:
            return OUTLINE
        if 2 <= f["down"] <= 4:                    # đầu ngói tròn ở mép hiên
            k = u % 4
            if k == 3:
                return OUTLINE
            rim = k != 1 or f["down"] != 3
            corner = k != 1 and f["down"] in (2, 4)
            return self.cap[2] if corner else self.cap[0] if rim else self.cap[1]
        if f["side"] == 2:
            return self.rib[0]
        c = self.rib[u % 4]
        if v % 8 == 7:
            c = self.rib[0]
        elif v % 8 == 0 and u % 4 != 0:
            c = self.rib[1]
        if variant == 1 and 5 <= u <= 6 and 9 <= v <= 13:      # một viên ngói vỡ
            c = self.rib[0] if u == 5 else self.rib[3]
        if variant == 2 and 9 <= u <= 11 and 2 <= v <= 4 and u % 4 != 0:   # địa y bám ngói
            c = (84, 106, 84) if dither(u, v, 0.6) else c
        return c


class WoodPlatformTheme:
    """Cầu ván gỗ một chiều (one-way): một hàng tile, chỉ xét láng giềng trái/phải."""
    name = "WoodPlatform"
    title = "Ván gỗ một chiều (one-way)"
    wood = [(124, 94, 60), (184, 148, 96), (214, 182, 128)]
    rope = (214, 208, 196)
    THICKNESS = 7

    def color(self, u, v, left_open, right_open):
        if v >= self.THICKNESS:
            return None
        end_l = left_open and u == 0
        end_r = right_open and u == TILE - 1
        if (left_open and u == 0 or right_open and u == TILE - 1) and v in (0, self.THICKNESS - 1):
            return None                                  # bo góc đầu ván
        if v == 0 or v == self.THICKNESS - 1 or end_l or end_r:
            return OUTLINE
        if v == 1:
            return self.wood[2]
        if v == self.THICKNESS - 2:
            return self.wood[0]
        if u in (7, 8) and not (left_open or right_open):
            return self.rope if (u + v) % 2 == 0 else self.wood[0]   # dây buộc giữa nhịp
        if left_open and u == 2 or right_open and u == TILE - 3:
            return OUTLINE if v == 3 else self.wood[1]                # đinh gỗ
        return self.wood[0] if rand01(u // 3, v, 5) < 0.18 else self.wood[1]


TERRAINS = [EarthTheme(), IshigakiTheme(), KawaraTheme()]
PLATFORM = WoodPlatformTheme()
FILL_VARIANTS = 3


def render_blob_tile(theme, mask, variant):
    fld = Field.from_mask(mask).carved(theme)
    img = Image.new("RGBA", (TILE, TILE), (0, 0, 0, 0))
    for v in range(TILE):
        for u in range(TILE):
            x, y = TILE + u, TILE + v
            if fld.at(x, y):
                img.putpixel((u, v), (*theme.color(u, v, fld.features(x, y), variant), 255))
    return img


def render_platform_tile(left_open, right_open):
    img = Image.new("RGBA", (TILE, TILE), (0, 0, 0, 0))
    for v in range(TILE):
        for u in range(TILE):
            c = PLATFORM.color(u, v, left_open, right_open)
            if c:
                img.putpixel((u, v), (*c, 255))
    return img


def build_terrain(theme):
    """→ [(tile image, rule neighbors)] – 47 tile blob + biến thể của tile đặc."""
    tiles = []
    full = canonical(255)
    for mask in BLOB_MASKS:
        tiles.append((render_blob_tile(theme, mask, 0), rule_neighbors(mask)))
    for variant in range(1, FILL_VARIANTS):
        tiles.append((render_blob_tile(theme, full, variant), rule_neighbors(full)))
    return tiles


def build_platform():
    tiles = []
    for left_open, right_open in ((True, True), (True, False), (False, False), (False, True)):
        n = [DONT_CARE] * 8
        n[3] = NOT_THIS if left_open else THIS     # W
        n[4] = NOT_THIS if right_open else THIS    # E
        tiles.append((render_platform_tile(left_open, right_open), n))
    return tiles


def pack_sheet(tiles):
    rows = math.ceil(len(tiles) / SHEET_COLS)
    sheet = Image.new("RGBA", (SHEET_COLS * CELL, rows * CELL), (0, 0, 0, 0))
    rects = []
    for i, (img, _) in enumerate(tiles):
        cx, cy = (i % SHEET_COLS) * CELL, (i // SHEET_COLS) * CELL
        # đệm: kéo dãn pixel mép ra PAD px
        padded = Image.new("RGBA", (CELL, CELL))
        for py in range(CELL):
            for px in range(CELL):
                sx = min(max(px - PAD, 0), TILE - 1)
                sy = min(max(py - PAD, 0), TILE - 1)
                padded.putpixel((px, py), img.getpixel((sx, sy)))
        sheet.paste(padded, (cx, cy))
        # Unity đo rect từ góc DƯỚI-trái
        rects.append((cx + PAD, sheet.height - (cy + PAD) - TILE, TILE, TILE))
    return sheet, rects


# ──────────────────────────────────────────────────────────────────────────────
# Nền parallax – mỗi lớp rộng 480 px, nối liền khi lặp ngang
# ──────────────────────────────────────────────────────────────────────────────
SKY = [(12, 10, 28), (18, 15, 40), (26, 21, 54), (36, 28, 70), (50, 38, 86), (68, 50, 100), (90, 64, 112),
       (112, 78, 118)]
MOON_C, MOON_R = (372, 66), 20


def new_layer(h):
    return Image.new("RGBA", (BG_W, h), (0, 0, 0, 0))


def put(img, x, y, c):
    if 0 <= y < img.height:
        img.putpixel((int(x) % BG_W, int(y)), (*c, 255))


def bg_sky():
    img = new_layer(BG_VIEW_H)
    mx, my = MOON_C
    for y in range(BG_VIEW_H):
        for x in range(BG_W):
            t = (y / (BG_VIEW_H - 1)) ** 1.25
            d = math.hypot(wrap_dx(x, mx), y - my)
            glow = max(0.0, 1 - (d - MOON_R) / 70) * 0.28       # quầng trăng
            img.putpixel((x, y), (*ramp(SKY, t + glow, x, y), 255))
    # sao
    for y in range(0, 190):
        for x in range(BG_W):
            r = rand01(x, y, 101)
            if r < 0.0016 and math.hypot(wrap_dx(x, mx), y - my) > MOON_R + 14:
                put(img, x, y, (226, 224, 240) if r < 0.0005 else (150, 146, 190))
    for i in range(7):
        x, y = ihash(i, 0, 102) % BG_W, 12 + ihash(i, 1, 102) % 140
        if math.hypot(wrap_dx(x, mx), y - my) < MOON_R + 20:
            continue
        put(img, x, y, (250, 248, 255))
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            put(img, x + dx, y + dy, (150, 146, 196))
    # trăng tròn
    for y in range(my - MOON_R - 1, my + MOON_R + 2):
        for x in range(mx - MOON_R - 1, mx + MOON_R + 2):
            d = math.hypot(x - mx, y - my)
            if d > MOON_R + 0.4:
                continue
            c = (238, 232, 208)
            maria = (math.sin((x - mx) * 0.31 + 1.2) + math.sin((y - my) * 0.27 + (x - mx) * 0.12)) * 0.5
            if maria > 0.45 and d < MOON_R - 2:
                c = (212, 206, 186) if maria < 0.7 or dither(x, y, 0.5) else (196, 190, 174)
            if d > MOON_R - 1.2 and (x - mx) + (y - my) > 0:
                c = (214, 208, 188)
            put(img, x, y, c)
    return img


def bg_clouds():
    img = new_layer(BG_VIEW_H)
    clouds = [(372, 80, 150, 4), (120, 54, 190, 3), (250, 120, 220, 5), (40, 150, 160, 3), (440, 168, 120, 2)]
    body, rim, under = (64, 52, 98), (126, 104, 150), (50, 40, 82)
    for i, (xc, yc, length, thick) in enumerate(clouds):
        for x in range(BG_W):
            dx = wrap_dx(x, xc) / (length / 2)
            if abs(dx) >= 1:
                continue
            bulge = 1 + 0.45 * math.sin(x * 0.11 + i) + 0.25 * math.sin(x * 0.29 + 2 * i)
            half = thick * bulge * math.sqrt(1 - dx * dx)
            for y in range(int(yc - half - 1), int(yc + half / 2 + 2)):
                dy = y - yc
                if dy < -half or dy > half / 2:
                    continue
                c = rim if dy < -half + 1.2 and math.hypot(wrap_dx(x, MOON_C[0]), yc - MOON_C[1]) < 120 else body
                if dy > half / 2 - 1.2:
                    c = under
                if abs(dx) > 0.82 and not dither(x, y, (1 - abs(dx)) / 0.18):
                    continue                                    # đuôi mây tan dần
                put(img, x, y, c)
    return img


def bg_mountains():
    img = new_layer(BG_TALL_H)
    far = [(60, 52, 98), (72, 62, 110), (90, 76, 124)]
    fuji = [(56, 50, 96), (70, 62, 112)]
    snow = [(150, 158, 200), (200, 208, 234)]
    near = [(38, 34, 70), (52, 46, 86)]
    mist = [(84, 68, 116), (100, 82, 128)]
    fx = 150

    def ridge_far(x):
        return 184 - periodic(x, [(16, 1, 0.4), (10, 3, 1.7), (5, 7, 0.2), (2, 13, 2.9)])

    def fuji_y(x):
        d = abs(x - fx)
        return 108 + (0 if d < 4 else 0.52 * (d - 4) + 0.0016 * (d - 4) ** 2)

    def ridge_near(x):
        return 218 - periodic(x, [(10, 2, 2.1), (6, 5, 0.6), (3, 11, 1.1)])

    for x in range(BG_W):
        rf, ry, rn = ridge_far(x), fuji_y(x), ridge_near(x)
        snowline = 132 + 4 * math.sin(x * 0.7) + (ihash(x, 0, 21) % 9 if ihash(x, 1, 21) % 3 == 0 else 0)
        for y in range(int(min(rf, ry)), BG_TALL_H):
            if y >= rn:
                c = near[1] if y - rn < 1 else near[0]
                if y > 262:
                    c = ramp([near[0], mist[0], mist[1]], (y - 262) / 70, x, y)
            elif y >= ry and (ry < rf or y < rf + 6):
                # Fuji phủ tuyết, sườn trái hứng trăng sáng hơn
                if y < snowline:
                    c = snow[1] if x <= fx + (y - 108) * 0.2 else snow[0]
                else:
                    c = fuji[1] if x < fx else fuji[0]
            elif y >= rf:
                c = far[2] if y < rf + 1 else far[1] if y < rf + 3 else far[0]
            else:
                continue
            if 200 < y < rn:                                   # sương lơ lửng chân núi
                c = ramp([c, mist[0]], (y - 200) / 40, x, y)
            img.putpixel((x, y), (*c, 255))
    return img


def bg_castle():
    """Thành Edo (tenshu 3 tầng) trên đồi, hàng thông matsu và mái phố machiya phía dưới."""
    img = new_layer(BG_TALL_H)
    sil, sil_l, roof, roof_l = (34, 30, 58), (54, 48, 84), (24, 20, 42), (86, 78, 128)
    stone, lit, lantern = (46, 40, 70), (238, 182, 98), (222, 98, 66)
    cx = 300

    def hill(x):
        return 214 - periodic(x, [(12, 2, 0.5), (6, 5, 1.3), (2, 11, 0.4)])

    for x in range(BG_W):
        h = hill(x)
        for y in range(int(h), BG_TALL_H):
            put(img, x, y, sil_l if y < h + 1 else sil)

    def rect(x0, x1, y0, y1, c):
        for y in range(int(y0), int(y1)):
            for x in range(int(x0), int(x1)):
                put(img, x, y, c)

    def roof_tier(y, half, thick=4):
        """Mái cong: mép hiên vểnh lên ở hai đầu, viền sáng ánh trăng ở trên."""
        for x in range(cx - half, cx + half + 1):
            d = abs(x - cx)
            lift = 2 if d > half - 3 else 1 if d > half - 7 else 0
            for k in range(thick):
                put(img, x, y - lift + k, roof_l if k == 0 else roof)
        for x in (cx - half - 1, cx + half + 1):
            put(img, x, y - 3, roof_l)

    base = int(hill(cx)) - 2
    for x in range(cx - 58, cx + 59):                 # chân thành bám xuống sườn đồi
        for y in range(base, int(hill(x)) + 1):
            put(img, x, y, sil)
    # nền đá ishigaki (hình thang, chân loe)
    for i in range(24):
        y = base - i
        half = 58 - int(i * 0.5)
        for x in range(cx - half, cx + half + 1):
            put(img, x, y, stone if (y + (x // 6)) % 5 else sil)
    top = base - 24
    tiers = [(42, 18), (31, 15), (21, 12)]
    for i, (half, h) in enumerate(tiers):
        rect(cx - half, cx + half + 1, top - h, top, sil)
        for wx in range(cx - half + 4, cx + half - 2, 7):          # cửa sổ: vài ô sáng đèn
            on = ihash(wx, i, 31) % 3 == 0
            rect(wx, wx + 2, top - h + 4, top - h + 7, lit if on else roof)
        roof_tier(top - h, half + 9, 5)
        top = top - h - 3
    # mái trên cùng + đầu hồi chidori-hafu + cá chép shachihoko
    for k in range(11):
        for x in range(cx - 11 + k, cx + 12 - k):
            put(img, x, top - k, roof_l if k == 10 or x in (cx - 11 + k, cx + 11 - k) else roof)
    for sx in (cx - 12, cx + 12):
        put(img, sx, top - 1, (226, 190, 96))
        put(img, sx, top - 2, (226, 190, 96))

    # thông matsu: thân xiêu, tán xoè thành các "đám mây" lá phẳng so le trái/phải
    for tx, scale in ((70, 1.0), (128, 0.8), (210, 0.9), (398, 1.1), (452, 0.75)):
        gy = int(hill(tx)) + 2
        hgt = int(38 * scale)
        lean = 1 if ihash(tx, 0, 32) % 2 else -1
        trunk = []
        for k in range(hgt):
            x = tx + lean * round(math.sin(k / hgt * 2.4) * 6 * scale)
            trunk.append((x, gy - k))
            for w in range(2 if k < hgt * 0.6 else 1):
                put(img, x + w, gy - k, sil)
        pads = [(0.45, -1, 13), (0.65, 1, 11), (0.82, -1, 9), (1.0, 0, 8)]
        for frac, side, half in pads:
            px0, py0 = trunk[min(hgt - 1, int(hgt * frac) - 1)]
            pcx = px0 + side * int(half * 0.6 * scale)
            hw, hh = half * scale, 3.2 * scale
            for py in range(int(py0 - hh - 2), int(py0 + hh)):
                for px in range(int(pcx - hw - 1), int(pcx + hw + 2)):
                    bump = 0.8 * math.sin(px * 0.9 + tx)
                    if ((px - pcx) / hw) ** 2 + ((py - py0 + 1 + bump) / hh) ** 2 <= 1:
                        top = ((px - pcx) / hw) ** 2 + ((py - py0 + bump) / hh) ** 2 > 1
                        put(img, px, py, sil_l if top and py < py0 else sil)

    # phố machiya: dãy mái thấp, vài đèn lồng chōchin
    x = 0
    while x < BG_W:
        w = 18 + ihash(x, 0, 41) % 14
        ry = 252 + ihash(x, 1, 41) % 8
        for k in range(5):
            for px in range(x - 2 + k, x + w + 2 - k):
                put(img, px, ry - k, roof_l if k == 4 else roof)
        rect(x, x + w, ry, BG_TALL_H, sil)
        rect(x, x + w, ry, ry + 2, roof)
        if ihash(x, 2, 41) % 3 == 0:
            rect(x + w // 2, x + w // 2 + 2, ry + 3, ry + 6, lantern)
        if ihash(x, 3, 41) % 2 == 0:
            rect(x + 3, x + 6, ry + 6, ry + 8, lit)
        x += w + 1
    return img


def bg_bamboo():
    """Rừng tre gần: các khóm thân tre có đốt, lá mảnh, nền đất tối."""
    img = new_layer(BG_TALL_H)
    # tông tối, ít tương phản để lớp gần không lấn át nhân vật / địa hình
    body, hi, dark, node, leaf, ground = (24, 36, 46), (40, 60, 64), (16, 22, 34), (50, 72, 72), (28, 46, 50), \
        (16, 18, 30)
    stalks = []
    for cx, count in ((36, 3), (250, 2), (420, 3)):
        for i in range(count):
            x = cx + i * (7 + ihash(cx, i, 51) % 6)
            stalks.append((x, 4 + ihash(cx, i, 52) % 3, 20 + ihash(cx, i, 53) % 10, ihash(cx, i, 54) % 20))
    for x0, w, seg, off in stalks:
        for y in range(BG_TALL_H):
            for k in range(w):
                c = hi if k == 1 else dark if k == w - 1 else body
                if (y + off) % seg == 0:
                    c = node
                elif (y + off) % seg == 1:
                    c = dark
                put(img, x0 + k, y, c)
        # lá: cụm nét chéo ở một số đốt
        for y in range(seg - off % seg, 240, seg):
            if ihash(x0, y, 55) % 3:
                continue
            side = 1 if ihash(x0, y, 56) % 2 else -1
            for j in range(3):
                length = 6 + j * 2
                for t in range(length):
                    lx = x0 + (w if side > 0 else -1) + side * t
                    ly = y + j * 2 - t // 2 + (1 if t > length - 3 else 0)
                    put(img, lx, ly, leaf)
    for x in range(BG_W):
        gy = 318 + round(periodic(x, [(3, 6, 0.3), (2, 17, 1.4)]))
        for y in range(gy, BG_TALL_H):
            put(img, x, y, ground if y > gy else leaf)
    return img


# (tên, hàm vẽ, hệ số parallax ngang, dọc, sortingOrder, trôi ngang units/s)
# Hệ số: 1 = dính theo camera (xa vô tận), 0 = đứng yên như địa hình.
BACKGROUNDS = [
    ("BG_Sky_Moon", bg_sky, 1.0, 1.0, -100, 0.0),
    ("BG_Clouds", bg_clouds, 0.95, 0.97, -90, 0.12),
    ("BG_Mountains", bg_mountains, 0.9, 0.94, -80, 0.0),
    ("BG_CastleSilhouette", bg_castle, 0.75, 0.86, -70, 0.0),
    ("BG_Bamboo", bg_bamboo, 0.5, 0.72, -60, 0.0),
]


# ──────────────────────────────────────────────────────────────────────────────
# .meta – GUID/internalID cố định theo tên
# ──────────────────────────────────────────────────────────────────────────────
def stable_guid(name):
    return hashlib.md5(f"SecretMission/Art/Environment/{name}".encode()).hexdigest()


def stable_id(name):
    v = int.from_bytes(hashlib.md5(name.encode()).digest()[:8], "little", signed=True)
    return v or 1


PLATFORM_SETTINGS = "\n".join("""  - serializedVersion: 4
    buildTarget: {t}
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0""".format(t=t) for t in ("DefaultTexturePlatform", "Standalone"))


def texture_meta(name, sprite_mode, pivot, sprites=()):
    """sprite_mode 1 = Single, 2 = Multiple (sprites = [(tên, (x, y, w, h))])."""
    px, py = pivot
    entries, table = [], []
    for sname, (x, y, w, h) in sprites:
        iid = stable_id(sname)
        entries.append(f"""    - serializedVersion: 2
      name: {sname}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {hashlib.md5(sname.encode()).hexdigest()}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []""")
        table.append(f"      {sname}: {iid}")
    sprites_yaml = "\n" + "\n".join(entries) if entries else " []"
    table_yaml = "\n" + "\n".join(table) if table else " {}"
    alignment = 0 if (px, py) == (0.5, 0.5) else 9
    return f"""fileFormatVersion: 2
guid: {stable_guid(name)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {sprite_mode}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: {alignment}
  spritePivot: {{x: {px:.8f}, y: {py:.8f}}}
  spritePixelsToUnits: {PPU}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
{PLATFORM_SETTINGS}
  spriteSheet:
    serializedVersion: 2
    sprites:{sprites_yaml}
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {hashlib.md5(name.encode()).hexdigest() if sprite_mode == 2 else "5e97eb03825dee720800000000000000"}
    internalID: {0 if sprite_mode == 2 else 21300000}
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:{table_yaml}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def write(path, text):
    with open(path, "w", encoding="utf-8", newline="\n") as fp:
        fp.write(text)


# ──────────────────────────────────────────────────────────────────────────────
# Preview cho Docs
# ──────────────────────────────────────────────────────────────────────────────
def scaled(img, s):
    return img.resize((img.width * s, img.height * s), Image.NEAREST)


def tileset_reference(tiles, scale=4, gap=2):
    """Bảng tile phóng to trên nền tối, đánh số theo thứ tự sprite (_00, _01…)."""
    n = len(tiles)
    rows = math.ceil(n / SHEET_COLS)
    cs = TILE * scale
    out = Image.new("RGBA", (SHEET_COLS * (cs + gap) + gap, rows * (cs + gap) + gap), (26, 24, 40, 255))
    for i, (img, _) in enumerate(tiles):
        out.alpha_composite(scaled(img, scale), (gap + (i % SHEET_COLS) * (cs + gap), gap + (i // SHEET_COLS) * (cs + gap)))
    return out


DEMO_MAP = [
    # 30 × 17 ô, 1 tile = 16 px → đúng 1 màn hình 480×270 (hàng cuối bị cắt 2 px)
    "..............................",
    "..............................",
    "..............................",
    "..............................",
    "..............................",
    "..............................",
    "..KKKKKKK.....................",
    ".KKKKKKKKK....................",
    "..............................",
    "............====..............",
    "..............................",
    "........................IIIIII",
    "....................EEEEIIIIII",
    "EEEEEEEEEE......EEEEEEEEIIIIII",
    "EEEEEEEEEEE...EEEEEEEEEEIIIIII",
    "EEEEEEEEEEEEEEEEEEEEEEEEIIIIII",
    "EEEEEEEEEEEEEEEEEEEEEEEEIIIIII",
]


def demo_scene(terrain_tiles, platform_tiles):
    view = new_layer(BG_VIEW_H)
    for name, build, *_ in BACKGROUNDS:
        layer = BG_CACHE[name]
        view.alpha_composite(layer.crop((0, 0, BG_W, BG_VIEW_H)))
    rows, cols = len(DEMO_MAP), len(DEMO_MAP[0])

    def cell(cx, cy):
        return DEMO_MAP[cy][cx] if 0 <= cy < rows and 0 <= cx < cols else None

    for cy in range(rows):
        for cx in range(cols):
            ch = cell(cx, cy)
            if ch == ".":
                continue
            if ch == "=":
                lo = cell(cx - 1, cy) != "="
                ro = cell(cx + 1, cy) != "="
                img = platform_tiles[[(True, True), (True, False), (False, False), (False, True)].index((lo, ro))][0]
            else:
                mask = 0
                for bit, (tx, ty) in TILE_OFFSET.items():
                    nx, ny = cx + tx - 1, cy + ty - 1
                    # ra ngoài khung demo: coi như liền (không vẽ viền ở mép ảnh)
                    inside = 0 <= nx < cols and 0 <= ny < rows
                    if (not inside and ny >= 0) or cell(nx, ny) == ch:
                        mask |= bit
                key = tuple(rule_neighbors(canonical(mask)))
                options = [img for img, n in terrain_tiles[NAME_BY_CHAR[ch]] if tuple(n) == key]
                img = options[ihash(cx, cy, 99) % len(options)]       # như RuleTile Random
            view.alpha_composite(img, (cx * TILE, cy * TILE))
    if os.path.exists(PLAYER_IDLE):
        ninja = Image.open(PLAYER_IDLE).convert("RGBA").crop((0, 0, 96, 64))
        view.alpha_composite(ninja, (4 * TILE - 48, 13 * TILE - 64))
    return view


BG_CACHE = {}
NAME_BY_CHAR = {t.name[0]: t.name for t in TERRAINS}


def main():
    for d in (TILESET_DIR, BG_DIR, DOC_IMG_DIR):
        os.makedirs(d, exist_ok=True)
    manifest = {"tileSize": TILE, "pixelsPerUnit": PPU, "tilesets": [], "backgrounds": []}
    terrain_tiles = {}

    sets = [(t.name, t.title, "Terrain", build_terrain(t)) for t in TERRAINS]
    sets.append((PLATFORM.name, PLATFORM.title, "OneWayPlatform", build_platform()))
    refs = []
    for name, title, kind, tiles in sets:
        sheet_name = f"Tileset_{name}"
        sheet, rects = pack_sheet(tiles)
        sheet.save(os.path.join(TILESET_DIR, sheet_name + ".png"), optimize=True)
        names = [f"{sheet_name}_{i:02d}" for i in range(len(tiles))]
        write(os.path.join(TILESET_DIR, sheet_name + ".png.meta"),
              texture_meta(sheet_name, 2, (0.5, 0.5), list(zip(names, rects))))
        manifest["tilesets"].append({
            "name": name,
            "sheet": sheet_name + ".png",
            "kind": kind,
            "tiles": [{"sprite": n, "neighbors": nb} for n, (_, nb) in zip(names, tiles)],
        })
        terrain_tiles[name] = tiles
        refs.append(tileset_reference(tiles))
        tileset_reference(tiles).save(os.path.join(DOC_IMG_DIR, sheet_name + "_Reference.png"))
        print(f"{sheet_name}.png  {len(tiles)} tiles  ({title})")

    for name, build, hx, vy, order, drift in BACKGROUNDS:
        img = build()
        BG_CACHE[name] = img
        img.save(os.path.join(BG_DIR, name + ".png"), optimize=True)
        # pivot = tâm của vùng 480×270 phía trên → lớp đặt tại vị trí camera là lấp kín màn hình
        pivot_y = 1 - (BG_VIEW_H / 2) / img.height
        write(os.path.join(BG_DIR, name + ".png.meta"), texture_meta(name, 1, (0.5, pivot_y)))
        manifest["backgrounds"].append({
            "sprite": name + ".png", "horizontalFactor": hx, "verticalFactor": vy,
            "sortingOrder": order, "driftSpeed": drift,
        })
        print(f"{name}.png  {img.width}×{img.height}  parallax {hx}/{vy}")

    write(os.path.join(ENV_DIR, "Environment_Edo.json"), json.dumps(manifest, indent=2) + "\n")

    # ── preview ──
    by_name = {t.name: terrain_tiles[t.name] for t in TERRAINS}
    demo = demo_scene(by_name, terrain_tiles[PLATFORM.name])
    scaled(demo, 3).convert("RGB").save(os.path.join(DOC_IMG_DIR, "Edo_Environment_Demo.png"))
    layers = Image.new("RGBA", (BG_W, BG_VIEW_H * len(BACKGROUNDS)), (255, 0, 255, 255))
    checker = Image.new("RGBA", (BG_W, BG_VIEW_H))
    for y in range(BG_VIEW_H):
        for x in range(BG_W):
            checker.putpixel((x, y), (70, 70, 80, 255) if (x // 8 + y // 8) % 2 else (90, 90, 100, 255))
    for i, (name, *_) in enumerate(BACKGROUNDS):
        tile = checker.copy()
        tile.alpha_composite(BG_CACHE[name].crop((0, 0, BG_W, BG_VIEW_H)))
        layers.paste(tile, (0, i * BG_VIEW_H))
    scaled(layers, 2).convert("RGB").save(os.path.join(DOC_IMG_DIR, "Edo_Background_Layers.png"))
    print("Generated", len(sets), "tilesets +", len(BACKGROUNDS), "background layers →",
          os.path.relpath(ENV_DIR, ROOT))


if __name__ == "__main__":
    sys.exit(main())
