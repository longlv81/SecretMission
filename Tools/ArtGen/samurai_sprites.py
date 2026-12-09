#!/usr/bin/env python3
"""
SecretMission – Samurai (Phase 3.3): procedural pixel-art sprites + Unity assets + Sumi Pixel projects.

Samurai là kẻ địch cận chiến đội kiếm (EnemyCorps.Katana). Nhân vật được dựng như "con rối" giống
ninja_sprites.py (hip, lean, IK tay/chân, góc kiếm) nên mọi frame chung một model, tỉ lệ & bảng màu
nhất quán. Cầm katana HAI TAY: pose chỉ cần vị trí tay nắm (grip) + góc kiếm, tay xa tự đặt dưới chuôi.

Thiết kế: giáp ō-yoroi sơn mài đen buộc dây đỏ cam (hi-odoshi), kabuto có kuwagata vàng, mặt nạ menpō đỏ
ria trắng, hakama xám chàm, suneate sắt, mang đủ daishō (katana + wakizashi). Cao ~37 px (2.3 unit),
frame 96×64, PPU 16, pivot (0.5, 0), nhìn sang PHẢI (lật bằng flipX) — cùng mật độ pixel với Ninja.

Đòn chính "Kesa-giri": Telegraph giơ kiếm lên thế jōdan (lóe sáng mũi kiếm) → Attack chém chéo xuống
một nhát mạnh (HitboxOpen(1) frame 1 → HitboxClose frame 3) → Recover thu kiếm về chūdan.

Output (chạy từ gốc repo, cần Pillow):
    python3 Tools/ArtGen/samurai_sprites.py
    → Assets/_Project/Art/Characters/Enemies/Katana/Samurai/Enemy_Samurai_<Anim>.png (+ .meta cắt sẵn)
    → …/Enemy_Samurai_Animations.json, Enemy_Samurai_Moveset.json
    → Assets/_Project/Animations/Enemies/Katana/Samurai/Samurai_<Anim>.anim + Samurai_AC.controller
    → Assets/_Project/Prefabs/Enemies/Katana/Enemy_Samurai.prefab + Data/…/EnemyData_Samurai.asset (chỉ tạo khi chưa có)
    → Tools/ArtGen/Source/Samurai/Enemy_Samurai_<Anim>.sumi.json  (mở trong Tools/PixelEditor/SumiPixel.html,
      mỗi frame có các layer Back / Body / Saya / Arm / Katana / FX để vẽ tay tiếp)
    → Docs/Characters/img/Samurai/ (GIF, contact sheet)

Sau khi đã vẽ tay sheet trong Sumi Pixel (Save into Unity folder giữ GUID), sheet PNG là nguồn chính:
đừng chạy lại script này nếu không muốn ghi đè (dùng --only-sumi / --only-previews để chỉ xuất phần phụ).
"""
from __future__ import annotations

import argparse
import base64
import hashlib
import io
import json
import math
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from ashigaru_unity import write_native

# ──────────────────────────────────────────────────────────────────────────────
# Canvas & paths
# ──────────────────────────────────────────────────────────────────────────────
W, H = 96, 64
CX = W // 2
PPU = 16
NAME = "Samurai"
CORPS = "Katana"
CORPS_ID = 2
PREFIX = f"Enemy_{NAME}_"
ROOT = Path(__file__).resolve().parents[2]
ART = Path(f"Assets/_Project/Art/Characters/Enemies/{CORPS}/{NAME}")
ANIM = Path(f"Assets/_Project/Animations/Enemies/{CORPS}/{NAME}")
PREFAB = Path(f"Assets/_Project/Prefabs/Enemies/{CORPS}/Enemy_{NAME}.prefab")
DATA = Path(f"Assets/_Project/Data/Enemies/{CORPS}/EnemyData_{NAME}.asset")
BASE_PREFAB = Path("Assets/_Project/Prefabs/Enemies/Yari/Enemy_Ashigaru.prefab")
BASE_DATA = Path("Assets/_Project/Data/Enemies/Yari/EnemyData_Ashigaru.asset")
SUMI = Path(f"Tools/ArtGen/Source/{NAME}")
PREVIEW = Path(f"Docs/Characters/img/{NAME}")

PAL = {
    "outline": (14, 10, 16),
    # giáp sơn mài đen
    "lac_d": (22, 20, 28),
    "lac": (40, 38, 50),
    "lac_l": (78, 76, 96),
    # dây buộc hi-odoshi đỏ cam
    "lace": (214, 78, 46),
    "lace_d": (150, 44, 36),
    # hakama xám chàm
    "hak_d": (52, 54, 70),
    "hak": (78, 82, 102),
    "hak_l": (110, 116, 140),
    # sắt (kabuto, suneate, kote)
    "iron_d": (34, 36, 46),
    "iron": (64, 68, 84),
    "iron_l": (120, 128, 148),
    # vàng – kuwagata, viền, tsuba
    "gold": (232, 182, 72),
    "gold_d": (160, 110, 40),
    # menpō đỏ sơn mài, ria trắng
    "mask": (168, 40, 40),
    "mask_d": (108, 26, 32),
    "beard": (236, 232, 222),
    "skin": (222, 172, 134),
    "eye": (250, 236, 200),
    # găng da, dép rơm
    "glove": (88, 58, 44),
    "straw": (196, 164, 102),
    # kiếm
    "steel_d": (104, 112, 132),
    "steel": (176, 186, 204),
    "steel_l": (236, 242, 250),
    "wrap": (214, 208, 196),
    "saya": (26, 22, 30),
    "saya_l": (70, 60, 86),
    # VFX
    "fx_w": (255, 255, 255),
    "fx_c": (255, 228, 196),
    "fx_b": (232, 132, 92),
    "glint": (255, 248, 220),
    "dust": (200, 188, 164),
    "dust_d": (150, 140, 124),
}


def rnd(v):
    return int(math.floor(v + 0.5))


