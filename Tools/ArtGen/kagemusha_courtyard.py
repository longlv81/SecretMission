#!/usr/bin/env python3
"""
SecretMission – nền + đạo cụ cho đấu trường boss Kagemusha (Stage 03 "Kagemusha Courtyard", roadmap 5.6).

Hướng thiết kế (Docs/Characters/Boss_Kagemusha.md): "sân trong sau torii, nền đá tối, rừng tre và đèn đá phía sau",
trời đêm trăng tròn. Dùng lại 2 lớp xa của bộ nền Edo (BG_Sky_Moon, BG_Clouds) rồi thêm 3 lớp riêng:
    BG_Courtyard_BambooFar  rừng tre xa dày đặc, tan trong sương lạnh            parallax 0.88 / 0.93
    BG_Courtyard_Honden     chính điện + gác chuông chùa, mái cong, ánh đèn hắt  parallax 0.70 / 0.84
    BG_Courtyard_Wall       tường đất tsuijibei mái ngói + hàng đèn đá tōrō sáng  parallax 0.45 / 0.70
Manifest riêng `Art/Environment/Backgrounds/Courtyard/Background_KagemushaCourtyard.json` (cùng định dạng mục
"backgrounds" của Environment_Edo.json) — StageLayoutBuilder dùng khi layout có `@background courtyard`.

Đạo cụ / VFX của đấu trường (PPU 16, Point, không nén, GUID cố định theo tên):
    Props/Prop_KekkaiGate.png        cổng chắn gỗ có dây shimenawa — đóng sau lưng người chơi khi vào trận (32×64)
    Props/Prop_LanternRope.png       đoạn dây treo đèn lồng, lặp ngang (16×6, Tiled)
    VFX/VFX_Kagemusha_IaiWave.png    làn chém iai dâng lên (attack 302), lặp ngang + dọc (16×16, Tiled)
    VFX/VFX_Kagemusha_Marker.png     vạch cảnh báo trên nền (điểm giậm đất, lửa đèn lồng rơi, điểm dịch chuyển) (48×8)

Chạy từ thư mục gốc repo (cần pillow):  python3 Tools/ArtGen/kagemusha_courtyard.py
Preview: Docs/Environment/img/Kagemusha_Courtyard_Layers.png
"""
import json
import math
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import edo_environment as edo  # noqa: E402 — dùng chung tiện ích vẽ + .meta (GUID theo tên)
from edo_environment import BG_W, BG_VIEW_H, BG_TALL_H, ihash, rand01, dither, ramp, periodic, put  # noqa: E402

ROOT = edo.ROOT
ENV_DIR = edo.ENV_DIR
COURTYARD_DIR = os.path.join(ENV_DIR, "Backgrounds", "Courtyard")
PROPS_DIR = os.path.join(ENV_DIR, "Props")
VFX_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "VFX")
DOC_IMG_DIR = os.path.join(ROOT, "Docs", "Environment", "img")
MANIFEST_PATH = os.path.join(COURTYARD_DIR, "Background_KagemushaCourtyard.json")

MOON_X = edo.MOON_C[0]

# Bảng màu đêm (cùng họ với SKY / núi của bộ Edo, lạnh hơn để đèn lồng nổi bật).
MIST = [(54, 44, 88), (66, 54, 100), (80, 66, 114)]
FAR_BAMBOO = [(30, 30, 62), (38, 40, 74), (48, 52, 86)]
HALL_SIL, HALL_RIM, HALL_ROOF, HALL_ROOF_RIM = (26, 22, 46), (60, 54, 92), (18, 15, 34), (92, 84, 132)
PILLAR = (92, 34, 38)
WINDOW_LIT, WINDOW_DIM = (236, 170, 92), (120, 66, 52)
WALL_PLASTER, WALL_SHADE, WALL_BASE = (58, 52, 78), (44, 40, 64), (32, 28, 50)
CAP_TILE, CAP_RIM = (22, 20, 38), (84, 80, 120)
STONE, STONE_LIT, STONE_DARK = (70, 66, 90), (110, 104, 128), (40, 38, 58)
FLAME, FLAME_CORE = (240, 150, 70), (255, 224, 150)
BAMBOO_TOP = [(22, 34, 44), (30, 48, 54), (40, 62, 64)]


def layer(h):
    return Image.new("RGBA", (BG_W, h), (0, 0, 0, 0))


def blend(c, other, t):
    return tuple(round(c[i] + (other[i] - c[i]) * t) for i in range(3))


