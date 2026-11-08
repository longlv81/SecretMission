#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art cho props môi trường Edo (hiện có: hokora — checkpoint đền nhỏ).

Dùng chung bảng màu "đêm trăng" với edo_environment.py: đá ishigaki cho bệ, ngói kawara cho mái,
gỗ tối như cầu ván, viền OUTLINE trùng ninja. Ánh trăng đến từ phía phải (trăng ở BG_Sky_Moon)
→ mép phải/trên sáng hơn.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_props.py
    → Assets/_Project/Art/Environment/Props/Prop_Hokora.png (+ .meta)          thân đền (không có đèn)
    → Assets/_Project/Art/Environment/Props/Prop_Hokora_Lantern.png (+ .meta)  2 đèn lồng chōchin, giấy trắng
    → Docs/Environment/img/Prop_Hokora_Preview.png                             preview trên nền thật

Hai sprite cùng kích thước canvas + cùng pivot (đáy giữa) → đặt chồng tại cùng vị trí là khớp.
Đèn lồng tách riêng vì Checkpoint.cs tô màu SpriteRenderer `_lantern` (tắt = nâu tối, bật = cam ấm):
giấy để gần trắng nên phép nhân màu cho ra đúng sắc đèn.
GUID cố định theo tên → build lại không làm mất tham chiếu. Cần Pillow.
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import edo_environment as env  # noqa: E402

W, H = 40, 48                                    # 2.5 × 3 unit ở PPU 16
PROPS_DIR = os.path.join(env.ENV_DIR, "Props")

OUTLINE = env.OUTLINE
ISHI = env.IshigakiTheme()
KAWA = env.KawaraTheme()
STONES = ISHI.stones[0]                           # tối → sáng
STONE_CAP = ISHI.cap
MORTAR = ISHI.mortar
MOSS = ISHI.moss
WOOD = [(58, 40, 36), (84, 58, 44), (112, 82, 56), (146, 112, 74)]   # gỗ cũ dưới trăng, tối hơn cầu ván
INTERIOR = (13, 10, 18)                           # trùng lối mật đạo (StageLayoutBuilder.DoorDark)
GOLD = (226, 190, 96)                             # gương thần shintai — trùng cá shachihoko trên thành
ROPE = [(150, 132, 100), (196, 180, 140)]         # shimenawa rơm
SHIDE = (214, 208, 196)                           # giấy shide (= dây buộc cầu ván)
PAPER = [(200, 192, 176), (236, 230, 216), (252, 250, 244)]          # giấy đèn lồng (gần trắng để tint)


class Canvas:
    """Toạ độ y tính từ đáy (yb = 0 là hàng chạm đất) cho dễ dựng từ dưới lên."""

    def __init__(self):
        self.img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    def put(self, x, yb, c):
        if 0 <= x < W and 0 <= yb < H:
            self.img.putpixel((x, H - 1 - yb), (*c, 255))

    def get(self, x, yb):
        if 0 <= x < W and 0 <= yb < H:
            return self.img.getpixel((x, H - 1 - yb))
        return (0, 0, 0, 0)

    def rect(self, x0, x1, y0, y1, c):
        for yb in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, yb, c)

    def outline(self):
        """Viền 1 px quanh mọi pixel đặc (như tile & ninja)."""
        solid = {(x, y) for y in range(H) for x in range(W) if self.get(x, y)[3]}
        for x, y in solid:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x + dx, y + dy) not in solid:
                    self.put(x + dx, y + dy, OUTLINE)


# ──────────────────────────────────────────────────────────────────────────────
# Hokora
# ──────────────────────────────────────────────────────────────────────────────
PLINTH_LO = (5, 34, 0, 4)          # x0, x1, y0, y1 – bệ đá dưới
PLINTH_HI = (8, 31, 5, 8)          # bệ đá trên
BODY = (11, 28, 9, 24)             # thân gỗ
EAVE_Y = 25                        # hàng mép hiên
ROOF_TOP = 33
RIDGE = (8, 31, 34, 36)
LANTERN_X = (5, 34)                # tâm 2 đèn lồng, treo ở 2 đầu hiên
LANTERN_Y = (14, 21)               # đáy/đỉnh thân đèn


def stone_block(c, x0, x1, y0, y1, row_h, joints_by_row):
    """Đá ishigaki: hàng đá cao row_h, mạch vữa dọc so le; cạnh trên/phải sáng (trăng), dưới/trái tối."""
    for yb in range(y0, y1 + 1):
        row = (yb - y0) // row_h
        sv = (yb - y0) % row_h
        joints = joints_by_row[row % len(joints_by_row)]
        for x in range(x0, x1 + 1):
            if x in joints:
                c.put(x, yb, MORTAR)
                continue
            left = max([j for j in joints if j < x] + [x0 - 1])
            right = min([j for j in joints if j > x] + [x1 + 1])
            if sv == row_h - 1:
                col = STONES[2]
            elif sv == 0 or x == left + 1:
                col = STONES[0]
            elif x == right - 1:
                col = STONES[2]
            else:
                col = STONES[1]
            c.put(x, yb, col)


