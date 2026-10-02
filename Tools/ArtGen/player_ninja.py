#!/usr/bin/env python3
"""
Sinh sprite sheet cho nhân vật chính "Ninja tóc trắng" (CLAUDE.md mục 1.2 & 5.4).

- Mỗi animation là 1 dải ngang (horizontal strip) các frame 48x48 px.
- Nhân vật cao ~28 px (≈1.75 unit với PPU 16), quay mặt sang PHẢI (lật bằng SpriteRenderer.flipX).
- Chân nhân vật đặt cách đáy frame 1 px (dành chỗ cho viền) → pivot (0.5, 1/48).
- Kèm file .meta (TextureImporter, Sprite Mode = Multiple) đã cắt sẵn từng frame,
  PPU 16, Filter Point, không nén – Unity import xong là dùng được ngay, không cần Sprite Editor.

Chạy lại script để tái tạo asset (GUID cố định theo tên file → không làm hỏng tham chiếu):
    pip install pillow
    python3 Tools/ArtGen/player_ninja.py            # ghi vào Assets/_Project/Art/Characters/Player/
    python3 Tools/ArtGen/player_ninja.py --preview out_dir   # thêm ảnh preview phóng to + GIF
"""
from __future__ import annotations

import argparse
import hashlib
import math
from dataclasses import dataclass, field, replace
from pathlib import Path

from PIL import Image

# ----------------------------------------------------------------------------- constants
FRAME = 48
CX = 24          # tâm ngang của nhân vật trong frame
GY = FRAME - 2   # hàng pixel của bàn chân (chừa 1 hàng cho viền)
PPU = 16

OUT_DIR = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/Characters/Player"
SHEET_PREFIX = "Player_Ninja_"

# Bảng màu – tông tối của shinobi shōzoku, điểm nhấn đỏ thẫm ở khăn/đai, tóc trắng.
OUTLINE = (14, 12, 22, 255)
CLOTH_BACK = (30, 32, 50, 255)
CLOTH = (46, 50, 76, 255)
CLOTH_HI = (70, 78, 112, 255)
MASK = (36, 38, 60, 255)
SASH = (164, 34, 44, 255)
SASH_DARK = (110, 22, 34, 255)
SKIN = (234, 192, 152, 255)
EYE = (18, 16, 28, 255)
HAIR = (244, 244, 240, 255)
HAIR_SHADE = (184, 192, 210, 255)
TABI = (96, 92, 104, 255)
METAL = (226, 232, 240, 255)
TSUBA = (204, 162, 64, 255)
HILT = (72, 44, 52, 255)
SAYA = (58, 30, 36, 255)
GHOST = (110, 150, 220)
SLASH_CORE = (255, 255, 255, 235)
SLASH_EDGE = (176, 214, 255, 150)
DUST = (200, 190, 170, 150)

Vec = tuple[float, float]


# ----------------------------------------------------------------------------- pose model
@dataclass
class Pose:
    """Toạ độ khớp tính bằng pixel: x sang phải, y hướng LÊN, gốc = giữa hai chân trên mặt đất."""
    hip: Vec = (0, 11)
    shoulder: Vec = (1, 19)
    head: Vec = (2, 23)
    knee_b: Vec = (-1, 6)
    foot_b: Vec = (-2, 0)
    knee_f: Vec = (2, 6)
    foot_f: Vec = (2, 0)
    elbow_b: Vec = (-1, 15)
    hand_b: Vec = (-1, 12)
    elbow_f: Vec = (3, 15)
    hand_f: Vec = (4, 12)
    sword: float | None = None   # góc lưỡi kiếm (độ, 0 = thẳng về trước) khi cầm; None = kiếm trong vỏ
    wind: Vec = (0.0, 0.0)       # gió thổi tóc/khăn (cộng dồn theo chiều dài)
    wave: float = 0.0            # pha sóng của khăn
    offset: Vec = (0, 0)         # dịch toàn bộ nhân vật
    slash: tuple | None = None   # (tâm, bán kính, góc đầu, góc cuối) – vệt chém
    ghosts: int = 0              # số bóng mờ (afterimage) khi dash
    dust: list = field(default_factory=list)
    flash: bool = False          # chớp trắng khi trúng đòn
    lying: bool = False          # tư thế nằm (Death) – đầu/tóc vẽ ngang