# ──────────────────────────────────────────────────────────────────────────────
# Lớp nền
# ──────────────────────────────────────────────────────────────────────────────
def bg_bamboo_far():
    """Rừng tre xa: thân mảnh dày đặc, ngọn đung đưa thành vòm, chân chìm trong sương."""
    img = layer(BG_VIEW_H)
    canopy = lambda x: 118 - periodic(x, [(10, 2, 0.7), (6, 5, 2.2), (3, 13, 0.4)])
    # vòm lá phía trên
    for x in range(BG_W):
        top = canopy(x)
        for y in range(int(top), BG_VIEW_H):
            t = (y - top) / 40
            c = ramp(FAR_BAMBOO[::-1], min(1.0, t), x, y)
            if y < top + 2 and abs(edo.wrap_dx(x, MOON_X)) < 90:
                c = FAR_BAMBOO[2]                                    # viền ngọn hứng trăng
            put(img, x, y, c)
    # thân tre: vạch sáng/tối dọc, đốt cách đều
    for i in range(70):
        x0 = (i * 7 + ihash(i, 0, 301) % 5) % BG_W
        seg = 14 + ihash(i, 1, 301) % 8
        off = ihash(i, 2, 301) % seg
        top = int(canopy(x0)) + 6 + ihash(i, 3, 301) % 18
        light = abs(edo.wrap_dx(x0, MOON_X)) < 120
        for y in range(top, BG_VIEW_H):
            c = FAR_BAMBOO[2] if light else FAR_BAMBOO[1]
            if (y + off) % seg == 0:
                c = FAR_BAMBOO[0]
            put(img, x0, y, c)
    # sương: dải sáng dần xuống chân
    for y in range(190, BG_VIEW_H):
        t = (y - 190) / (BG_VIEW_H - 190)
        for x in range(BG_W):
            if dither(x, y, t * 0.85):
                put(img, x, y, ramp(MIST, t, x, y))
    return img


def bg_honden():
    """Chính điện chùa (mái irimoya cong, cột son) + gác chuông shōrō, đèn hắt qua song cửa; sương che chân."""
    img = layer(BG_TALL_H)

    def rect(x0, x1, y0, y1, c):
        for y in range(int(y0), int(y1)):
            for x in range(int(x0), int(x1)):
                put(img, x, y, c)

    def curved_roof(cx, half, y, thick, lift=4):
        """Mái cong vểnh hai đầu, gờ nóc sáng ánh trăng."""
        for x in range(cx - half, cx + half + 1):
            d = abs(x - cx) / half
            rise = round(lift * d ** 3)
            sag = round(2 * (1 - d) ** 2)
            for k in range(thick):
                yy = y - rise + sag + k
                put(img, x, yy, HALL_ROOF_RIM if k == 0 else HALL_ROOF)
        # ngói: vạch dọc
        for x in range(cx - half + 3, cx + half - 2, 3):
            d = abs(x - cx) / half
            for k in range(1, thick - 1):
                put(img, x, y - round(lift * d ** 3) + round(2 * (1 - d) ** 2) + k, HALL_SIL)

    def hall(cx, half, base, height, tiers):
        rect(cx - half, cx + half + 1, base - height, base, HALL_SIL)
        # cột son + song cửa sáng đèn
        for i, px in enumerate(range(cx - half + 3, cx + half - 1, 9)):
            rect(px, px + 2, base - height + 6, base, PILLAR)
            if i % 2 == 0 and px + 9 < cx + half:
                lit = ihash(px, cx, 311) % 3 != 0
                for wy in range(base - height + 9, base - 4):
                    for wx in range(px + 3, px + 8):
                        on = lit and (wx + wy) % 2 == 0
                        put(img, wx, wy, WINDOW_LIT if on else WINDOW_DIM if lit else HALL_ROOF)
        # bậc đá + hiên
        rect(cx - half - 4, cx + half + 5, base, base + 3, STONE_DARK)
        top = base - height
        for t, (h_half, h) in enumerate(tiers):
            curved_roof(cx, h_half, top, 6, lift=5 + t)
            if t + 1 < len(tiers):
                rect(cx - h_half + 14, cx + h_half - 13, top - tiers[t + 1][1], top, HALL_SIL)
                top -= tiers[t + 1][1]
        # nóc + chim trĩ (kim loại) hai đầu
        for k in range(4):
            for x in range(cx - 10 + k * 2, cx + 11 - k * 2):
                put(img, x, top - 2 - k, HALL_ROOF_RIM if k == 3 else HALL_ROOF)

    ground = 160
    # đồi thấp phía sau
    for x in range(BG_W):
        hy = ground - 16 - periodic(x, [(6, 2, 1.1), (3, 7, 0.3)])
        for y in range(int(hy), BG_TALL_H):
            put(img, x, y, HALL_SIL if y > hy + 1 else HALL_RIM)
    hall(150, 66, ground, 40, [(96, 0), (66, 26)])
    # gác chuông shōrō: mái nhỏ trên 4 cột, chuông đồng
    bx = 300
    rect(bx - 16, bx - 13, ground - 40, ground, HALL_SIL)
    rect(bx + 13, bx + 16, ground - 40, ground, HALL_SIL)
    curved_roof(bx, 28, ground - 44, 5, lift=4)
    rect(bx - 4, bx + 5, ground - 36, ground - 24, (70, 60, 52))
    rect(bx - 5, bx + 6, ground - 25, ground - 23, (96, 84, 70))
    # tháp gỗ xa (bảo tháp 3 tầng) — tránh vùng trăng
    tx = 430
    for i, (half, h) in enumerate(((20, 18), (16, 16), (12, 14))):
        base = ground - 4 - i * 20
        rect(tx - half + 6, tx + half - 5, base - h, base, HALL_SIL)
        curved_roof(tx, half + 4, base - h, 4, lift=3)
    rect(tx - 1, tx + 1, ground - 90, ground - 64, HALL_ROOF_RIM)          # chóp sōrin
    # sương dày ở chân
    for y in range(ground - 10, BG_TALL_H):
        t = (y - ground + 10) / (BG_TALL_H - ground + 10)
        for x in range(BG_W):
            if dither(x, y, 0.35 + t * 0.6):
                put(img, x, y, ramp(MIST, t, x, y))
    return img