def draw_plinth(c):
    x0, x1, y0, y1 = PLINTH_LO
    stone_block(c, x0, x1, y0, y1 - 1, 2, [(11, 19, 27), (8, 15, 23, 30)])
    c.rect(x0, x1, y1, y1, STONE_CAP[1])                      # mặt bệ lát phẳng
    c.rect(x0 + 1, x1, y1, y1, STONE_CAP[0])
    x0, x1, y0, y1 = PLINTH_HI
    stone_block(c, x0, x1, y0, y1 - 1, 3, [(14, 21, 27)])
    c.rect(x0, x1, y1, y1, STONE_CAP[1])
    c.rect(x0 + 1, x1, y1, y1, STONE_CAP[0])
    for x, yb in ((6, 0), (7, 0), (6, 1), (9, 5), (10, 5), (33, 0), (32, 0)):   # rêu ở chân đá
        c.put(x, yb, MOSS)


def draw_body(c):
    x0, x1, y0, y1 = BODY
    c.rect(x0, x1, y0, y1, WOOD[1])
    # cột trụ hai bên; cột phải hứng trăng
    c.rect(x0, x0 + 1, y0, y1, WOOD[0])
    c.rect(x1 - 1, x1, y0, y1, WOOD[1])
    c.rect(x1, x1, y0, y1, WOOD[2])
    # bậc gỗ trước cửa
    c.rect(x0 + 2, x1 - 2, y0, y0, WOOD[2])
    c.rect(x0 + 3, x1 - 2, y0, y0, WOOD[3])
    # khoang thờ tối + gương thần shintai
    ix0, ix1, iy0, iy1 = x0 + 3, x1 - 3, y0 + 2, y1 - 3
    c.rect(ix0, ix1, iy0, iy1, INTERIOR)
    mx, my = (ix0 + ix1) // 2, iy0 + 5
    for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (0, -1), (1, -1), (-1, 0), (2, 0)):
        c.put(mx + dx, my + dy, GOLD)
    c.put(mx + 1, my + 1, (250, 232, 170))
    # cửa lưới kōshi: song dọc mỗi 3 px + 1 thanh ngang
    for x in range(ix0 + 1, ix1, 3):
        c.rect(x, x, iy0, iy1, WOOD[2])
    c.rect(ix0, ix1, iy0 + 3, iy0 + 3, WOOD[2])
    c.rect(ix0, ix1, iy1 + 1, iy1 + 1, WOOD[0])                # bóng đổ dưới xà
    # xà ngang nuki chìa ra hai bên cột
    c.rect(x0 - 2, x1 + 2, y1 - 1, y1, WOOD[2])
    c.rect(x0 - 2, x1 + 2, y1, y1, WOOD[3])


def draw_shimenawa(c):
    x0, x1, _, y1 = BODY
    cx = (x0 + x1) / 2
    for x in range(x0 - 1, x1 + 2):
        sag = 1 if abs(x - cx) < 6 else 0
        yb = y1 - 2 - sag
        c.put(x, yb, ROPE[1] if x % 2 else ROPE[0])
        c.put(x, yb - 1, ROPE[0] if x % 2 else ROPE[1])
    for sx in (x0 + 4, x1 - 4):                               # 2 dải giấy shide hình sét
        top = y1 - 5
        for k, dx in enumerate((0, 1, 1, 0, 0, 1)):
            c.put(sx + dx, top - k, SHIDE)


def draw_roof(c):
    # thân mái hình thang: rãnh ngói chạy dọc (giống tileset Kawara)
    for yb in range(EAVE_Y + 1, ROOF_TOP + 1):
        t = (yb - EAVE_Y - 1) / (ROOF_TOP - EAVE_Y - 1)
        half = round(17 - 6 * t)
        for x in range(20 - half, 20 + half):
            col = KAWA.rib[(x - 20) % 4]
            if x == 20 + half - 1:
                col = KAWA.rib[1]                                   # mép phải sáng
            if yb == ROOF_TOP:
                col = KAWA.rib[0]                                   # bóng dưới nóc
            c.put(x, yb, col)
    # mép hiên: hàng đầu ngói tròn, hai đầu vểnh lên
    for x in range(3, 37):
        k = (x - 3) % 3
        c.put(x, EAVE_Y, KAWA.cap[2] if k == 2 else KAWA.cap[0] if k == 1 else KAWA.cap[1])
    for x, yb in ((2, EAVE_Y + 1), (3, EAVE_Y + 1), (36, EAVE_Y + 1), (37, EAVE_Y + 1)):
        c.put(x, yb, KAWA.cap[0])
    # nóc munagawara + ngói quỷ onigawara hai đầu
    x0, x1, y0, y1 = RIDGE
    for yb in range(y0, y1 + 1):
        col = KAWA.ridge[2] if yb == y0 else KAWA.ridge[1] if yb < y1 else KAWA.ridge[0]
        c.rect(x0, x1, yb, yb, col)
    for ex in (x0 - 1, x1 + 1):
        c.rect(ex, ex, y0, y1 + 1, KAWA.ridge[1])
        c.put(ex, y1 + 1, KAWA.ridge[0])