# ----------------------------------------------------------------------------- raster helpers
class Canvas:
    def __init__(self) -> None:
        self.img = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
        self.px = self.img.load()
        self.ox = 0.0
        self.oy = 0.0

    def to_img(self, p: Vec) -> tuple[int, int]:
        return round(CX + p[0] + self.ox), round(GY - p[1] - self.oy)

    def plot_i(self, x: int, y: int, col) -> None:
        if 0 <= x < FRAME and 0 <= y < FRAME:
            self.px[x, y] = col

    def plot(self, p: Vec, col) -> None:
        self.plot_i(*self.to_img(p), col)

    def line(self, a: Vec, b: Vec, col, w: int = 1) -> None:
        x0, y0 = self.to_img(a)
        x1, y1 = self.to_img(b)
        for x, y in bresenham(x0, y0, x1, y1):
            self.stamp(x, y, col, w)

    def stamp(self, x: int, y: int, col, w: int) -> None:
        if w <= 1:
            self.plot_i(x, y, col)
            return
        lo = -(w // 2)
        hi = lo + w
        for dx in range(lo, hi):
            for dy in range(lo, hi):
                # bo góc cho brush >= 3 để nét không bị vuông cứng
                if w >= 3 and abs(dx) == abs(lo) and abs(dy) == abs(lo) and w % 2 == 1:
                    continue
                self.plot_i(x + dx, y + dy, col)

    def disc(self, c: Vec, r: float, col) -> None:
        cx, cy = self.to_img(c)
        ir = math.ceil(r)
        for dx in range(-ir, ir + 1):
            for dy in range(-ir, ir + 1):
                if dx * dx + dy * dy <= r * r + 0.5:
                    self.plot_i(cx + dx, cy + dy, col)


def bresenham(x0: int, y0: int, x1: int, y1: int):
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        yield x0, y0
        if x0 == x1 and y0 == y1:
            return
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def add(a: Vec, b: Vec) -> Vec:
    return a[0] + b[0], a[1] + b[1]


def lerp(a: Vec, b: Vec, t: float) -> Vec:
    return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t


def polar(deg: float, length: float) -> Vec:
    r = math.radians(deg)
    return math.cos(r) * length, math.sin(r) * length


# ----------------------------------------------------------------------------- body parts
def draw_leg(c: Canvas, hip: Vec, knee: Vec, foot: Vec, col) -> None:
    c.line(hip, knee, col, 3)
    c.line(knee, foot, col, 3)
    # tabi/waraji: bàn chân hướng về trước
    c.line(add(foot, (-1, 0)), add(foot, (2, 0)), TABI, 1)
    c.line(add(foot, (-1, 1)), add(foot, (1, 1)), TABI, 1)


def draw_arm(c: Canvas, shoulder: Vec, elbow: Vec, hand: Vec, col) -> None:
    c.line(shoulder, elbow, col, 2)
    c.line(elbow, hand, col, 2)
    c.plot(hand, SKIN)


def draw_scarf(c: Canvas, p: Pose) -> None:
    """Khăn đỏ bay phía sau gáy – điểm nhấn màu và chỉ báo chuyển động."""
    start = add(p.shoulder, (-1, 1))
    pts = [start]
    for i in range(1, 8):
        x = start[0] - i * 1.5 + p.wind[0] * i * 0.35
        y = start[1] - i * 0.45 + p.wind[1] * i * 0.35 + math.sin(p.wave + i * 0.9) * min(i, 3) * 0.45
        pts.append((x, y))
    for i in range(len(pts) - 1):
        w = 2 if i < 4 else 1
        c.line(pts[i], pts[i + 1], SASH if i % 3 else SASH_DARK, w)


def draw_saya(c: Canvas, p: Pose) -> None:
    """Vỏ kiếm đeo chéo sau lưng; chuôi nhô qua vai khi kiếm còn trong vỏ."""
    low = add(p.hip, (-7, -1))
    high = add(p.shoulder, (-1, 3))
    c.line(low, high, SAYA, 2)
    if p.sword is None:
        d = (high[0] - low[0], high[1] - low[1])
        n = math.hypot(*d)
        u = (d[0] / n, d[1] / n)
        c.plot(add(high, (u[0] * 1, u[1] * 1)), TSUBA)
        c.line(add(high, (u[0] * 2, u[1] * 2)), add(high, (u[0] * 5, u[1] * 5)), HILT, 2)


def draw_torso(c: Canvas, p: Pose) -> None:
    c.line(p.hip, p.shoulder, CLOTH, 5)
    c.line(add(p.hip, (1, 1)), add(p.shoulder, (1, -1)), CLOTH_HI, 1)
    # obi (đai) đỏ + 2 đuôi đai bay sau hông
    belt = lerp(p.hip, p.shoulder, 0.18)
    c.line(add(belt, (-2, 0)), add(belt, (2, 0)), SASH, 1)
    c.line(add(belt, (-2, -1)), add(belt, (-4 + p.wind[0] * 0.3, -3 + p.wind[1] * 0.3)), SASH_DARK, 1)


def draw_head(c: Canvas, p: Pose) -> None:
    h = p.head
    c.disc(h, 3.2, MASK)
    if p.lying:
        # đầu nằm ngang: mặt hướng lên trời
        c.line(add(h, (0, 1)), add(h, (1, 3)), SKIN, 1)
        c.plot(add(h, (0, 2)), EYE)
        hair = [((-1, 0), (-6, -1)), ((-1, 1), (-7, 2)), ((-1, -1), (-6, -3)), ((-2, 2), (-5, 4))]
        for a, b in hair:
            c.line(add(h, a), add(h, b), HAIR, 2)
        c.line(add(h, (-3, -2)), add(h, (-6, -3)), HAIR_SHADE, 1)
        return
    # dải mắt lộ ra giữa mũ trùm và khăn che mặt
    c.line(add(h, (0, 1)), add(h, (3, 1)), SKIN, 1)
    c.line(add(h, (0, 0)), add(h, (3, 0)), SKIN, 1)
    c.plot(add(h, (2, 0)), EYE)
    c.plot(add(h, (2, 1)), EYE)
    # nếp khăn che mặt
    c.plot(add(h, (3, -1)), CLOTH_HI)
    draw_hair(c, p)


def draw_hair(c: Canvas, p: Pose) -> None:
    """Tóc trắng vuốt ngược: phủ đỉnh đầu rồi xoè thành 4 mũi tóc nhọn ra sau."""
    h = p.head
    wx, wy = p.wind
    # mái vuốt ngược trên đỉnh đầu
    c.line(add(h, (2, 3)), add(h, (-2, 4)), HAIR, 2)
    c.line(add(h, (1, 2)), add(h, (-2, 2)), HAIR, 1)
    c.plot(add(h, (3, 2)), HAIR)
    spikes = [
        ((-1, 4), (-6 + wx * 0.6, 5 + wy * 0.5)),
        ((-2, 3), (-8 + wx * 0.8, 3 + wy * 0.6)),
        ((-2, 1), (-7 + wx * 0.8, 0 + wy * 0.7)),
        ((-2, -1), (-5 + wx * 0.6, -3 + wy * 0.6)),
    ]
    for i, (a, b) in enumerate(spikes):
        base = add(h, a)
        tip = add(h, b)
        mid = lerp(base, tip, 0.5)
        c.line(base, mid, HAIR, 2)
        c.line(mid, tip, HAIR if i < 2 else HAIR_SHADE, 1)
    c.line(add(h, (-2, 0)), add(h, (-3, -2)), HAIR_SHADE, 1)


def draw_sword(c: Canvas, p: Pose) -> None:
    hand = p.hand_f
    ang = p.sword
    c.line(add(hand, polar(ang, -3)), add(hand, polar(ang, 0)), HILT, 1)
    c.plot(add(hand, polar(ang, 1)), TSUBA)
    tip = add(hand, polar(ang, 14))
    c.line(add(hand, polar(ang, 2)), tip, METAL, 1)


def outline(img: Image.Image) -> None:
    px = img.load()
    solid = [[px[x, y][3] > 0 for y in range(FRAME)] for x in range(FRAME)]
    for x in range(FRAME):
        for y in range(FRAME):
            if solid[x][y]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < FRAME and 0 <= ny < FRAME and solid[nx][ny]:
                    px[x, y] = OUTLINE
                    break


def render_body(p: Pose) -> Image.Image:
    c = Canvas()
    c.ox, c.oy = p.offset
    draw_arm(c, p.shoulder, p.elbow_b, p.hand_b, CLOTH_BACK)
    draw_leg(c, p.hip, p.knee_b, p.foot_b, CLOTH_BACK)
    draw_scarf(c, p)
    if not p.lying:
        draw_saya(c, p)
    draw_torso(c, p)
    draw_leg(c, p.hip, p.knee_f, p.foot_f, CLOTH)
    draw_head(c, p)
    if p.sword is not None:
        draw_sword(c, p)
    draw_arm(c, p.shoulder, p.elbow_f, p.hand_f, CLOTH)
    if p.sword is not None:
        c.plot(p.hand_f, SKIN)
    outline(c.img)
    if p.flash:
        px = c.img.load()
        for x in range(FRAME):
            for y in range(FRAME):
                r, g, b, a = px[x, y]
                if a:
                    px[x, y] = (min(255, r + 150), min(255, g + 150), min(255, b + 150), a)
    return c.img


def render_slash(p: Pose) -> Image.Image:
    """Vệt chém hình lưỡi liềm (không viền) – mỏng ở hai đầu, dày ở giữa."""
    img = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
    if not p.slash:
        return img
    center, radius, a0, a1 = p.slash
    px = img.load()
    cxi = CX + center[0] + p.offset[0]
    cyi = GY - center[1] - p.offset[1]
    lo, hi = min(a0, a1), max(a0, a1)
    for x in range(FRAME):
        for y in range(FRAME):
            dx, dy = x - cxi, cyi - y
            d = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dy, dx))
            if not lo <= ang <= hi:
                continue
            t = (ang - lo) / (hi - lo) if hi > lo else 0.5
            # đầu vệt (phía kiếm vừa quét tới) dày hơn đuôi
            tt = t if a1 > a0 else 1 - t
            thick = 0.6 + 3.2 * math.sin(math.pi * min(1.0, tt * 0.9 + 0.1)) * (0.4 + 0.6 * tt)
            if radius - thick <= d <= radius:
                px[x, y] = SLASH_CORE if d >= radius - thick * 0.55 else SLASH_EDGE
    return img


