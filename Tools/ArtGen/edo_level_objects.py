#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art cho vật thể màn chơi Phase 4: vật phẩm, bẫy và bùa niêm phong cổng ra.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_level_objects.py
    → Assets/_Project/Art/Items/Item_Onigiri.png, Item_Sake.png, Item_Koban.png        (+ .meta, pivot đáy giữa)
    → Assets/_Project/Art/Items/Item_Makimono.png                                      16×8 cuộn kiến thức (Codex)
    → Assets/_Project/Art/Environment/Props/Trap_Makibishi.png                         16×6, pivot đáy giữa
    → Assets/_Project/Art/Environment/Props/Trap_BambooTrapdoor.png                    32×6, pivot trái-trên (bản lề)
    → Assets/_Project/Art/Environment/Props/Trap_SwingingLog.png                       14×48, pivot trên giữa (điểm treo)
    → Assets/_Project/Art/Environment/Props/Prop_GateSeal.png                          36×48, pivot đáy giữa
    → Docs/Environment/img/LevelObjects_Preview.png                                    preview phóng to

Mỗi sprite vẽ bằng lưới ký tự (dễ sửa tay) + bảng màu chung "đêm trăng" (viền OUTLINE trùng ninja).
PPU 16, Point, không nén (PixelArtTextureImporter). GUID cố định theo tên. Cần Pillow.
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import edo_environment as env  # noqa: E402

ITEMS_DIR = os.path.join(env.ROOT, "Assets", "_Project", "Art", "Items")
PROPS_DIR = os.path.join(env.ENV_DIR, "Props")

PALETTE = {
    "#": env.OUTLINE,
    # cơm trắng (bóng xanh trăng) + rong biển nori
    "w": (236, 232, 222), "W": (252, 250, 244), "v": (188, 190, 204),
    "n": (30, 46, 40), "N": (52, 76, 62),
    # tokkuri sứ kem + men chàm + nút rơm
    "c": (222, 206, 176), "C": (246, 236, 210), "b": (54, 72, 130), "B": (86, 108, 170), "s": (196, 164, 96),
    # vàng koban
    "g": (176, 128, 44), "G": (226, 190, 96), "Y": (252, 232, 150),
    # sắt makibishi
    "i": (62, 64, 78), "I": (108, 112, 132), "J": (168, 172, 190),
    # tre
    "t": (96, 120, 52), "T": (146, 168, 78), "U": (198, 206, 118), "k": (66, 84, 36),
    # gỗ + dây thừng
    "o": (70, 48, 36), "O": (110, 78, 54), "P": (150, 112, 74), "r": (150, 132, 100), "R": (196, 180, 140),
    # bùa ofuda giấy + mực đỏ
    "p": (214, 208, 196), "q": (250, 246, 236), "m": (176, 40, 40),
}

ONIGIRI = [
    "....####....",
    "...#WWww#...",
    "..#WWwwww#..",
    "..#Wwwwww#..",
    ".#Wwwwwwwv#.",
    ".#wwwwwwwv#.",
    "#wwwnnnnwvv#",
    "#wwwnNNnwvv#",
    "#wwvnNNnvvv#",
    "#vvvnnnnvvv#",
    ".##########.",
    "............",
]

SAKE = [
    "...####...",
    "...#ss#...",
    "...#ss#...",
    "..##CC##..",
    "..#CCcc#..",
    "..#Cccc#..",
    ".#CCcccc#.",
    ".#BBbbbb#.",
    "#CBbbbbbc#",
    "#CBbbbbbc#",
    "#CCcccccc#",
    "#Ccccccbc#",
    ".#cccccc#.",
    "..######..",
]

KOBAN = [
    "...######...",
    "..#YYGGGg#..",
    ".#YGGgGGGg#.",
    "#YGGGgGGGGg#",
    "#GGGGgGGGGg#",
    ".#GGGgGGGg#.",
    "..#gggggg#..",
    "...######...",
]

# Cuộn giấy makimono nằm ngang: trục gỗ hai đầu, giấy washi, dây buộc đỏ ở giữa (Codex — kiến thức Edo).
MAKIMONO = [
    ".##..........##.",
    "#OP##########PO#",
    "#OPqqqqqqqqqqPO#",
    "#oPqqqqmmqqqqPo#",
    "#oPpqqqmmqqqpPo#",
    "#oPppppmmppppPo#",
    "#oP##########Po#",
    ".##..........##.",
]

MAKIBISHI = [
    "..J......J..J...",
    ".#I#..J.#I#.I#..",
    "#IiI##I#IiI#iI#.",
    "#iiiIiiIiiiIii#.",
    ".#i#iIi#i#iIi#J.",
    "..#..#...#..#.#.",
]

TRAPDOOR = [
    "################################",
    "#UTTkUTTTkUTTTkUTTkUTTTkUTTTkTT#",
    "#TTtkTTttkTTtTkTTtkTTttkTTtTkTt#",
    "#ttTktttTkttTtkttTkttTtkttTtktt#",
    "#ottkoottkootttkottkoottkoottko#",
    "################################",
]


