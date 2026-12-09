#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art generator for the player "Ninja tóc trắng".

Vì sao procedural: nhân vật được dựng như một "con rối" (hip, lean, IK tay/chân, góc kiếm),
nên mọi frame dùng chung một model → tỉ lệ & bảng màu luôn nhất quán, và có thể chỉnh
pose / timing rồi build lại toàn bộ sprite sheet chỉ bằng một lệnh.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/ninja_sprites.py
    → Assets/_Project/Art/Characters/Player/Player_Ninja_<Anim>.png (+ .meta)  (dải ngang, frame 96×64)
    → Assets/_Project/Art/Characters/Player/Player_Ninja_Animations.json      (timing + animation events + vfx)
    → Assets/_Project/Art/VFX/VFX_<Name>.png (+ .meta)                         (VFX tách khỏi nhân vật, vd. vệt chém đòn 5)
    → Docs/Characters/img/*                                                    (strip, GIF, contact sheet phóng to)

File .meta sinh kèm đã cắt sẵn frame (Player_Ninja_<Anim>_0…N), PPU 16, Point, không nén, pivot (0.5, 0).
GUID & internalID cố định theo tên → build lại không làm mất tham chiếu trong clip / prefab.
Sau khi chạy: mở Unity → SecretMission ▸ Setup ▸ Build Player Animations (5.1) để cập nhật clip + Animator.

Quy ước: nhìn sang phải, chân chạm hàng pixel cuối, tâm frame = pivot Bottom Center, PPU 16.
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
W, H = 96, 64
CX = W // 2

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Player")
VFX_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "VFX")
DOC_IMG_DIR = os.path.join(ROOT, "Docs", "Characters", "img")

PAL = {
    "outline": (20, 17, 28),
    # shinobi shōzoku – chàm đêm
    "cloth_d": (29, 31, 50),
    "cloth": (45, 50, 76),
    "cloth_l": (72, 82, 116),
    # tóc trắng vuốt ngược
    "hair": (246, 244, 236),
    "hair_s": (200, 200, 218),
    "hair_d": (138, 136, 168),
    "skin": (234, 186, 152),
    "skin_s": (186, 128, 104),
    "eye": (20, 17, 28),
    # khăn quàng / khăn che mặt đỏ thẫm
    "red": (186, 44, 52),
    "red_s": (124, 28, 44),
    "red_l": (226, 86, 70),
    # thép
    "metal": (150, 162, 182),
    "metal_l": (228, 236, 244),
    "metal_d": (88, 98, 118),
    # đồng thau / vàng – tsuba, kojiri
    "gold": (222, 170, 70),
    "gold_d": (150, 104, 40),
    # bao kiếm sơn mài đen
    "saya": (28, 24, 38),
    "saya_l": (70, 60, 92),
    # dây quấn chân, chuôi kiếm
    "wrap": (214, 208, 196),
    "tan": (184, 148, 96),
    "tan_d": (124, 94, 60),
    "paper": (240, 228, 196),
    # VFX – vệt chém ánh trăng
    "fx_w": (255, 255, 255),
    "fx_c": (196, 236, 255),
    "fx_b": (110, 172, 236),
    "ghost": (112, 164, 236),
    "dust": (200, 188, 164),
    "dust_d": (150, 140, 124),
}


def rnd(v):
    return int(math.floor(v + 0.5))


class Layer:
    """RGBA layer vẽ bằng toạ độ local: x sang phải, y lên trên, gốc = pivot (giữa, đáy)."""

    def __init__(self):
        self.img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        self.px = self.img.load()

    def put(self, x, y, col, alpha=255):
        X = CX + rnd(x)
        Y = H - 1 - rnd(y)
        if 0 <= X < W and 0 <= Y < H:
            rgb = PAL[col] if isinstance(col, str) else col
            self.px[X, Y] = (*rgb, alpha)

    def get_alpha(self, x, y):
        X = CX + rnd(x)
        Y = H - 1 - rnd(y)
        if 0 <= X < W and 0 <= Y < H:
            return self.px[X, Y][3]
        return 0


# ──────────────────────────────────────────────────────────────────────────────
# Primitive
# ──────────────────────────────────────────────────────────────────────────────
BRUSH = {
    1: [(0, 0)],
    2: [(0, 0), (1, 0), (0, 1), (1, 1)],
    3: [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)],
    4: [(dx, dy) for dx in range(-1, 3) for dy in range(-1, 3) if not (dx in (-1, 2) and dy in (-1, 2))],
}


def stroke(layer, p0, p1, col, w=1):
    dist = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
    steps = max(1, int(dist * 4))
    seen = set()
    for i in range(steps + 1):
        t = i / steps
        x = rnd(p0[0] + (p1[0] - p0[0]) * t)
        y = rnd(p0[1] + (p1[1] - p0[1]) * t)
        for dx, dy in BRUSH[w]:
            if (x + dx, y + dy) not in seen:
                seen.add((x + dx, y + dy))
                layer.put(x + dx, y + dy, col)


def fill_tri(layer, a, b, c, col):
    xs = [a[0], b[0], c[0]]
    ys = [a[1], b[1], c[1]]

    def side(p, q, r):
        return (p[0] - r[0]) * (q[1] - r[1]) - (q[0] - r[0]) * (p[1] - r[1])

    for x in range(rnd(min(xs)) - 1, rnd(max(xs)) + 2):
        for y in range(rnd(min(ys)) - 1, rnd(max(ys)) + 2):
            p = (x, y)
            d1, d2, d3 = side(p, a, b), side(p, b, c), side(p, c, a)
            neg = d1 < 0 or d2 < 0 or d3 < 0
            pos = d1 > 0 or d2 > 0 or d3 > 0
            if not (neg and pos):
                layer.put(x, y, col)


def add(p, q, s=1.0):
    return (p[0] + q[0] * s, p[1] + q[1] * s)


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
# Đầu nhìn nghiêng sang phải. Tóc trắng vuốt ngược, trán & mắt lộ ra, khăn đỏ che từ mũi xuống.
HEAD = [
    "...WWWWW..",
    "..wWWWWWW.",
    ".wwWWWWWWW",
    "gwwwWWWWWW",
    "ggwwwWSgSS",
    ".ggwwSSSES",
    ".gRRRRRRRR",
    "..rRRRRRRR",
    "..rrRRRRr.",
    "...rrRRr..",
]
HEAD_KEYS = {
    "W": "hair", "w": "hair_s", "g": "hair_d", "S": "skin", "s": "skin_s",
    "E": "eye", "R": "red", "r": "red_s",
}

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


def draw_torso(layer, pose):
    hip, u, v, _, _ = skeleton(pose)
    a = 0.0
    while a <= TORSO_LEN:
        half = 3.0 + a * 0.12
        b = -half
        while b <= half + 0.01:
            p = add(add(hip, u, a), v, b)
            if a < 2.0:
                col = "red_s" if a >= 0.5 else "saya"             # obi + mép dưới
                if abs(b - 1.5) < 0.6 and 0.5 <= a < 2.0:
                    col = "red"                                   # nút thắt obi
            elif b < -half + 1.5:
                col = "cloth_d"
            elif a > 6.5 and abs(b - (a - 8.0) - 0.5) < 0.55:
                col = "cloth_l"                                   # vạt áo chéo
            elif b > half - 1.2 and a > 4:
                col = "cloth_l"
            else:
                col = "cloth"
            layer.put(p[0], p[1], col)
            b += 0.5
        a += 0.5
    # shuriken trên obi (công cụ nhẫn giả)
    s = add(add(hip, u, 1.0), v, -1.5)
    for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
        layer.put(s[0] + dx, s[1] + dy, "metal_l" if (dx, dy) == (0, 0) else "metal")


def draw_head(layer, pose):
    _, u, v, _, neck = skeleton(pose)
    ox = rnd(neck[0]) - 4
    oy = rnd(neck[1]) - 1
    sway = pose["hair_sway"]
    # tóc vuốt ngược: 3 chỏm nhọn bay ra sau
    spikes = [
        ((ox + 3, oy + 9), (ox + 1, oy + 7), (ox - 4 + sway, oy + 11)),
        ((ox + 1, oy + 8), (ox + 0, oy + 5), (ox - 6 + sway, oy + 7)),
        ((ox + 1, oy + 6), (ox + 1, oy + 3), (ox - 4 + sway, oy + 3 + sway // 2)),
    ]
    for a, b, tip in spikes:
        fill_tri(layer, a, b, tip, "hair_s")
        stroke(layer, a, tip, "hair")
        stroke(layer, b, tip, "hair_d")
    for r, row in enumerate(HEAD):
        for c, ch in enumerate(row):
            if ch == ".":
                continue
            layer.put(ox + c, oy + (len(HEAD) - 1 - r), HEAD_KEYS[ch])


def draw_scarf(layer, pose):
    _, u, v, _, neck = skeleton(pose)
    start = add(neck, v, -2)
    base = math.radians(pose["scarf_angle"])
    for tail, (off, ln) in enumerate(((0.0, pose["scarf_len"]), (-1.6, pose["scarf_len"] - 3))):
        prev = add(start, (0, off))
        for i in range(1, ln + 1):
            wave = math.sin(i * 0.7 + pose["scarf_phase"] + tail * 1.3) * pose["scarf_wave"] * min(1.0, i / 4)
            perp = (-math.sin(base), math.cos(base))
            p = add(add(start, (0, off)), (math.cos(base) * i, math.sin(base) * i))
            p = add(p, perp, wave)
            w = 2 if i < ln - 3 else 1
            stroke(layer, prev, p, "red" if tail == 0 else "red_s", w)
            prev = p


def leg_points(pose, near):
    hip, u, v, _, _ = skeleton(pose)
    root = add(hip, v, 1.0 if near else -1.0)
    foot = pose["nf"] if near else pose["ff"]
    knee, ankle = ik(root, (foot[0], foot[1] + 1), THIGH, SHIN, +1)
    return root, knee, ankle


def draw_leg(layer, pose, near):
    root, knee, ankle = leg_points(pose, near)
    thigh_col = "cloth" if near else "cloth_d"
    shin_col = "cloth" if near else "saya"
    stroke(layer, root, knee, thigh_col, 3)
    stroke(layer, knee, ankle, shin_col, 3 if near else 2)
    if near:
        # kyahan – dây quấn ống chân
        for t in (0.35, 0.7):
            p = (knee[0] + (ankle[0] - knee[0]) * t, knee[1] + (ankle[1] - knee[1]) * t)
            layer.put(p[0] - 1, p[1], "cloth_l")
            layer.put(p[0], p[1] + 1, "cloth_l")
        # kunai giắt đùi
        m = (root[0] + (knee[0] - root[0]) * 0.55, root[1] + (knee[1] - root[1]) * 0.55)
        layer.put(m[0] - 1, m[1], "tan_d")
        layer.put(m[0], m[1], "tan_d")
        layer.put(m[0] + 1, m[1], "tan_d")
        layer.put(m[0] - 1, m[1] + 1, "metal")
        layer.put(m[0] - 1, m[1] - 1, "metal_l")
        layer.put(m[0] - 1, m[1] - 2, "metal_l")
    # tabi
    toe = (ankle[0] + 3, ankle[1] - 1)
    stroke(layer, (ankle[0], ankle[1] - 1), toe, "saya", 2)
    if near:
        layer.put(toe[0], toe[1] + 1, "cloth_d")


def arm_points(pose, near):
    _, u, v, shoulder, _ = skeleton(pose)
    root = add(shoulder, v, 0.5 if near else -1.0)
    hand = pose["nh"] if near else pose["fh"]
    elbow, wrist = ik(root, hand, UPPER_ARM, FOREARM, pose["n_bend"] if near else pose["f_bend"])
    return root, elbow, wrist


def draw_arm(layer, pose, near):
    root, elbow, wrist = arm_points(pose, near)
    stroke(layer, root, elbow, "cloth" if near else "cloth_d", 2 if near else 2)
    stroke(layer, elbow, wrist, "metal_d" if near else "saya", 2)   # tekko – giáp tay
    if near:
        mid = ((elbow[0] + wrist[0]) / 2, (elbow[1] + wrist[1]) / 2)
        layer.put(mid[0], mid[1] + 1, "metal")
    layer.put(wrist[0], wrist[1], "skin")
    layer.put(wrist[0] + 1, wrist[1], "skin_s")


def koiguchi(pose):
    hip, u, v, _, _ = skeleton(pose)
    return add(add(hip, v, 2.0), u, 1.5)


def draw_saya(layer, pose):
    mouth = koiguchi(pose)
    d = dir_of(pose["saya_angle"])
    end = add(mouth, d, 15)
    stroke(layer, mouth, end, "saya", 2)
    n = (-d[1], d[0])
    stroke(layer, add(mouth, n, 1), add(end, n, 1), "saya_l", 1)
    layer.put(end[0], end[1], "gold")
    layer.put(end[0] + d[0], end[1] + d[1], "gold_d")
    # sageo – dây buộc bao kiếm
    layer.put(mouth[0] - 2, mouth[1] - 1, "red_l")
    layer.put(mouth[0] - 2, mouth[1] - 2, "red")
    layer.put(mouth[0] - 3, mouth[1] - 3, "red_s")
    if pose["sword"] == "sheathed":
        hd = dir_of(pose["saya_angle"] - 180)
        tn = (-hd[1], hd[0])
        stroke(layer, add(mouth, tn, -1), add(mouth, tn, 1), "gold")
        for i in range(1, 6):
            q = add(mouth, hd, i)
            layer.put(q[0], q[1], "wrap" if i % 2 else "saya")
        layer.put(*add(mouth, hd, 6), "gold_d")


def sword_points(pose):
    hand = arm_points(pose, pose["sword_hand"] == "nh")[2]
    d = dir_of(pose["sword_angle"])
    return hand, d


def draw_sword(layer, pose):
    hand, d = sword_points(pose)
    n = (-d[1], d[0])
    # tsuka quấn dây
    for i in range(-3, 2):
        q = add(hand, d, i)
        layer.put(q[0], q[1], "wrap" if i % 2 else "saya")
    tsuba = add(hand, d, 2)
    stroke(layer, add(tsuba, n, -1), add(tsuba, n, 1), "gold")
    blade0 = add(hand, d, 3)
    tip = add(hand, d, 3 + BLADE_LEN)
    stroke(layer, blade0, tip, "metal_l")
    stroke(layer, add(blade0, n, 1), add(add(hand, d, 3 + BLADE_LEN - 3), n, 1), "metal")
    return tip


def sword_tip(pose):
    hand, d = sword_points(pose)
    return add(hand, d, 3 + BLADE_LEN)


def render_figure(pose):
    """Ghép nhân vật theo lớp (sau → trước), mỗi lớp có viền riêng để tay/chân tách khỏi thân."""
    back = Layer()
    draw_scarf(back, pose)
    # makimono – cuộn giấy mật lệnh đeo chéo sau lưng
    hip, u, v, shoulder, _ = skeleton(pose)
    top = add(add(shoulder, v, -3), u, 2)
    bot = add(add(hip, v, -4.5), u, 3)
    stroke(back, top, bot, "tan", 3)
    stroke(back, add(top, u, 0), add(top, u, 1), "paper", 2)
    mid = ((top[0] + bot[0]) / 2, (top[1] + bot[1]) / 2)
    back.put(mid[0], mid[1], "red")
    draw_leg(back, pose, near=False)
    if pose["draw_far_arm"]:
        draw_arm(back, pose, near=False)
    if pose["sword"] == "hand" and pose["sword_z"] == "back":
        draw_sword(back, pose)

    body = Layer()
    draw_torso(body, pose)
    draw_head(body, pose)
    draw_leg(body, pose, near=True)

    saya = Layer()
    draw_saya(saya, pose)

    front = Layer()
    draw_arm(front, pose, near=True)

    sword = Layer()
    if pose["sword"] == "hand" and pose["sword_z"] == "front":
        draw_sword(sword, pose)

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for lay in (back, body, saya, front, sword):
        img.alpha_composite(outlined(lay))
    if pose["flip"]:
        img = img.transpose(Image.FLIP_LEFT_RIGHT)
        shifted = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        shifted.paste(img, (-1, 0))
        img = shifted
    return img


def ghost_of(img, alpha, dx):
    """Afterimage: silhouette tô màu lam trong suốt, dịch dx pixel."""
    g = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sp = img.load()
    gp = g.load()
    rgb = PAL["ghost"]
    for y in range(H):
        for x in range(W):
            if sp[x, y][3] > 0:
                nx = x + dx
                if 0 <= nx < W:
                    gp[nx, y] = (*rgb, alpha)
    return g


# ──────────────────────────────────────────────────────────────────────────────
# VFX (không viền – vệt chém ánh trăng)
# ──────────────────────────────────────────────────────────────────────────────
def dithered(x, y, strength):
    if strength >= 0.85:
        return False
    if strength >= 0.55:
        return (rnd(x) + rnd(y)) % 2 == 0 and (rnd(x) // 2 + rnd(y)) % 2 == 0
    if strength >= 0.3:
        return (rnd(x) + rnd(y)) % 2 == 0
    return not (rnd(x) % 2 == 0 and rnd(y) % 2 == 0)


def arc_smear(fx, center, r, a_from, a_to, width, strength=1.0, ry_scale=1.0):
    """Vệt cung: đầu (a_to, phía lưỡi kiếm) dày, đuôi (a_from) mảnh dần."""
    span = abs(a_to - a_from)
    steps = max(8, int(span * r / 12))
    for i in range(steps + 1):
        t = i / steps
        ang = math.radians(a_from + (a_to - a_from) * t)
        lw = max(1, rnd(width * (t ** 0.8) * (0.55 + 0.45 * strength)))
        for k in range(lw):
            rr = r - k
            x = center[0] + rr * math.cos(ang)
            y = center[1] + rr * ry_scale * math.sin(ang)
            if dithered(x, y, strength):
                continue
            if k == 0:
                col = "fx_w"
            elif k <= lw * 0.5:
                col = "fx_c"
            else:
                col = "fx_b"
            fx.put(x, y, col)


def line_slash(fx, p0, p1, width, strength=1.0):
    """Đường chém thẳng hình thấu kính (dày ở giữa, nhọn hai đầu)."""
    d = (p1[0] - p0[0], p1[1] - p0[1])
    ln = math.hypot(*d)
    u = (d[0] / ln, d[1] / ln)
    n = (-u[1], u[0])
    steps = int(ln * 2)
    for i in range(steps + 1):
        t = i / steps
        c = add(p0, d, t)
        half = width * math.sin(math.pi * t) / 2
        k = -half
        while k <= half + 0.01:
            q = add(c, n, k)
            if not dithered(q[0], q[1], strength):
                edge = abs(k) / max(half, 0.01)
                fx.put(q[0], q[1], "fx_w" if edge < 0.4 else ("fx_c" if edge < 0.8 else "fx_b"))
            k += 0.5


def star(fx, p, size, strength=1.0):
    fx.put(p[0], p[1], "fx_w")
    for i in range(1, size + 1):
        col = "fx_w" if i < size else "fx_c"
        for dx, dy in ((i, 0), (-i, 0), (0, i), (0, -i)):
            if not dithered(p[0] + dx, p[1] + dy, strength):
                fx.put(p[0] + dx, p[1] + dy, col)
    if size >= 3:
        for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            fx.put(p[0] + dx, p[1] + dy, "fx_c")


def dust(fx, p, r, strength=1.0):
    for dx in range(-r, r + 1):
        for dy in range(0, r + 1):
            if dx * dx + (dy * 1.6) ** 2 <= r * r and not dithered(p[0] + dx, p[1] + dy, strength):
                fx.put(p[0] + dx, p[1] + dy, "dust" if dy > r / 3 else "dust_d")


def speed_lines(fx, x0, x1, ys, strength=1.0):
    for i, y in enumerate(ys):
        a = x0 + (i % 3) * 4
        for x in range(rnd(a), rnd(x1)):
            if not dithered(x, y, strength * (0.4 + 0.6 * (x - a) / max(1, x1 - a))):
                fx.put(x, y, "fx_c" if (x - a) > (x1 - a) * 0.6 else "fx_b")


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
                sword="hand", sword_angle=28, saya_angle=205)
    base.update(kw)
    return P(**base)


def anim_idle():
    frames = []
    for i in range(6):
        bob = (0, 0, 1, 1, 1, 0)[i]
        frames.append(frame(P(
            hip=(0, 13 - bob), nh=(5, 15 - bob), fh=(-1, 8 - bob),
            scarf_phase=i * (2 * math.pi / 6), scarf_wave=1.2,
            hair_sway=(0, 0, 1, 1, 0, 0)[i],
        )))
    return frames


def anim_sheathe():
    """Nōtō – tra kiếm vào bao khi combo hết hạn ở đòn 1–4."""
    poses = [
        chudan(sword_angle=-15, nh=(6, 13), fh=(5, 13)),
        chudan(lean=4, nh=(2, 15), fh=(-1, 13), sword_angle=196, sword_hand="nh"),
        P(nh=(4, 15), scarf_phase=1.0),
        P(scarf_phase=2.0),
    ]

    def glint(fx, pose):
        star(fx, add(koiguchi(pose), (1, 1)), 2)

    return [frame(poses[0]), frame(poses[1]), frame(poses[2], glint), frame(poses[3])]


def anim_attack1():
    """Đòn 1 – Kesa-giri (袈裟斬り): rút kiếm, chém chéo từ vai xuống. Đơn giản, nhanh."""
    raise_ = P(hip=(0, 12), lean=-4, nf=(5, 0), ff=(-4, 0), nh=(2, 23), fh=(1, 22),
               sword="hand", sword_angle=110, scarf_angle=200)
    wind = P(hip=(-1, 12), lean=-8, nf=(5, 0), ff=(-4, 0), nh=(-1, 26), fh=(-2, 25),
             sword="hand", sword_angle=140, n_bend=1, f_bend=1, scarf_angle=210)
    mid = P(hip=(1, 12), lean=8, nf=(7, 0), ff=(-4, 0), nh=(7, 21), fh=(6, 21),
            sword="hand", sword_angle=35, scarf_angle=195)
    hit = P(hip=(2, 11), lean=18, nf=(9, 0), ff=(-4, 0), nh=(10, 13), fh=(9, 13),
            sword="hand", sword_angle=-40, scarf_angle=185, scarf_wave=1.6)
    follow = P(hip=(2, 11), lean=20, nf=(9, 0), ff=(-4, 0), nh=(8, 10), fh=(7, 10),
               sword="hand", sword_angle=-70, scarf_angle=195)
    settle = chudan(hip=(2, 12), lean=10, nf=(8, 0), nh=(7, 13), fh=(6, 13), sword_angle=-15)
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
    drop = P(hip=(0, 11), lean=16, nf=(6, 0), ff=(-5, 0), nh=(-1, 9), fh=(-2, 9),
             sword="hand", sword_angle=205, sword_z="back", n_bend=1, f_bend=1, scarf_angle=200)
    rise = P(hip=(2, 11), lean=12, nf=(8, 0), ff=(-5, 0), nh=(6, 10), fh=(5, 10),
             sword="hand", sword_angle=-55, scarf_angle=190)
    hit = P(hip=(3, 14), lean=-6, nf=(9, 1), ff=(-3, 0), nh=(8, 23), fh=(7, 23),
            sword="hand", sword_angle=62, scarf_angle=230, scarf_wave=1.6)
    follow = P(hip=(3, 14), lean=-8, nf=(8, 0), ff=(-3, 0), nh=(5, 27), fh=(4, 27),
               sword="hand", sword_angle=98, n_bend=1, f_bend=1, scarf_angle=225)
    settle = P(hip=(3, 13), lean=-3, nf=(8, 0), ff=(-3, 0), nh=(5, 23), fh=(4, 23),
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
    wind = P(hip=(0, 12), lean=10, nf=(6, 0), ff=(-5, 0), nh=(-4, 15), fh=(-5, 15),
             sword="hand", sword_angle=178, sword_z="back", n_bend=1, f_bend=1, scarf_angle=200)
    cut1 = P(hip=(1, 12), lean=12, nf=(6, 0), ff=(-5, 0), nh=(9, 17), fh=(8, 17),
             sword="hand", sword_angle=2, scarf_angle=175, scarf_wave=1.8)
    spin = P(hip=(1, 12), lean=8, nf=(5, 0), ff=(-4, 0), nh=(7, 17), fh=(6, 17),
             sword="hand", sword_angle=-4, flip=True, scarf_angle=200)
    cut2 = P(hip=(3, 12), lean=14, nf=(9, 0), ff=(-4, 0), nh=(10, 16), fh=(9, 16),
             sword="hand", sword_angle=-4, scarf_angle=172, scarf_wave=2.0)
    wrap = P(hip=(3, 12), lean=10, nf=(9, 0), ff=(-4, 0), nh=(0, 17), fh=(-1, 17),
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
    crouch = P(hip=(0, 10), lean=16, nf=(5, 0), ff=(-4, 0), nh=(3, 20), fh=(2, 20),
               sword="hand", sword_angle=118, scarf_angle=205)
    hop = P(hip=(1, 18), lean=-6, nf=(5, 6), ff=(-3, 5), nh=(1, 32), fh=(0, 32),
            sword="hand", sword_angle=100, n_bend=1, f_bend=1, scarf_angle=245, scarf_wave=1.4)
    peak = P(hip=(2, 20), lean=-12, nf=(6, 10), ff=(-2, 8), nh=(-1, 33), fh=(-2, 33),
             sword="hand", sword_angle=150, n_bend=1, f_bend=1, scarf_angle=230)
    down = P(hip=(3, 15), lean=12, nf=(8, 4), ff=(-3, 3), nh=(10, 22), fh=(9, 22),
             sword="hand", sword_angle=18, scarf_angle=110, scarf_wave=1.2)
    impact = P(hip=(4, 9), lean=26, nf=(11, 0), ff=(-4, 0), nh=(12, 9), fh=(11, 9),
               sword="hand", sword_angle=-80, scarf_angle=120, scarf_wave=0.8)
    hold = P(hip=(4, 9), lean=26, nf=(11, 0), ff=(-4, 0), nh=(12, 9), fh=(11, 9),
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
SENKO_SLASHES = [
    ((-44, 7), (-17, 27)),
    ((-41, 30), (-20, 4)),
    ((-47, 19), (-13, 15)),
    ((-35, 2), (-27, 33)),
    ((-45, 25), (-24, 12)),
    ((-30, 29), (-14, 9)),
]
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
    iai = P(hip=(-1, 10), lean=22, nf=(7, 0), ff=(-6, 0), nh=(5, 13), fh=(1, 11),
            scarf_angle=200, saya_angle=195)
    coil = P(hip=(-2, 9), lean=28, nf=(7, 0), ff=(-7, 0), nh=(4, 12), fh=(1, 10),
             scarf_angle=190, saya_angle=190, scarf_wave=0.6)
    dash = P(hip=(4, 10), lean=52, nf=(11, 1), ff=(-9, 3), nh=(5, 12), fh=(4, 12),
             sword="hand", sword_angle=186, sword_z="back", n_bend=1, f_bend=1,
             scarf_angle=178, scarf_wave=0.5, scarf_len=15, hair_sway=-2, saya_angle=188)
    dash2 = dict(dash)
    dash2.update(scarf_phase=1.5, nf=(12, 2), ff=(-8, 2))
    skid = P(hip=(2, 11), lean=30, nf=(10, 0), ff=(-6, 0), nh=(-2, 12), fh=(-3, 12),
             sword="hand", sword_angle=200, sword_z="back", n_bend=1, f_bend=1,
             scarf_angle=172, scarf_wave=1.2, scarf_len=14, saya_angle=195)
    zanshin = P(hip=(1, 12), lean=14, nf=(8, 0), ff=(-5, 0), nh=(3, 15), fh=(0, 14),
                sword="hand", sword_angle=198, n_bend=1, f_bend=1, scarf_angle=185, saya_angle=198)
    click = P(hip=(1, 13), lean=6, nf=(7, 0), ff=(-4, 0), nh=(5, 15),
              scarf_angle=200, scarf_wave=1.2)
    fade = P(hip=(1, 13), lean=4, nf=(6, 0), ff=(-3, 0), nh=(5, 15),
             scarf_angle=205, scarf_phase=1.0)
    rest = P(hip=(1, 13), lean=4, nf=(5, 0), ff=(-3, 0), scarf_phase=2.0)

    def glint(size):
        def fx(layer, pose):
            star(layer, add(koiguchi(pose), (1, 1)), size)
        return fx

    def dash_fx(streak_strength, n_lines):
        def fx(layer, pose):
            line_slash(layer, (-46, 15), (2, 15), 3, streak_strength)
            speed_lines(layer, -46, -6, [6, 10, 22, 26][:n_lines], 0.8)
            dust(layer, (-12, 0), 3, 0.6)
        return fx

    ghost_pose = dict(dash)
    return [
        frame(iai, glint(2)),
        frame(coil, lambda l, p: (glint(4)(l, p), dust(l, (-9, 0), 2, 0.7))),
        frame(dash, dash_fx(1.0, 4), ghosts=[(ghost_pose, -14, 150), (iai, -28, 90), (coil, -40, 50)]),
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
        vfx(senko_burst(6, 4, 1.0, flash=True, sparks=[((-40, 26), 2), ((-20, 8), 2), ((-34, 6), 1)])),
        vfx(senko_burst(6, 3, 0.45, sparks=[((-44, 30), 1), ((-16, 4), 1)])),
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
            hair_sway=-1 - (i % 2), saya_angle=196,
        ), (lambda l, p: dust(l, (-7, 0), 2, 0.5)) if i in (2, 6) else None))
    return frames


def anim_jump():
    """Bật nhảy: duỗi người lên, chân thu dần, khăn rủ xuống phía sau."""
    launch = P(hip=(0, 13), lean=6, nf=(3, 2), ff=(-4, 0), nh=(4, 18), fh=(-3, 10),
               scarf_angle=230, scarf_wave=0.8, hair_sway=-1)
    rise = P(hip=(0, 14), lean=2, nf=(3, 5), ff=(-3, 3), nh=(5, 17), fh=(-4, 12),
             scarf_angle=245, scarf_wave=1.0, hair_sway=-1, saya_angle=210)
    tuck = P(hip=(0, 14), lean=4, nf=(4, 7), ff=(-2, 5), nh=(5, 16), fh=(-4, 13),
             scarf_angle=240, scarf_wave=1.2, scarf_phase=1.0, saya_angle=212)
    return [frame(launch, lambda l, p: dust(l, (0, 0), 3, 0.6)), frame(rise), frame(tuck)]


def _tucked(phase):
    return P(hip=(0, 15), lean=10, nf=(5, 9), ff=(2, 7), nh=(6, 12), fh=(3, 11),
             scarf_angle=200, scarf_wave=1.4, scarf_phase=phase, saya_angle=215)


def _rotated(img, angle):
    """Xoay frame quanh hông (lộn nhào). Bội số 90° nên không vỡ pixel."""
    return img.rotate(angle, resample=Image.NEAREST, center=(CX, H - 1 - 17))


def anim_double_jump():
    """Lộn nhào một vòng trên không, vòng gió dưới chân ở frame đầu."""
    puff = frame(_tucked(0.0), lambda l, p: (arc_smear(l, (0, 4), 7, 200, 340, 2, 0.6, ry_scale=0.35),
                                             dust(l, (0, 0), 2, 0.3)))
    frames = [puff]
    for k, angle in enumerate((-90, -180, -270)):
        frames.append(_rotated(frame(_tucked(1.0 + k)), angle))
    frames.append(frame(P(hip=(0, 14), lean=4, nf=(4, 5), ff=(-2, 4), nh=(5, 16), fh=(-4, 12),
                          scarf_angle=215, scarf_wave=1.2, saya_angle=210)))
    return frames


def anim_fall():
    """Rơi: tay mở cân bằng, khăn & tóc bị gió hất ngược lên."""
    frames = []
    for i in range(2):
        frames.append(frame(P(
            hip=(0, 13), lean=0, nf=(3, 3 - i), ff=(-3, 1), nh=(6, 20 + i), fh=(-5, 18 - i),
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
    kick = P(hip=(-1, 10), lean=34, nf=(6, 0), ff=(-7, 0), nh=(-5, 10), fh=(-6, 9),
             n_bend=1, f_bend=1, scarf_angle=190, scarf_wave=0.8, hair_sway=-1, saya_angle=192)

    def streak(phase, near_foot, far_foot):
        return P(hip=(2, 9), lean=56, nf=near_foot, ff=far_foot, nh=(-7, 10), fh=(-8, 8),
                 n_bend=1, f_bend=1, scarf_angle=178, scarf_wave=0.5, scarf_len=16,
                 scarf_phase=phase, hair_sway=-3, saya_angle=186)

    s1 = streak(0.0, (10, 1), (-10, 3))
    s2 = streak(1.6, (11, 2), (-9, 2))
    s3 = streak(3.2, (10, 1), (-10, 3))
    skid = P(hip=(1, 10), lean=24, nf=(8, 0), ff=(-6, 0), nh=(-3, 11), fh=(-5, 10),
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
    recoil = P(hip=(-2, 12), lean=-18, nf=(4, 0), ff=(-5, 0), nh=(6, 20), fh=(1, 19),
               n_bend=1, f_bend=1, scarf_angle=20, scarf_wave=1.6, hair_sway=2, saya_angle=220)
    stagger = P(hip=(-2, 12), lean=-10, nf=(3, 0), ff=(-5, 0), nh=(4, 16), fh=(0, 14),
                scarf_angle=60, scarf_wave=1.4, hair_sway=1, saya_angle=212)
    recover = P(hip=(-1, 13), lean=2, nf=(4, 0), ff=(-4, 0), nh=(5, 15),
                scarf_angle=170, scarf_wave=1.2)

    def hit_flash(layer, pose):
        star(layer, (5, 19), 4)

    return [frame(recoil, hit_flash), frame(stagger), frame(recover)]


def anim_death():
    """Gục ngã: giật ngửa → khuỵu gối → đổ sấp về trước, khăn rủ xuống đất."""
    recoil = P(hip=(-2, 12), lean=-18, nf=(4, 0), ff=(-5, 0), nh=(6, 20), fh=(1, 19),
               n_bend=1, f_bend=1, scarf_angle=20, scarf_wave=1.6, hair_sway=2, saya_angle=220)
    kneel = P(hip=(-1, 7), lean=20, nf=(5, 0), ff=(-6, 0), nh=(5, 6), fh=(3, 5),
              scarf_angle=200, scarf_wave=0.8, saya_angle=200)
    slump = P(hip=(-1, 6), lean=48, nf=(6, 0), ff=(-6, 0), nh=(9, 2), fh=(8, 1),
              scarf_angle=230, scarf_wave=0.6, saya_angle=190)
    # Nằm sấp: dựng thế đứng duỗi thẳng rồi xoay 90° theo chiều kim đồng hồ (mặt úp xuống đất).
    prone = P(hip=(0, 13), lean=0, nf=(1, 0), ff=(-1, 0), nh=(4, 21), fh=(3, 20),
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
                n_bend=-1, f_bend=-1, scarf_angle=258, scarf_wave=0.6, scarf_phase=phase,
                scarf_len=11, hair_sway=0, saya_angle=236)
    base.update(kw)
    return P(**base)


def anim_ledge_grab():
    """Chộp mép khi đang rơi: tay duỗi căng theo đà → co tay hãm lại → bàn chân tì vào vách → treo yên."""
    catch = _hang(hip=(1, 13), lean=-2, nf=(2, 0), ff=(0, 1), scarf_angle=115, scarf_wave=1.2,
                  hair_sway=1, saya_angle=222)
    brace = _hang(hip=(1, 16), lean=-4, nf=(2, 4), ff=(0, 6), scarf_angle=170, scarf_wave=1.0,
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
    pull = _hang(hip=(1, 18), lean=-2, nf=(2, 9), ff=(0, 6), n_bend=1, f_bend=1, scarf_angle=250, phase=0.5)
    heave = P(hip=(2, 22), lean=10, nf=(3, 13), ff=(1, 8), nh=(face + 1, top), fh=(face - 1, top),
              n_bend=1, f_bend=1, scarf_angle=235, scarf_wave=0.8, saya_angle=228)
    mantle = P(hip=(4, 26), lean=30, nf=(3, 18), ff=(1, 12), nh=(11, top), fh=(9, top),
               n_bend=1, f_bend=1, scarf_angle=215, scarf_wave=1.0, saya_angle=215, hair_sway=-1)
    knee = P(hip=(8, 31), lean=36, nf=(10, top), ff=(3, 22), nh=(14, top), fh=(12, top),
             n_bend=1, f_bend=1, scarf_angle=200, scarf_wave=1.0, saya_angle=205, hair_sway=-1)
    over = P(hip=(11, 36), lean=26, nf=(13, top), ff=(8, top), nh=(16, top + 3), fh=(13, top + 2),
             n_bend=1, f_bend=1, scarf_angle=195, scarf_wave=1.0, scarf_phase=1.0, saya_angle=200)
    crouch = P(hip=(CLIMB_END_X, top + 8), lean=12, nf=(CLIMB_END_X + 3, top), ff=(CLIMB_END_X - 3, top),
               nh=(CLIMB_END_X + 5, top + 10), fh=(CLIMB_END_X + 1, top + 8),
               scarf_angle=200, scarf_wave=1.0, scarf_phase=2.0, saya_angle=200)
    rise = P(hip=(CLIMB_END_X, top + 10), lean=8, nf=(CLIMB_END_X + 3, top), ff=(CLIMB_END_X - 3, top),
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
        for x in range(CX + LEDGE_FACE_X, W):
            for y in range(H - LEDGE_TOP_Y, H):
                bg.putpixel((x, y), (*(LEDGE_STONE_TOP if y == H - LEDGE_TOP_Y else LEDGE_STONE), 255))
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
  spritePixelsToUnits: 16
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
    manifest = {"frameWidth": W, "frameHeight": H, "pixelsPerUnit": 16, "animations": [], "vfx": []}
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
        scale = 4
        ledge = anim.get("ledge", False)
        gif_frames = [preview_frame(f, scale, ledge).convert("RGB") for f in preview]
        gif_frames[0].save(
            os.path.join(DOC_IMG_DIR, f"{sheet_name}.gif"), save_all=True,
            append_images=gif_frames[1:], duration=[d * 2 for d in anim["durations"]], loop=0,
            disposal=2)
        contact_rows.append([preview_frame(f, 3, ledge) for f in preview])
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
    cw, ch = W * 3, H * 3
    contact = Image.new("RGBA", (cw * cols + 2 * (cols - 1), ch * len(contact_rows) + 2 * (len(contact_rows) - 1)),
                        (10, 10, 16, 255))
    for r, row in enumerate(contact_rows):
        for c, img in enumerate(row):
            contact.paste(img, (c * (cw + 2), r * (ch + 2)))
    contact.convert("RGB").save(os.path.join(DOC_IMG_DIR, "Player_Ninja_ContactSheet.png"))

    # Design sheet: Idle frame 0, cắt sát nhân vật, phóng to ×8
    idle0 = anim_idle()[0]
    left, top, right, _ = idle0.getbbox()
    pad = 3
    box = (max(0, left - pad), max(0, top - pad), min(W, right + pad), H)
    hero = preview_frame(idle0, 1).crop(box)
    hero = hero.resize((hero.width * 8, hero.height * 8), Image.NEAREST)
    hero.convert("RGB").save(os.path.join(DOC_IMG_DIR, "Player_Ninja_Design.png"))
    print("Generated", len(ANIMATIONS), "animations +", len(VFX_ANIMATIONS), "VFX →", os.path.relpath(ART_DIR, ROOT))


if __name__ == "__main__":
    sys.exit(main())
