#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art cho props môi trường Edo: hokora (checkpoint đền nhỏ) và wara-ningyō
(bù nhìn rơm tập kiếm — hình nộm thử đòn của Phase 2.3).

Dùng chung bảng màu "đêm trăng" với edo_environment.py: đá ishigaki cho bệ, ngói kawara cho mái,
gỗ tối như cầu ván, viền OUTLINE trùng ninja. Ánh trăng đến từ phía phải (trăng ở BG_Sky_Moon)
→ mép phải/trên sáng hơn.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_props.py
    → Assets/_Project/Art/Environment/Props/Prop_Hokora.png (+ .meta)          thân đền (không có đèn)
    → Assets/_Project/Art/Environment/Props/Prop_Hokora_Lantern.png (+ .meta)  2 đèn lồng chōchin, giấy trắng
    → Docs/Environment/img/Prop_Hokora_Preview.png                             preview trên nền thật
    → Assets/_Project/Art/Environment/Props/Prop_WaraNingyo.png (+ .meta)      bù nhìn rơm 24×40 (TrainingDummy.cs)
    → Docs/Environment/img/Prop_WaraNingyo_Preview.png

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

    def __init__(self, w=W, h=H):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    def put(self, x, yb, c):
        if 0 <= x < self.w and 0 <= yb < self.h:
            self.img.putpixel((x, self.h - 1 - yb), (*c, 255))

    def get(self, x, yb):
        if 0 <= x < self.w and 0 <= yb < self.h:
            return self.img.getpixel((x, self.h - 1 - yb))
        return (0, 0, 0, 0)

    def rect(self, x0, x1, y0, y1, c):
        for yb in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, yb, c)

    def outline(self):
        """Viền 1 px quanh mọi pixel đặc (như tile & ninja)."""
        solid = {(x, y) for y in range(self.h) for x in range(self.w) if self.get(x, y)[3]}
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
# Wara-ningyō — bù nhìn rơm tập kiếm (TrainingDummy.cs)
# Cọc gỗ cắm đất, tay ngang bằng thanh tre, thân bó rơm buộc 2 vòng dây, đầu bó rơm quấn khăn đỏ.
# Pivot đáy giữa: TrainingDummy lắc thân quanh chân cọc.
# ──────────────────────────────────────────────────────────────────────────────
DW, DH = 24, 40
STRAW = [(104, 84, 50), (140, 114, 66), (178, 148, 90), (210, 184, 124)]   # rơm dưới trăng: tối → sáng
BAMBOO = [(70, 82, 52), (104, 120, 72), (140, 156, 96)]
CLOTH = [(112, 28, 34), (152, 40, 44)]                                       # khăn đỏ (cùng tông khăn che mặt Ninja)
DUMMY_BODY = (6, 17, 9, 27)          # x0, x1, y0, y1 bó rơm thân
DUMMY_HEAD = (8, 15, 29, 36)         # bó rơm đầu
DUMMY_ARMS_Y = 24                    # thanh tre ngang (2 px: y, y + 1)


