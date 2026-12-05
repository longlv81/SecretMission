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
            elif key in ("backwall", "refuge"):
                meta.setdefault(key, []).append(tuple(map(int, vals)))
            elif key == "scroll":
                meta.setdefault(key, []).append((int(vals[0]), int(vals[1]), vals[2]))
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
    backgrounds = os.path.join(ENV, "Backgrounds")
    sky = Image.open(os.path.join(backgrounds, "BG_Sky_Moon.png")).convert("RGBA")
    ground_px = (h - 1 - (0 - oy)) * TILE + TILE
    if meta.get("background", ["edo"])[0] == "courtyard":
        # Sân chùa đêm (Tools/ArtGen/kagemusha_courtyard.py): chân tường sân (px 222 của lớp) ngang mặt sân.
        layers_bg = [sky] + [Image.open(os.path.join(backgrounds, "Courtyard", f"BG_Courtyard_{n}.png")).convert("RGBA")
                             for n in ("BambooFar", "Honden", "Wall")]
        for layer in layers_bg:
            for x in range(0, canvas.width, layer.width):
                canvas.alpha_composite(layer, (x, ground_px - 222))
    else:
        mountains = Image.open(os.path.join(backgrounds, "BG_Mountains.png")).convert("RGBA")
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
    # Boss + đèn lồng nguy hiểm: frame 416×272 PPU 48 → thu 1/3 về 16 px/unit; pivot chân 16 px từ đáy frame.
    kagemusha_sheet = os.path.join(ART, "Characters", "Enemies", "Katana", "Kagemusha", "Boss_Kagemusha_ArmoredIdle.png")
    kagemusha = None
    if os.path.exists(kagemusha_sheet):
        kagemusha = first_frame(kagemusha_sheet, 416).transpose(Image.FLIP_LEFT_RIGHT)   # quay về phía người chơi
        kagemusha = kagemusha.resize((kagemusha.width // 3, kagemusha.height // 3), Image.NEAREST)
    lantern_sheet = os.path.join(ENV, "KagemushaArena", "Arena_Kagemusha_LanternWarning.png")
    hazard = None
    if os.path.exists(lantern_sheet):
        hazard = first_frame(lantern_sheet, 416)
        hazard = hazard.resize((hazard.width // 3, hazard.height // 3), Image.NEAREST)
    frame_foot = 16 // 3                     # pivot y 0.0588 × 272 px ≈ 16 px → 5 px sau khi thu nhỏ
    lantern_top = 55 // 3                    # đỉnh dây đèn cao hơn pivot 55 px (khớp StageLayoutBuilder)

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
    ropes = []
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
            elif c == "B" and kagemusha is not None:
                canvas.alpha_composite(kagemusha, (px - kagemusha.width // 2, foot - kagemusha.height + frame_foot))
            elif c == "!":
                hang = foot - TILE                                  # điểm treo = mép trên ô
                ropes.append((px, hang))
                if hazard is not None:
                    pivot_y = hang + lantern_top
                    canvas.alpha_composite(hazard, (px - hazard.width // 2, pivot_y - hazard.height + frame_foot))
                for r, a in ((36, 20), (22, 28)):
                    glow_draw.ellipse((px - r, hang + 10 - r, px + r, hang + 10 + r), fill=(255, 150, 80, a))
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
    if ropes:   # dây treo đèn ngang đấu trường
        ry = ropes[0][1]
        draw.line((min(p[0] for p in ropes) - 3 * TILE, ry, max(p[0] for p in ropes) + 3 * TILE, ry),
                  fill=(60, 40, 30, 255), width=2)
    if "arena" in meta:   # đấu trường boss (đỏ) + chỗ trú Bão kiếm gió (xanh)
        ax0, ax1 = map(int, meta["arena"])
        for x in (ax0, ax1 + 1):
            draw.line((x * TILE, 0, x * TILE, canvas.height), fill=(230, 80, 70, 160), width=1)
        draw.text((ax0 * TILE + 4, 18), "ARENA", fill=(230, 110, 100, 255))
    for x0, y0, x1, y1 in meta.get("refuge", []):
        top = (h - 1 - (y1 - oy)) * TILE
        bottom = (h - (y0 - oy)) * TILE
        draw.rectangle((x0 * TILE, top, (x1 + 1) * TILE - 1, bottom - 1), outline=(110, 220, 255, 220))
        draw.text((x0 * TILE + 3, bottom - 12), "SAFE", fill=(150, 230, 255, 255))
    scroll_sprite = prop(os.path.join(items, "Item_Makimono.png"))
    for x, y, entry_id in meta.get("scroll", []):   # cuộn makimono (Codex) — chân tại ô (x, y)
        px, foot = x * TILE + TILE // 2, (h - (y - oy)) * TILE
        if scroll_sprite is not None:
            canvas.alpha_composite(scroll_sprite, (px - scroll_sprite.width // 2, foot - scroll_sprite.height - 2))
        draw.text((px - 3 * len(entry_id), foot - 30), entry_id, fill=(250, 240, 200, 255))
    for n, name, x in meta["act"]:
        draw.line((x * TILE, 0, x * TILE, canvas.height), fill=(255, 230, 150, 140), width=2)
        draw.text((x * TILE + 6, 6), f"ACT {n}  {name}", fill=(255, 230, 150, 255))

    if scale != 1:
        canvas = canvas.resize((canvas.width * scale, canvas.height * scale), Image.NEAREST)
    canvas.convert("RGB").save(out_path)


if __name__ == "__main__":
    scale = int(sys.argv[sys.argv.index("--scale") + 1]) if "--scale" in sys.argv else 1
    render(sys.argv[1], sys.argv[2], scale)