def bg_wall():
    """Tường đất tsuijibei có mái ngói, vạch trắng 5 đường (chùa hoàng gia) — hàng đèn đá tōrō sáng phía trước."""
    img = layer(BG_TALL_H)
    cap, top, bottom = 150, 156, 222
    # ngọn tre lấp ló sau tường
    for i in range(34):
        x0 = (i * 14 + ihash(i, 0, 321) % 9) % BG_W
        h = 30 + ihash(i, 1, 321) % 40
        for y in range(cap - h, cap):
            put(img, x0, y, BAMBOO_TOP[1])
            put(img, x0 + 1, y, BAMBOO_TOP[0])
        for j in range(3):
            ly = cap - h + 6 + j * 9
            side = 1 if (i + j) % 2 else -1
            for t in range(8):
                put(img, x0 + side * (2 + t), ly - t // 3, BAMBOO_TOP[2] if t < 3 else BAMBOO_TOP[1])
    # thân tường + vạch trắng sujibei
    for x in range(BG_W):
        for y in range(top, bottom):
            c = WALL_PLASTER if y < bottom - 14 else WALL_BASE
            if y < bottom - 14 and (rand01(x, y, 323) < 0.05 or y > bottom - 18 and dither(x, y, 0.5)):
                c = WALL_SHADE                                   # vữa loang + bóng chân tường
            if x % 60 in (0, 1, 2):
                c = (52, 36, 34) if x % 60 != 0 else (34, 24, 26)    # cột gỗ chia ô tường
            put(img, x, y, c)
        for k in range(5):
            put(img, x, top + 10 + k * 5, (120, 112, 140))
        # mái ngói trên tường
        for k in range(7):
            put(img, x - k // 2, cap + k, CAP_RIM if k == 0 else CAP_TILE)
        if x % 4 == 0:
            for k in range(1, 6):
                put(img, x, cap + k, WALL_BASE)
    for x in range(BG_W):                    # nền sỏi tối dưới chân tường
        for y in range(bottom, BG_TALL_H):
            put(img, x, y, STONE_DARK if rand01(x, y, 322) > 0.12 else WALL_BASE)

    # đèn đá tōrō: chân, thân, hộp lửa sáng, mái nón, hắt sáng lên tường
    for lx in (40, 160, 280, 400):
        base = bottom + 4
        glow_y = base - 30
        for y in range(top, bottom):
            for x in range(lx - 26, lx + 27):
                d = math.hypot(x - lx, (y - glow_y) * 1.3)
                if d < 26 and dither(x, y, (1 - d / 26) * 0.55):
                    put(img, x, y, (98, 72, 84))
        def r(x0, x1, y0, y1, c):
            for y in range(y0, y1):
                for x in range(x0, x1):
                    put(img, x, y, c)
        r(lx - 6, lx + 7, base - 4, base, STONE_DARK)
        r(lx - 2, lx + 3, base - 18, base - 4, STONE)
        put(img, lx - 2, base - 12, STONE_LIT)
        r(lx - 7, lx + 8, base - 20, base - 18, STONE)
        r(lx - 5, lx + 6, base - 28, base - 20, STONE_DARK)
        r(lx - 3, lx + 4, base - 27, base - 21, FLAME)
        r(lx - 1, lx + 2, base - 26, base - 22, FLAME_CORE)
        for k in range(5):
            r(lx - 9 + k, lx + 10 - k, base - 30 - k, base - 29 - k, STONE_LIT if k == 0 else STONE)
        put(img, lx, base - 35, STONE_LIT)
    return img


# (tên file trong manifest, hàm vẽ hoặc None = dùng lại lớp Edo, hệ số ngang, dọc, sortingOrder, trôi)
LAYERS = [
    ("BG_Sky_Moon.png", None, 1.0, 1.0, -100, 0.0),
    ("BG_Clouds.png", None, 0.95, 0.97, -90, 0.08),
    ("Courtyard/BG_Courtyard_BambooFar.png", bg_bamboo_far, 0.88, 0.93, -80, 0.0),
    ("Courtyard/BG_Courtyard_Honden.png", bg_honden, 0.7, 0.84, -70, 0.0),
    ("Courtyard/BG_Courtyard_Wall.png", bg_wall, 0.45, 0.7, -60, 0.0),
]


# ──────────────────────────────────────────────────────────────────────────────
# Đạo cụ / VFX
# ──────────────────────────────────────────────────────────────────────────────
WOOD, WOOD_LIT, WOOD_DARK = (96, 62, 40), (138, 94, 58), (54, 34, 26)
ROPE, ROPE_DARK, PAPER = (196, 170, 112), (140, 116, 74), (236, 232, 220)
OUTLINE = edo.OUTLINE


def prop_kekkai_gate():
    """Cổng chắn gỗ 2×4 ô: hai trụ, song gỗ, dây shimenawa + giấy shide ngang giữa. Pivot đáy giữa."""
    w, h = 32, 64
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y in range(h):
        for x in range(w):
            post = x < 4 or x >= w - 4
            bar = (x - 4) % 6 in (0, 1) and 4 <= x < w - 4 and 6 <= y
            rail = y in (8, 9, 40, 41, 60, 61) and 4 <= x < w - 4
            if post or bar or rail or y < 6:
                c = WOOD_LIT if (x % 6 == 1 or y < 2) else WOOD
                if post and (x in (0, w - 1)):
                    c = OUTLINE
                if y < 6:
                    c = WOOD_DARK if y >= 4 else WOOD_LIT
                px[x, y] = (*c, 255)
    for x in range(w):                                     # shimenawa xoắn
        yy = 22 + round(2 * math.sin(x * 0.4))
        for k in range(3):
            px[x, yy + k] = (*(ROPE if (x + k) % 3 else ROPE_DARK), 255)
    for sx in (9, 16, 23):                                  # giấy shide zig-zag
        for k in range(10):
            x = sx + (1 if (k // 3) % 2 else 0)
            px[x, 25 + k] = (*PAPER, 255)
            px[x + 1, 25 + k] = (*PAPER, 255)
    return img


def prop_lantern_rope():
    """Đoạn dây 16×6 lặp ngang (Tiled): dây xoắn võng nhẹ."""
    img = Image.new("RGBA", (16, 6), (0, 0, 0, 0))
    for x in range(16):
        y = 1 + round(1.2 * math.sin(x / 16 * math.pi))
        img.putpixel((x, y), (*ROPE_DARK, 255))
        img.putpixel((x, y + 1), (*(ROPE if x % 3 else ROPE_DARK), 255))
    return img


def vfx_iai_wave():
    """Ô 16×16 lặp (Tiled) của làn chém dâng lên: vệt ngà dọc + vệt chéo, nền trong suốt một phần."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    for y in range(16):
        for x in range(16):
            streak = (x + y // 2) % 8
            if streak == 0:
                img.putpixel((x, y), (255, 246, 214, 230))
            elif streak == 1:
                img.putpixel((x, y), (232, 210, 160, 170))
            elif (x * 3 + y) % 11 == 0:
                img.putpixel((x, y), (200, 180, 140, 110))
            else:
                img.putpixel((x, y), (180, 150, 110, 46))
    return img


def vfx_marker():
    """Vạch cảnh báo 48×8 trên nền: elip mực đỏ, viền sáng. Tô màu lúc chạy (SpriteRenderer.color)."""
    w, h = 48, 8
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y in range(h):
        for x in range(w):
            d = ((x - w / 2 + 0.5) / (w / 2)) ** 2 + ((y - h / 2 + 0.5) / (h / 2)) ** 2
            if d <= 1:
                a = 230 if d > 0.7 else 120 if dither(x, y, 0.5) else 70
                img.putpixel((x, y), (255, 255, 255, a))
    return img


PROPS = [
    # (thư mục, tên, hàm, pivot)
    (PROPS_DIR, "Prop_KekkaiGate", prop_kekkai_gate, (0.5, 0.0)),
    (PROPS_DIR, "Prop_LanternRope", prop_lantern_rope, (0.5, 0.5)),
    (VFX_DIR, "VFX_Kagemusha_IaiWave", vfx_iai_wave, (0.5, 0.0)),
    (VFX_DIR, "VFX_Kagemusha_Marker", vfx_marker, (0.5, 0.5)),
]


def main():
    for d in (COURTYARD_DIR, PROPS_DIR, VFX_DIR, DOC_IMG_DIR):
        os.makedirs(d, exist_ok=True)
    manifest = {"pixelsPerUnit": edo.PPU, "backgrounds": []}
    images = []
    for rel, build, hx, vy, order, drift in LAYERS:
        name = os.path.splitext(os.path.basename(rel))[0]
        if build is None:
            img = Image.open(os.path.join(ENV_DIR, "Backgrounds", rel)).convert("RGBA")
        else:
            img = build()
            img.save(os.path.join(COURTYARD_DIR, name + ".png"), optimize=True)
            pivot_y = 1 - (BG_VIEW_H / 2) / img.height
            edo.write(os.path.join(COURTYARD_DIR, name + ".png.meta"), edo.texture_meta(name, 1, (0.5, pivot_y)))
            print(f"{rel}  {img.width}×{img.height}  parallax {hx}/{vy}")
        images.append(img)
        manifest["backgrounds"].append({"sprite": rel, "horizontalFactor": hx, "verticalFactor": vy,
                                        "sortingOrder": order, "driftSpeed": drift})
    edo.write(MANIFEST_PATH, json.dumps(manifest, indent=2) + "\n")
    edo.write(MANIFEST_PATH + ".meta",
              f"fileFormatVersion: 2\nguid: {edo.stable_guid('Background_KagemushaCourtyard.json')}\n"
              "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    folder_meta = os.path.join(ENV_DIR, "Backgrounds", "Courtyard.meta")
    if not os.path.exists(folder_meta):
        edo.write(folder_meta, f"fileFormatVersion: 2\nguid: {edo.stable_guid('Backgrounds/Courtyard')}\n"
                  "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n"
                  "  assetBundleVariant: \n")

    for folder, name, build, pivot in PROPS:
        img = build()
        img.save(os.path.join(folder, name + ".png"), optimize=True)
        # Full Rect (spriteMeshType 0) — dây / làn chém vẽ bằng SpriteRenderer Tiled.
        edo.write(os.path.join(folder, name + ".png.meta"), edo.texture_meta(name, 1, pivot))
        print(f"{os.path.relpath(folder, ROOT)}/{name}.png  {img.width}×{img.height}")

    # ── preview: các lớp chồng lên nhau ở 2 vị trí camera ──
    preview = Image.new("RGBA", (BG_W * 2, BG_VIEW_H), (0, 0, 0, 255))
    for shot, cam in enumerate((0, 160)):
        frame = Image.new("RGBA", (BG_W, BG_VIEW_H), (0, 0, 0, 255))
        for img, (_, _, hx, _, _, _) in zip(images, LAYERS):
            dx = round(cam * (1 - hx)) % BG_W
            crop = img.crop((0, 0, BG_W, BG_VIEW_H))       # pivot = tâm 270 px trên cùng → camera thấy đúng vùng này
            for ox in (-dx, BG_W - dx):
                frame.alpha_composite(crop, (ox, 0))
        preview.paste(frame, (shot * BG_W, 0))
    edo.scaled(preview, 2).convert("RGB").save(os.path.join(DOC_IMG_DIR, "Kagemusha_Courtyard_Layers.png"))
    print("✔ manifest →", os.path.relpath(MANIFEST_PATH, ROOT))


if __name__ == "__main__":
    sys.exit(main())