def straw_fill(c, x0, x1, y0, y1, round_corners=True):
    """Bó rơm: sợi dọc so le 3 sắc, mép phải sáng (trăng), mép trái tối; bo 4 góc 1 px."""
    for yb in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            corner = (x in (x0, x1)) and (yb in (y0, y1))
            if round_corners and corner:
                continue
            if x == x0:
                col = STRAW[0]
            elif x >= x1 - 1:
                col = STRAW[3] if x == x1 else STRAW[2]
            else:
                # sợi rơm: cột chẵn/lẻ lệch nhau, thỉnh thoảng một sợi tối để có vân
                strand = (x * 7 + (yb // 3) * 3) % 5
                col = STRAW[1] if strand in (0, 3) else STRAW[2]
                if strand == 1 and (yb + x) % 4 == 0:
                    col = STRAW[0]
            c.put(x, yb, col)


def build_wara_ningyo():
    c = Canvas(DW, DH)
    # cọc gỗ: từ đất lên tới trong đầu (bị thân che phần giữa)
    for yb in range(0, 33):
        c.put(11, yb, WOOD[0])
        c.put(12, yb, WOOD[2] if yb < 9 else WOOD[1])
    c.rect(9, 14, 0, 0, WOOD[0])                                  # vết đất quanh chân cọc
    c.put(14, 0, WOOD[1])
    # tay ngang bằng tre, đốt tre ở 2 đầu
    for x in range(1, DW - 1):
        c.put(x, DUMMY_ARMS_Y, BAMBOO[0])
        c.put(x, DUMMY_ARMS_Y + 1, BAMBOO[2] if x > 11 else BAMBOO[1])
    for x in (4, 19):
        c.put(x, DUMMY_ARMS_Y, OUTLINE)
        c.put(x, DUMMY_ARMS_Y + 1, BAMBOO[0])
    # thân + chân rơm xòe
    x0, x1, y0, y1 = DUMMY_BODY
    straw_fill(c, x0, x1, y0, y1)
    for x in range(x0 + 1, x1):
        tip = 1 + (x * 5) % 3                                     # sợi rơm thò xuống so le
        for yb in range(y0 - tip, y0):
            c.put(x, yb, STRAW[1] if x % 2 else STRAW[2])
    # dây buộc (nawa) 2 vòng
    for yb in (12, 22):
        for x in range(x0, x1 + 1):
            c.put(x, yb, ROPE[0] if x < x1 - 1 else ROPE[1])
        c.put(x0 + 3, yb - 1, ROPE[0])                            # nút buộc
    # đầu
    hx0, hx1, hy0, hy1 = DUMMY_HEAD
    straw_fill(c, hx0, hx1, hy0, hy1)
    for x in range(hx0 + 1, hx1):                                 # ngọn rơm dựng trên đỉnh
        if x % 2 == 0:
            c.put(x, hy1 + 1, STRAW[2])
    for x in range(hx0, hx1 + 1):                                 # khăn đỏ hachimaki
        c.put(x, 33, CLOTH[0] if x < hx1 - 1 else CLOTH[1])
    c.put(hx0 - 1, 33, CLOTH[0])                                  # đuôi khăn bay về sau (trái)
    c.put(hx0 - 2, 32, CLOTH[0])
    # cổ: bó rơm thắt lại giữa đầu và thân
    c.rect(10, 13, 28, 28, ROPE[0])
    c.outline()
    return c.img


def preview_dummy(dummy):
    view_w, view_h = 120, 70
    bg = Image.new("RGBA", (view_w, view_h), (0, 0, 0, 255))
    for name in ("BG_Sky_Moon", "BG_Clouds", "BG_Mountains", "BG_CastleSilhouette", "BG_Bamboo"):
        path = os.path.join(env.BG_DIR, name + ".png")
        if os.path.exists(path):
            layer = Image.open(path).convert("RGBA")
            bg.alpha_composite(layer.crop((300, 170, 300 + view_w, 170 + view_h)))
    ground_y = view_h - 12
    for x in range(view_w):
        for y in range(ground_y, view_h):
            bg.putpixel((x, y), (*STONES[1], 255) if y > ground_y else (*STONE_CAP[1], 255))
    bg.alpha_composite(dummy, (30, ground_y - DH))
    tilted = dummy.rotate(-12, resample=Image.NEAREST, center=(DW // 2, DH - 1), expand=False)
    bg.alpha_composite(tilted, (70, ground_y - DH))
    return env.scaled(bg, 4).convert("RGB")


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

    dummy = build_wara_ningyo()
    dummy.save(os.path.join(PROPS_DIR, "Prop_WaraNingyo.png"), optimize=True)
    env.write(os.path.join(PROPS_DIR, "Prop_WaraNingyo.png.meta"), env.texture_meta("Prop_WaraNingyo", 1, (0.5, 0.0)))
    print(f"Prop_WaraNingyo.png  {dummy.width}×{dummy.height}")
    preview_dummy(dummy).save(os.path.join(env.DOC_IMG_DIR, "Prop_WaraNingyo_Preview.png"))


if __name__ == "__main__":
    sys.exit(main())