class Layer:
    """RGBA layer, toạ độ local: x sang phải, y lên trên, gốc = pivot (giữa, đáy)."""

    def __init__(self):
        self.img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        self.px = self.img.load()

    def put(self, x, y, col, alpha=255):
        X, Y = CX + rnd(x), H - 1 - rnd(y)
        if 0 <= X < W and 0 <= Y < H:
            self.px[X, Y] = (*(PAL[col] if isinstance(col, str) else col), alpha)


BRUSH = {
    1: [(0, 0)],
    2: [(0, 0), (1, 0), (0, 1), (1, 1)],
    3: [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)],
    4: [(dx, dy) for dx in range(-1, 3) for dy in range(-1, 3) if not (dx in (-1, 2) and dy in (-1, 2))],
}


def stroke(layer, p0, p1, col, w=1):
    steps = max(1, int(math.hypot(p1[0] - p0[0], p1[1] - p0[1]) * 4))
    seen = set()
    for i in range(steps + 1):
        t = i / steps
        x, y = rnd(p0[0] + (p1[0] - p0[0]) * t), rnd(p0[1] + (p1[1] - p0[1]) * t)
        for dx, dy in BRUSH[w]:
            if (x + dx, y + dy) not in seen:
                seen.add((x + dx, y + dy))
                layer.put(x + dx, y + dy, col)


def add(p, q, s=1.0):
    return (p[0] + q[0] * s, p[1] + q[1] * s)


def lerp(p, q, t):
    return (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)


def dir_of(deg):
    r = math.radians(deg)
    return (math.cos(r), math.sin(r))


def ik(root, target, l1, l2, bend):
    dx, dy = target[0] - root[0], target[1] - root[1]
    d = max(abs(l1 - l2) + 0.01, min(l1 + l2 - 0.01, math.hypot(dx, dy)))
    base = math.atan2(dy, dx)
    a = math.acos(max(-1.0, min(1.0, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d))))
    ang = base + bend * a
    mid = (root[0] + l1 * math.cos(ang), root[1] + l1 * math.sin(ang))
    ang2 = math.atan2(target[1] - mid[1], target[0] - mid[0])
    return mid, (mid[0] + l2 * math.cos(ang2), mid[1] + l2 * math.sin(ang2))


