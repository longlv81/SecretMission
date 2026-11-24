#!/usr/bin/env python3
"""
SecretMission – procedural pixel-art cho đạn ném của kẻ địch (Phase 3.4): shuriken bốn cánh của Ninja đối thủ.

Output (chạy từ thư mục gốc repo):
    python3 Tools/ArtGen/edo_projectiles.py
    → Assets/_Project/Art/VFX/Projectile_Shuriken.png (+ .meta)   12×12, PPU 16, pivot giữa

Projectile.cs xoay sprite theo bước 45° (không xoay mượt) nên hình bốn cánh đối xứng vẫn giữ nét pixel.
Thép tối với mép cánh sáng (ánh trăng), lỗ giữa xuyên thấu như shuriken thật. GUID cố định theo tên. Cần Pillow.
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import edo_environment as env  # noqa: E402

SIZE = 12
VFX_DIR = os.path.join(env.ROOT, "Assets", "_Project", "Art", "VFX")
NAME = "Projectile_Shuriken"

OUTLINE = env.OUTLINE
STEEL = [(54, 58, 72), (92, 98, 116), (150, 158, 178), (214, 220, 232)]   # tối → sáng


# Góc phần tư trên-trái (6×6): một cánh chĩa lên, chân cánh xoắn sang trái (dáng chong chóng).
# Số = độ sáng thép (0 tối → 3 sáng), "." = trong suốt. Lỗ giữa 2×2 khoét sau khi ghép 4 góc.
QUADRANT = [
    ".....3",
    ".....3",
    "....32",
    "....21",
    "...211",
    "..2211",
]


def build_shuriken():
    grid = [[None] * SIZE for _ in range(SIZE)]
    for y, row in enumerate(QUADRANT):
        for x, ch in enumerate(row):
            if ch != ".":
                grid[y][x] = int(ch)
    # Quay cả lưới 90° ba lần (lưới chẵn nên phép quay chính xác) rồi chồng lên — đối xứng quay 4 phía.
    full = [row[:] for row in grid]
    current = grid
    for _ in range(3):
        current = [[current[SIZE - 1 - x][y] for x in range(SIZE)] for y in range(SIZE)]
        for y in range(SIZE):
            for x in range(SIZE):
                if current[y][x] is not None:
                    full[y][x] = current[y][x]

    hole = {(5, 5), (6, 5), (5, 6), (6, 6)}
    for x, y in hole:
        full[y][x] = None

    img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    px = img.load()
    for y in range(SIZE):
        for x in range(SIZE):
            if full[y][x] is not None:
                px[x, y] = STEEL[full[y][x]] + (255,)
    # Viền OUTLINE quanh thép (trùng phong cách nhân vật); lỗ giữa giữ trong suốt.
    for y in range(SIZE):
        for x in range(SIZE):
            if full[y][x] is not None or (x, y) in hole:
                continue
            neighbours = ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
            if any(0 <= nx < SIZE and 0 <= ny < SIZE and full[ny][nx] is not None for nx, ny in neighbours):
                px[x, y] = OUTLINE + (255,)
    return img


def main():
    os.makedirs(VFX_DIR, exist_ok=True)
    img = build_shuriken()
    img.save(os.path.join(VFX_DIR, NAME + ".png"), optimize=True)
    env.write(os.path.join(VFX_DIR, NAME + ".png.meta"), env.texture_meta(NAME, 1, (0.5, 0.5)))
    print(f"{NAME}.png  {img.width}×{img.height}")


if __name__ == "__main__":
    sys.exit(main())