def render_frame(p: Pose) -> Image.Image:
    frame = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
    # bóng mờ phía sau khi dash
    for i in range(p.ghosts, 0, -1):
        ghost = render_body(replace(p, offset=(p.offset[0] - 7 * i, p.offset[1]), slash=None, ghosts=0))
        gp = ghost.load()
        alpha = int(110 / (i + 0.8))
        for x in range(FRAME):
            for y in range(FRAME):
                if gp[x, y][3]:
                    gp[x, y] = (*GHOST, alpha)
                else:
                    gp[x, y] = (0, 0, 0, 0)
        frame.alpha_composite(ghost)
    for (dx, dy) in p.dust:
        x, y = round(CX + dx), round(GY - dy)
        if 0 <= x < FRAME and 0 <= y < FRAME:
            frame.putpixel((x, y), DUST)
    frame.alpha_composite(render_body(p))
    frame.alpha_composite(render_slash(p))
    return frame


# ----------------------------------------------------------------------------- animations
def idle() -> list[Pose]:
    """Thế thủ thở nhẹ, tay đặt gần chuôi kiếm."""
    frames = []
    for i in range(4):
        b = [0, -0.5, -1, -0.5][i]
        frames.append(Pose(
            hip=(0, 11 + b * 0.5), shoulder=(1, 19 + b), head=(2, 23 + b),
            knee_b=(-2, 6), foot_b=(-3, 0), knee_f=(3, 6), foot_f=(3, 0),
            elbow_b=(-1, 15 + b), hand_b=(0, 12 + b),
            elbow_f=(3, 15 + b), hand_f=(5, 13 + b),
            wind=(0, -1), wave=i * math.pi / 2,
        ))
    return frames