def draw_lantern_cords(c):
    for lx in LANTERN_X:
        c.rect(lx, lx, LANTERN_Y[1] + 1, EAVE_Y - 1, OUTLINE)


def draw_lanterns(c):
    """Chōchin giấy: nắp gỗ đen trên/dưới, thân phình, gân tre ngang mỗi 2 hàng, sáng bên phải."""
    y0, y1 = LANTERN_Y
    for lx in LANTERN_X:
        c.rect(lx - 1, lx + 1, y1, y1, OUTLINE)
        c.rect(lx - 1, lx + 1, y0, y0, OUTLINE)
        for yb in range(y0 + 1, y1):
            half = 2 if y0 + 1 < yb < y1 - 1 else 1
            for x in range(lx - half, lx + half + 1):
                col = PAPER[1]
                if (yb - y0) % 2 == 0:
                    col = PAPER[0]                                  # gân tre
                if x == lx + half - 1 and half == 2:
                    col = PAPER[2]
                if x == lx - half:
                    col = PAPER[0]
                c.put(x, yb, col)
        c.put(lx, y0 + 3, PAPER[0])                                 # nét mực (mon) giữa đèn
        c.put(lx, y0 + 4, (150, 140, 128))


def build_hokora():
    shrine = Canvas()
    draw_plinth(shrine)
    draw_body(shrine)
    draw_shimenawa(shrine)
    draw_roof(shrine)
    shrine.outline()
    draw_lantern_cords(shrine)

    lantern = Canvas()
    draw_lanterns(lantern)
    lantern.outline()
    return shrine.img, lantern.img


# ──────────────────────────────────────────────────────────────────────────────
# Preview: hokora trên nền + đất thật, đèn tắt và bật (màu tint khớp Checkpoint.cs)
# ──────────────────────────────────────────────────────────────────────────────
UNLIT = (0.35, 0.3, 0.28)
LIT = (1.0, 0.72, 0.3)


def tinted(img, rgb):
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (round(r * rgb[0]), round(g * rgb[1]), round(b * rgb[2]), a)
    return out


def preview(shrine, lantern):
    view_w, view_h = 200, 90
    bg = Image.new("RGBA", (view_w, view_h), (0, 0, 0, 255))
    for name in ("BG_Sky_Moon", "BG_Clouds", "BG_Mountains", "BG_CastleSilhouette", "BG_Bamboo"):
        path = os.path.join(env.BG_DIR, name + ".png")
        if os.path.exists(path):
            layer = Image.open(path).convert("RGBA")
            bg.alpha_composite(layer.crop((260, 150, 260 + view_w, 150 + view_h)))
    ground_y = view_h - 16
    earth = os.path.join(env.TILESET_DIR, "Tileset_Earth.png")
    if os.path.exists(earth):
        sheet = Image.open(earth).convert("RGBA")
        top = sheet.crop((env.PAD + env.CELL * (31 % env.SHEET_COLS), env.PAD + env.CELL * (31 // env.SHEET_COLS),
                          env.PAD + env.CELL * (31 % env.SHEET_COLS) + env.TILE,
                          env.PAD + env.CELL * (31 // env.SHEET_COLS) + env.TILE))
        for x in range(0, view_w, env.TILE):
            bg.alpha_composite(top, (x, ground_y))
    for i, tint in enumerate((UNLIT, LIT)):
        x = 30 + i * 90
        bg.alpha_composite(shrine, (x, ground_y - H))
        bg.alpha_composite(tinted(lantern, tint), (x, ground_y - H))
    if os.path.exists(env.PLAYER_IDLE):
        ninja = Image.open(env.PLAYER_IDLE).convert("RGBA").crop((0, 0, 96, 64))
        bg.alpha_composite(ninja, (55, ground_y - 64))
    return env.scaled(bg, 4).convert("RGB")


def main():
    os.makedirs(PROPS_DIR, exist_ok=True)
    os.makedirs(env.DOC_IMG_DIR, exist_ok=True)
    shrine, lantern = build_hokora()
    for name, img in (("Prop_Hokora", shrine), ("Prop_Hokora_Lantern", lantern)):
        img.save(os.path.join(PROPS_DIR, name + ".png"), optimize=True)
        # pivot đáy giữa (CLAUDE.md 5.4) → đặt tại chân ô layout là đứng đúng mặt đất
        env.write(os.path.join(PROPS_DIR, name + ".png.meta"), env.texture_meta(name, 1, (0.5, 0.0)))
        print(f"{name}.png  {img.width}×{img.height}")
    preview(shrine, lantern).save(os.path.join(env.DOC_IMG_DIR, "Prop_Hokora_Preview.png"))


if __name__ == "__main__":
    sys.exit(main())
