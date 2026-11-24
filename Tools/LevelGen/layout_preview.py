#!/usr/bin/env python3
"""
Vẽ preview một file layout stage (định dạng của StageLayout.cs) bằng tileset + sprite thật của dự án.
Auto-tile mô phỏng RuleTile: duyệt rule theo thứ tự trong Environment_Edo.json, rule khớp đầu tiên thắng.

    python3 Tools/LevelGen/layout_preview.py <layout.txt> <out.png> [--scale 2]
Cần pillow và các PNG đã kéo về từ Git LFS.
"""
import json
import os
import re
import sys

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "_Project", "Art")
ENV = os.path.join(ART, "Environment")
TILE = 16

TERRAIN = {"E": "Earth", "I": "Ishigaki", "K": "Kawara", "=": "WoodPlatform"}
NEIGHBORS = [(-1, 1), (0, 1), (1, 1), (-1, 0), (1, 0), (-1, -1), (0, -1), (1, -1)]
BACKWALL_TINT = (0.38, 0.34, 0.42)      # khớp StageLevelBuilder.BackwallTint


def parse(path):
    meta, rows, in_grid = {"act": []}, [], False
    for line in open(path, encoding="utf-8").read().splitlines():
        if in_grid:
            if line:
                rows.append(line)
        elif line.startswith("@grid"):
            in_grid = True
        elif line.startswith("@"):
            key, *vals = line[1:].split()
            if key == "act":
                meta["act"].append((int(vals[0]), vals[1], int(vals[2])))
            elif key == "backwall":
                meta.setdefault("backwall", []).append(tuple(map(int, vals)))
            else:
                meta[key] = vals
    return meta, rows


def load_sprites(sheet_png):
    """Đọc rect các sprite từ .meta (toạ độ Unity: gốc dưới-trái)."""
    img = Image.open(sheet_png).convert("RGBA")
    text = open(sheet_png + ".meta", encoding="utf-8").read()
    sprites = {}
    for m in re.finditer(r"name: (\S+)\n\s+rect:\n\s+serializedVersion: 2\n\s+x: (\d+)\n\s+y: (\d+)\n\s+width: (\d+)\n\s+height: (\d+)", text):
        name, x, y, w, h = m.group(1), *map(int, m.groups()[1:])
        sprites[name] = img.crop((x, img.height - y - h, x + w, img.height - y))
    return sprites


def load_rules():
    manifest = json.load(open(os.path.join(ENV, "Environment_Edo.json"), encoding="utf-8"))
    rules = {}
    for ts in manifest["tilesets"]:
        sprites = load_sprites(os.path.join(ENV, "Tilesets", ts["sheet"]))
        seen, ordered = set(), []
        for t in ts["tiles"]:      # GroupBy giữ thứ tự xuất hiện đầu tiên
            key = tuple(t["neighbors"])
            if key not in seen:
                seen.add(key)
                ordered.append((key, sprites[t["sprite"]]))
        rules[ts["name"]] = (ordered, sprites[ts["tiles"][0]["sprite"]])
    return rules


def pick(rules, same):
    ordered, default = rules
    for cond, sprite in ordered:
        if all(c == 0 or (c == 1) == same[i] for i, c in enumerate(cond)):
            return sprite
    return default


def tint(img, k):
    r, g, b, a = img.split()
    return Image.merge("RGBA", (r.point(lambda v: int(v * k[0])), g.point(lambda v: int(v * k[1])),
                                b.point(lambda v: int(v * k[2])), a))


def first_frame(path, frame_w):
    img = Image.open(path).convert("RGBA")
    return img.crop((0, 0, frame_w, img.height))


def _run_start(ch, x, y):
    while ch(x - 1, y) == "D":
        x -= 1
    return x