def run() -> list[Pose]:
    """Chạy khom người kiểu ninja: thân đổ về trước, tay sau kéo dài."""
    frames = []
    n = 8
    for i in range(n):
        ph = i / n * 2 * math.pi
        bob = abs(math.sin(ph)) * 1.2
        lean = 3
        hip = (0, 10 + bob)
        shoulder = (lean + 1, 17.5 + bob)
        head = (lean + 3, 21.5 + bob)

        def leg(phase: float) -> tuple[Vec, Vec]:
            fx = math.sin(phase) * 6
            lift = max(0.0, math.cos(phase)) * 4
            foot = (fx, lift if fx < 3 else lift * 0.5)
            knee = ((hip[0] + foot[0]) / 2 + 2.5, (hip[1] + foot[1]) / 2 + 1 + lift * 0.3)
            return knee, foot

        kf, ff = leg(ph)
        kb, fb = leg(ph + math.pi)
        swing = math.sin(ph)
        frames.append(Pose(
            hip=hip, shoulder=shoulder, head=head,
            knee_f=kf, foot_f=ff, knee_b=kb, foot_b=fb,
            elbow_f=(shoulder[0] - swing * 2.5, shoulder[1] - 3.5),
            hand_f=(shoulder[0] - swing * 5 + 1, shoulder[1] - 6 + abs(swing)),
            elbow_b=(shoulder[0] + swing * 2.5 - 1, shoulder[1] - 3.5),
            hand_b=(shoulder[0] + swing * 5, shoulder[1] - 6 + abs(swing)),
            wind=(-4, 1), wave=ph * 2,
            dust=[(-6 - i % 3, 1), (-8 - i % 2, 0)] if i in (1, 5) else [],
        ))
    return frames


