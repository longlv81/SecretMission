#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art generator for the player "Ninja tóc trắng" (bản HD).

Vì sao procedural: nhân vật được dựng như một "con rối" (hip, lean, IK tay/chân, góc kiếm),
nên mọi frame dùng chung một model → tỉ lệ & bảng màu luôn nhất quán, và có thể chỉnh
pose / timing rồi build lại toàn bộ sprite sheet chỉ bằng một lệnh.

Bản HD (11/2026): pose vẫn khai báo bằng "đơn vị thiết kế" (= 1 pixel của bản cũ 96×64 @ PPU 16),
nhưng mọi chi tiết được raster ở độ phân giải ×SCALE (3) với PPU 48 → kích thước nhân vật trong world
KHÔNG đổi (vẫn ~2 unit), collider / hitbox / bám mép giữ nguyên, chỉ có thêm chi tiết: mặt có biểu cảm
(mắt, mày, chớp mắt), khăn che mặt có nếp, băng trán hachigane, áo có cổ chéo & nếp gấp, đai obi + nút,
giáp tay tekko, xà cạp kyahan, tabi + dép rơm waraji, kunai giắt đùi, shuriken, cuộn makimono có dây đeo,
katana có dây quấn chuôi hishi-maki, tsuba, habaki, đường hamon.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/ninja_sprites.py
    → Assets/_Project/Art/Characters/Player/Player_Ninja_<Anim>.png (+ .meta)  (dải ngang, frame 256×192)
    → Assets/_Project/Art/Characters/Player/Player_Ninja_Animations.json      (timing + animation events + vfx)
    → Assets/_Project/Art/VFX/VFX_<Name>.png (+ .meta)                         (VFX tách khỏi nhân vật, vd. vệt chém đòn 5)
    → Docs/Characters/img/*                                                    (strip, GIF, contact sheet phóng to)

File .meta sinh kèm đã cắt sẵn frame (Player_Ninja_<Anim>_0…N), PPU 48, Point, không nén, pivot (0.5, 0).
GUID & internalID cố định theo tên → build lại không làm mất tham chiếu trong clip / prefab.
Sau khi chạy: mở Unity → SecretMission ▸ Setup ▸ Build Player Animations (5.1) để cập nhật clip + Animator.

Quy ước: nhìn sang phải, chân chạm hàng pixel cuối, tâm frame = pivot Bottom Center.
Cần Pillow: pip install pillow
"""
import hashlib
import json
import math
import os
import sys

from PIL import Image

# ──────────────────────────────────────────────────────────────────────────────
# Canvas
# ──────────────────────────────────────────────────────────────────────────────
# SCALE pixel thật cho mỗi đơn vị thiết kế. PPU = 16 × SCALE → 1 đơn vị thiết kế vẫn = 1/16 unit world.
SCALE = 3
PPU = 16 * SCALE
W, H = 256, 192                      # frame 256×192 px = 5.33 × 4 unit world
CX = W // 2
# Bề rộng nửa frame tính bằng đơn vị thiết kế – VFX / afterimage phải nằm trong ±HALF_W_D.
HALF_W_D = CX / SCALE

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Player")
VFX_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "VFX")
DOC_IMG_DIR = os.path.join(ROOT, "Docs", "Characters", "img")

PAL = {
    "outline": (20, 17, 28),
    # shinobi shōzoku – chàm đêm
    "cloth_dd": (20, 21, 36),
    "cloth_d": (29, 31, 50),
    "cloth": (45, 50, 76),
    "cloth_l": (72, 82, 116),
    "cloth_ll": (104, 116, 152),
    # tóc trắng vuốt ngược
    "hair_w": (255, 255, 250),
    "hair": (246, 244, 236),
    "hair_s": (200, 200, 218),
    "hair_d": (138, 136, 168),
    "skin_l": (250, 212, 180),
    "skin": (234, 186, 152),
    "skin_s": (186, 128, 104),
    "skin_d": (128, 76, 70),
    # mắt hổ phách – ánh nhìn "nhẫn" sắc lạnh
    "eye_w": (236, 236, 244),
    "iris": (226, 164, 58),
    "iris_d": (150, 84, 34),
    "pupil": (24, 16, 22),
    # khăn quàng / khăn che mặt đỏ thẫm
    "red_d": (84, 18, 34),
    "red_s": (124, 28, 44),
    "red": (186, 44, 52),
    "red_l": (226, 86, 70),
    # băng trán hachimaki
    "band": (34, 30, 48),
    "band_l": (62, 56, 82),
    # thép
    "metal_dd": (56, 62, 80),
    "metal_d": (88, 98, 118),
    "metal": (150, 162, 182),
    "metal_l": (228, 236, 244),
    # đồng thau / vàng – tsuba, kojiri, habaki
    "gold_l": (250, 214, 120),
    "gold": (222, 170, 70),
    "gold_d": (150, 104, 40),
    # bao kiếm sơn mài đen
    "saya": (28, 24, 38),
    "saya_m": (44, 38, 60),
    "saya_l": (82, 72, 108),
    # dây quấn chân, chuôi kiếm
    "wrap_l": (236, 232, 222),
    "wrap": (214, 208, 196),
    "wrap_d": (160, 152, 146),
    "tan_l": (214, 180, 124),
    "tan": (184, 148, 96),
    "tan_d": (124, 94, 60),
    "straw": (206, 176, 112),
    "straw_d": (142, 112, 64),
    "paper": (240, 228, 196),
    # VFX – vệt chém ánh trăng
    "fx_w": (255, 255, 255),
    "fx_c": (196, 236, 255),
    "fx_b": (110, 172, 236),
    "ghost": (112, 164, 236),
    "dust_l": (226, 214, 190),
    "dust": (200, 188, 164),
    "dust_d": (150, 140, 124),
}

# Ánh trăng chiếu từ phía trước – trên (nhân vật nhìn sang phải).
_L = (0.55, 0.85)
LIGHT = (_L[0] / math.hypot(*_L), _L[1] / math.hypot(*_L))


def rnd(v):
    return int(math.floor(v + 0.5))


def to_px(x, y):
    """Đơn vị thiết kế → pixel trên canvas (y lật, gốc = pivot giữa đáy)."""
    return CX + rnd(x * SCALE), H - 1 - rnd(y * SCALE)


def to_d(X, Y):
    """Tâm pixel → đơn vị thiết kế."""
    return (X - CX) / SCALE, (H - 1 - Y) / SCALE


class Layer:
    """RGBA layer. put() nhận toạ độ thiết kế (x phải, y lên, gốc = pivot), putp() nhận pixel."""

    def __init__(self):
        self.img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        self.px = self.img.load()

    def putp(self, X, Y, col, alpha=255):
        if 0 <= X < W and 0 <= Y < H:
            rgb = PAL[col] if isinstance(col, str) else col
            self.px[X, Y] = (*rgb, alpha)

    def put(self, x, y, col, alpha=255):
        X, Y = to_px(x, y)
        self.putp(X, Y, col, alpha)

    def getp(self, X, Y):
        if 0 <= X < W and 0 <= Y < H:
            return self.px[X, Y]
        return (0, 0, 0, 0)


def _px_box(points, pad):
    xs = [p[0] for p in points]
    ys = [p[1] for p in points]
    x0 = max(0, CX + int(math.floor((min(xs) - pad) * SCALE)) - 1)
    x1 = min(W - 1, CX + int(math.ceil((max(xs) + pad) * SCALE)) + 1)
    y0 = max(0, H - 1 - int(math.ceil((max(ys) + pad) * SCALE)) - 1)
    y1 = min(H - 1, H - 1 - int(math.floor((min(ys) - pad) * SCALE)) + 1)
    return x0, x1, y0, y1


# ──────────────────────────────────────────────────────────────────────────────
# Primitive (raster ở độ phân giải HD, toạ độ thiết kế)
# ──────────────────────────────────────────────────────────────────────────────
def tone(lum, dark, base, light, lo=-0.3, hi=0.38):
    if lum > hi:
        return light
    if lum < lo:
        return dark
    return base


def segment(layer, p0, p1, r0, r1, paint, caps=True):
    """
    Khối hình con nhộng p0→p1, bán kính r0→r1 (đơn vị thiết kế). paint(t, s, lum) → màu hoặc None:
    t = vị trí dọc khối (0..1), s = lệch ngang chuẩn hoá (-1 phía phải-tay-trái hướng p0→p1 … +1),
    lum = cos góc giữa pháp tuyến bề mặt và hướng sáng (để đổ bóng 3 tông).
    """
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dx, dy)
    if ln < 1e-6:
        dx, dy, ln = 0.0, 1.0, 1e-6
    u = (dx / ln, dy / ln)
    nrm = (-u[1], u[0])
    x0, x1, y0, y1 = _px_box((p0, p1), max(r0, r1) + 0.5)
    for Y in range(y0, y1 + 1):
        for X in range(x0, x1 + 1):
            q = to_d(X, Y)
            wx, wy = q[0] - p0[0], q[1] - p0[1]
            along = wx * u[0] + wy * u[1]
            t = along / ln
            if not caps and (t < 0 or t > 1):
                continue
            tc = min(1.0, max(0.0, t))
            cx, cy = p0[0] + u[0] * tc * ln, p0[1] + u[1] * tc * ln
            r = r0 + (r1 - r0) * tc
            vx, vy = q[0] - cx, q[1] - cy
            d = math.hypot(vx, vy)
            if d > r:
                continue
            s = (vx * nrm[0] + vy * nrm[1]) / max(r, 1e-6)
            lum = (vx * LIGHT[0] + vy * LIGHT[1]) / max(r, 1e-6)
            col = paint(t, s, lum)
            if col:
                layer.putp(X, Y, col)


def shaded(dark, base, light):
    return lambda t, s, lum: tone(lum, dark, base, light)


def ellipse(layer, c, rx, ry, paint, angle=0.0):
    """Elip tâm c, bán trục rx/ry (thiết kế), xoay angle độ. paint(nx, ny, lum) với nx, ny ∈ [-1, 1]."""
    a = math.radians(angle)
    ca, sa = math.cos(a), math.sin(a)
    r = max(rx, ry)
    x0, x1, y0, y1 = _px_box((c,), r + 0.5)
    for Y in range(y0, y1 + 1):
        for X in range(x0, x1 + 1):
            q = to_d(X, Y)
            vx, vy = q[0] - c[0], q[1] - c[1]
            lx = (vx * ca + vy * sa) / rx
            ly = (-vx * sa + vy * ca) / ry
            if lx * lx + ly * ly > 1.0:
                continue
            lum = lx * LIGHT[0] + ly * LIGHT[1]
            col = paint(lx, ly, lum)
            if col:
                layer.putp(X, Y, col)


def fill_poly(layer, pts, col):
    """Đa giác (toạ độ thiết kế), tô một màu. Test chẵn–lẻ theo tâm pixel."""
    x0, x1, y0, y1 = _px_box(pts, 0.5)
    n = len(pts)
    for Y in range(y0, y1 + 1):
        for X in range(x0, x1 + 1):
            q = to_d(X, Y)
            inside = False
            j = n - 1
            for i in range(n):
                xi, yi = pts[i]
                xj, yj = pts[j]
                if (yi > q[1]) != (yj > q[1]):
                    xc = xi + (q[1] - yi) * (xj - xi) / (yj - yi)
                    if q[0] < xc:
                        inside = not inside
                j = i
            if inside:
                layer.putp(X, Y, col)


def fill_tri(layer, a, b, c, col):
    fill_poly(layer, (a, b, c), col)


def line_px(layer, p0, p1, col, width=1):
    """Đường 1 pixel HD (hoặc dày `width` pixel) giữa hai điểm thiết kế."""
    X0, Y0 = to_px(*p0)
    X1, Y1 = to_px(*p1)
    steps = max(abs(X1 - X0), abs(Y1 - Y0), 1)
    for i in range(steps + 1):
        X = rnd(X0 + (X1 - X0) * i / steps)
        Y = rnd(Y0 + (Y1 - Y0) * i / steps)
        for dx in range(width):
            for dy in range(width):
                layer.putp(X + dx - width // 2, Y + dy - width // 2, col)


def stroke(layer, p0, p1, col, w=1):
    """Tương thích bản cũ: nét dày w đơn vị thiết kế."""
    r = max(0.5, w / 2.0)
    segment(layer, p0, p1, r, r, lambda t, s, lum: col)


def add(p, q, s=1.0):
    return (p[0] + q[0] * s, p[1] + q[1] * s)


def lerp(p, q, t):
    return (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)


def dir_of(deg):
    r = math.radians(deg)
    return (math.cos(r), math.sin(r))


def ik(root, target, l1, l2, bend):
    """IK 2 khớp: trả về (khớp giữa, điểm cuối). bend=+1 gập ngược chiều kim đồng hồ."""
    dx, dy = target[0] - root[0], target[1] - root[1]
    d = math.hypot(dx, dy)
    d = max(abs(l1 - l2) + 0.01, min(l1 + l2 - 0.01, d))
    base = math.atan2(dy, dx)
    cos_a = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)
    a = math.acos(max(-1.0, min(1.0, cos_a)))
    ang = base + bend * a
    mid = (root[0] + l1 * math.cos(ang), root[1] + l1 * math.sin(ang))
    ang2 = math.atan2(target[1] - mid[1], target[0] - mid[0])
    end = (mid[0] + l2 * math.cos(ang2), mid[1] + l2 * math.sin(ang2))
    return mid, end


def outlined(layer, col="outline"):
    """Viền 1px quanh silhouette của layer (viền ngoài kiểu pixel art cổ điển)."""
    src = layer.img
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sp = src.load()
    op = out.load()
    rgb = PAL[col]
    for y in range(H):
        for x in range(W):
            if sp[x, y][3] > 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < W and 0 <= ny < H and sp[nx, ny][3] > 0:
                    op[x, y] = (*rgb, 255)
                    break
    out.alpha_composite(src)
    return out


# ──────────────────────────────────────────────────────────────────────────────
# Character model
# ──────────────────────────────────────────────────────────────────────────────
# Đầu nhìn nghiêng sang phải, vẽ tay từng pixel ở độ phân giải HD (34×34). Tóc trắng vuốt ngược, băng trán
# hachimaki có tấm thép hachigane, khăn đỏ che từ sống mũi xuống cổ (có nếp gấp). Vùng mắt (EYE_*)
# – được phủ bằng biểu cảm (FACES) theo pose["face"].
HEAD = [
    "..............hhHHHHH.............",
    "..........ghhhHHHHHHWWH...........",
    "........gghhhhHHHhhHHHWWH.........",
    ".......gghhhhhhHHHHhhHHHWWH.......",
    "......gghhhhhhhhHHHHHhhHHHWH......",
    ".....ggghhhhhhhhhhHHHHHhhHHHW.....",
    "....gghhhhgghhhhhhhHHHHHHhhHHH....",
    "....gghhhhhhgghhhhhhhHHHHHHHhHH...",
    "...ggghhhhhhhhgghhhhhhHHHHHHHHHH..",
    "...gghhhhhhhhhhhgghhhhhmmmmmmmmHH.",
    "..ggghhhhhhhbbbbbbbbbbbmMMMMMMmbb.",
    "..gghhhhhhhbBBBBBBBBBBBmMMMxMMmBb.",
    "..gghhhhhhhhbbbbbbbbbbbmmmmmmmmbS.",
    ".gghhhhhhhhkkSSSSSSSSSSSSSSSSSSSS.",
    ".ghhhhhhhhhksSSSSSSSSSSSSSSSSSSSSS",
    ".gghhhhhhhkssskSSSSSSSSSSSSSSSSSS.",
    "..ghhhhhhhksksskSSSSSSSSSSSSSSSSS.",
    "..gghhhhhhkssskSSSSSSSSSSSSSSSSSSS",
    "...ghhhhhhkkssSSSSSSSSSSSSSSSSSSSS",
    "...gghhhhhgkkSSSSSSSSSSSSSSSSSSSSS",
    "....ghhhhgLLLLLLLLLLLLLLLLLLLLLLLL",
    "....gghhgRRRRRRRRRRRRRRRRRRRRRRRRR",
    ".....ghhgdRRRRRRRRRRRRRRRRRRRRRRRL",
    ".....g.ggdRRRRRdRRRRRRRRRRRRRRRRR.",
    "......g.gdrRRRRRdRRRRRRRRRRRRRRR..",
    ".........ddrRRRRRdRRRRRRRRRRRRRR..",
    "..........drrRRRRRdRRRRRRRRRRRRr..",
    "..........ddrrRRRRRdRRRRRRRRRRr...",
    "...........ddrrrRRRRRRRRRRRRrr....",
    "............ddrrrrRRRRRRRrrrr.....",
    "............dddrrrrrrrrrrrd.......",
    ".............ddrrrrrrrrrrd........",
    ".............ddrrrrrrrrrd.........",
    "..............ddrrrrrrrd..........",
]
HEAD_W = len(HEAD[0])
assert all(len(r) == HEAD_W for r in HEAD), [len(r) for r in HEAD]
HEAD_KEYS = {
    "H": "hair", "W": "hair_w", "h": "hair_s", "g": "hair_d",
    "b": "band", "B": "band_l", "m": "metal_d", "M": "metal", "x": "metal_dd",
    "S": "skin", "s": "skin_s", "k": "skin_d", "d": "red_d",
    "R": "red", "r": "red_s", "L": "red_l",
}
# Vùng mắt trong HEAD: cột 23–31, hàng 13–18.
EYE_COL, EYE_ROW = 23, 13
EYE_W, EYE_H = 9, 6
FACE_KEYS = {"S": "skin", "s": "skin_s", "l": "skin_l", "k": "skin_d", "o": "outline",
             "e": "eye_w", "i": "iris", "j": "iris_d", "p": "pupil", "h": "fx_w"}
# Mỗi biểu cảm 9×6 pixel (mày · mí trên · mắt · bọng dưới). "." = giữ nguyên HEAD.
FACES = {
    # tỉnh, lạnh lùng – mặc định
    "calm": [
        "SSooooooS",
        "SlSSSSSSS",
        "SoooooooS",
        "SeejihpoS",
        "SSejiiiSS",
        "SSskkkkSS",
    ],
    # chớp mắt (Idle)
    "blink": [
        "SSooooooS",
        "SlSSSSSSS",
        "SSSSSSSSS",
        "SSSSSSSSS",
        "SoooooooS",
        "SSskkkkSS",
    ],
    # tập trung – thủ thế, lấy đà
    "focus": [
        "SoooSSSSS",
        "SSSoooooS",
        "SoooooooS",
        "SeejihpoS",
        "SSkkkkkSS",
        "SSSSSSSSS",
    ],
    # dữ dội – khoảnh khắc chém trúng / lướt
    "fierce": [
        "ooSSSSSSS",
        "SoooSSSSS",
        "SSSoooooo",
        "SejjiphoS",
        "SkkkkkkSS",
        "SSSSSSSSS",
    ],
    # nhăn đau – trúng đòn
    "pain": [
        "SSSSSoooS",
        "SSSoooSSS",
        "SoooSSSSS",
        "SSSooooSS",
        "SoooSSSSS",
        "SSSSSkSkS",
    ],
    # gắng sức – bám mép, đu người
    "strain": [
        "SooSSSSSS",
        "SSoooooSS",
        "SSSSSSSSS",
        "SoooooooS",
        "SSejiipSS",
        "SSkkkkkSS",
    ],
    # bất tỉnh – Death
    "ko": [
        "SSSSSSSSS",
        "SSSoooooS",
        "SSoSSSSSS",
        "SSSSSSSSS",
        "SSooooooS",
        "SSSskkSSS",
    ],
}
assert all(len(f) == EYE_H and all(len(r) == EYE_W for r in f) for f in FACES.values())

# Đầu quay 3/4 (ngực & mặt hướng ra camera nhưng vẫn nhìn sang phải): thấy cả hai mắt, tấm hachigane ở giữa
# trán, tai lùi về sau. Dùng khi pose["turn"] >= HEAD_34_TURN. Vùng mắt cột 13–31: mắt gần (9 cột, như FACES)
# + sống mũi + mắt xa thu hẹp (5 cột) – sinh tự động từ FACES nên mọi biểu cảm có sẵn bản 3/4.
HEAD_34 = [
    "...............hhHHHH.............",
    "...........ghhhHHHHHHWWH..........",
    ".........gghhhhHHHhhHHHWWH........",
    "........gghhhhhhHHHHhhHHHWWH......",
    ".......gghhhhhhhhHHHHHhhHHHWH.....",
    "......ggghhhhhhhhhHHHHHHhhHHHW....",
    ".....gghhhhgghhhhhhhHHHHHHHhHHH...",
    ".....gghhhhhhgghhhhhhhHHHHHHHHHH..",
    "....ggghhhhhhhhgghhhmmmmmmmmmmHHH.",
    "....gghhhhhhbbbbbbbbmMMMMMMMMmbbb.",
    "...ggghhhhhbBBBBBBBBmMMMxxMMMmBBb.",
    "...gghhhhhhhbbbbbbbbmMMMMMMMMmbbb.",
    "...gghhhhhhhkSSSSSSSmmmmmmmmmmSSS.",
    "..gghhhhhhhkSSSSSSSSSSSSSSSSSSSSS.",
    "..ghhhhhhhkssSSSSSSSSSSSSSSSSSSSS.",
    "..gghhhhhkssskSSSSSSSSSSSSSSSSSSS.",
    "...ghhhhhksksskSSSSSSSSSSSSSSSSSS.",
    "...gghhhhkssskSSSSSSSSSSSSSSSSSSs.",
    "....ghhhhkkssSSSSSSSSSSSSSSSSSSs..",
    "....gghhhgkkSSSSSSSSSSSSSSSSSSss..",
    ".....ghhgLLLLLLLLLLLLLLLLLLLLLLL..",
    ".....ghgRRRRRRRRRRRRRRRRRRLLRRRR..",
    "......ggdRRRRRRRRRRRRRRRRRLRrRRr..",
    "......g.dRRRRdRRRRRRRRRRRRRRrRr...",
    "........ddRRRRdRRRRRRRRRRRRRRrr...",
    "........ddrRRRRdRRRRRRRRRRRRRr....",
    ".........drrRRRRdRRRRRRRRRRRr.....",
    ".........ddrrRRRRRRRRRRRRRrr......",
    "..........ddrrrRRRRRRRRRrrr.......",
    "...........ddrrrrrRRRRrrrd........",
    "............dddrrrrrrrrrd.........",
    ".............ddrrrrrrrrd..........",
    ".............ddrrrrrrrd...........",
    "..............ddrrrrrd............",
]
assert len(HEAD_34) == len(HEAD) and all(len(r) == HEAD_W for r in HEAD_34)
HEAD_34_TURN = 0.45
EYE_COL_34 = 13


def face_34(face):
    """Biểu cảm 3/4: [má] + mắt gần (đủ 9 cột) + sống mũi + mắt xa (5 cột giữa của mắt gần) + [má]."""
    out = []
    for r, row in enumerate(face):
        bridge = "SSs" if r >= 2 else "SSS"
        out.append("S" + row + bridge + row[2:7] + "S")
    return out


THIGH, SHIN = 7.0, 6.0
UPPER_ARM, FOREARM = 5.0, 5.0
TORSO_LEN = 10.0
BLADE_LEN = 16


def default_pose():
    return {
        "hip": (0, 13),
        "lean": 4,          # độ nghiêng thân về phía trước (độ)
        "nf": (4, 0),       # bàn chân gần (chân trái, phía camera)
        "ff": (-3, 0),      # bàn chân xa
        "nh": (5, 15),      # tay gần (tay trái)
        "fh": (-1, 8),      # tay xa (tay phải – tay cầm kiếm)
        "n_bend": -1,
        "f_bend": -1,
        "sword": "sheathed",  # "sheathed" | "hand" | "none"
        "sword_angle": 0,
        "sword_hand": "nh",
        "sword_z": "front",
        "saya_angle": 200,
        "scarf_angle": 205,
        "scarf_wave": 1.0,
        "scarf_phase": 0.0,
        "scarf_len": 12,
        "hair_sway": 0,
        "flip": False,
        "draw_far_arm": True,
        "face": "calm",
        "turn": 0.0,        # 0 = thân nghiêng hẳn, 1 = ngực quay ra camera (đầu vẫn nhìn ngang)
    }


def P(**kw):
    p = default_pose()
    p.update(kw)
    return p


def frame_axes(pose):
    lean = math.radians(pose["lean"])
    u = (math.sin(lean), math.cos(lean))      # dọc thân, hướng lên
    v = (math.cos(lean), -math.sin(lean))     # vuông góc, hướng ra trước
    return u, v


def skeleton(pose):
    hip = pose["hip"]
    u, v = frame_axes(pose)
    shoulder = add(hip, u, TORSO_LEN - 1)
    neck = add(hip, u, TORSO_LEN + 0.5)
    return hip, u, v, shoulder, neck


def _torso_half(a):
    half = 3.0 + a * 0.12
    top = TORSO_LEN - 1.6
    if a > top:                                   # vai bo tròn
        k = (a - top) / 1.9
        half *= math.sqrt(max(0.0, 1.0 - k * k))
    return half


def draw_torso(layer, pose):
    """
    Uwagi (áo) cổ chéo + đai obi + quai đeo makimono + shuriken. Toạ độ cục bộ (a dọc thân, b ra trước).
    pose["turn"] (0 = nghiêng hẳn, 1 = quay mặt ra camera): thân rộng ra, đường giữa ngực (nơi hai vạt áo
    bắt chéo, nút obi) dời từ mép trước vào giữa → dáng 3/4 trong khi đầu vẫn nhìn sang ngang.
    """
    hip, u, v, _, _ = skeleton(pose)
    turn = pose.get("turn", 0.0)
    widen = 1.0 + 0.5 * turn
    corners = [add(add(hip, u, a), v, b) for a in (-0.8, TORSO_LEN + 0.5) for b in (-5.5, 5.5)]
    x0, x1, y0, y1 = _px_box(corners, 0.5)
    for Y in range(y0, y1 + 1):
        for X in range(x0, x1 + 1):
            q = to_d(X, Y)
            wx, wy = q[0] - hip[0], q[1] - hip[1]
            a = wx * u[0] + wy * u[1]
            b = wx * v[0] + wy * v[1]
            if a < -0.6 or a > TORSO_LEN + 0.3:
                continue
            half = _torso_half(max(a, 0.0)) * widen
            if abs(b) > half:
                continue
            bc = half * (0.62 - 0.5 * turn)                   # đường giữa ngực
            lum = ((b - bc * 0.4 * turn) / half) * 0.7 + 0.2  # sáng dần về phía trước
            if a < 0.9:
                col = tone(lum, "cloth_dd", "cloth_d", "cloth")           # cạp quần
            elif a < 2.7:                                                 # obi
                col = "red_s"
                if a > 2.35 or a < 1.15:
                    col = "red_d"
                elif b > half - 0.9:
                    col = "red"
                kb = b - bc
                if -0.3 <= kb <= 1.5 and 1.0 <= a <= 2.8:                 # nút thắt obi
                    col = "red_l" if (kb > 0.7 and a > 1.9) else "red"
                    if abs(kb - 0.6) < 0.2:
                        col = "red_s"
            else:
                col = tone(lum, "cloth_d", "cloth", "cloth_l", lo=-0.15, hi=0.62)
                if b < -half + 0.9:
                    col = "cloth_dd"
                spread = 0.5 + 2.6 * turn
                k = (a - 5.0) / (TORSO_LEN - 5.0)
                under = bc - spread * k                                   # vạt dưới (phía lưng)
                over = bc - 0.5 + (spread + 0.9) * k                      # vạt trên (phía trước)
                if a > 5.0 and abs(b - over) < 0.42:
                    col = "cloth_ll" if b > over else "cloth_l"
                elif a > 5.0 and abs(b - (over - 0.6)) < 0.2:
                    col = "cloth_dd"
                elif a > 5.6 and abs(b - under) < 0.3:
                    col = "cloth_l"
                elif a > 7.4 and under + 0.3 < b < over - 0.4:
                    col = "red_s" if a > 8.2 else "red_d"                 # áo lót juban lộ ở cổ
                elif 3.0 < a < 6.0 and abs(b - (-0.6 + (a - 3.0) * 0.45)) < 0.18:
                    col = "cloth_d"                                       # nếp gấp
                elif 3.2 < a < 5.0 and abs(b - (bc + 0.6 + (a - 3.2) * 0.5)) < 0.16:
                    col = "cloth_d"
                # quai đeo makimono chéo ngực
                sa = 9.6 - (b / widen + 2.8) * 1.15
                if abs(a - sa) < 0.42 and a > 2.7:
                    col = "tan_l" if a - sa > 0.12 else ("tan_d" if a - sa < -0.2 else "tan")
            layer.putp(X, Y, col)
    # shuriken trên obi (công cụ nhẫn giả)
    s = add(add(hip, u, 1.8), v, -1.7 - 0.9 * turn)
    for k in range(4):
        ang = math.radians(45 + k * 90 + pose["lean"])
        tip = add(s, (math.cos(ang), math.sin(ang)), 1.25)
        side = add(s, (math.cos(ang + math.pi / 2), math.sin(ang + math.pi / 2)), 0.4)
        fill_tri(layer, s, tip, side, "metal_l")
        side2 = add(s, (math.cos(ang - math.pi / 2), math.sin(ang - math.pi / 2)), 0.4)
        fill_tri(layer, s, tip, side2, "metal")
    layer.put(s[0], s[1], "metal_dd")


def _head_origin(pose):
    """Pixel (X, Y) góc trên-trái của HEAD."""
    _, _, _, _, neck = skeleton(pose)
    X, Y = to_px(*neck)
    return X - 18, Y + 4 - (len(HEAD) - 1)


def draw_hair_spikes(layer, pose):
    """Chỏm tóc vuốt ngược bay ra sau – vẽ trên layer riêng phía sau đầu (toạ độ theo pixel của HEAD)."""
    ox, oy = _head_origin(pose)
    sway = pose["hair_sway"]

    def hp(c, r):
        return to_d(ox + c, oy + r)

    # (gốc trên, gốc dưới, ngọn) – ngọn lệch theo hair_sway (đơn vị thiết kế)
    spikes = [
        (hp(12, 1), hp(5, 7), add(hp(-10, -2), (sway, 0))),
        (hp(6, 5), hp(2, 13), add(hp(-17, 6), (sway, 0))),
        (hp(3, 11), hp(2, 19), add(hp(-14, 17), (sway, -sway / 2))),
        (hp(4, 16), hp(5, 23), add(hp(-6, 27), (sway * 0.6, 0))),
    ]
    for a, b, tip in spikes:
        fill_tri(layer, a, b, tip, "hair")
        fill_tri(layer, lerp(a, b, 0.55), b, lerp(b, tip, 0.85), "hair_s")
        line_px(layer, a, tip, "hair_w")
        line_px(layer, lerp(a, b, 0.75), lerp(b, tip, 0.7), "hair_d")


def draw_head(layer, pose):
    ox, oy = _head_origin(pose)
    face = FACES.get(pose.get("face", "calm"), FACES["calm"])
    template, eye_col = HEAD, EYE_COL
    if pose.get("turn", 0.0) >= HEAD_34_TURN:
        template, eye_col, face = HEAD_34, EYE_COL_34, face_34(face)
    eye_w = len(face[0])
    for r, row in enumerate(template):
        for c, ch in enumerate(row):
            if EYE_ROW <= r < EYE_ROW + EYE_H and eye_col <= c < eye_col + eye_w:
                fch = face[r - EYE_ROW][c - eye_col]
                if fch != ".":
                    layer.putp(ox + c, oy + r, FACE_KEYS[fch])
                    continue
            if ch == ".":
                continue
            layer.putp(ox + c, oy + r, HEAD_KEYS[ch])
    # đuôi băng trán bay theo khăn
    sway = pose["hair_sway"]
    base = math.radians(pose["scarf_angle"] + 8)
    start = to_d(ox + 11, oy + 11)
    prev = start
    for i in range(1, 6):
        p = add(start, (math.cos(base) * i * 0.9, math.sin(base) * i * 0.9 + math.sin(i + pose["scarf_phase"]) * 0.25))
        segment(layer, prev, p, 0.45, 0.32, lambda t, s, lum: "band_l" if s > 0.5 else "band")
        prev = p
    del sway


def draw_scarf(layer, pose):
    """Hai đuôi khăn đỏ – dải vải dày, thon dần, có mặt sáng / mặt tối."""
    _, u, v, _, neck = skeleton(pose)
    start = add(neck, v, -2)
    base = math.radians(pose["scarf_angle"])
    perp = (-math.sin(base), math.cos(base))
    for tail, (off, ln) in enumerate(((0.0, pose["scarf_len"]), (-1.6, pose["scarf_len"] - 3))):
        prev = add(start, (0, off))
        tones = ("red_s", "red", "red_l") if tail == 0 else ("red_d", "red_s", "red")
        for i in range(1, ln + 1):
            wave = math.sin(i * 0.7 + pose["scarf_phase"] + tail * 1.3) * pose["scarf_wave"] * min(1.0, i / 4)
            p = add(add(start, (0, off)), (math.cos(base) * i, math.sin(base) * i))
            p = add(p, perp, wave)
            k = (i - 1) / max(1, ln - 1)
            r0 = 1.05 - 0.65 * k
            r1 = 1.05 - 0.65 * (i / max(1, ln))
            segment(layer, prev, p, r0, r1,
                    lambda t, s, lum, tn=tones: tn[2] if s > 0.55 else (tn[0] if s < -0.45 else tn[1]))
            prev = p
        # mép đuôi khăn rách / tua
        line_px(layer, prev, add(prev, (math.cos(base) * 0.8, math.sin(base) * 0.8 - 0.4)), tones[0])


def leg_points(pose, near):
    hip, u, v, _, _ = skeleton(pose)
    turn = pose.get("turn", 0.0)
    root = add(hip, v, (1.0 + 0.6 * turn) if near else (-1.0 - 1.0 * turn))
    foot = pose["nf"] if near else pose["ff"]
    knee, ankle = ik(root, (foot[0], foot[1] + 1), THIGH, SHIN, +1)
    return root, knee, ankle


def draw_leg(layer, pose, near):
    root, knee, ankle = leg_points(pose, near)
    if near:
        pants = ("cloth_d", "cloth", "cloth_l")
        wraps = ("tan_d", "wrap_d", "wrap")
        tabi = ("saya", "saya_m", "saya_l")
    else:
        pants = ("cloth_dd", "cloth_d", "cloth")
        wraps = ("cloth_dd", "tan_d", "wrap_d")
        tabi = ("outline", "saya", "saya_m")

    # quần tattsuke-bakama – phồng ở đùi, bó dưới gối
    def thigh_paint(t, s, lum):
        col = tone(lum, *pants)
        if 0.35 < t < 0.75 and abs(s + 0.2 - (t - 0.35)) < 0.12:
            col = pants[0]                                  # nếp vải
        return col
    segment(layer, root, knee, 1.85, 1.35, thigh_paint)

    # xà cạp kyahan quấn chéo
    def shin_paint(t, s, lum):
        col = tone(lum, *wraps)
        if t < 0.12:
            return "tan_d" if near else "outline"           # dây buộc dưới gối
        if ((t * 6.0 + s * 0.45) % 1.0) < 0.2:
            col = wraps[0]
        return col
    segment(layer, knee, ankle, 1.3, 1.0, shin_paint)

    # tabi xẻ ngón + đế rơm waraji
    toe = (ankle[0] + 3.0, ankle[1] - 0.9)
    heel = (ankle[0] - 0.6, ankle[1] - 0.6)
    segment(layer, heel, toe, 1.0, 0.75, shaded(*tabi))
    line_px(layer, (heel[0] - 0.3, heel[1] - 0.9), (toe[0] + 0.4, toe[1] - 0.65), "straw" if near else "straw_d")
    line_px(layer, (ankle[0] + 0.4, ankle[1] - 0.2), (ankle[0] + 1.6, ankle[1] - 1.4), "straw_d")   # quai dép
    if near:
        layer.put(toe[0] - 0.6, toe[1] + 0.2, "outline")     # khe ngón tabi
        # kunai giắt đùi: bao da + cán quấn + vòng chuôi
        m = lerp(root, knee, 0.5)
        d = ((knee[0] - root[0]) / THIGH, (knee[1] - root[1]) / THIGH)
        side = (d[1], -d[0])
        holster = add(m, side, 1.3)
        segment(layer, add(holster, d, -0.9), add(holster, d, 0.9), 0.45, 0.4, shaded("tan_d", "tan", "tan_l"))
        ring = add(holster, d, -1.9)
        segment(layer, add(holster, d, -0.8), ring, 0.3, 0.3, lambda t, s, lum: "red_s" if int(t * 4) % 2 else "tan_d")
        ellipse(layer, add(ring, d, -0.45), 0.55, 0.55,
                lambda x, y, lum: "metal" if x * x + y * y > 0.25 else None)
        segment(layer, add(holster, d, 0.9), add(holster, d, 2.1), 0.32, 0.05, shaded("metal_d", "metal", "metal_l"))
        # dây buộc ngang đùi
        line_px(layer, add(m, side, -1.6), add(m, side, 1.6), "tan_d")


def arm_points(pose, near):
    _, u, v, shoulder, _ = skeleton(pose)
    turn = pose.get("turn", 0.0)
    edge = _torso_half(TORSO_LEN - 1) * (1.0 + 0.5 * turn)      # mép vai (theo bề rộng thân khi quay 3/4)
    off = (0.5 + (edge - 1.4) * turn) if near else (-1.0 - (edge - 1.6) * turn)
    root = add(shoulder, v, off)
    hand = pose["nh"] if near else pose["fh"]
    elbow, wrist = ik(root, hand, UPPER_ARM, FOREARM, pose["n_bend"] if near else pose["f_bend"])
    return root, elbow, wrist


def draw_arm(layer, pose, near):
    root, elbow, wrist = arm_points(pose, near)
    sleeve = ("cloth_d", "cloth", "cloth_l") if near else ("cloth_dd", "cloth_d", "cloth")
    plate = ("metal_dd", "metal_d", "metal") if near else ("outline", "metal_dd", "metal_d")

    def sleeve_paint(t, s, lum):
        col = tone(lum, *sleeve)
        if t > 0.86:
            col = sleeve[0]                                  # mép tay áo nhét vào tekko
        return col
    segment(layer, root, elbow, 1.45, 1.2, sleeve_paint)

    # tekko – giáp tay: các thanh thép trên nền vải, mép đỏ
    def tekko_paint(t, s, lum):
        if t < 0.1:
            return "cloth_dd"
        if t > 0.86:
            return "red_s" if near else "red_d"
        if abs(s) > 0.72:
            return "cloth_dd"
        col = tone(lum, *plate)
        if (t * 5.0) % 1.0 < 0.18:
            col = plate[0]
        return col
    segment(layer, elbow, wrist, 1.15, 1.0, tekko_paint)
    # nắm tay (găng che mu bàn tay, ngón lộ)
    d = (wrist[0] - elbow[0], wrist[1] - elbow[1])
    ln = math.hypot(*d) or 1.0
    d = (d[0] / ln, d[1] / ln)
    hand_c = add(wrist, d, 0.6)
    skin = ("skin_s", "skin", "skin_l") if near else ("skin_d", "skin_s", "skin")
    ellipse(layer, hand_c, 1.15, 1.0, lambda x, y, lum: tone(lum, *skin))
    segment(layer, add(hand_c, d, -0.9), add(hand_c, d, -0.1), 0.85, 0.75,
            shaded("cloth_dd", "cloth_d", "cloth"))


def koiguchi(pose):
    hip, u, v, _, _ = skeleton(pose)
    return add(add(hip, v, 2.0), u, 1.5)


def _tsuka(layer, a, b, r=0.62):
    """Chuôi kiếm: dây quấn hishi-maki (hoa văn thoi trắng trên nền da cá đen) + kashira vàng ở đầu."""
    def paint(t, s, lum):
        if t < 0.08:
            return "gold" if lum > 0 else "gold_d"
        k = (t * 7.0 + abs(s) * 0.5) % 1.0
        if k < 0.42:
            return "wrap_l" if lum > 0.3 else "wrap"
        return "saya" if lum < 0.2 else "saya_m"
    segment(layer, a, b, r, r, paint)


def _tsuba(layer, c, d, big=1.55):
    n = (-d[1], d[0])
    ang = math.degrees(math.atan2(n[1], n[0]))
    ellipse(layer, c, big, 0.5, lambda x, y, lum: ("gold_d" if x * x + y * y > 0.55 else
                                                   ("gold_l" if lum > 0.3 else "gold")), angle=ang)


def draw_saya(layer, pose):
    mouth = koiguchi(pose)
    d = dir_of(pose["saya_angle"])
    end = add(mouth, d, 15)

    def paint(t, s, lum):
        if t > 0.94:
            return "gold_l" if lum > 0.3 else ("gold" if lum > -0.2 else "gold_d")   # kojiri
        if t < 0.05:
            return "gold_d"                                                           # koiguchi
        if lum > 0.45 and 0.1 < t < 0.85:
            return "saya_l"                                                           # vệt bóng sơn mài
        return "saya_m" if lum > -0.1 else "saya"
    segment(layer, mouth, end, 0.85, 0.75, paint)
    # kurikata + sageo – dây buộc bao kiếm thắt nút, buông xuống
    kuri = add(add(mouth, d, 2.4), (-d[1], d[0]), -0.8)
    ellipse(layer, kuri, 0.5, 0.5, lambda x, y, lum: "saya_l" if lum > 0 else "saya")
    p1 = add(kuri, (-0.4, -1.2))
    p2 = add(kuri, (0.6, -2.4))
    segment(layer, kuri, p1, 0.3, 0.3, lambda t, s, lum: "red_l" if lum > 0.2 else "red")
    segment(layer, p1, p2, 0.3, 0.25, lambda t, s, lum: "red" if lum > 0.2 else "red_s")
    segment(layer, kuri, add(kuri, (-1.2, -1.8)), 0.25, 0.25, lambda t, s, lum: "red_s")
    if pose["sword"] == "sheathed":
        hd = dir_of(pose["saya_angle"] - 180)
        _tsuba(layer, add(mouth, hd, 0.3), hd, 1.4)
        _tsuka(layer, add(mouth, hd, 5.8), add(mouth, hd, 0.8))


def sword_points(pose):
    hand = arm_points(pose, pose["sword_hand"] == "nh")[2]
    d = dir_of(pose["sword_angle"])
    return hand, d


def draw_sword(layer, pose):
    hand, d = sword_points(pose)
    n = (-d[1], d[0])
    _tsuka(layer, add(hand, d, -3.4), add(hand, d, 1.5))
    _tsuba(layer, add(hand, d, 2.0), d)
    segment(layer, add(hand, d, 2.4), add(hand, d, 3.1), 0.5, 0.45, shaded("gold_d", "gold", "gold_l"))  # habaki
    blade0 = add(hand, d, 3.0)
    tip = add(hand, d, 3 + BLADE_LEN)
    kissaki = add(hand, d, 3 + BLADE_LEN - 1.8)
    # lưỡi: sống (mune) tối · thân · hamon · lưỡi sắc (ha) sáng; mũi kissaki vát
    poly_spine = [add(blade0, n, 0.5), add(kissaki, n, 0.45), tip, add(kissaki, n, -0.5), add(blade0, n, -0.55)]
    fill_poly(layer, poly_spine, "metal")
    line_px(layer, add(blade0, n, 0.4), add(kissaki, n, 0.35), "metal_d")
    line_px(layer, add(blade0, n, -0.4), add(kissaki, n, -0.42), "metal_l")
    line_px(layer, add(kissaki, n, -0.42), tip, "metal_l")
    # hamon gợn sóng
    for i in range(int((BLADE_LEN - 2) * SCALE)):
        t = i / SCALE
        w = -0.05 + 0.12 * math.sin(t * 2.2)
        layer.put(*add(add(blade0, d, t + 0.3), n, w), "fx_c")
    return tip


def sword_tip(pose):
    hand, d = sword_points(pose)
    return add(hand, d, 3 + BLADE_LEN)


def draw_makimono(layer, pose):
    """Cuộn mật lệnh makimono đeo chéo sau lưng: lõi gỗ, giấy, dây đỏ buộc giữa."""
    hip, u, v, shoulder, _ = skeleton(pose)
    top = add(add(shoulder, v, -3.2), u, 2.2)
    bot = add(add(hip, v, -4.6), u, 3.0)

    def paint(t, s, lum):
        if t < 0.07 or t > 0.93:
            return "tan_d" if lum < 0.2 else "tan"
        if t < 0.13 or t > 0.87:
            return "paper"
        if abs(t - 0.5) < 0.05:
            return "red" if lum > 0 else "red_s"
        return tone(lum, "tan_d", "tan", "tan_l")
    segment(layer, top, bot, 1.25, 1.25, paint, caps=False)


def render_figure(pose):
    """Ghép nhân vật theo lớp (sau → trước), mỗi lớp có viền riêng để tay/chân tách khỏi thân."""
    back = Layer()
    draw_scarf(back, pose)
    draw_makimono(back, pose)
    draw_leg(back, pose, near=False)
    if pose["draw_far_arm"]:
        draw_arm(back, pose, near=False)
    if pose["sword"] == "hand" and pose["sword_z"] == "back":
        draw_sword(back, pose)

    hair = Layer()
    draw_hair_spikes(hair, pose)

    body = Layer()
    draw_torso(body, pose)
    draw_head(body, pose)

    leg = Layer()
    draw_leg(leg, pose, near=True)

    saya = Layer()
    draw_saya(saya, pose)

    front = Layer()
    draw_arm(front, pose, near=True)

    sword = Layer()
    if pose["sword"] == "hand" and pose["sword_z"] == "front":
        draw_sword(sword, pose)

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for lay in (back, hair, body, leg, saya, front, sword):
        img.alpha_composite(outlined(lay))
    if pose["flip"]:
        img = img.transpose(Image.FLIP_LEFT_RIGHT)
        shifted = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        shifted.paste(img, (-1, 0))
        img = shifted
    return img


def ghost_of(img, alpha, dx):
    """Afterimage: silhouette tô màu lam trong suốt, dịch dx đơn vị thiết kế."""
    g = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sp = img.load()
    gp = g.load()
    rgb = PAL["ghost"]
    shift = rnd(dx * SCALE)
    for y in range(H):
        for x in range(W):
            if sp[x, y][3] > 0:
                nx = x + shift
                if 0 <= nx < W:
                    gp[nx, y] = (*rgb, alpha)
    return g


# ──────────────────────────────────────────────────────────────────────────────
# VFX (không viền – vệt chém ánh trăng), raster HD
# ──────────────────────────────────────────────────────────────────────────────
_BAYER = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))


def dithered(X, Y, strength):
    """True = bỏ pixel (X, Y) – dither Bayer 4×4 theo pixel HD, strength 1 = đặc."""
    return (_BAYER[Y % 4][X % 4] + 0.5) / 16.0 >= strength * 1.12


def _fx_put(fx, x, y, col, strength):
    X, Y = to_px(x, y)
    if not dithered(X, Y, strength):
        fx.putp(X, Y, col)


def arc_smear(fx, center, r, a_from, a_to, width, strength=1.0, ry_scale=1.0):
    """Vệt cung: đầu (a_to, phía lưỡi kiếm) dày, đuôi (a_from) mảnh dần."""
    span = abs(a_to - a_from)
    steps = max(16, int(math.radians(span) * r * SCALE * 1.6))
    for i in range(steps + 1):
        t = i / steps
        ang = math.radians(a_from + (a_to - a_from) * t)
        lw = max(1, rnd(width * SCALE * (t ** 0.8) * (0.55 + 0.45 * strength)))
        for k in range(lw):
            rr = r - k / SCALE
            x = center[0] + rr * math.cos(ang)
            y = center[1] + rr * ry_scale * math.sin(ang)
            if k < 2:
                col = "fx_w"
            elif k <= lw * 0.5:
                col = "fx_c"
            else:
                col = "fx_b"
            _fx_put(fx, x, y, col, strength * (1.0 - 0.35 * k / lw))


def line_slash(fx, p0, p1, width, strength=1.0):
    """Đường chém thẳng hình thấu kính (dày ở giữa, nhọn hai đầu)."""
    d = (p1[0] - p0[0], p1[1] - p0[1])
    ln = math.hypot(*d)
    u = (d[0] / ln, d[1] / ln)
    n = (-u[1], u[0])
    steps = int(ln * SCALE * 2)
    for i in range(steps + 1):
        t = i / steps
        c = add(p0, d, t)
        half = width * math.sin(math.pi * t) / 2
        k = -half
        while k <= half + 0.01:
            q = add(c, n, k)
            edge = abs(k) / max(half, 0.01)
            _fx_put(fx, q[0], q[1], "fx_w" if edge < 0.4 else ("fx_c" if edge < 0.8 else "fx_b"), strength)
            k += 0.5 / SCALE


def star(fx, p, size, strength=1.0):
    """Ánh loé 4 cánh (+ 4 cánh chéo ngắn) – size theo đơn vị thiết kế."""
    X0, Y0 = to_px(*p)
    arm = size * SCALE
    for i in range(arm + 1):
        k = i / max(1, arm)
        col = "fx_w" if k < 0.55 else ("fx_c" if k < 0.85 else "fx_b")
        thick = 1 if k < 0.35 else 0
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            for w in range(-thick, thick + 1):
                X = X0 + dx * i + (w if dx == 0 else 0)
                Y = Y0 + dy * i + (w if dy == 0 else 0)
                if not dithered(X, Y, strength):
                    fx.putp(X, Y, col)
    diag = max(1, arm // 2)
    for i in range(1, diag + 1):
        col = "fx_c" if i < diag * 0.7 else "fx_b"
        for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            if not dithered(X0 + dx * i, Y0 + dy * i, strength):
                fx.putp(X0 + dx * i, Y0 + dy * i, col)


def dust(fx, p, r, strength=1.0):
    """Cụm bụi: 3 búi tròn dẹt, mặt trên sáng."""
    puffs = ((0.0, 0.35, 1.0), (-r * 0.7, 0.15, 0.7), (r * 0.75, 0.1, 0.65))
    for ox, oy, k in puffs:
        c = (p[0] + ox, p[1] + oy * r)
        rr = r * k
        X0, X1, Y0, Y1 = _px_box((c,), rr + 0.5)
        for Y in range(Y0, Y1 + 1):
            for X in range(X0, X1 + 1):
                q = to_d(X, Y)
                lx = (q[0] - c[0]) / rr
                ly = (q[1] - c[1]) / (rr * 0.62)
                if lx * lx + ly * ly > 1.0 or q[1] < -0.01:
                    continue
                lum = lx * LIGHT[0] + ly * LIGHT[1]
                col = "dust_l" if lum > 0.45 else ("dust" if lum > -0.25 else "dust_d")
                if not dithered(X, Y, strength):
                    fx.putp(X, Y, col)


def speed_lines(fx, x0, x1, ys, strength=1.0):
    for i, y in enumerate(ys):
        a = x0 + (i % 3) * 4
        X0, Yp = to_px(a, y)
        X1, _ = to_px(x1, y)
        for X in range(X0, X1):
            k = (X - X0) / max(1, X1 - X0)
            if not dithered(X, Yp, strength * (0.35 + 0.65 * k)):
                fx.putp(X, Yp, "fx_c" if k > 0.6 else "fx_b")


# ──────────────────────────────────────────────────────────────────────────────
# Animations
# ──────────────────────────────────────────────────────────────────────────────
def frame(pose, fx=None, ghosts=()):
    """Một frame = nhân vật + afterimage (phía sau) + VFX (phía trước)."""
    fig = render_figure(pose)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for gpose, dx, alpha in ghosts:
        img.alpha_composite(ghost_of(render_figure(gpose), alpha, dx))
    img.alpha_composite(fig)
    if fx is not None:
        layer = Layer()
        fx(layer, pose)
        img.alpha_composite(layer.img)
    return img


def shoulder_of(pose):
    return skeleton(pose)[3]


def tip_radius(pose):
    s = shoulder_of(pose)
    t = sword_tip(pose)
    return math.hypot(t[0] - s[0], t[1] - s[1])


def chudan(**kw):
    """Thế trung đoạn – thế kết thúc chung của đòn 1–4, nối sang đòn kế tiếp."""
    base = dict(hip=(1, 13), lean=6, nf=(5, 0), ff=(-4, 0), nh=(6, 15), fh=(5, 15),
                sword="hand", sword_angle=28, saya_angle=205, face="focus", turn=0.5)
    base.update(kw)
    return P(**base)




def idle_pose(bob=0, phase=0.0, **kw):
    """Thế đứng chờ 3/4: ngực quay ra camera, đầu nghiêng 3/4 vẫn nhìn về hướng đi, tay trái đặt lên chuôi kiếm."""
    base = dict(turn=0.8, lean=2, hip=(0, 13 - bob), nf=(5, 0), ff=(-4, 0),
                nh=(5.5, 14.5 - bob), fh=(-6, 9 - bob), n_bend=-1, f_bend=-1,
                scarf_phase=phase, scarf_wave=1.2)
    base.update(kw)
    return P(**base)


def anim_idle():
    """Thở chậm (thân hạ 1 đơn vị rồi lên), khăn & tóc phất phơ, chớp mắt ở frame 4."""
    frames = []
    for i in range(6):
        frames.append(frame(idle_pose(
            bob=(0, 0, 1, 1, 1, 0)[i], phase=i * (2 * math.pi / 6),
            hair_sway=(0, 0, 1, 1, 0, 0)[i], face="blink" if i == 4 else "calm",
        )))
    return frames


def anim_sheathe():
    """Nōtō – tra kiếm vào bao khi combo hết hạn ở đòn 1–4."""
    poses = [
        chudan(sword_angle=-15, nh=(6, 13), fh=(5, 13)),
        chudan(lean=4, nh=(2, 15), fh=(-1, 13), sword_angle=196, sword_hand="nh"),
        idle_pose(turn=0.45, nh=(4, 15), fh=(-4, 10), scarf_phase=1.0, face="focus"),
        idle_pose(scarf_phase=2.0),
    ]

    def glint(fx, pose):
        star(fx, add(koiguchi(pose), (1, 1)), 2)

    return [frame(poses[0]), frame(poses[1]), frame(poses[2], glint), frame(poses[3])]


def anim_attack1():
    """Đòn 1 – Kesa-giri (袈裟斬り): rút kiếm, chém chéo từ vai xuống. Đơn giản, nhanh."""
    raise_ = P(face="focus", hip=(0, 12), lean=-4, nf=(5, 0), ff=(-4, 0), nh=(2, 23), fh=(1, 22),
               sword="hand", sword_angle=110, scarf_angle=200)
    wind = P(face="focus", hip=(-1, 12), lean=-8, nf=(5, 0), ff=(-4, 0), nh=(-1, 26), fh=(-2, 25),
             sword="hand", sword_angle=140, n_bend=1, f_bend=1, scarf_angle=210)
    mid = P(face="fierce", hip=(1, 12), lean=8, nf=(7, 0), ff=(-4, 0), nh=(7, 21), fh=(6, 21),
            sword="hand", sword_angle=35, scarf_angle=195)
    hit = P(face="fierce", hip=(2, 11), lean=18, nf=(9, 0), ff=(-4, 0), nh=(10, 13), fh=(9, 13),
            sword="hand", sword_angle=-40, scarf_angle=185, scarf_wave=1.6)
    follow = P(face="fierce", hip=(2, 11), lean=20, nf=(9, 0), ff=(-4, 0), nh=(8, 10), fh=(7, 10),
               sword="hand", sword_angle=-70, scarf_angle=195)
    settle = chudan(face="focus", hip=(2, 12), lean=10, nf=(8, 0), nh=(7, 13), fh=(6, 13), sword_angle=-15)
    ready = chudan(hip=(2, 13), nf=(7, 0))

    def smear(a_from, a_to, width, strength):
        def fx(layer, pose):
            arc_smear(layer, shoulder_of(pose), tip_radius(pose), a_from, a_to, width, strength)
        return fx

    return [
        frame(raise_),
        frame(wind),
        frame(mid, smear(140, 35, 5, 1.0)),
        frame(hit, smear(140, -40, 7, 1.0)),
        frame(follow, smear(110, -70, 6, 0.6)),
        frame(settle, smear(60, -60, 3, 0.25)),
        frame(ready),
    ]


def anim_attack2():
    """Đòn 2 – Kiri-age (斬り上げ): hạ thấp người, bước tới, chém hất ngược từ dưới lên."""
    drop = P(face="focus", hip=(0, 11), lean=16, nf=(6, 0), ff=(-5, 0), nh=(-1, 9), fh=(-2, 9),
             sword="hand", sword_angle=205, sword_z="back", n_bend=1, f_bend=1, scarf_angle=200)
    rise = P(face="fierce", hip=(2, 11), lean=12, nf=(8, 0), ff=(-5, 0), nh=(6, 10), fh=(5, 10),
             sword="hand", sword_angle=-55, scarf_angle=190)
    hit = P(face="fierce", hip=(3, 14), lean=-6, nf=(9, 1), ff=(-3, 0), nh=(8, 23), fh=(7, 23),
            sword="hand", sword_angle=62, scarf_angle=230, scarf_wave=1.6)
    follow = P(face="fierce", hip=(3, 14), lean=-8, nf=(8, 0), ff=(-3, 0), nh=(5, 27), fh=(4, 27),
               sword="hand", sword_angle=98, n_bend=1, f_bend=1, scarf_angle=225)
    settle = P(face="focus", hip=(3, 13), lean=-3, nf=(8, 0), ff=(-3, 0), nh=(5, 23), fh=(4, 23),
               sword="hand", sword_angle=110, n_bend=1, f_bend=1, scarf_angle=215)
    ready = chudan(hip=(3, 13), nf=(8, 0), ff=(-3, 0))

    def smear(a_from, a_to, width, strength):
        def fx(layer, pose):
            arc_smear(layer, shoulder_of(pose), tip_radius(pose), a_from, a_to, width, strength)
        return fx

    def dust_kick(layer, pose):
        dust(layer, (-6, 0), 3, 0.6)

    return [
        frame(drop),
        frame(rise, lambda l, p: (smear(210, 305, 5, 1.0)(l, p), dust_kick(l, p))),
        frame(hit, smear(220, 422, 7, 1.0)),
        frame(follow, smear(280, 458, 6, 0.6)),
        frame(settle, smear(380, 470, 3, 0.25)),
        frame(ready),
    ]


def anim_attack3():
    """Đòn 3 – Yoko-ichimonji (横一文字): xoay người một vòng, chém ngang 2 lần (2 hit)."""
    wind = P(face="focus", hip=(0, 12), lean=10, nf=(6, 0), ff=(-5, 0), nh=(-4, 15), fh=(-5, 15),
             sword="hand", sword_angle=178, sword_z="back", n_bend=1, f_bend=1, scarf_angle=200)
    cut1 = P(face="fierce", hip=(1, 12), lean=12, nf=(6, 0), ff=(-5, 0), nh=(9, 17), fh=(8, 17),
             sword="hand", sword_angle=2, scarf_angle=175, scarf_wave=1.8)
    spin = P(face="fierce", hip=(1, 12), lean=8, nf=(5, 0), ff=(-4, 0), nh=(7, 17), fh=(6, 17),
             sword="hand", sword_angle=-4, flip=True, scarf_angle=200)
    cut2 = P(face="fierce", hip=(3, 12), lean=14, nf=(9, 0), ff=(-4, 0), nh=(10, 16), fh=(9, 16),
             sword="hand", sword_angle=-4, scarf_angle=172, scarf_wave=2.0)
    wrap = P(face="focus", hip=(3, 12), lean=10, nf=(9, 0), ff=(-4, 0), nh=(0, 17), fh=(-1, 17),
             sword="hand", sword_angle=168, sword_z="back", n_bend=1, f_bend=1, scarf_angle=190)
    ready = chudan(hip=(3, 13), nf=(8, 0), ff=(-3, 0))

    def ring(front_from, front_to, width, strength):
        def fx(layer, pose):
            c = (pose["hip"][0], 18)
            arc_smear(layer, c, 26, front_from, front_to, width, strength, ry_scale=0.22)
        return fx

    return [
        frame(wind),
        frame(cut1, ring(180, 360, 4, 1.0)),
        frame(spin, ring(0, 200, 3, 0.6)),
        frame(cut2, ring(190, 370, 5, 1.0)),
        frame(wrap, ring(250, 400, 4, 0.5)),
        frame(ready, ring(330, 380, 2, 0.25)),
    ]


def anim_attack4():
    """Đòn 4 – Kabuto-wari (兜割り): bật nhảy ngắn, bổ thẳng xuống, kiếm cắm đất tung bụi."""
    crouch = P(face="focus", hip=(0, 10), lean=16, nf=(5, 0), ff=(-4, 0), nh=(3, 20), fh=(2, 20),
               sword="hand", sword_angle=118, scarf_angle=205)
    hop = P(face="focus", hip=(1, 18), lean=-6, nf=(5, 6), ff=(-3, 5), nh=(1, 32), fh=(0, 32),
            sword="hand", sword_angle=100, n_bend=1, f_bend=1, scarf_angle=245, scarf_wave=1.4)
    peak = P(face="focus", hip=(2, 20), lean=-12, nf=(6, 10), ff=(-2, 8), nh=(-1, 33), fh=(-2, 33),
             sword="hand", sword_angle=150, n_bend=1, f_bend=1, scarf_angle=230)
    down = P(face="fierce", hip=(3, 15), lean=12, nf=(8, 4), ff=(-3, 3), nh=(10, 22), fh=(9, 22),
             sword="hand", sword_angle=18, scarf_angle=110, scarf_wave=1.2)
    impact = P(face="fierce", hip=(4, 9), lean=26, nf=(11, 0), ff=(-4, 0), nh=(12, 9), fh=(11, 9),
               sword="hand", sword_angle=-80, scarf_angle=120, scarf_wave=0.8)
    hold = P(face="fierce", hip=(4, 9), lean=26, nf=(11, 0), ff=(-4, 0), nh=(12, 9), fh=(11, 9),
             sword="hand", sword_angle=-80, scarf_angle=170, scarf_wave=1.0)
    rise = chudan(hip=(4, 12), lean=12, nf=(10, 0), ff=(-4, 0), nh=(9, 12), fh=(8, 12),
                  sword_angle=-30)
    ready = chudan(hip=(4, 13), nf=(9, 0), ff=(-3, 0))

    def smear(a_from, a_to, width, strength):
        def fx(layer, pose):
            arc_smear(layer, shoulder_of(pose), tip_radius(pose), a_from, a_to, width, strength)
        return fx

    def ground_hit(r, strength, spark=True):
        def fx(layer, pose):
            tip = sword_tip(pose)
            gx = tip[0]
            if spark:
                star(layer, (gx, 2), 4, strength)
                line_slash(layer, (gx - 1, 0), (gx + 1, 14), 3, strength)
            dust(layer, (gx - 5 - r, 0), r, strength)
            dust(layer, (gx + 5 + r, 0), r, strength)
        return fx

    return [
        frame(crouch, lambda l, p: dust(l, (0, 0), 2, 0.5)),
        frame(hop),
        frame(peak),
        frame(down, smear(150, 18, 6, 1.0)),
        frame(impact, lambda l, p: (smear(150, -80, 8, 1.0)(l, p), ground_hit(3, 1.0)(l, p))),
        frame(hold, lambda l, p: (smear(60, -80, 4, 0.5)(l, p), ground_hit(5, 0.7, spark=False)(l, p))),
        frame(rise, ground_hit(7, 0.3, spark=False)),
        frame(ready),
    ]


# Đòn 5 – các vệt chém đan chéo. Toạ độ tính từ chân nhân vật lúc dừng lướt (frame "skid") → cùng pivot với body.
SENKO_HIT_C = (-30, 17)  # tâm vệt chém – nơi đối thủ vừa bị lướt qua
# Không đối xứng tâm: các nhát lệch nhau, dài ngắn khác nhau → cảm giác "nhiều nhát cùng lúc"
# (Bản HD: x thu về quanh tâm -30 ×0.75 để vừa frame 256 px = ±42.7 đơn vị thiết kế.)
_SENKO_RAW = [
    ((-44, 7), (-17, 27)),
    ((-41, 30), (-20, 4)),
    ((-47, 19), (-13, 15)),
    ((-35, 2), (-27, 33)),
    ((-45, 25), (-24, 12)),
    ((-30, 29), (-14, 9)),
]
SENKO_SLASHES = [tuple((SENKO_HIT_C[0] + (x - SENKO_HIT_C[0]) * 0.75, y) for x, y in seg) for seg in _SENKO_RAW]
# Frame của Attack5 mà vệt chém xuất hiện → event SlashVfxSpawn (prefab VFX tách khỏi nhân vật, đứng yên trong world).
SENKO_SLASH_SPAWN_FRAME = 4


def senko_burst(count, width, strength, flash=False, sparks=()):
    def fx(layer, pose=None):
        for a, b in SENKO_SLASHES[:count]:
            line_slash(layer, a, b, width, strength)
        if flash:
            star(layer, SENKO_HIT_C, 6, 1.0)
        for p, s in sparks:
            star(layer, p, s, strength)
    return fx


def anim_attack5():
    """
    Đòn 5 – Senkō Rengiri (閃光連斬, "Liên trảm chớp loé"): tra kiếm thủ thế iai, lướt xuyên qua
    đối thủ, để lại nhiều vệt chém đan chéo phía sau rồi nổ tung khi tra kiếm "cạch".
    Nhân vật kết thúc ở PHÍA TRƯỚC vị trí cũ → lợi thế vị trí (vượt qua kẻ địch / áp sát nhóm kế).
    Sheet này CHỈ có nhân vật (+ afterimage, bụi, ánh loé ở tsuba – những thứ đi theo người). Các vệt chém
    nằm ở sheet riêng <c>VFX_SenkoSlash</c> (xem anim_senko_slash) – spawn thành prefab ở frame
    SENKO_SLASH_SPAWN_FRAME và đứng yên tại chỗ cho tới khi tan, kể cả khi nhân vật đã đi chỗ khác.
    """
    iai = P(face="focus", hip=(-1, 10), lean=22, nf=(7, 0), ff=(-6, 0), nh=(5, 13), fh=(1, 11),
            scarf_angle=200, saya_angle=195)
    coil = P(face="focus", hip=(-2, 9), lean=28, nf=(7, 0), ff=(-7, 0), nh=(4, 12), fh=(1, 10),
             scarf_angle=190, saya_angle=190, scarf_wave=0.6)
    dash = P(face="fierce", hip=(4, 10), lean=52, nf=(11, 1), ff=(-9, 3), nh=(5, 12), fh=(4, 12),
             sword="hand", sword_angle=186, sword_z="back", n_bend=1, f_bend=1,
             scarf_angle=178, scarf_wave=0.5, scarf_len=15, hair_sway=-2, saya_angle=188)
    dash2 = dict(dash)
    dash2.update(scarf_phase=1.5, nf=(12, 2), ff=(-8, 2))
    skid = P(face="fierce", hip=(2, 11), lean=30, nf=(10, 0), ff=(-6, 0), nh=(-2, 12), fh=(-3, 12),
             sword="hand", sword_angle=200, sword_z="back", n_bend=1, f_bend=1,
             scarf_angle=172, scarf_wave=1.2, scarf_len=14, saya_angle=195)
    zanshin = P(face="focus", hip=(1, 12), lean=14, nf=(8, 0), ff=(-5, 0), nh=(3, 15), fh=(0, 14),
                sword="hand", sword_angle=198, n_bend=1, f_bend=1, scarf_angle=185, saya_angle=198)
    click = P(face="calm", turn=0.3, hip=(1, 13), lean=6, nf=(7, 0), ff=(-4, 0), nh=(5, 15),
              scarf_angle=200, scarf_wave=1.2)
    fade = P(face="calm", turn=0.55, hip=(1, 13), lean=4, nf=(6, 0), ff=(-3, 0), nh=(5, 15),
             scarf_angle=205, scarf_phase=1.0)
    rest = P(face="calm", turn=0.8, hip=(1, 13), lean=4, nf=(5, 0), ff=(-3, 0), scarf_phase=2.0)

    def glint(size):
        def fx(layer, pose):
            star(layer, add(koiguchi(pose), (1, 1)), size)
        return fx

    def dash_fx(streak_strength, n_lines):
        def fx(layer, pose):
            line_slash(layer, (-41, 15), (2, 15), 3, streak_strength)
            speed_lines(layer, -41, -6, [6, 10, 22, 26][:n_lines], 0.8)
            dust(layer, (-12, 0), 3, 0.6)
        return fx

    ghost_pose = dict(dash)
    return [
        frame(iai, glint(2)),
        frame(coil, lambda l, p: (glint(4)(l, p), dust(l, (-9, 0), 2, 0.7))),
        frame(dash, dash_fx(1.0, 4), ghosts=[(ghost_pose, -14, 150), (iai, -18, 90), (coil, -23, 50)]),
        frame(dash2, dash_fx(0.8, 3), ghosts=[(ghost_pose, -12, 120), (ghost_pose, -24, 70)]),
        frame(skid, lambda l, p: dust(l, (-4, 0), 3, 0.8), ghosts=[(skid, -8, 90)]),
        frame(zanshin),
        frame(click, glint(2)),
        frame(fade),
        frame(rest),
    ]


def anim_senko_slash():
    """
    VFX vệt chém của đòn 5, tách khỏi nhân vật. Frame i ứng với frame SENKO_SLASH_SPAWN_FRAME + i của Attack5
    (cùng canvas 96×64, cùng pivot chân) → spawn tại chân nhân vật thì khớp từng pixel với bản bake cũ.
    Frame 2 = "cạch": các vệt nổ (cue → sát thương FinisherBurst).
    """
    def vfx(fx):
        layer = Layer()
        fx(layer)
        return layer.img

    return [
        vfx(senko_burst(2, 3, 1.0)),
        vfx(senko_burst(5, 3, 1.0)),
        vfx(senko_burst(6, 4, 1.0, flash=True, sparks=[((-37, 26), 2), ((-22, 8), 2), ((-33, 6), 1)])),
        vfx(senko_burst(6, 3, 0.45, sparks=[((-40, 30), 1), ((-19, 4), 1)])),
        vfx(senko_burst(6, 2, 0.2)),
    ]


# ── Di chuyển (Run · Jump · DoubleJump · Fall · Dash) & trạng thái (Hurt · Death) ──
# Kiếm luôn trong vỏ (trừ khi chém), tay áp sát chuôi để đọc rõ dáng nhẫn giả.
def anim_run():
    """Chạy kiểu nhẫn giả: thân đổ về trước, tay vung ra sau, khăn & tóc dạt thẳng phía sau."""
    frames = []
    n = 8
    for i in range(n):
        t = i * 2 * math.pi / n

        def foot(phase):
            x = 6.5 * math.cos(phase)
            lift = max(0.0, math.sin(phase)) * 4.0     # nhấc chân khi đưa về trước
            return (x, lift)

        bob = 1 if i % 4 in (1, 3) else 0
        swing = math.cos(t) * 1.5
        frames.append(frame(P(
            hip=(1, 12 - bob), lean=20,
            nf=foot(t), ff=foot(t + math.pi),
            nh=(-6 + swing, 10 - bob), fh=(-7 - swing, 11 - bob), n_bend=1, f_bend=1,
            scarf_angle=184, scarf_wave=1.4, scarf_len=14, scarf_phase=t,
            hair_sway=-1 - (i % 2), saya_angle=196, face="focus", turn=0.15,
        ), (lambda l, p: dust(l, (-7, 0), 2, 0.5)) if i in (2, 6) else None))
    return frames


def anim_jump():
    """Bật nhảy: duỗi người lên, chân thu dần, khăn rủ xuống phía sau."""
    launch = P(face="focus", turn=0.3, hip=(0, 13), lean=6, nf=(3, 2), ff=(-4, 0), nh=(4, 18), fh=(-3, 10),
               scarf_angle=230, scarf_wave=0.8, hair_sway=-1)
    rise = P(face="calm", turn=0.5, hip=(0, 14), lean=2, nf=(3, 5), ff=(-3, 3), nh=(5, 17), fh=(-4, 12),
             scarf_angle=245, scarf_wave=1.0, hair_sway=-1, saya_angle=210)
    tuck = P(face="calm", turn=0.5, hip=(0, 14), lean=4, nf=(4, 7), ff=(-2, 5), nh=(5, 16), fh=(-4, 13),
             scarf_angle=240, scarf_wave=1.2, scarf_phase=1.0, saya_angle=212)
    return [frame(launch, lambda l, p: dust(l, (0, 0), 3, 0.6)), frame(rise), frame(tuck)]


def _tucked(phase):
    return P(face="focus", hip=(0, 15), lean=10, nf=(5, 9), ff=(2, 7), nh=(6, 12), fh=(3, 11),
             scarf_angle=200, scarf_wave=1.4, scarf_phase=phase, saya_angle=215)


def _rotated(img, angle):
    """Xoay frame quanh hông (lộn nhào). Bội số 90° nên không vỡ pixel."""
    return img.rotate(angle, resample=Image.NEAREST, center=(CX, H - 1 - 17 * SCALE))


def anim_double_jump():
    """Lộn nhào một vòng trên không, vòng gió dưới chân ở frame đầu."""
    puff = frame(_tucked(0.0), lambda l, p: (arc_smear(l, (0, 4), 7, 200, 340, 2, 0.6, ry_scale=0.35),
                                             dust(l, (0, 0), 2, 0.3)))
    frames = [puff]
    for k, angle in enumerate((-90, -180, -270)):
        frames.append(_rotated(frame(_tucked(1.0 + k)), angle))
    frames.append(frame(P(hip=(0, 14), lean=4, nf=(4, 5), ff=(-2, 4), nh=(5, 16), fh=(-4, 12), turn=0.5,
                          scarf_angle=215, scarf_wave=1.2, saya_angle=210)))
    return frames


def anim_fall():
    """Rơi: tay mở cân bằng, khăn & tóc bị gió hất ngược lên."""
    frames = []
    for i in range(2):
        frames.append(frame(P(
            hip=(0, 13), lean=0, nf=(3, 3 - i), ff=(-3, 1), nh=(6, 20 + i), fh=(-5, 18 - i), turn=0.5,
            face="focus",
            n_bend=1, f_bend=-1, scarf_angle=120 + i * 8, scarf_wave=1.6, scarf_phase=i * 1.8,
            hair_sway=1, saya_angle=215,
        )))
    return frames


def anim_dash():
    """
    Dash — "Kage-bashiri" (影走り, chạy bóng): bật thấp người, lao ngang với kiếm trong vỏ,
    để lại afterimage lam + vệt gió (CLAUDE.md 1.2: thoắt ẩn thoắt hiện, có afterimage khi Dash).
    Frame 1–3 lặp lại được trong pha lướt; frame 4 là phanh trượt khi Dash kết thúc.
    """
    kick = P(face="focus", hip=(-1, 10), lean=34, nf=(6, 0), ff=(-7, 0), nh=(-5, 10), fh=(-6, 9),
             n_bend=1, f_bend=1, scarf_angle=190, scarf_wave=0.8, hair_sway=-1, saya_angle=192)

    def streak(phase, near_foot, far_foot):
        return P(face="fierce", hip=(2, 9), lean=56, nf=near_foot, ff=far_foot, nh=(-7, 10), fh=(-8, 8),
                 n_bend=1, f_bend=1, scarf_angle=178, scarf_wave=0.5, scarf_len=16,
                 scarf_phase=phase, hair_sway=-3, saya_angle=186)

    s1 = streak(0.0, (10, 1), (-10, 3))
    s2 = streak(1.6, (11, 2), (-9, 2))
    s3 = streak(3.2, (10, 1), (-10, 3))
    skid = P(face="focus", hip=(1, 10), lean=24, nf=(8, 0), ff=(-6, 0), nh=(-3, 11), fh=(-5, 10),
             n_bend=1, f_bend=1, scarf_angle=172, scarf_wave=1.4, scarf_len=14, hair_sway=-2,
             saya_angle=194)

    def wind(strength, n_lines):
        def fx(layer, pose):
            speed_lines(layer, -40, -10, [5, 11, 19, 25][:n_lines], strength)
        return fx

    return [
        frame(kick, lambda l, p: dust(l, (-6, 0), 3, 0.8)),
        frame(s1, wind(1.0, 4), ghosts=[(kick, -24, 60), (s1, -13, 110)]),
        frame(s2, wind(0.9, 4), ghosts=[(s1, -30, 35), (s1, -20, 60), (s2, -11, 100)]),
        frame(s3, wind(0.7, 3), ghosts=[(s2, -22, 45), (s3, -11, 85)]),
        frame(skid, lambda l, p: (dust(l, (-4, 0), 3, 0.8), dust(l, (6, 0), 2, 0.5)),
              ghosts=[(skid, -9, 50)]),
    ]


def anim_hurt():
    """Trúng đòn: giật ngửa ra sau, khăn hất về trước."""
    recoil = P(face="pain", turn=0.5, hip=(-2, 12), lean=-18, nf=(4, 0), ff=(-5, 0), nh=(6, 20), fh=(1, 19),
               n_bend=1, f_bend=1, scarf_angle=20, scarf_wave=1.6, hair_sway=2, saya_angle=220)
    stagger = P(face="pain", turn=0.5, hip=(-2, 12), lean=-10, nf=(3, 0), ff=(-5, 0), nh=(4, 16), fh=(0, 14),
                scarf_angle=60, scarf_wave=1.4, hair_sway=1, saya_angle=212)
    recover = P(face="focus", turn=0.5, hip=(-1, 13), lean=2, nf=(4, 0), ff=(-4, 0), nh=(5, 15),
                scarf_angle=170, scarf_wave=1.2)

    def hit_flash(layer, pose):
        star(layer, (5, 19), 4)

    return [frame(recoil, hit_flash), frame(stagger), frame(recover)]


def anim_death():
    """Gục ngã: giật ngửa → khuỵu gối → đổ sấp về trước, khăn rủ xuống đất."""
    recoil = P(face="pain", turn=0.5, hip=(-2, 12), lean=-18, nf=(4, 0), ff=(-5, 0), nh=(6, 20), fh=(1, 19),
               n_bend=1, f_bend=1, scarf_angle=20, scarf_wave=1.6, hair_sway=2, saya_angle=220)
    kneel = P(face="pain", turn=0.6, hip=(-1, 7), lean=20, nf=(5, 0), ff=(-6, 0), nh=(5, 6), fh=(3, 5),
              scarf_angle=200, scarf_wave=0.8, saya_angle=200)
    slump = P(face="ko", hip=(-1, 6), lean=48, nf=(6, 0), ff=(-6, 0), nh=(9, 2), fh=(8, 1),
              scarf_angle=230, scarf_wave=0.6, saya_angle=190)
    # Nằm sấp: dựng thế đứng duỗi thẳng rồi xoay 90° theo chiều kim đồng hồ (mặt úp xuống đất).
    prone = P(face="ko", hip=(0, 13), lean=0, nf=(1, 0), ff=(-1, 0), nh=(4, 21), fh=(3, 20),
              n_bend=1, f_bend=1, scarf_angle=245, scarf_wave=0.6, scarf_len=10, saya_angle=262,
              hair_sway=4)
    prone_still = dict(prone)
    prone_still.update(scarf_angle=252, scarf_wave=0.2, scarf_phase=1.5)

    def lying(pose, fx=None):
        img = frame(pose).rotate(-90, resample=Image.NEAREST, center=(CX, H - 1))
        left, top, right, bottom = img.getbbox()
        laid = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        laid.paste(img, (CX - (left + right) // 2, H - bottom))   # căn giữa pivot, nằm trên mặt đất
        if fx is not None:
            layer = Layer()
            fx(layer, pose)
            laid.alpha_composite(layer.img)
        return laid

    return [
        frame(recoil, lambda l, p: star(l, (5, 19), 4)),
        frame(kneel),
        frame(slump, lambda l, p: dust(l, (6, 0), 2, 0.5)),
        lying(prone, lambda l, p: (dust(l, (-14, 0), 3, 0.6), dust(l, (14, 0), 3, 0.6))),
        lying(prone_still, lambda l, p: (dust(l, (-17, 0), 2, 0.25), dust(l, (17, 0), 2, 0.25))),
        lying(prone_still),
    ]


# ── Bám mép (Ledge Grab / Hang / Climb) ──────────────────────────────────────
# Toạ độ local của 3 clip này: pivot (0, 0) = chân collider khi đang treo. Mép đá nằm ở
# (LEDGE_FACE_X, LEDGE_TOP_Y): tường chiếm x >= LEDGE_FACE_X, mặt trên là hàng y = LEDGE_TOP_Y - 1,
# tay bám ngay trên mặt đó. PlayerController đặt nhân vật theo đúng 2 số này (LedgeHandHeightPixels,
# collider rộng 12 px → mặt tường cách tâm 6 px) — đổi ở đây thì đổi cả hằng số bên C#.
LEDGE_FACE_X = 6
LEDGE_TOP_Y = 32
# Frame cuối của LedgeClimb: chân đứng trên mép, cách mặt tường CLIMB_END_X - LEDGE_FACE_X px.
# Hết clip, script dời collider tới đúng chỗ này rồi phát Idle (LedgeClimbForwardPixels bên C#).
CLIMB_END_X = 14


def _hang(bob=0, phase=0.0, **kw):
    """
    Treo mình kiểu nhẫn giả: hai tay bám chắc mép (tay không xê dịch), thân thả lỏng sát tường,
    hai bàn chân tì vào vách đá. Chỉ khăn & tóc chuyển động — thân không lắc qua lại.
    """
    base = dict(hip=(1, 15 - bob), lean=-6, nf=(2, 6 - bob), ff=(0, 9 - bob),
                nh=(LEDGE_FACE_X, LEDGE_TOP_Y), fh=(LEDGE_FACE_X - 2, LEDGE_TOP_Y),
                n_bend=-1, f_bend=-1, scarf_angle=258, scarf_wave=0.6, scarf_phase=phase, face="focus",
                scarf_len=11, hair_sway=0, saya_angle=236)
    base.update(kw)
    return P(**base)


def anim_ledge_grab():
    """Chộp mép khi đang rơi: tay duỗi căng theo đà → co tay hãm lại → bàn chân tì vào vách → treo yên."""
    catch = _hang(face="strain", hip=(1, 13), lean=-2, nf=(2, 0), ff=(0, 1), scarf_angle=115, scarf_wave=1.2,
                  hair_sway=1, saya_angle=222)
    brace = _hang(face="strain", hip=(1, 16), lean=-4, nf=(2, 4), ff=(0, 6), scarf_angle=170, scarf_wave=1.0,
                  phase=0.8, saya_angle=230)
    settle = _hang(bob=1, phase=1.6, scarf_angle=230, scarf_wave=0.8)

    def grip_dust(layer, pose):
        dust(layer, (LEDGE_FACE_X + 3, LEDGE_TOP_Y), 2, 0.25)

    return [frame(catch, grip_dust), frame(brace), frame(settle), frame(_hang(phase=2.4))]


def anim_ledge_hang():
    """Treo chờ (loop): thở nhẹ — thân hạ 1 px rồi lên lại, khăn & tóc phất phơ trong gió."""
    bobs = (0, 0, 0, 1, 1, 0)
    return [frame(_hang(bob=bobs[i], phase=i * (2 * math.pi / 6), hair_sway=(0, 0, 1, 1, 0, 0)[i]))
            for i in range(6)]


def anim_ledge_climb():
    """Đu người lên mép: co tay kéo người, chân đạp vách → tì khuỷu, gác gối → bò qua mép → ngồi thụp trên mặt đá."""
    top = LEDGE_TOP_Y
    face = LEDGE_FACE_X
    pull = _hang(face="strain", hip=(1, 18), lean=-2, nf=(2, 9), ff=(0, 6), n_bend=1, f_bend=1, scarf_angle=250, phase=0.5)
    heave = P(face="strain", hip=(2, 22), lean=10, nf=(3, 13), ff=(1, 8), nh=(face + 1, top), fh=(face - 1, top),
              n_bend=1, f_bend=1, scarf_angle=235, scarf_wave=0.8, saya_angle=228)
    mantle = P(face="strain", hip=(4, 26), lean=30, nf=(3, 18), ff=(1, 12), nh=(11, top), fh=(9, top),
               n_bend=1, f_bend=1, scarf_angle=215, scarf_wave=1.0, saya_angle=215, hair_sway=-1)
    knee = P(face="strain", hip=(8, 31), lean=36, nf=(10, top), ff=(3, 22), nh=(14, top), fh=(12, top),
             n_bend=1, f_bend=1, scarf_angle=200, scarf_wave=1.0, saya_angle=205, hair_sway=-1)
    over = P(face="focus", hip=(11, 36), lean=26, nf=(13, top), ff=(8, top), nh=(16, top + 3), fh=(13, top + 2),
             n_bend=1, f_bend=1, scarf_angle=195, scarf_wave=1.0, scarf_phase=1.0, saya_angle=200)
    crouch = P(face="focus", turn=0.5, hip=(CLIMB_END_X, top + 8), lean=12, nf=(CLIMB_END_X + 3, top), ff=(CLIMB_END_X - 3, top),
               nh=(CLIMB_END_X + 5, top + 10), fh=(CLIMB_END_X + 1, top + 8),
               scarf_angle=200, scarf_wave=1.0, scarf_phase=2.0, saya_angle=200)
    rise = P(face="calm", turn=0.7, hip=(CLIMB_END_X, top + 10), lean=8, nf=(CLIMB_END_X + 3, top), ff=(CLIMB_END_X - 3, top),
             nh=(CLIMB_END_X + 5, top + 13), fh=(CLIMB_END_X, top + 9),
             scarf_angle=205, scarf_wave=0.9, scarf_phase=2.8, saya_angle=202)

    def scuff(layer, pose):
        dust(layer, (CLIMB_END_X - 6, top), 2, 0.4)

    return [frame(pull), frame(heave), frame(mantle), frame(knee), frame(over, scuff), frame(crouch), frame(rise)]


# Timing (ms / frame) + Animation Events theo index frame.
# Event: HitboxOpen(int comboStep) · HitboxClose · ComboWindowOpen · LungeStart · LungeEnd · SlashVfxSpawn · AttackEnd
ANIMATIONS = [
    {
        "name": "Idle", "build": anim_idle, "loop": True,
        "durations": [160, 160, 160, 160, 160, 160], "events": [],
    },
    {
        "name": "Run", "build": anim_run, "loop": True,
        "durations": [75] * 8, "events": [],
    },
    {
        "name": "Jump", "build": anim_jump, "loop": False,
        "durations": [60, 90, 120], "events": [],
    },
    {
        "name": "DoubleJump", "build": anim_double_jump, "loop": False,
        "durations": [50, 45, 45, 45, 90], "events": [],
    },
    {
        "name": "Fall", "build": anim_fall, "loop": True,
        "durations": [120, 120], "events": [],
    },
    {
        "name": "Dash", "build": anim_dash, "loop": False,
        "durations": [30, 40, 40, 40, 70], "events": [],
    },
    {
        "name": "Sheathe", "build": anim_sheathe, "loop": False,
        "durations": [60, 60, 90, 80],
        "events": [{"frame": 3, "fn": "AttackEnd"}],
    },
    {
        "name": "Attack1", "build": anim_attack1, "loop": False,
        "durations": [50, 50, 33, 50, 70, 80, 90],
        "events": [{"frame": 2, "fn": "HitboxOpen", "intArg": 1}, {"frame": 4, "fn": "HitboxClose"},
                   {"frame": 4, "fn": "ComboWindowOpen"}, {"frame": 6, "fn": "AttackEnd"}],
    },
    {
        "name": "Attack2", "build": anim_attack2, "loop": False,
        "durations": [60, 33, 50, 70, 80, 90],
        "events": [{"frame": 1, "fn": "LungeStart"}, {"frame": 1, "fn": "HitboxOpen", "intArg": 2},
                   {"frame": 3, "fn": "HitboxClose"}, {"frame": 3, "fn": "LungeEnd"},
                   {"frame": 3, "fn": "ComboWindowOpen"}, {"frame": 5, "fn": "AttackEnd"}],
    },
    {
        "name": "Attack3", "build": anim_attack3, "loop": False,
        "durations": [70, 40, 50, 50, 80, 90],
        "events": [{"frame": 1, "fn": "HitboxOpen", "intArg": 3}, {"frame": 2, "fn": "HitboxClose"},
                   {"frame": 3, "fn": "HitboxOpen", "intArg": 3}, {"frame": 4, "fn": "HitboxClose"},
                   {"frame": 4, "fn": "ComboWindowOpen"}, {"frame": 5, "fn": "AttackEnd"}],
    },
    {
        "name": "Attack4", "build": anim_attack4, "loop": False,
        "durations": [70, 60, 60, 33, 90, 70, 80, 90],
        "events": [{"frame": 1, "fn": "LungeStart"}, {"frame": 3, "fn": "HitboxOpen", "intArg": 4},
                   {"frame": 4, "fn": "LungeEnd"}, {"frame": 5, "fn": "HitboxClose"},
                   {"frame": 6, "fn": "ComboWindowOpen"}, {"frame": 7, "fn": "AttackEnd"}],
    },
    {
        "name": "Attack5", "build": anim_attack5, "loop": False,
        "durations": [80, 90, 50, 50, 70, 80, 100, 100, 110],
        "events": [{"frame": 2, "fn": "LungeStart"}, {"frame": 2, "fn": "HitboxOpen", "intArg": 5},
                   {"frame": 4, "fn": "HitboxClose"}, {"frame": 4, "fn": "LungeEnd"},
                   {"frame": SENKO_SLASH_SPAWN_FRAME, "fn": "SlashVfxSpawn"}, {"frame": 8, "fn": "AttackEnd"}],
    },
    {
        "name": "Hurt", "build": anim_hurt, "loop": False,
        "durations": [60, 100, 120], "events": [],
    },
    {
        "name": "Death", "build": anim_death, "loop": False,
        "durations": [80, 120, 120, 140, 200, 400], "events": [],
    },
    {
        "name": "LedgeGrab", "build": anim_ledge_grab, "loop": False, "ledge": True,
        "durations": [80, 120, 150, 180], "events": [],
    },
    {
        "name": "LedgeHang", "build": anim_ledge_hang, "loop": True, "ledge": True,
        "durations": [220, 220, 220, 260, 260, 220], "events": [],
    },
    {
        "name": "LedgeClimb", "build": anim_ledge_climb, "loop": False, "ledge": True,
        "durations": [110, 100, 100, 100, 110, 120, 140], "events": [],
    },
]


# VFX tách khỏi nhân vật → Art/VFX/VFX_<name>.png, dựng thành prefab bởi menu Build Player Animations (5.1).
# host/hostFrame: animation + frame của nhân vật phát event spawn; durations phải khớp đúng các frame đó của host
# để vệt chém và nhân vật chạy cùng nhịp. cueFrame: frame VFX gây sát thương (FinisherBurst – vệt chém nổ).
VFX_ANIMATIONS = [
    {
        "name": "SenkoSlash", "build": anim_senko_slash, "host": "Attack5",
        "hostFrame": SENKO_SLASH_SPAWN_FRAME, "cueFrame": 2,
        "durations": [70, 80, 100, 100, 110],
    },
]


# ──────────────────────────────────────────────────────────────────────────────
# Export
# ──────────────────────────────────────────────────────────────────────────────
BG = (26, 24, 40)
GROUND = (64, 56, 52)


LEDGE_STONE = (92, 84, 96)
LEDGE_STONE_TOP = (128, 118, 120)


def preview_frame(img, scale, ledge=False):
    bg = Image.new("RGBA", (W, H), (*BG, 255))
    for x in range(W):
        bg.putpixel((x, H - 1), (*GROUND, 255))
    if ledge:
        # Khối đá giả (chỉ cho ảnh xem trước) để thấy tay bám đúng mép.
        top = H - LEDGE_TOP_Y * SCALE
        for x in range(CX + LEDGE_FACE_X * SCALE, W):
            for y in range(top, H):
                bg.putpixel((x, y), (*(LEDGE_STONE_TOP if y - top < 2 else LEDGE_STONE), 255))
    bg.alpha_composite(img)
    return bg.resize((W * scale, H * scale), Image.NEAREST)


def stable_guid(name: str) -> str:
    return hashlib.md5(f"SecretMission/Art/Player/{name}".encode()).hexdigest()


def stable_id(name: str) -> int:
    # internalID của sprite: số nguyên 64-bit có dấu, khác 0, cố định theo tên
    v = int.from_bytes(hashlib.md5(name.encode()).digest()[:8], "little", signed=True)
    return v or 1


def sprite_meta(sheet: str, frame_count: int) -> str:
    pivot_y = 0.0
    sprites = []
    table = []
    for i in range(frame_count):
        name = f"{sheet}_{i}"
        iid = stable_id(name)
        sprites.append(f"""    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {i * W}
        y: 0
        width: {W}
        height: {H}
      alignment: 9
      pivot: {{x: 0.5, y: {pivot_y:.8f}}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {hashlib.md5(name.encode()).hexdigest()}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []""")
        table.append(f"      {name}: {iid}")
    platform = """  - serializedVersion: 4
    buildTarget: {target}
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
    forceMaximumCompressionQuality_BC6H_BC7: 0"""
    platforms = "\n".join(platform.format(target=t) for t in ("DefaultTexturePlatform", "Standalone"))
    return f"""fileFormatVersion: 2
guid: {stable_guid(sheet)}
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
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 9
  spritePivot: {{x: 0.5, y: {pivot_y:.8f}}}
  spritePixelsToUnits: {PPU}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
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
{platforms}
  spriteSheet:
    serializedVersion: 2
    sprites:
{chr(10).join(sprites)}
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {hashlib.md5(sheet.encode()).hexdigest()}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:
{chr(10).join(table)}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""



def write_sheet(folder, sheet_name, frames):
    sheet = Image.new("RGBA", (W * len(frames), H), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * W, 0))
    sheet.save(os.path.join(folder, sheet_name + ".png"), optimize=True)
    with open(os.path.join(folder, sheet_name + ".png.meta"), "w", encoding="utf-8", newline="\n") as fp:
        fp.write(sprite_meta(sheet_name, len(frames)))
    sheet.save(os.path.join(DOC_IMG_DIR, sheet_name + "_Strip.png"))


def build_vfx():
    """Dựng VFX + kiểm tra khớp nhịp với animation chủ. Trả về {host: [(vfx, frames), ...]}."""
    durations = {a["name"]: a["durations"] for a in ANIMATIONS}
    by_host = {}
    for vfx in VFX_ANIMATIONS:
        frames = vfx["build"]()
        n = len(frames)
        assert len(vfx["durations"]) == n, vfx["name"]
        start = vfx["hostFrame"]
        assert durations[vfx["host"]][start:start + n] == vfx["durations"], \
            f"{vfx['name']}: durations lệch với {vfx['host']}[{start}:{start + n}]"
        assert 0 <= vfx["cueFrame"] < n, vfx["name"]
        by_host.setdefault(vfx["host"], []).append((vfx, frames))
    return by_host


def with_vfx(frames, vfx_list):
    """Ảnh xem trước (Docs): ghép VFX lên nhân vật như lúc chơi khi nhân vật đứng yên sau khi spawn."""
    out = [f.copy() for f in frames]
    for vfx, vframes in vfx_list:
        for i, vf in enumerate(vframes):
            out[vfx["hostFrame"] + i].alpha_composite(vf)
    return out


def main():
    os.makedirs(ART_DIR, exist_ok=True)
    os.makedirs(VFX_DIR, exist_ok=True)
    os.makedirs(DOC_IMG_DIR, exist_ok=True)
    manifest = {"frameWidth": W, "frameHeight": H, "pixelsPerUnit": PPU, "animations": [], "vfx": []}
    contact_rows = []
    vfx_by_host = build_vfx()

    for anim in ANIMATIONS:
        frames = anim["build"]()
        assert len(frames) == len(anim["durations"]), anim["name"]
        sheet_name = f"Player_Ninja_{anim['name']}"
        write_sheet(ART_DIR, sheet_name, frames)
        manifest["animations"].append({
            "name": anim["name"],
            "sheet": sheet_name + ".png",
            "loop": anim["loop"],
            "durationsMs": anim["durations"],
            "events": anim["events"],
        })

        preview = with_vfx(frames, vfx_by_host.get(anim["name"], []))
        scale = 2
        ledge = anim.get("ledge", False)
        gif_frames = [preview_frame(f, scale, ledge).convert("RGB") for f in preview]
        gif_frames[0].save(
            os.path.join(DOC_IMG_DIR, f"{sheet_name}.gif"), save_all=True,
            append_images=gif_frames[1:], duration=[d * 2 for d in anim["durations"]], loop=0,
            disposal=2)
        contact_rows.append([preview_frame(f, 1, ledge) for f in preview])
        print(f"{sheet_name}.png  {len(frames)} frames")

    for vfx_list in vfx_by_host.values():
        for vfx, frames in vfx_list:
            sheet_name = f"VFX_{vfx['name']}"
            write_sheet(VFX_DIR, sheet_name, frames)
            manifest["vfx"].append({
                "name": vfx["name"],
                "sheet": sheet_name + ".png",
                "host": vfx["host"],
                "hostFrame": vfx["hostFrame"],
                "cueFrame": vfx["cueFrame"],
                "durationsMs": vfx["durations"],
            })
            print(f"{sheet_name}.png  {len(frames)} frames (VFX, spawn ở {vfx['host']}[{vfx['hostFrame']}])")

    with open(os.path.join(ART_DIR, "Player_Ninja_Animations.json"), "w", encoding="utf-8", newline="\n") as fp:
        json.dump(manifest, fp, indent=2)
        fp.write("\n")

    cols = max(len(r) for r in contact_rows)
    cw, ch = W, H
    contact = Image.new("RGBA", (cw * cols + 2 * (cols - 1), ch * len(contact_rows) + 2 * (len(contact_rows) - 1)),
                        (10, 10, 16, 255))
    for r, row in enumerate(contact_rows):
        for c, img in enumerate(row):
            contact.paste(img, (c * (cw + 2), r * (ch + 2)))
    contact.convert("RGB").save(os.path.join(DOC_IMG_DIR, "Player_Ninja_ContactSheet.png"))

    # Design sheet: Idle frame 0, cắt sát nhân vật, phóng to ×8
    idle0 = anim_idle()[0]
    left, top, right, _ = idle0.getbbox()
    pad = 3 * SCALE
    box = (max(0, left - pad), max(0, top - pad), min(W, right + pad), H)
    hero = preview_frame(idle0, 1).crop(box)
    hero = hero.resize((hero.width * 4, hero.height * 4), Image.NEAREST)
    hero.convert("RGB").save(os.path.join(DOC_IMG_DIR, "Player_Ninja_Design.png"))
    print("Generated", len(ANIMATIONS), "animations +", len(VFX_ANIMATIONS), "VFX →", os.path.relpath(ART_DIR, ROOT))


if __name__ == "__main__":
    sys.exit(main())
