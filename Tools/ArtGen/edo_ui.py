#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art cho UI Edo (Phase 6.1–6.3): giấy washi, khung sơn mài, biểu tượng HUD,
vệt mực sumi-e cho màn Stage Clear.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_ui.py
    → Assets/_Project/Art/UI/UI_Panel_Washi.png (+ .meta)   24×24, 9-slice viền 6 px — khung Pause Menu
    → Assets/_Project/Art/UI/UI_Bar_Frame.png (+ .meta)     16×8, 9-slice viền 3 px — nền thanh máu / thể lực
    → Assets/_Project/Art/UI/UI_Bar_Fill.png (+ .meta)      4×4 trắng — phần đầy, tô màu bằng Image.color
    → Assets/_Project/Art/UI/UI_Icon_Heart.png (+ .meta)    12×12 trái tim đỏ son — máu
    → Assets/_Project/Art/UI/UI_Icon_Dash.png (+ .meta)     14×15 dấu chân + vệt gió — thể lực Dash
    → Assets/_Project/Art/UI/UI_Icon_Ofuda.png (+ .meta)    10×14 bùa ofuda — số địch còn lại (màn Purge)
    → Assets/_Project/Art/UI/UI_Banner_Sumi.png (+ .meta)   160×36 vệt mực + dấu triện đỏ — Stage Clear
    → Assets/_Project/Art/UI/UI_Banner_Title.png (+ .meta)  192×36 vệt mực dài, đuôi gọn — tên game ở Main Menu
    → Assets/_Project/Art/UI/UI_Seal_<Up|Down|Left|Right>.png (+ .meta)  14×14 ô giấy washi, mũi tên mực
                                                            — một ấn tay đã kết (HUD nhẫn thuật)
    → Assets/_Project/Art/UI/UI_Seal_Empty.png (+ .meta)    14×14 ô sơn mài trống — chỗ chờ ấn kế khi đang kết ấn
    → Docs/UI/img/UI_Preview.png                            preview phóng to