def outlined(img, col="outline"):
    """Viền ngoài 1 px quanh silhouette (mỗi layer có viền riêng để tay/chân tách khỏi thân)."""
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sp, op = img.load(), out.load()
    w, h = img.size
    for y in range(h):
        for x in range(w):
            if sp[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and sp[nx, ny][3]:
                    op[x, y] = (*PAL[col], 255)
                    break
    out.alpha_composite(img)
    return out


# ──────────────────────────────────────────────────────────────────────────────
# Character model
# ──────────────────────────────────────────────────────────────────────────────
THIGH, SHIN = 8.0, 7.0
UPPER_ARM, FOREARM = 5.5, 5.0
TORSO_LEN = 11.0
TSUKA = 4          # chuôi kiếm: tay gần ở đầu chuôi sát tsuba, tay xa thấp hơn TSUKA px
BLADE_LEN = 18

# Đầu nhìn nghiêng sang phải: kabuto sắt + viền vàng, shikoro (che gáy) buộc dây phía sau,
# menpō đỏ có ria trắng. Hàng cuối nằm ở cổ.
HEAD = [
    "......kKKL....",
    ".....kKKKKL...",
    "....kKKKKKKL..",
    "..ggGGGGGGGGGg",
    ".sslfSSSSSES..",
    "sslsfSSSSSSS..",
    "slss.mMMMWWW..",
    "sslss.mMMMMM..",
    "slsss..mmMM...",
    "sslsss.mmm....",
]
HEAD_KEYS = {
    "K": "iron", "k": "iron_d", "L": "iron_l", "G": "gold", "g": "gold_d", "s": "lac", "l": "lace",
    "S": "skin", "E": "eye", "M": "mask", "m": "mask_d", "W": "beard", "f": "gold_d",
}


def default_pose():
    return {
        "hip": (0, 15), "lean": 4,
        "nf": (6, 0), "ff": (-5, 0),       # bàn chân gần / xa
        "grip": (9, 19),                   # tay gần trên chuôi kiếm
        "sword": "hand",                   # "hand" | "none"
        "sword_angle": 35,
        "free_hand": None,                 # khi không cầm kiếm: vị trí tay xa
        "head_dy": 0, "head_dx": 0,
        "flip": False,
        "knee_lift": 0,
    }


def P(**kw):
    p = default_pose()
    p.update(kw)
    return p


def axes(pose):
    lean = math.radians(pose["lean"])
    return (math.sin(lean), math.cos(lean)), (math.cos(lean), -math.sin(lean))


def skeleton(pose):
    hip = pose["hip"]
    u, v = axes(pose)
    return hip, u, v, add(hip, u, TORSO_LEN - 1.5), add(hip, u, TORSO_LEN + 0.5)


def hands(pose):
    """(tay gần, tay xa). Cầm kiếm hai tay: tay xa nằm dưới tay gần dọc theo chuôi."""
    g = pose["grip"]
    if pose["sword"] == "hand":
        return g, add(g, dir_of(pose["sword_angle"]), -TSUKA)
    return g, pose["free_hand"] or add(g, (-3, -1))


def draw_torso(layer, pose):
    hip, u, v, _, _ = skeleton(pose)
    a = 0.0
    while a <= TORSO_LEN:
        half = 3.6 + a * 0.12
        b = -half
        while b <= half + 0.01:
            p = add(add(hip, u, a), v, b)
            row = int(a * 2)
            if a < 1.5:
                col = "lace_d" if row % 2 else "gold_d"                       # dây thắt eo (uwa-obi)
            elif a >= TORSO_LEN - 0.6:
                col = "gold"                                                  # viền ngực (munaita)
            elif b < -half + 1.2:
                col = "lac_d"
            elif int(a) % 3 == 2:
                col = "lace"                                                  # hàng dây odoshi
            elif int(a) % 3 == 0 and int(b + 10) % 2 == 0:
                col = "lace_d"                                                # sợi dây dọc nối các phiến
            elif b > half - 1.2:
                col = "lac_l"
            else:
                col = "lac"
            layer.put(p[0], p[1], col)
            b += 0.5
        a += 0.5
    # kusazuri – váy giáp nhiều phiến treo dưới eo, che nửa đùi
    a = -0.5
    while a >= -5.5:
        half = 4.0 + (-a) * 0.25
        b = -half
        while b <= half + 0.01:
            p = add(add(hip, u, a), v, b)
            k = int((b + half) * 2)
            if k % 6 == 0:
                col = "lac_d"                                                 # khe giữa các phiến
            elif int(-a) % 2 == 1 and int(-a * 2) % 2 == 0:
                col = "lace"
            else:
                col = "lac_l" if b > half - 1.5 else "lac"
            layer.put(p[0], p[1], col)
            b += 0.5
        a -= 0.5


def draw_head(layer, pose):
    _, u, v, _, neck = skeleton(pose)
    ox = rnd(neck[0]) - 6 + pose["head_dx"]
    oy = rnd(neck[1]) - 1 + pose["head_dy"]
    rows = len(HEAD)
    for r, line in enumerate(HEAD):
        for c, ch in enumerate(line):
            if ch != ".":
                layer.put(ox + c, oy + (rows - 1 - r), HEAD_KEYS[ch])
    # kuwagata – hai sừng vàng nhìn nghiêng thành 2 nhánh song song, cong ra trước
    top = oy + rows - 1
    for dx, col in ((0, "gold_d"), (2, "gold")):
        x0 = ox + 8 + dx
        stroke(layer, (x0, top + 1), (x0 + 1, top + 4), col)
        stroke(layer, (x0 + 1, top + 4), (x0 + 2, top + 6), col)
    layer.put(ox + 9, top + 1, "lace")                                     # maedate – mon giữa hai sừng


def leg_points(pose, near):
    hip, u, v, _, _ = skeleton(pose)
    root = add(hip, v, 1.2 if near else -1.2)
    foot = pose["nf"] if near else pose["ff"]
    knee, ankle = ik(root, (foot[0], foot[1] + 1.5), THIGH, SHIN, +1)
    return root, knee, ankle


def draw_leg(layer, pose, near):
    root, knee, ankle = leg_points(pose, near)
    # hakama ống rộng: đùi + gối dày, ống chân có suneate sắt
    stroke(layer, root, knee, "hak" if near else "hak_d", 4 if near else 3)
    stroke(layer, knee, lerp(knee, ankle, 0.35), "hak" if near else "hak_d", 3)
    stroke(layer, lerp(knee, ankle, 0.3), ankle, "iron" if near else "iron_d", 2)
    if near:
        stroke(layer, add(knee, (0.5, 0.5)), add(lerp(knee, ankle, 0.3), (0.5, 0)), "hak_l")
        m = lerp(knee, ankle, 0.65)
        layer.put(m[0] + 1, m[1], "iron_l")
        layer.put(m[0] + 1, m[1] - 1, "gold_d")
    # tabi + dép rơm waraji
    toe = (ankle[0] + 3, ankle[1] - 1.5)
    stroke(layer, (ankle[0] - 1, ankle[1] - 1), toe, "iron_d" if not near else "saya", 2)
    stroke(layer, (ankle[0] - 1, ankle[1] - 2), (toe[0], toe[1] - 0.5), "straw")


def arm_points(pose, near):
    _, u, v, shoulder, _ = skeleton(pose)
    root = add(shoulder, v, 0.8 if near else -1.4)
    nh, fh = hands(pose)
    elbow, wrist = ik(root, nh if near else fh, UPPER_ARM, FOREARM, -1)
    return root, elbow, wrist


def draw_arm(layer, pose, near):
    root, elbow, wrist = arm_points(pose, near)
    stroke(layer, root, elbow, "hak_d" if near else "lac_d", 3 if near else 2)
    stroke(layer, elbow, wrist, "iron" if near else "iron_d", 2)                 # kote
    if near:
        layer.put(*lerp(elbow, wrist, 0.5), "iron_l")
    layer.put(wrist[0], wrist[1], "glove")
    layer.put(wrist[0] + 1, wrist[1], "glove")
    if near:
        # sode – phiến giáp vai, treo theo cánh tay trên
        d = (elbow[0] - root[0], elbow[1] - root[1])
        ln = math.hypot(*d) or 1
        d = (d[0] / ln, d[1] / ln)
        if d[1] > 0.2:                                                           # tay giơ cao → sode lật xuống sau vai
            d = (-0.35, -0.94)
        n = (-d[1], d[0])
        for i in range(0, 6):
            for j in range(-2, 3):
                q = add(add(add(root, (0, 0.5)), d, i * 0.9), n, j * 0.9)
                col = "lace" if i % 2 == 1 and j % 2 == 0 else ("lac_l" if j == 2 else "lac")
                if i == 0:
                    col = "gold_d"
                layer.put(q[0], q[1], col)


def koiguchi(pose):
    hip, u, v, _, _ = skeleton(pose)
    return add(add(hip, v, 2.5), u, 1.0)


def draw_saya(layer, pose):
    """Daishō: bao katana dài + wakizashi ngắn (chuôi còn trong bao) ở hông gần."""
    mouth = koiguchi(pose)
    d = dir_of(205 + pose["lean"] * 0.3)
    end = add(mouth, d, 17)
    stroke(layer, mouth, end, "saya", 2)
    n = (-d[1], d[0])
    stroke(layer, add(mouth, n, 1), add(end, n, 1), "saya_l")
    layer.put(*end, "gold")
    # wakizashi
    w0 = add(mouth, (0.5, -1.5))
    wd = dir_of(195 + pose["lean"] * 0.3)
    stroke(layer, w0, add(w0, wd, 10), "saya", 2)
    layer.put(*add(w0, wd, 10), "gold_d")
    hd = (-wd[0], -wd[1])
    for i in range(1, 5):
        layer.put(*add(w0, hd, i), "wrap" if i % 2 else "saya")
    layer.put(*add(w0, hd, 0.5), "gold")


def sword_geom(pose):
    g = pose["grip"]
    d = dir_of(pose["sword_angle"])
    return g, d, add(g, d, 2 + BLADE_LEN)


def draw_sword(layer, pose):
    g, d, tip = sword_geom(pose)
    n = (-d[1], d[0])
    for i in range(-TSUKA - 1, 1):
        layer.put(*add(g, d, i), "wrap" if i % 2 else "saya")
    tsuba = add(g, d, 1)
    stroke(layer, add(tsuba, n, -1.2), add(tsuba, n, 1.2), "gold")
    b0 = add(g, d, 2)
    stroke(layer, b0, tip, "steel_l")
    stroke(layer, add(b0, n, 1), add(add(g, d, BLADE_LEN - 2), n, 1), "steel")
    layer.put(*add(tip, d, -1), "steel_l")


def sword_tip(pose):
    return sword_geom(pose)[2]


LAYERS = ("Back", "Body", "Saya", "Arm", "Katana", "FX")


def render_layers(pose, fx=None):
    """Trả về dict tên layer → ảnh (đã viền), thứ tự sau → trước như LAYERS."""
    back, body, saya, arm, sword, fxl = (Layer() for _ in LAYERS)
    draw_leg(back, pose, near=False)
    draw_arm(back, pose, near=False)
    draw_leg(body, pose, near=True)
    draw_torso(body, pose)
    draw_head(body, pose)
    draw_saya(saya, pose)
    draw_arm(arm, pose, near=True)
    if pose["sword"] == "hand":
        draw_sword(sword, pose)
    if fx:
        fx(fxl, pose)
    out = {}
    for name, lay in zip(LAYERS, (back, body, saya, arm, sword, fxl)):
        out[name] = lay.img if name == "FX" else outlined(lay.img)
    if pose["flip"]:
        for k, im in out.items():
            im = im.transpose(Image.FLIP_LEFT_RIGHT)
            shifted = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            shifted.paste(im, (-1, 0))
            out[k] = shifted
    return out


def flatten(layers):
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for name in LAYERS:
        img.alpha_composite(layers[name])
    return img


# ──────────────────────────────────────────────────────────────────────────────
# VFX (không viền)
# ──────────────────────────────────────────────────────────────────────────────
def dithered(x, y, strength):
    if strength >= 0.85:
        return False
    if strength >= 0.55:
        return (rnd(x) + rnd(y)) % 2 == 0 and (rnd(x) // 2 + rnd(y)) % 2 == 0
    if strength >= 0.3:
        return (rnd(x) + rnd(y)) % 2 == 0
    return not (rnd(x) % 2 == 0 and rnd(y) % 2 == 0)


SMEAR_POINTS: list[tuple[float, float]] = []   # gom điểm vệt chém của frame đánh → tính hitbox


def arc_smear(fx, center, r, a_from, a_to, width, strength=1.0, record=False):
    """Vệt cung kiếm: đầu (a_to) dày, đuôi (a_from) mảnh dần — màu thép ấm của ánh đèn lồng."""
    span = abs(a_to - a_from)
    steps = max(8, int(span * r / 10))
    for i in range(steps + 1):
        t = i / steps
        ang = math.radians(a_from + (a_to - a_from) * t)
        lw = max(1, rnd(width * (t ** 0.8) * (0.55 + 0.45 * strength)))
        for k in range(lw):
            rr = r - k
            x, y = center[0] + rr * math.cos(ang), center[1] + rr * math.sin(ang)
            if record:
                SMEAR_POINTS.append((x, y))
            if dithered(x, y, strength):
                continue
            fx.put(x, y, "fx_w" if k == 0 else ("fx_c" if k <= lw * 0.5 else "fx_b"))


def star(fx, p, size):
    fx.put(p[0], p[1], "fx_w")
    for i in range(1, size + 1):
        for dx, dy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            fx.put(p[0] + dx, p[1] + dy, "glint" if i < size else "fx_c")
    if size >= 3:
        for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            fx.put(p[0] + dx, p[1] + dy, "fx_c")


def dust(fx, p, r, strength=1.0):
    for dx in range(-r, r + 1):
        for dy in range(0, r + 1):
            if dx * dx + (dy * 1.6) ** 2 <= r * r and not dithered(p[0] + dx, p[1] + dy, strength):
                fx.put(p[0] + dx, p[1] + dy, "dust" if dy > r / 3 else "dust_d")


def shoulder(pose):
    return skeleton(pose)[3]


def reach(pose):
    s, t = shoulder(pose), sword_tip(pose)
    return math.hypot(t[0] - s[0], t[1] - s[1])


# ──────────────────────────────────────────────────────────────────────────────
# Poses
# ──────────────────────────────────────────────────────────────────────────────
def chudan(**kw):
    """Thế trung đoạn: kiếm chĩa vào cổ đối thủ — pose chờ chung (Idle, cuối Recover/Hurt)."""
    base = dict(hip=(0, 15), lean=5, nf=(6, 0), ff=(-5, 0), grip=(9, 19), sword_angle=32)
    base.update(kw)
    return P(**base)


def jodan(**kw):
    """Thế thượng đoạn: kiếm giơ cao quá đầu, mũi kiếm ngả ra sau — cuối Telegraph."""
    base = dict(hip=(-1, 14), lean=-4, nf=(8, 0), ff=(-6, 0), grip=(2, 33), sword_angle=150)
    base.update(kw)
    return P(**base)


def walk_feet(phase, stride, lift):
    """Chu kỳ bước: trả về (chân gần, chân xa, nhịp nâng hông)."""
    def foot(ph):
        s = math.sin(ph)
        x = stride * math.cos(ph)
        y = max(0.0, s) * lift
        return (x, y)
    n = foot(phase)
    f = foot(phase + math.pi)
    bob = abs(math.cos(phase)) * 1.0
    return (n[0] + 1, n[1]), (f[0] - 1, f[1]), bob


# ──────────────────────────────────────────────────────────────────────────────
# Animations: list of (pose, fx) per frame
# ──────────────────────────────────────────────────────────────────────────────
def anim_idle():
    # thở: chân khóa tuyệt đối, thân + kiếm lên xuống 1 px, chu kỳ 2.4 s
    return [(chudan(hip=(0, 15 + dy), grip=(9, 19 + dy)), None) for dy in (0, 0, -1, -1, 0, 0)]


def anim_walk():
    frames = []
    for i in range(8):
        ph = i / 8 * 2 * math.pi
        nf, ff, bob = walk_feet(ph, 4.5, 2.0)
        hy = 14.6 + bob
        frames.append((P(hip=(0, hy), lean=3, nf=nf, ff=ff, grip=(8, hy + 2), sword_angle=-12), None))
    return frames


def anim_chase():
    frames = []
    for i in range(8):
        ph = i / 8 * 2 * math.pi
        nf, ff, bob = walk_feet(ph, 7.0, 4.0)
        hy = 13.6 + bob * 1.2
        frames.append((P(hip=(1, hy), lean=16, nf=(nf[0] + 2, nf[1]), ff=(ff[0] + 1, ff[1]),
                         grip=(10, hy + 6), sword_angle=12), None))
    return frames


def anim_turn():
    return [
        (chudan(), None),
        (P(hip=(0, 14), lean=0, nf=(3, 0), ff=(-3, 0), grip=(3, 21), sword_angle=88), None),
        (P(hip=(0, 14), lean=2, nf=(5, 0), ff=(-4, 0), grip=(6, 20), sword_angle=60, flip=True), None),
    ]


def glint_fx(size):
    def fx(layer, pose):
        star(layer, sword_tip(pose), size)
    return fx


def anim_telegraph():
    return [
        (chudan(), None),
        (P(hip=(-0.5, 14.5), lean=0, nf=(7, 0), ff=(-6, 0), grip=(6, 27), sword_angle=95), None),
        (jodan(), glint_fx(2)),
        (jodan(hip=(-1, 13), nf=(9, 0), grip=(2, 32)), glint_fx(4)),
    ]


ATTACK = "Attack"
HIT_ID = 1


def slash_fx(a_from, a_to, width, strength, record):
    def fx(layer, pose):
        arc_smear(layer, shoulder(pose), reach(pose) - 1, a_from, a_to, width, strength, record)
    return fx


def anim_attack():
    # Kesa-giri: chém chéo từ vai trái đối thủ xuống hông phải, bước dồn chân trước
    return [
        (jodan(hip=(0, 13), lean=2, nf=(10, 0), ff=(-6, 0), grip=(4, 33), sword_angle=135), None),
        (P(hip=(4, 12), lean=14, nf=(13, 0), ff=(-5, 0), grip=(15, 22), sword_angle=40),
         slash_fx(130, 40, 3, 0.7, True)),
        (P(hip=(6, 11), lean=22, nf=(15, 0), ff=(-4, 0), grip=(17, 12), sword_angle=-38),
         slash_fx(110, -38, 4, 1.0, True)),
        (P(hip=(6, 11), lean=22, nf=(15, 0), ff=(-4, 0), grip=(16, 11), sword_angle=-50),
         lambda layer, pose: (slash_fx(40, -50, 3, 0.35, False)(layer, pose), dust(layer, (15, 0), 3, 0.6))),
    ]


def anim_recover():
    return [
        (P(hip=(6, 11), lean=20, nf=(15, 0), ff=(-4, 0), grip=(16, 11), sword_angle=-50), None),
        (P(hip=(4, 12.5), lean=14, nf=(12, 0), ff=(-4, 0), grip=(14, 14), sword_angle=-25), None),
        (P(hip=(2, 14), lean=8, nf=(9, 0), ff=(-5, 0), grip=(11, 17), sword_angle=10), None),
        (chudan(), None),
    ]


def anim_hurt_light():
    return [
        (chudan(hip=(-2, 15), lean=-10, grip=(7, 20), sword_angle=45, head_dx=-1), None),
        (chudan(hip=(-3, 14), lean=-14, nf=(5, 0), ff=(-7, 0), grip=(6, 19), sword_angle=55, head_dx=-1), None),
        (chudan(hip=(-1, 15), lean=0, grip=(8, 19), sword_angle=38), None),
    ]


def anim_hurt_heavy():
    def dust_back(layer, pose):
        dust(layer, (-8, 0), 3, 0.5)
    return [
        (P(hip=(-3, 15), lean=-18, nf=(4, 0), ff=(-8, 0), grip=(5, 20), sword_angle=70, head_dx=-1), None),
        (P(hip=(-7, 13), lean=-24, nf=(0, 0), ff=(-12, 0), grip=(-1, 18), sword_angle=95, head_dx=-1), dust_back),
        (P(hip=(-6, 9), lean=10, nf=(-1, 0), ff=(-13, 1), grip=(1, 8), sword_angle=-80), dust_back),   # chống kiếm quỳ
        (P(hip=(-3, 13), lean=8, nf=(4, 0), ff=(-8, 0), grip=(5, 15), sword_angle=10), None),
    ]


DEATH_FALL_FROM = 4   # các frame từ đây là xác nằm sấp (xoay 90°), kiếm rơi bên cạnh


def anim_death():
    kneel = dict(hip=(-2, 9), nf=(5, 0), ff=(-9, 1))
    return [
        (P(hip=(-3, 15), lean=-16, nf=(4, 0), ff=(-8, 0), grip=(5, 20), sword_angle=75), None),
        (P(**kneel, lean=6, grip=(5, 9), sword_angle=-85), None),
        (P(**kneel, lean=24, grip=(6, 6), sword_angle=-100, head_dy=-1), None),
        (P(**kneel, lean=40, sword="none", grip=(7, 4), free_hand=(4, 3), head_dy=-1), None),
        (P(hip=(0, 15), lean=0, nf=(1, 0), ff=(-1, 0), sword="none", grip=(3, 8), free_hand=(-2, 8)), None),
        (P(hip=(0, 15), lean=0, nf=(1, 0), ff=(-1, 0), sword="none", grip=(3, 8), free_hand=(-2, 8)), None),
    ]


ANIMS = {
    "Idle": (anim_idle, [400] * 6, True),
    "Walk": (anim_walk, [200, 160, 160, 200, 200, 160, 160, 200], True),
    "Chase": (anim_chase, [120, 100, 100, 120, 120, 100, 100, 120], True),
    "Turn": (anim_turn, [140, 140, 160], False),
    "Telegraph": (anim_telegraph, [140, 160, 180, 260], False),
    ATTACK: (anim_attack, [70, 70, 90, 220], False),
    "Recover": (anim_recover, [180, 200, 220, 260], False),
    "HurtLight": (anim_hurt_light, [100, 140, 210], False),
    "HurtHeavy": (anim_hurt_heavy, [120, 180, 260, 280], False),
    "Death": (anim_death, [140, 200, 240, 260, 400, 600], False),
}
EVENTS = {ATTACK: [{"frame": 1, "fn": "HitboxOpen", "intArg": HIT_ID}, {"frame": 3, "fn": "HitboxClose"}]}
LOOPING = tuple(n for n, (_, _, loop) in ANIMS.items() if loop)


# ──────────────────────────────────────────────────────────────────────────────
# Death: xoay 90° (giữ pixel sắc nét) cho tư thế nằm sấp
# ──────────────────────────────────────────────────────────────────────────────
def lying(layers, settle):
    big = 160
    rotated = {}
    layers = {**layers, "Saya": Image.new("RGBA", (W, H), (0, 0, 0, 0))}
    for k, im in layers.items():
        canvas = Image.new("RGBA", (big, big), (0, 0, 0, 0))
        canvas.paste(im, (big // 2 - CX, big // 2 - (H - 1)))
        rotated[k] = canvas.transpose(Image.ROTATE_270)          # ngã về phía trước (bên phải)
    comp = Image.new("RGBA", (big, big), (0, 0, 0, 0))
    for im in rotated.values():
        comp.alpha_composite(im)
    l, t, r, b = comp.getbbox()
    dx = CX + 2 - (l + r) // 2
    dy = (H - 1 - settle) - (b - 1)
    out = {}
    for k, im in rotated.items():
        o = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        o.paste(im, (dx, dy), im)
        out[k] = o
    # katana rơi trên đất, phía sau xác
    ground = Layer()
    g = (-20, 1)
    for i in range(-TSUKA - 1, 1):
        ground.put(g[0] + i, g[1], "wrap" if i % 2 else "saya")
    ground.put(g[0] + 1, g[1] + 1, "gold")
    ground.put(g[0] + 1, g[1] - 1, "gold")
    stroke(ground, (g[0] + 2, g[1]), (g[0] + 2 + BLADE_LEN, g[1]), "steel_l")
    stroke(ground, (g[0] + 2, g[1] + 1), (g[0] + BLADE_LEN - 1, g[1] + 1), "steel")
    out["Katana"] = outlined(ground.img)
    return out


# ──────────────────────────────────────────────────────────────────────────────
# Build
# ──────────────────────────────────────────────────────────────────────────────
def build():
    """name → list of frames; mỗi frame là dict layer → ảnh."""
    SMEAR_POINTS.clear()
    clips = {}
    for name, (fn, timings, _) in ANIMS.items():
        frames = [render_layers(pose, fx) for pose, fx in fn()]
        if name == "Death":
            frames = frames[:DEATH_FALL_FROM] + [lying(f, 0) for f in frames[DEATH_FALL_FROM:]]
        assert len(frames) == len(timings), name
        clips[name] = frames
    return clips


def guid(name):
    return hashlib.md5(f"SecretMission/{NAME}/{name}".encode()).hexdigest()


def stable_id(name):
    v = int.from_bytes(hashlib.md5(name.encode()).digest()[:8], "little", signed=True)
    return v or 1


def sprite_meta(sheet, count):
    sprites, table = [], []
    for i in range(count):
        nm = f"{sheet}_{i}"
        sid = hashlib.md5(f"spriteID/{nm}".encode()).hexdigest()
        sprites.append(f"""    - serializedVersion: 2
      name: {nm}
      rect:
        serializedVersion: 2
        x: {i * W}
        y: 0
        width: {W}
        height: {H}
      alignment: 9
      pivot: {{x: 0.5, y: 0}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sid}
      internalID: {stable_id(nm)}
      vertices: []
      indices:
      edges: []
      weights: []""")
        table.append(f"      {nm}: {stable_id(nm)}")
    platform = lambda target: f"""  - serializedVersion: 4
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
    return f"""fileFormatVersion: 2
guid: {guid(sheet)}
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
  spritePivot: {{x: 0.5, y: 0}}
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
{platform("DefaultTexturePlatform")}
{platform("Standalone")}
  spriteSheet:
    serializedVersion: 2
    sprites:
{chr(10).join(sprites)}
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {hashlib.md5(f"sheet/{sheet}".encode()).hexdigest()}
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


def meta_file(path, root, importer="DefaultImporter"):
    path, root = path.resolve(), root.resolve()
    dst = Path(str(path) + ".meta")
    if not dst.exists():
        folder = "folderAsset: yes\n" if path.is_dir() else ""
        dst.write_text(f"fileFormatVersion: 2\nguid: {guid(path.relative_to(root).as_posix())}\n{folder}"
                       f"{importer}:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")


def ensure_folders(root, rel):
    """Tạo thư mục + .meta cho từng cấp mới (Unity cần .meta cho folder)."""
    parts = Path(rel).parts
    for i in range(3, len(parts) + 1):        # bỏ Assets/_Project
        p = root.joinpath(*parts[:i])
        p.mkdir(parents=True, exist_ok=True)
        meta_file(p, root)


def manifest():
    return {"frameWidth": W, "frameHeight": H, "pixelsPerUnit": PPU, "pivot": {"x": 0.5, "y": 0},
            "animations": [{"name": n, "sheet": PREFIX + n + ".png", "loop": loop, "durationsMs": t,
                            "events": EVENTS.get(n, [])} for n, (_, t, loop) in ANIMS.items()]}


def hitbox_units():
    xs = [p[0] for p in SMEAR_POINTS] or [0]
    ys = [p[1] for p in SMEAR_POINTS] or [0]
    x0, x1 = max(4, min(xs)), max(xs) + 1          # bỏ phần cung phía sau lưng, chỉ phía trước mặt
    y0, y1 = max(0, min(ys)), max(ys) + 1
    r = lambda v: round(v / PPU, 4)
    return {"center": {"x": r((x0 + x1) / 2), "y": r((y0 + y1) / 2)}, "size": {"x": r(x1 - x0), "y": r(y1 - y0)}}


def moveset():
    t = {n: tm for n, (_, tm, _) in ANIMS.items()}
    starts = [sum(t[ATTACK][:e["frame"]]) for e in EVENTS[ATTACK]]
    return {
        "schemaVersion": 1, "animationManifest": f"{PREFIX}Animations.json", "corps": CORPS,
        "implementation": "Shared EnemyController; HitboxOpen(1) uses EnemyDataSO.Attack.",
        "primaryAttack": {
            "name": "Kesa-giri", "sequence": ["Telegraph", ATTACK, "Recover"], "lockFacingUntil": "Recover completes",
            "telegraphMs": sum(t["Telegraph"]), "attackMs": sum(t[ATTACK]), "recoveryMs": sum(t["Recover"]),
            "windows": [{"attackId": HIT_ID, "openMs": starts[0], "closeMs": starts[1]}],
            "hitboxLocalUnits": {str(HIT_ID): hitbox_units()},
            "damageApplicationsPerTargetPerWindow": 1, "mirrorHitboxWithFacing": True, "disableHitboxOnInterrupt": True},
        "movement": {"patrol": "Walk", "pursuit": "Chase", "reorient": "Turn", "rootMotion": False},
        "reactions": {"light": "HurtLight", "heavy": "HurtHeavy", "lethal": "Death"},
        "balancing": f"HP, poise, damage, speeds: {DATA.as_posix()}.",
    }


DATA_OVERRIDES = {
    "_corps": str(CORPS_ID), "_walkSpeed": "1.3", "_chaseSpeed": "4.0", "_eyeOffset": "{x: 0.3, y: 2}",
    "_visionRange": "7.5", "_visionHalfAngle": "35", "_attackRange": "1.9", "_attackCooldown": "1.1",
    "_maxHealth": "120", "_maxPoise": "70", "_damage": "25", "_poiseDamage": "40", "_knockbackForce": "7",
    "_knockbackLift": "2", "_isHeavy": "1",
}


def asset_guid(root, rel):
    return re.search(r"^guid: (\w+)", (root / (str(rel) + ".meta")).read_text(), re.M)[1]


def write_data(root, box):
    dst = root / DATA
    if not dst.exists():
        text = (root / BASE_DATA).read_text()
        text = re.sub(r"^  m_Name: .*$", f"  m_Name: EnemyData_{NAME}", text, count=1, flags=re.M)
        for k, v in DATA_OVERRIDES.items():
            text = re.sub(rf"^(\s+){k}: .*$", rf"\g<1>{k}: {v}", text, count=1, flags=re.M)
        c, s = box["center"], box["size"]
        text = re.sub(r"^(\s+)_hitboxOffset: .*$", rf"\g<1>_hitboxOffset: {{x: {c['x']:g}, y: {c['y']:g}}}", text, count=1, flags=re.M)
        text = re.sub(r"^(\s+)_hitboxSize: .*$", rf"\g<1>_hitboxSize: {{x: {s['x']:g}, y: {s['y']:g}}}", text, count=1, flags=re.M)
        ensure_folders(root, DATA.parent)
        dst.write_text(text)
    meta_file(dst, root, "NativeFormatImporter")


def write_prefab(root):
    """Seed một lần từ prefab Ashigaru: cùng thân, layer, component AI; thay art + controller + data."""
    dst = root / PREFAB
    if not dst.exists():
        text = (root / BASE_PREFAB).read_text()
        text = re.sub(r"^  m_Name: Enemy_Ashigaru$", f"  m_Name: Enemy_{NAME}", text, count=1, flags=re.M)
        idle = f"{PREFIX}Idle"
        text = re.sub(r"^  m_Sprite: \{.*\}$", f"  m_Sprite: {{fileID: {stable_id(idle + '_0')}, guid: {guid(idle)}, type: 3}}",
                      text, count=1, flags=re.M)
        text = re.sub(r"^  m_Size: \{x: 6\.666667, y: 4\}$", f"  m_Size: {{x: {W / PPU:g}, y: {H / PPU:g}}}", text, count=1, flags=re.M)
        text = re.sub(r"^  m_Controller: \{.*\}$",
                      f"  m_Controller: {{fileID: 9100000, guid: {asset_guid(root, ANIM / f'{NAME}_AC.controller')}, type: 2}}",
                      text, count=1, flags=re.M)
        text = re.sub(r"^  _data: \{.*\}$", f"  _data: {{fileID: 11400000, guid: {asset_guid(root, DATA)}, type: 2}}",
                      text, count=1, flags=re.M)
        ensure_folders(root, PREFAB.parent)
        dst.write_text(text)
    meta_file(dst, root, "PrefabImporter")


# ──────────────────────────────────────────────────────────────────────────────
# Sumi Pixel projects + previews
# ──────────────────────────────────────────────────────────────────────────────
def data_url(img):
    buf = io.BytesIO()
    img.save(buf, "PNG")
    return "data:image/png;base64," + base64.b64encode(buf.getvalue()).decode()


SUMI_PALETTE = ["#%02x%02x%02x" % PAL[k] for k in (
    "outline", "lac_d", "lac", "lac_l", "lace_d", "lace", "hak_d", "hak", "hak_l", "iron_d", "iron", "iron_l",
    "gold_d", "gold", "mask_d", "mask", "beard", "skin", "eye", "glove", "straw", "saya", "saya_l",
    "steel_d", "steel", "steel_l", "wrap", "fx_b", "fx_c", "fx_w", "dust_d", "dust")]


def sumi_project(name, frames, timings):
    return {
        "app": "sumi-pixel", "version": 1, "name": PREFIX + name, "w": W, "h": H, "palette": SUMI_PALETTE,
        "layers": [{"name": n, "visible": True, "opacity": 1} for n in LAYERS],
        "frames": [{"dur": ms, "cels": [data_url(f[n]) for n in LAYERS]} for f, ms in zip(frames, timings)],
    }


def preview(img, scale=3, bg=(30, 28, 40)):
    b = Image.new("RGBA", img.size, (*bg, 255))
    for x in range(W):
        b.putpixel((x, H - 1), (64, 56, 52, 255))
    b.alpha_composite(img)
    return b.resize((img.width * scale, img.height * scale), Image.NEAREST)


def write_previews(root, flat):
    docs = root / PREVIEW
    docs.mkdir(parents=True, exist_ok=True)
    font = ImageFont.load_default(size=16)
    cols = max(map(len, flat.values()))
    sc = 2
    contact = Image.new("RGB", (cols * W * sc + 170, len(flat) * (H * sc + 26)), (20, 18, 30))
    draw = ImageDraw.Draw(contact)
    for row, (name, clip) in enumerate(flat.items()):
        tm = ANIMS[name][1]
        prev = [preview(im, 3) for im in clip]
        prev[0].save(docs / f"{PREFIX}{name}.gif", save_all=True, append_images=prev[1:], duration=tm, disposal=2,
                     **({"loop": 0} if name in LOOPING else {}))
        y = row * (H * sc + 26)
        draw.text((12, y + 40), name, fill="#e8b648", font=font)
        draw.text((12, y + 62), f"{len(clip)}f / {sum(tm)}ms", fill="#a8b2c3", font=font)
        for i, im in enumerate(clip):
            contact.paste(preview(im, sc), (170 + i * W * sc, y))
            draw.text((176 + i * W * sc, y + H * sc + 4), f"{i}: {tm[i]}ms", fill="#a8b2c3", font=font)
    contact.save(docs / f"{PREFIX}ContactSheet.png")
    preview(flat["Idle"][0], 6).save(docs / f"{PREFIX}Design.png")
    seq = ["Telegraph", ATTACK, "Recover"]
    cyc = [preview(im, 3) for n in seq for im in flat[n]]
    cyc[0].save(docs / f"{PREFIX}AttackCycle.gif", save_all=True, append_images=cyc[1:],
                duration=[t for n in seq for t in ANIMS[n][1]], disposal=2, loop=0)


def write_outputs(root, only_sumi=False, only_previews=False):
    clips = build()
    flat = {n: [flatten(f) for f in frames] for n, frames in clips.items()}
    if not only_previews:
        (root / SUMI).mkdir(parents=True, exist_ok=True)
        for name, frames in clips.items():
            (root / SUMI / f"{PREFIX}{name}.sumi.json").write_text(json.dumps(sumi_project(name, frames, ANIMS[name][1])))
    if not (only_sumi or only_previews):
        ensure_folders(root, ART)
        art = root / ART
        for name, clip in flat.items():
            sheet = Image.new("RGBA", (W * len(clip), H))
            for i, im in enumerate(clip):
                sheet.alpha_composite(im, (W * i, 0))
            sheet.save(art / f"{PREFIX}{name}.png", optimize=True)
            (art / f"{PREFIX}{name}.png.meta").write_text(sprite_meta(PREFIX + name, len(clip)))
        moves = moveset()
        for label, obj in (("Animations", manifest()), ("Moveset", moves)):
            path = art / f"{PREFIX}{label}.json"
            path.write_text(json.dumps(obj, indent=2) + "\n")
            meta_file(path, root, "TextScriptImporter")
        ensure_folders(root, ANIM)
        write_native(root, manifest(), guid, stable_id, meta_file, sheet_prefix=PREFIX, anim_dir=ANIM,
                     clip_prefix=f"{NAME}_", prefab=None)
        write_data(root, moves["primaryAttack"]["hitboxLocalUnits"][str(HIT_ID)])
        write_prefab(root)
    if not only_sumi:
        write_previews(root, flat)
    print(f"{NAME}: {len(flat)} animations, {sum(map(len, flat.values()))} frames")


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--output-root", type=Path, default=ROOT)
    ap.add_argument("--only-sumi", action="store_true", help="chỉ xuất .sumi.json (không ghi đè sheet Unity)")
    ap.add_argument("--only-previews", action="store_true", help="chỉ xuất GIF/contact sheet")
    a = ap.parse_args()
    write_outputs(a.output_root.resolve(), a.only_sumi, a.only_previews)