def jump() -> list[Pose]:
    """Bật nhảy: đầu gối co lên, tay vung lên trên."""
    base = dict(hip=(0, 13), shoulder=(1, 21), head=(2, 25), wind=(-2, -4))
    return [
        Pose(**base, knee_f=(3, 9), foot_f=(1, 4), knee_b=(-1, 8), foot_b=(-3, 3),
             elbow_f=(4, 23), hand_f=(6, 26), elbow_b=(-2, 18), hand_b=(-4, 15), wave=0.0,
             dust=[(-4, 0), (4, 0), (-6, 1), (6, 1)]),
        Pose(**base, knee_f=(4, 10), foot_f=(2, 5), knee_b=(0, 9), foot_b=(-2, 5),
             elbow_f=(4, 22), hand_f=(6, 24), elbow_b=(-2, 18), hand_b=(-4, 16), wave=1.5),
    ]


def double_jump() -> list[Pose]:
    """Nhảy lần 2: co gối ôm người, lộn nhẹ về trước rồi bung người ra."""
    up = dict(wind=(-1, -5))
    return [
        Pose(**up, hip=(0, 14), shoulder=(1, 21), head=(2, 25),
             knee_f=(5, 17), foot_f=(2, 12), knee_b=(4, 16), foot_b=(0, 12),
             elbow_f=(4, 18), hand_f=(6, 16), elbow_b=(3, 18), hand_b=(5, 16), wave=0.0),
        Pose(**up, hip=(-1, 15), shoulder=(4, 20), head=(7, 21),
             knee_f=(3, 13), foot_f=(-2, 12), knee_b=(2, 14), foot_b=(-3, 13),
             elbow_f=(6, 17), hand_f=(5, 14), elbow_b=(5, 17), hand_b=(4, 14), wave=1.2),
        Pose(**up, hip=(0, 14), shoulder=(2, 21), head=(3, 25),
             knee_f=(5, 15), foot_f=(2, 11), knee_b=(3, 14), foot_b=(-1, 11),
             elbow_f=(5, 20), hand_f=(7, 18), elbow_b=(-1, 19), hand_b=(-3, 17), wave=2.4),
        Pose(**up, hip=(0, 13), shoulder=(1, 21), head=(2, 25),
             knee_f=(3, 9), foot_f=(3, 4), knee_b=(-1, 9), foot_b=(-3, 5),
             elbow_f=(4, 22), hand_f=(6, 25), elbow_b=(-3, 19), hand_b=(-6, 21), wave=3.6),
    ]


def fall() -> list[Pose]:
    """Rơi: chân duỗi chuẩn bị tiếp đất, tóc và khăn hất ngược lên."""
    frames = []
    for i in range(2):
        f = i * 0.6
        frames.append(Pose(
            hip=(0, 12), shoulder=(1, 20), head=(2, 24),
            knee_f=(3, 7), foot_f=(3, 2 + f), knee_b=(-1, 8), foot_b=(-3, 4 - f),
            elbow_f=(4, 20), hand_f=(7, 21 + f), elbow_b=(-3, 20), hand_b=(-6, 21 - f),
            wind=(-1, 6), wave=i * 2.0,
        ))
    return frames


def dash() -> list[Pose]:
    """Lướt sát đất với afterimage – thân gần như nằm ngang (i-frames)."""
    frames = []
    for i in range(4):
        low = [1, 0, 0, 1][i]
        frames.append(Pose(
            hip=(-2, 8 + low), shoulder=(5, 13 + low), head=(9, 15 + low),
            knee_f=(3, 4 + low), foot_f=(5, 1), knee_b=(-6, 5 + low), foot_b=(-10, 2),
            elbow_f=(8, 11 + low), hand_f=(11, 10 + low), elbow_b=(1, 10 + low), hand_b=(-3, 9 + low),
            wind=(-10, 2), wave=i * 1.7,
            ghosts=2 if i in (1, 2) else 1,
            dust=[(-12, 0), (-14, 1), (-16, 0)] if i == 0 else [],
        ))
    return frames