Tiền mon dùng lại Art/Items/Item_Koban.png. Bảng màu chung edo_environment.py (viền OUTLINE trùng ninja).
GUID cố định theo tên → sinh lại không mất tham chiếu trong prefab HUD. Cần Pillow.
"""
import math
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import edo_environment as env  # noqa: E402

UI_DIR = os.path.join(env.ROOT, "Assets", "_Project", "Art", "UI")
DOC_IMG_DIR = os.path.join(env.ROOT, "Docs", "UI", "img")

INK = env.OUTLINE
INK_SOFT = (46, 40, 56)
WASHI = [(214, 200, 168), (226, 213, 182), (236, 226, 198), (244, 236, 212)]
LACQUER = (30, 18, 20)
LACQUER_HI = (70, 34, 30)
GOLD = (196, 152, 64)
GOLD_HI = (236, 200, 104)
VERMILION = (196, 52, 36)
VERMILION_HI = (232, 96, 60)
VERMILION_DARK = (140, 32, 28)
MATCHA = (120, 158, 64)
MATCHA_HI = (172, 202, 102)
PAPER = (232, 220, 186)
PAPER_SHADE = (198, 182, 146)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def put(img, x, y, c, a=255):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), (*c, a))


# ──────────────────────────────────────────────────────────────────────────────
# Khung
# ──────────────────────────────────────────────────────────────────────────────
def build_washi_panel(size=24, border=6):
    """Giấy washi có sợi xơ, viền mực sumi 2 px hơi loang ở góc. 9-slice: góc giữ nguyên, giữa kéo giãn."""
    img = canvas(size, size)
    for y in range(size):
        for x in range(size):
            fiber = env.rand01(x // 2, y, 7) * 0.6 + env.rand01(x, y, 11) * 0.4
            put(img, x, y, env.ramp(WASHI, fiber, x, y))
    for i in range(size):
        for d in (0, 1):
            for x, y in ((i, d), (i, size - 1 - d), (d, i), (size - 1 - d, i)):
                put(img, x, y, INK if d == 0 else INK_SOFT)
    # góc bo: khoét điểm góc, chấm mực loang ở góc trong
    for x, y in ((0, 0), (size - 1, 0), (0, size - 1), (size - 1, size - 1)):
        put(img, x, y, INK, 0)
    for x, y in ((2, 2), (size - 3, 2), (2, size - 3), (size - 3, size - 3)):
        put(img, x, y, INK_SOFT)
    assert border * 2 < size
    return img


def build_bar_frame(w=16, h=8):
    """Khung sơn mài đen viền vàng; lòng tối = phần thanh đã cạn."""
    img = canvas(w, h)
    for y in range(h):
        for x in range(w):
            edge = x in (0, w - 1) or y in (0, h - 1)
            rim = x in (1, w - 2) or y in (1, h - 2)
            if edge:
                put(img, x, y, INK)
            elif rim:
                put(img, x, y, GOLD_HI if y == 1 else GOLD)
            else:
                put(img, x, y, LACQUER_HI if y == 2 else LACQUER)
    for x, y in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        put(img, x, y, INK, 0)
    return img


def build_bar_fill():
    img = canvas(4, 4)
    for y in range(4):
        for x in range(4):
            put(img, x, y, (255, 255, 255))
    return img


# ──────────────────────────────────────────────────────────────────────────────
# Biểu tượng
# ──────────────────────────────────────────────────────────────────────────────
HEART = [
    "............",
    "..###..###..",
    ".#RRr##rrr#.",
    "#RppRrrrrrr#",
    "#RpRrrrrrrr#",
    "#Rrrrrrrrrd#",
    ".#rrrrrrrd#.",
    "..#rrrrrd#..",
    "...#rrrd#...",
    "....#rd#....",
    ".....##.....",
    "............",
]


def build_heart():
    """Trái tim đỏ son (dáng inome — họa tiết trái tim trên kiến trúc Nhật) — máu. Vẽ tay theo lưới 12×12."""
    colors = {"#": INK, "r": VERMILION, "R": VERMILION_HI, "d": VERMILION_DARK, "p": PAPER}
    return from_grid(HEART, colors)


# Dấu chân phải in mực trắng (nhìn từ dưới: 4 ngón cong dần + gan bàn chân + vòm + gót), lướt sang phải.
DASH = [
    "....www.......",
    "....www.ww....",
    ".....w..ww.ww.",
    "............w.",
    "..............",
    ".....wwwwww...",
    "GGG.wwwwwwwW..",
    "....wwwwwwwW..",
    "ggg..wwwwwwW..",
    "......wwwwwW..",
    "gg.....wwwwW..",
    "......wwwwwW..",
    "......wwwwww..",
    ".......wwww...",
    "..............",
]


def build_dash():
    """Dấu chân trắng có bóng mực, vệt gió xanh phía sau — thể lực Dash."""
    colors = {"w": PAPER, "W": PAPER_SHADE, "g": MATCHA, "G": MATCHA_HI}
    img = from_grid(DASH, colors)
    drop_shadow(img, DASH, {"w", "W"})
    return img


def drop_shadow(img, grid, body):
    """Bóng mực lệch 1 px xuống-phải: tách hình khỏi nền mà vẫn giữ khe giữa các ngón chân."""
    for y, row in enumerate(grid):
        for x, ch in enumerate(row):
            if ch in body and y + 1 < len(grid) and x + 1 < len(row) and grid[y + 1][x + 1] == ".":
                put(img, x + 1, y + 1, INK)


def from_grid(grid, colors):
    w = max(len(row) for row in grid)
    img = canvas(w, len(grid))
    for y, row in enumerate(grid):
        for x, ch in enumerate(row):
            if ch in colors:
                put(img, x, y, colors[ch])
    return img


def build_ofuda(w=10, h=14):
    """Bùa ofuda: giấy dọc, chữ mực, dấu son — cùng loại bùa niêm phong cổng Purge."""
    img = canvas(w, h)
    for y in range(h):
        for x in range(w):
            if x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, INK)
            else:
                put(img, x, y, PAPER_SHADE if x == w - 2 else PAPER)
    for y in (2, 3, 5, 6, 7, 9):
        put(img, w // 2, y, INK)
    for x, y in ((3, 3), (6, 6), (3, 7)):
        put(img, x, y, INK)
    for x in range(3, 7):
        for y in range(10, 12):
            put(img, x, y, VERMILION)
    return img


def build_banner(w=160, h=36):
    """Vệt mực sumi-e quét ngang (đầu đậm, đuôi xơ) + dấu triện đỏ góc phải — nền chữ STAGE CLEAR."""
    img = canvas(w, h)
    cy = h / 2
    for x in range(w):
        t = x / (w - 1)
        thick = (h / 2 - 2) * (0.75 + 0.25 * math.sin(t * math.pi)) * (1 - 0.35 * t)
        wobble = math.sin(t * 9.0) * 1.2
        for y in range(h):
            d = abs(y - cy - wobble)
            if d > thick:
                continue
            # đuôi khô: lỗ hổng theo sợi lông bút
            dry = t > 0.7 and env.rand01(x // 3, y, 5) < (t - 0.7) * 2.2
            if dry:
                continue
            edge = d > thick - 1.2
            put(img, x, y, INK_SOFT if edge else INK, 235 if edge else 250)
    # viền giấy xơ quanh vệt mực: tách vệt khỏi nền trời đêm cũng gần màu mực
    halo = canvas(w, h)
    for y in range(h):
        for x in range(w):
            if img.getpixel((x, y))[3]:
                continue
            near = any(0 <= x + dx < w and 0 <= y + dy < h and img.getpixel((x + dx, y + dy))[3]
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if near and env.rand01(x, y, 9) > 0.15:
                put(halo, x, y, PAPER, 210)
    img.alpha_composite(halo)
    # dấu triện vuông
    sx, sy = w - 20, 4
    for y in range(sy, sy + 12):
        for x in range(sx, sx + 12):
            border = x in (sx, sx + 11) or y in (sy, sy + 11)
            inner = (x - sx) in (4, 7) or (y - sy) in (4, 7)
            if border or (inner and env.rand01(x, y, 3) > 0.25):
                put(img, x, y, VERMILION)
    return img


def build_title_banner(w=192, h=36):
    """Băng mực cho tên game ở Main Menu.

    Khác UI_Banner_Sumi: "SECRET MISSION" (~117 px) dài hơn "STAGE CLEAR" nên trên băng 160 px chữ chạy
    đè lên đuôi khô và dấu triện → trông như sprite vỡ. Băng này dài hơn, giữ mực đặc tới 80 % chiều dài
    (đủ chỗ cho chữ), viền giấy chỉ bám mép ngoài (không lấp lỗ đuôi khô thành hạt lấm tấm) và dấu triện
    tô đặc đỏ son để đọc ra là con dấu, không phải khung debug.
    """
    img = canvas(w, h)
    cy = h / 2
    dry_from = 0.8
    envelope = canvas(w, h)
    for x in range(w):
        t = x / (w - 1)
        thick = (h / 2 - 2) * (0.75 + 0.25 * math.sin(t * math.pi)) * (1 - 0.3 * t)
        wobble = math.sin(t * 7.0) * 1.0
        for y in range(h):
            d = abs(y - cy - wobble)
            if d > thick:
                continue
            put(envelope, x, y, INK)
            # đuôi khô: sợi lông bút tách theo hàng ngang (theo y), không rỗ từng điểm
            if t > dry_from and env.rand01(y // 2, 0, 5) < (t - dry_from) * 3.0:
                continue
            edge = d > thick - 1.2
            put(img, x, y, INK_SOFT if edge else INK, 235 if edge else 250)
    # viền giấy chỉ ở mép ngoài vệt mực (không lấp lỗ bên trong đuôi khô)
    halo = canvas(w, h)
    for y in range(h):
        for x in range(w):
            if envelope.getpixel((x, y))[3]:
                continue
            near = any(0 <= x + dx < w and 0 <= y + dy < h and img.getpixel((x + dx, y + dy))[3]
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if near and env.rand01(x, y, 9) > 0.15:
                put(halo, x, y, PAPER, 210)
    img.alpha_composite(halo)
    # dấu triện đỏ son tô đặc, nét chữ khắc màu giấy
    sx, sy = w - 22, 5
    for y in range(sy, sy + 12):
        for x in range(sx, sx + 12):
            lx, ly = x - sx, y - sy
            if lx in (0, 11) and ly in (0, 11):
                continue  # bo góc
            carved = 2 <= lx <= 9 and 2 <= ly <= 9 and (lx in (2, 6) or ly in (2, 5, 9))
            put(img, x, y, PAPER if carved else (VERMILION_DARK if lx == 11 or ly == 11 else VERMILION))
    return img


# Mũi tên LÊN mực đậm (thân 2 px, đầu tam giác đặc 10 px) trên lưới 14×14 — xoay cho 3 hướng còn lại.
SEAL_ARROW = [
    "..............",
    "..............",
    "......##......",
    ".....####.....",
    "....######....",
    "...########...",
    "..##########..",
    "......##......",
    "......##......",
    "......##......",
    "......##......",
    "......##......",
    "..............",
    "..............",
]

SEAL_TILE = 14
SEAL_ROTATIONS = {
    "Up": None,
    "Right": Image.Transpose.ROTATE_270,
    "Down": Image.Transpose.ROTATE_180,
    "Left": Image.Transpose.ROTATE_90,
}


def build_seal_tile(direction):
    """Ô ấn tay: giấy washi viền mực bo góc, mép phải/dưới đổ bóng, mũi tên mực đậm đối xứng (đọc rõ ở ×2–×5)."""
    n = SEAL_TILE
    img = canvas(n, n)
    for y in range(n):
        for x in range(n):
            if x in (0, n - 1) or y in (0, n - 1):
                if (x, y) not in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)):
                    put(img, x, y, INK)  # bo góc 1 px
            elif x == n - 2 or y == n - 2:
                put(img, x, y, PAPER_SHADE)
            elif x == 1 or y == 1:
                put(img, x, y, WASHI[3])
            else:
                put(img, x, y, PAPER)
    arrow = from_grid(SEAL_ARROW, {"#": INK})
    rotation = SEAL_ROTATIONS[direction]
    if rotation is not None:
        arrow = arrow.transpose(rotation)
    img.alpha_composite(arrow)
    return img


def build_seal_empty():
    """Ô trống: khung sơn mài tối, viền vàng mờ — chỗ của ấn kế tiếp khi đang ở thế kết ấn."""
    n = SEAL_TILE
    img = canvas(n, n)
    for y in range(n):
        for x in range(n):
            if (x, y) in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)):
                continue
            if x in (0, n - 1) or y in (0, n - 1):
                put(img, x, y, INK)
            elif x in (1, n - 2) or y in (1, n - 2):
                put(img, x, y, GOLD if (x + y) % 2 == 0 else LACQUER_HI)
            else:
                put(img, x, y, LACQUER, 200)
    return img


# ──────────────────────────────────────────────────────────────────────────────
def sliced_meta(name, border):
    text = env.texture_meta(name, 1, (0.5, 0.5))
    return text.replace("spriteBorder: {x: 0, y: 0, z: 0, w: 0}",
                        f"spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}")


def preview(images):
    scale, gap = 6, 8
    w = sum(img.width * scale + gap for img in images) + gap
    h = max(img.height for img in images) * scale + 2 * gap
    sheet = Image.new("RGBA", (w, h), (24, 20, 36, 255))
    x = gap
    for img in images:
        sheet.alpha_composite(env.scaled(img, scale), (x, gap))
        x += img.width * scale + gap
    return sheet


def main():
    os.makedirs(UI_DIR, exist_ok=True)
    os.makedirs(DOC_IMG_DIR, exist_ok=True)
    assets = [
        ("UI_Panel_Washi", build_washi_panel(), 6),
        ("UI_Bar_Frame", build_bar_frame(), 3),
        ("UI_Bar_Fill", build_bar_fill(), 0),
        ("UI_Icon_Heart", build_heart(), 0),
        ("UI_Icon_Dash", build_dash(), 0),
        ("UI_Icon_Ofuda", build_ofuda(), 0),
        ("UI_Banner_Sumi", build_banner(), 0),
        ("UI_Banner_Title", build_title_banner(), 0),
        *[(f"UI_Seal_{d}", build_seal_tile(d), 0) for d in SEAL_ROTATIONS],
        ("UI_Seal_Empty", build_seal_empty(), 0),
    ]
    for name, img, border in assets:
        img.save(os.path.join(UI_DIR, name + ".png"), optimize=True)
        env.write(os.path.join(UI_DIR, name + ".png.meta"), sliced_meta(name, border))
        print(f"{name}.png  {img.width}×{img.height}" + (f"  9-slice {border}" if border else ""))
    preview([img for _, img, _ in assets]).save(os.path.join(DOC_IMG_DIR, "UI_Preview.png"))
    print("✔ Docs/UI/img/UI_Preview.png")


if __name__ == "__main__":
    sys.exit(main())