def render(layout_path, out_path, scale=1):
    meta, rows = parse(layout_path)
    h, w = len(rows), len(rows[0])
    oy = int(meta["origin"][1])
    rules = load_rules()

    def ch(x, y):           # toạ độ lưới: y = 0 là hàng dưới cùng
        return rows[h - 1 - y][x] if 0 <= x < w and 0 <= y < h else "."

    canvas = Image.new("RGBA", (w * TILE, h * TILE), (17, 15, 28, 255))

    # Nền trời lặp ngang, đáy trời ngang mặt đất (y = 0).
    sky = Image.open(os.path.join(ENV, "Backgrounds", "BG_Sky_Moon.png")).convert("RGBA")
    mountains = Image.open(os.path.join(ENV, "Backgrounds", "BG_Mountains.png")).convert("RGBA")
    ground_px = (h - 1 - (0 - oy)) * TILE + TILE
    for x in range(0, canvas.width, sky.width):
        canvas.alpha_composite(sky, (x, max(0, ground_px - sky.height - 40)))
        canvas.alpha_composite(mountains, (x, ground_px - mountains.height + 60))

    layers = {"b": [], "solid": [], "=": []}
    back = set()
    for x0, y0, x1, y1 in meta.get("backwall", []):
        back |= {(x, y - oy) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)}
    for (x, y) in back:
        same = [(x + dx, y + dy) in back for dx, dy in NEIGHBORS]
        layers["b"].append(((x, y), tint(pick(rules["Ishigaki"], same), BACKWALL_TINT)))
    for y in range(h):
        for x in range(w):
            c = ch(x, y)
            if c not in TERRAIN:
                continue
            same = [ch(x + dx, y + dy) == c for dx, dy in NEIGHBORS]
            layers["=" if c == "=" else "solid"].append(((x, y), pick(rules[TERRAIN[c]], same)))
    for key in ("b", "=", "solid"):
        for (x, y), sprite in layers[key]:
            canvas.alpha_composite(sprite, (x * TILE, (h - 1 - y) * TILE))

    draw = ImageDraw.Draw(canvas)
    ninja = first_frame(os.path.join(ART, "Characters", "Player", "Player_Ninja_Idle.png"), 64)
    enemies = os.path.join(ART, "Characters", "Enemies", "Yari")
    ashigaru = first_frame(os.path.join(enemies, "Ashigaru", "Enemy_Ashigaru_Idle.png"), 192)
    ashigaru = ashigaru.resize((ashigaru.width // 3, ashigaru.height // 3), Image.NEAREST)
    kumigashira = first_frame(os.path.join(enemies, "Kumigashira", "Enemy_Kumigashira_Idle.png"), 192)
    kumigashira = kumigashira.resize((kumigashira.width // 3, kumigashira.height // 3), Image.NEAREST)   # PPU 48 → 16
    props = os.path.join(ART, "Environment", "Props")
    hokora = None
    if os.path.exists(os.path.join(props, "Prop_Hokora.png")):     # art từ Tools/ArtGen/edo_props.py
        hokora = Image.open(os.path.join(props, "Prop_Hokora.png")).convert("RGBA")
        hokora.alpha_composite(Image.open(os.path.join(props, "Prop_Hokora_Lantern.png")).convert("RGBA"))
    samurai = first_frame(os.path.join(ART, "Characters", "Enemies", "Katana", "Samurai", "Enemy_Samurai_Idle.png"), 96)

    def prop(path):
        return Image.open(path).convert("RGBA") if os.path.exists(path) else None

    items = os.path.join(ART, "Items")
    # Ký hiệu → (sprite, pivot) — pivot khớp .meta: "bottom" = đáy giữa tại chân ô, "top" = đỉnh giữa ở trần,
    # "hinge" = góc trên-trái ở mặt sàn (cửa sập).
    objects = {
        "^": (prop(os.path.join(props, "Trap_Makibishi.png")), "bottom"),
        "D": (prop(os.path.join(props, "Trap_BambooTrapdoor.png")), "hinge"),
        "L": (prop(os.path.join(props, "Trap_SwingingLog.png")), "top"),
        "o": (prop(os.path.join(items, "Item_Onigiri.png")), "bottom"),
        "s": (prop(os.path.join(items, "Item_Sake.png")), "bottom"),
        "$": (prop(os.path.join(items, "Item_Koban.png")), "bottom"),
        "c": (prop(os.path.join(props, "Prop_Chochin.png")), "top"),
        "t": (prop(os.path.join(props, "Prop_Toro.png")), "bottom"),
    }
    torii = prop(os.path.join(props, "Prop_Torii.png")) if meta.get("exit", ["passage"])[0] == "torii" else None
    glow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    glow_draw = ImageDraw.Draw(glow)

    for y in range(h):
        for x in range(w):
            c = ch(x, y)
            px, foot = x * TILE + TILE // 2, (h - y) * TILE     # chân = mép dưới ô
            if c in objects and objects[c][0] is not None:
                sprite, pivot = objects[c]
                if c == "D" and ch(x - 1, y) == "D" and (x - _run_start(ch, x, y)) % 2:
                    continue                                    # ô thứ 2 của cửa sập
                if pivot == "bottom":
                    canvas.alpha_composite(sprite, (px - sprite.width // 2, foot - sprite.height))
                elif pivot == "top":
                    canvas.alpha_composite(sprite, (px - sprite.width // 2, foot - TILE))
                else:
                    canvas.alpha_composite(sprite, (x * TILE, foot - TILE))
                if c in ("c", "t"):                            # quầng Light2D (bán kính ~3 unit)
                    gy = foot - TILE + 9 if c == "c" else foot - 20
                    for r, a in ((48, 22), (32, 26), (18, 34)):
                        glow_draw.ellipse((px - r, gy - r, px + r, gy + r), fill=(255, 170, 90, a))
            elif c == "S":
                canvas.alpha_composite(samurai, (px - samurai.width // 2, foot - samurai.height))
                draw.line((px - 4 * TILE, foot + 1, px + 4 * TILE, foot + 1), fill=(220, 70, 60, 255))
            elif c == "T" and torii is not None:
                canvas.alpha_composite(torii, (px - torii.width // 2, foot - torii.height))
            elif c == "P":
                canvas.alpha_composite(ninja, (px - ninja.width // 2, foot - ninja.height))
            elif c in ("A", "C"):
                sprite = ashigaru if c == "A" else kumigashira
                canvas.alpha_composite(sprite, (px - sprite.width // 2, foot - sprite.height))
                draw.line((px - 4 * TILE, foot + 1, px + 4 * TILE, foot + 1), fill=(220, 70, 60, 255))
            elif c == "H" and hokora is not None:     # pivot đáy giữa, khớp StageLayoutBuilder
                canvas.alpha_composite(hokora, (px - hokora.width // 2, foot - hokora.height))
            elif c == "H":     # hokora tạm (chưa sinh art): mái + thân
                draw.rectangle((px - 10, foot - 22, px + 10, foot), fill=(150, 112, 70, 255), outline=(20, 17, 28, 255))
                draw.polygon([(px - 14, foot - 22), (px, foot - 32), (px + 14, foot - 22)], fill=(60, 70, 90, 255))
            elif c == "T":     # mật đạo tạm: khung gỗ + lối tối (khớp StageLayoutBuilder.PlaceExit)
                wood = (92, 64, 46, 255)
                draw.rectangle((px - 16, foot - 48, px + 16, foot), fill=(13, 10, 18, 255))
                draw.rectangle((px - 21, foot - 53, px - 16, foot), fill=wood)
                draw.rectangle((px + 16, foot - 53, px + 21, foot), fill=wood)
                draw.rectangle((px - 24, foot - 54, px + 24, foot - 48), fill=wood)

    canvas.alpha_composite(glow)
    for n, name, x in meta["act"]:
        draw.line((x * TILE, 0, x * TILE, canvas.height), fill=(255, 230, 150, 140), width=2)
        draw.text((x * TILE + 6, 6), f"ACT {n}  {name}", fill=(255, 230, 150, 255))

    if scale != 1:
        canvas = canvas.resize((canvas.width * scale, canvas.height * scale), Image.NEAREST)
    canvas.convert("RGB").save(out_path)


if __name__ == "__main__":
    scale = int(sys.argv[sys.argv.index("--scale") + 1]) if "--scale" in sys.argv else 1
    render(sys.argv[1], sys.argv[2], scale)