def attack1() -> list[Pose]:
    """Đòn 1 – rút kiếm chém ngang từ trên chéo xuống (iai)."""
    stance = dict(knee_b=(-3, 6), foot_b=(-5, 0), knee_f=(5, 6), foot_f=(6, 0))
    return [
        Pose(**stance, hip=(0, 10), shoulder=(0, 18), head=(1, 22),
             elbow_f=(-1, 15), hand_f=(-3, 13), elbow_b=(-2, 15), hand_b=(-3, 13), sword=200, wind=(0, -1)),
        Pose(**stance, hip=(0, 10), shoulder=(2, 18), head=(3, 22),
             elbow_f=(5, 20), hand_f=(7, 22), elbow_b=(2, 17), hand_b=(6, 21), sword=70, wind=(-2, 0)),
        Pose(**stance, hip=(1, 10), shoulder=(4, 18), head=(5, 22),
             elbow_f=(8, 17), hand_f=(11, 16), elbow_b=(6, 16), hand_b=(10, 16), sword=-10,
             slash=((4, 18), 19, -40, 75), wind=(-4, 0)),
        Pose(**stance, hip=(1, 10), shoulder=(4, 17), head=(5, 21),
             elbow_f=(8, 14), hand_f=(10, 11), elbow_b=(6, 14), hand_b=(9, 11), sword=-40,
             slash=((4, 18), 19, -55, 10), wind=(-3, 1)),
        Pose(**stance, hip=(0, 10), shoulder=(3, 18), head=(4, 22),
             elbow_f=(6, 14), hand_f=(8, 12), elbow_b=(4, 14), hand_b=(7, 12), sword=-30, wind=(-1, 0)),
    ]


def attack2() -> list[Pose]:
    """Đòn 2 – chém hất ngược từ dưới lên (kiri-age)."""
    stance = dict(knee_b=(-4, 5), foot_b=(-6, 0), knee_f=(5, 5), foot_f=(7, 0))
    return [
        Pose(**stance, hip=(0, 9), shoulder=(2, 16), head=(4, 20),
             elbow_f=(4, 12), hand_f=(3, 9), elbow_b=(2, 12), hand_b=(3, 9), sword=-150, wind=(-1, 0)),
        Pose(**stance, hip=(0, 9), shoulder=(3, 17), head=(5, 21),
             elbow_f=(6, 13), hand_f=(9, 11), elbow_b=(4, 13), hand_b=(8, 11), sword=-20, wind=(-3, 1)),
        Pose(**stance, hip=(1, 10), shoulder=(4, 18), head=(5, 22),
             elbow_f=(8, 19), hand_f=(10, 22), elbow_b=(6, 18), hand_b=(9, 22), sword=55,
             slash=((4, 17), 18, -60, 70), wind=(-4, 2)),
        Pose(**stance, hip=(1, 10), shoulder=(3, 19), head=(4, 23),
             elbow_f=(5, 22), hand_f=(6, 26), elbow_b=(4, 21), hand_b=(5, 25), sword=100,
             slash=((4, 17), 18, 10, 105), wind=(-3, 3)),
        Pose(**stance, hip=(0, 10), shoulder=(2, 18), head=(3, 22),
             elbow_f=(5, 19), hand_f=(7, 21), elbow_b=(3, 18), hand_b=(6, 20), sword=75, wind=(-1, 1)),
    ]