def swinging_log():
    rows = []
    for y in range(28):                      # dây thừng xoắn, hai sợi lệch nhau
        a = "R" if y % 4 < 2 else "r"
        b = "r" if y % 4 < 2 else "R"
        rows.append("......#" + a + b + "#....")
    rows.append("....##RR##....")
    body = [
        "..##########..",
        ".#PPOOOOOOOO#.",
        "#PPOOooOOOOoO#",
        "#POOOOOOoOOOO#",
        "#POoOOOOOOOoO#",
        "#POOOOooOOOOO#",
        "#rrrrrrrrrrrr#",
        "#RRRRRRRRRRRR#",
        "#POOOoOOOOOOO#",
        "#POOOOOOooOOO#",
        "#POoOOOOOOOoO#",
        "#POOOOOOOOOOO#",
        "#rrrrrrrrrrrr#",
        "#RRRRRRRRRRRR#",
        "#POOOOoOOOOOO#",
        "#POOOOOOOOoOO#",
        ".#OOOOOOOOOO#.",
        "..##########..",
        "..............",
    ]
    return rows + body


def gate_seal():
    """Hai thanh gỗ bắt chéo đóng đinh trước cửa + ba lá bùa ofuda — màn Purge: cổng bị niêm phong."""
    w, h = 36, 48
    grid = [["." for _ in range(w)] for _ in range(h)]

    def put(x, y, ch):
        if 0 <= x < w and 0 <= y < h:
            grid[y][x] = ch

    for t in range(h):                       # hai thanh chéo dày 4 px
        for k in range(4):
            x1 = int(round(t * (w - 5) / (h - 1))) + k
            x2 = w - 5 - int(round(t * (w - 5) / (h - 1))) + k
            put(x1, t, "P" if k == 0 else ("o" if k == 3 else "O"))
            put(x2, t, "P" if k == 0 else ("o" if k == 3 else "O"))
    for x, top in ((5, 6), (16, 14), (27, 6)):   # bùa ofuda 6×14: giấy trắng, chữ mực đỏ
        for y in range(top, top + 14):
            for dx in range(6):
                edge = dx in (0, 5) or y in (top, top + 13)
                ch = "#" if edge else ("q" if dx in (1, 2) else "p")
                put(x + dx, y, ch)
        for y in range(top + 3, top + 11, 2):
            put(x + 2, y, "m")
            put(x + 3, y, "m")
    # viền ngoài quanh thanh gỗ
    solid = {(x, y) for y in range(h) for x in range(w) if grid[y][x] != "."}
    for x, y in list(solid):
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if (nx, ny) not in solid:
                put(nx, ny, "#")
    return ["".join(row) for row in grid]


def render(rows):
    h, w = len(rows), max(len(r) for r in rows)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                px[x, y] = PALETTE[ch] + (255,)
    return img


SPRITES = [
    # (tên, thư mục, lưới, pivot)
    ("Item_Onigiri", ITEMS_DIR, ONIGIRI, (0.5, 0.0)),
    ("Item_Sake", ITEMS_DIR, SAKE, (0.5, 0.0)),
    ("Item_Koban", ITEMS_DIR, KOBAN, (0.5, 0.0)),
    ("Item_Makimono", ITEMS_DIR, MAKIMONO, (0.5, 0.0)),
    ("Trap_Makibishi", PROPS_DIR, MAKIBISHI, (0.5, 0.0)),
    ("Trap_BambooTrapdoor", PROPS_DIR, TRAPDOOR, (0.0, 1.0)),
    ("Trap_SwingingLog", PROPS_DIR, swinging_log(), (0.5, 1.0)),
    ("Prop_GateSeal", PROPS_DIR, gate_seal(), (0.5, 0.0)),
]


def preview(images, scale=6):
    pad = 4
    w = sum(img.width for img in images) + pad * (len(images) + 1)
    h = max(img.height for img in images) + pad * 2
    sheet = Image.new("RGBA", (w, h), (24, 22, 36, 255))
    x = pad
    for img in images:
        sheet.alpha_composite(img, (x, h - pad - img.height))
        x += img.width + pad
    return sheet.resize((w * scale, h * scale), Image.NEAREST)


def main():
    for folder in (ITEMS_DIR, PROPS_DIR, env.DOC_IMG_DIR):
        os.makedirs(folder, exist_ok=True)
    images = []
    for name, folder, rows, pivot in SPRITES:
        widths = {len(r) for r in rows}
        if len(widths) != 1:
            raise ValueError(f"{name}: các hàng lưới không cùng độ rộng {sorted(widths)}")
        img = render(rows)
        img.save(os.path.join(folder, name + ".png"), optimize=True)
        env.write(os.path.join(folder, name + ".png.meta"), env.texture_meta(name, 1, pivot))
        images.append(img)
        print(f"{name}.png  {img.width}×{img.height}")
    preview(images).save(os.path.join(env.DOC_IMG_DIR, "LevelObjects_Preview.png"))


if __name__ == "__main__":
    sys.exit(main())