def attack3() -> list[Pose]:
    """Đòn 3 – nhảy nhẹ, bổ dọc toàn lực (knockback mạnh)."""
    return [
        Pose(hip=(0, 9), shoulder=(-1, 17), head=(0, 21),
             knee_b=(-3, 5), foot_b=(-4, 0), knee_f=(3, 5), foot_f=(4, 0),
             elbow_f=(-1, 21), hand_f=(-2, 24), elbow_b=(-2, 21), hand_b=(-2, 24), sword=150, wind=(1, -1)),
        Pose(hip=(0, 13), shoulder=(0, 21), head=(1, 25),
             knee_b=(-2, 9), foot_b=(-4, 4), knee_f=(4, 9), foot_f=(3, 4),
             elbow_f=(1, 25), hand_f=(1, 29), elbow_b=(0, 25), hand_b=(1, 29), sword=115, wind=(-1, -3),
             offset=(0, 2)),
        Pose(hip=(1, 12), shoulder=(4, 20), head=(6, 23),
             knee_b=(-3, 8), foot_b=(-5, 4), knee_f=(6, 8), foot_f=(6, 3),
             elbow_f=(7, 23), hand_f=(10, 24), elbow_b=(6, 22), hand_b=(9, 24), sword=40,
             slash=((4, 15), 21, 30, 100), wind=(-3, 2), offset=(0, 1)),
        Pose(hip=(1, 8), shoulder=(5, 15), head=(7, 18),
             knee_b=(-5, 4), foot_b=(-8, 0), knee_f=(6, 5), foot_f=(7, 0),
             elbow_f=(9, 12), hand_f=(11, 8), elbow_b=(7, 12), hand_b=(10, 8), sword=-60,
             slash=((4, 15), 21, -70, 60), wind=(-2, 4), dust=[(14, 0), (16, 1), (18, 0), (12, 1)]),
        Pose(hip=(1, 8), shoulder=(5, 15), head=(7, 18),
             knee_b=(-5, 4), foot_b=(-8, 0), knee_f=(6, 5), foot_f=(7, 0),
             elbow_f=(9, 11), hand_f=(11, 7), elbow_b=(7, 11), hand_b=(10, 7), sword=-75,
             slash=((4, 15), 21, -80, -20), wind=(-1, 2), dust=[(17, 2), (19, 1), (13, 2)]),
        Pose(hip=(0, 10), shoulder=(3, 18), head=(4, 22),
             knee_b=(-3, 6), foot_b=(-5, 0), knee_f=(4, 6), foot_f=(5, 0),
             elbow_f=(6, 14), hand_f=(8, 12), elbow_b=(4, 14), hand_b=(7, 12), sword=-30, wind=(0, 0)),
    ]


def hurt() -> list[Pose]:
    """Trúng đòn: giật ngửa ra sau, chớp trắng ở frame đầu."""
    p = Pose(hip=(-1, 11), shoulder=(-3, 18), head=(-3, 22),
             knee_b=(-3, 6), foot_b=(-5, 0), knee_f=(1, 6), foot_f=(2, 0),
             elbow_f=(1, 17), hand_f=(4, 19), elbow_b=(-6, 16), hand_b=(-8, 18), wind=(3, 2))
    return [replace(p, flash=True), replace(p, wave=1.2, hip=(-1, 10.5))]


def death() -> list[Pose]:
    """Gục ngã: khuỵu gối → đổ người → nằm bất động."""
    return [
        Pose(hip=(-1, 11), shoulder=(-3, 18), head=(-3, 22),
             knee_b=(-3, 6), foot_b=(-5, 0), knee_f=(1, 6), foot_f=(2, 0),
             elbow_f=(1, 17), hand_f=(4, 19), elbow_b=(-6, 16), hand_b=(-8, 18), wind=(3, 2), flash=True),
        Pose(hip=(0, 7), shoulder=(1, 14), head=(3, 17),
             knee_b=(-3, 2), foot_b=(-6, 0), knee_f=(4, 3), foot_f=(2, 0),
             elbow_f=(3, 10), hand_f=(4, 6), elbow_b=(-1, 10), hand_b=(0, 6), wind=(-1, -2)),
        Pose(hip=(0, 4), shoulder=(4, 9), head=(7, 11),
             knee_b=(-3, 2), foot_b=(-7, 0), knee_f=(3, 2), foot_f=(0, 0),
             elbow_f=(6, 5), hand_f=(8, 1), elbow_b=(3, 6), hand_b=(5, 1), wind=(-2, -2)),
        Pose(hip=(-2, 2.5), shoulder=(-9, 3.5), head=(-13, 4), lying=True,
             knee_b=(3, 3), foot_b=(8, 1), knee_f=(4, 2), foot_f=(9, 0),
             elbow_f=(-7, 1), hand_f=(-4, 0), elbow_b=(-10, 1), hand_b=(-12, 0), wind=(5, -3), wave=0.5),
        Pose(hip=(-2, 2), shoulder=(-9, 3), head=(-13, 3.5), lying=True,
             knee_b=(3, 2.5), foot_b=(8, 1), knee_f=(4, 2), foot_f=(9, 0),
             elbow_f=(-7, 1), hand_f=(-4, 0), elbow_b=(-10, 1), hand_b=(-12, 0), wind=(6, -4), wave=1.0),
        Pose(hip=(-2, 2), shoulder=(-9, 3), head=(-13, 3.5), lying=True,
             knee_b=(3, 2.5), foot_b=(8, 1), knee_f=(4, 2), foot_f=(9, 0),
             elbow_f=(-7, 1), hand_f=(-4, 0), elbow_b=(-10, 1), hand_b=(-12, 0), wind=(6, -5), wave=1.4),
    ]


# Tên sheet → (danh sách pose, fps gợi ý cho Animation Clip)
ANIMATIONS = {
    "Idle": (idle, 6),
    "Run": (run, 12),
    "Jump": (jump, 10),
    "DoubleJump": (double_jump, 16),
    "Fall": (fall, 8),
    "Dash": (dash, 16),
    "Attack1": (attack1, 14),
    "Attack2": (attack2, 14),
    "Attack3": (attack3, 12),
    "Hurt": (hurt, 10),
    "Death": (death, 8),
}


# ----------------------------------------------------------------------------- unity .meta
def stable_guid(name: str) -> str:
    return hashlib.md5(f"SecretMission/Art/Player/{name}".encode()).hexdigest()


def stable_id(name: str) -> int:
    # internalID của sprite: số nguyên 64-bit có dấu, khác 0, cố định theo tên
    v = int.from_bytes(hashlib.md5(name.encode()).digest()[:8], "little", signed=True)
    return v or 1


def sprite_meta(sheet: str, frame_count: int) -> str:
    pivot_y = 1 / FRAME
    sprites = []
    table = []
    for i in range(frame_count):
        name = f"{sheet}_{i}"
        iid = stable_id(name)
        sprites.append(f"""    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {i * FRAME}
        y: 0
        width: {FRAME}
        height: {FRAME}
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


# ----------------------------------------------------------------------------- main
def build_sheet(poses: list[Pose]) -> Image.Image:
    sheet = Image.new("RGBA", (FRAME * len(poses), FRAME), (0, 0, 0, 0))
    for i, p in enumerate(poses):
        sheet.alpha_composite(render_frame(p), (i * FRAME, 0))
    return sheet


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", type=Path, default=OUT_DIR, help="thư mục ghi sprite sheet")
    ap.add_argument("--preview", type=Path, help="thư mục ghi ảnh preview phóng to (không đưa vào Unity)")
    ap.add_argument("--scale", type=int, default=6)
    args = ap.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)

    sheets = {}
    for name, (factory, fps) in ANIMATIONS.items():
        poses = factory()
        sheet_name = SHEET_PREFIX + name
        img = build_sheet(poses)
        img.save(args.out / f"{sheet_name}.png", optimize=True)
        (args.out / f"{sheet_name}.png.meta").write_text(sprite_meta(sheet_name, len(poses)), newline="\n")
        sheets[name] = (img, len(poses), fps)
        print(f"{sheet_name}.png  {len(poses)} frames @ {fps} fps")

    if args.preview:
        write_previews(args.preview, sheets, args.scale)


def write_previews(out: Path, sheets: dict, scale: int) -> None:
    out.mkdir(parents=True, exist_ok=True)
    bg = (52, 46, 60, 255)
    rows = max(n for _, n, _ in sheets.values())
    overview = Image.new("RGBA", (FRAME * rows, FRAME * len(sheets)), bg)
    for r, (name, (img, n, fps)) in enumerate(sheets.items()):
        overview.alpha_composite(img, (0, r * FRAME))
        frames = []
        for i in range(n):
            f = Image.new("RGBA", (FRAME, FRAME), bg)
            f.alpha_composite(img.crop((i * FRAME, 0, (i + 1) * FRAME, FRAME)))
            frames.append(f.resize((FRAME * scale, FRAME * scale), Image.NEAREST).convert("P"))
        frames[0].save(out / f"{SHEET_PREFIX}{name}.gif", save_all=True, append_images=frames[1:],
                       duration=int(1000 / fps), loop=0, disposal=2)
    overview.resize((overview.width * scale, overview.height * scale), Image.NEAREST).save(
        out / f"{SHEET_PREFIX}Overview.png")


if __name__ == "__main__":
    main()
