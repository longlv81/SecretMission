#!/usr/bin/env python3
"""
SecretMission – sinh layout Stage 01 "Castle Gate" (3 hồi: ngoài thành → vườn thành → trong thành).

Layout là một file text ký tự (1 ký tự = 1 ô tile = 1 unit) để designer đọc/sửa được bằng mắt,
và menu Unity  SecretMission ▸ Level ▸ Build Stage 01 (Castle Gate)  đọc nó để vẽ Tilemap + đặt entity.

Chạy từ thư mục gốc repo:
    python3 Tools/LevelGen/stage01_castle.py                 # ghi layout (+ .meta GUID cố định)
    python3 Tools/LevelGen/stage01_castle.py --preview a.png # thêm ảnh preview vẽ bằng tileset thật (cần pillow + LFS)

Quy ước toạ độ: ô (x, y) là ô world; "mặt đứng" (surface) s nghĩa là chân nhân vật ở y = s,
tức ô đặc cao nhất bên dưới là hàng s - 1.

Số đo di chuyển lấy từ PlayerStatsSO mặc định (để kiểm tra khoảng cách):
    nhảy 3.5 · nhảy đôi tổng ~6 · bám mép thêm ~2 → tường ≤ 7
    khe ≤ 4 nhảy thường · ≤ 8 nhảy đôi · ≤ 10 nhảy đôi + dash trên không
"""
import argparse
import hashlib
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
LAYOUT_PATH = os.path.join(ROOT, "Assets", "_Project", "Data", "Levels", "Stage01_CastleGate_Layout.txt")

WIDTH = 342
Y_MIN = -8
Y_MAX = 37            # hàng trên cùng (gồm)

# ── Ký hiệu (khớp StageLayout.cs) ──
EMPTY = "."
EARTH = "E"           # đất + cỏ          → Tilemap_Ground, RuleTile_Earth
ISHIGAKI = "I"        # tường đá thành     → Tilemap_Ground, RuleTile_Ishigaki
KAWARA = "K"          # mái ngói           → Tilemap_Ground, RuleTile_Kawara
PLANK = "="           # ván gỗ một chiều   → Tilemap_OneWayPlatform, RuleTile_WoodPlatform
SPAWN = "P"           # PlayerSpawn (điểm A)
ASHIGARU = "A"        # Enemy_Ashigaru
KUMIGASHIRA = "C"     # Enemy_Kumigashira (đội trưởng đội giáo)
HOKORA = "H"          # Checkpoint_Hokora
EXIT = "T"            # ExitGate (điểm B)

ACTS = [
    (1, "Act1_OutsideCastle", 0),
    (2, "Act2_CastleGarden", 124),
    (3, "Act3_CastleKeep", 246),
]


class Grid:
    def __init__(self):
        self.cells = {}
        self.backwalls = []   # (x0, y0, x1, y1) — vách nền không va chạm, nằm sau mọi ô khác

    def backwall(self, x0, x1, y0, y1):
        """Tường trong thành / cột cổng → Tilemap_Background (tô tối, không va chạm)."""
        self.backwalls.append((x0, y0, x1, y1))

    def put(self, ch, x, y):
        assert 0 <= x < WIDTH and Y_MIN <= y <= Y_MAX, (ch, x, y)
        self.cells[(x, y)] = ch

    def get(self, x, y):
        return self.cells.get((x, y), EMPTY)

    def fill(self, ch, x0, x1, y0, y1):
        """Tô hình chữ nhật ô [x0..x1] × [y0..y1] (gồm cả hai đầu)."""
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                self.put(ch, x, y)

    def clear(self, x0, x1, y0, y1):
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                self.cells.pop((x, y), None)

    def ground(self, ch, x0, x1, surface):
        """Khối đặc từ đáy map tới mặt đứng `surface`."""
        self.fill(ch, x0, x1, Y_MIN, surface - 1)

    def plank(self, x0, x1, surface):
        self.fill(PLANK, x0, x1, surface - 1, surface - 1)

    def pit(self, x0, x1):
        """Hố tới đáy map — rơi vào là chạm KillZone, hồi sinh ở Hokora gần nhất."""
        self.clear(x0, x1, Y_MIN, Y_MAX)

    def entity(self, ch, x, surface):
        assert self.get(x, surface) == EMPTY, f"{ch} at ({x},{surface}) đè lên {self.get(x, surface)}"
        assert self.get(x, surface - 1) in (EARTH, ISHIGAKI, KAWARA, PLANK), f"{ch} at ({x},{surface}) không có nền"
        self.put(ch, x, surface)


# ──────────────────────────────────────────────────────────────────────────────
# Hồi 1 — Ngoài thành (Sotobori: hào ngoài, tường ishigaki, cổng Ōte-mon)   x 0–123
# ──────────────────────────────────────────────────────────────────────────────
def act1(g):
    g.ground(EARTH, 0, 123, 0)
    g.fill(ISHIGAKI, 0, 1, 0, 20)                 # mép trái map

    g.entity(SPAWN, 5, 0)
    g.ground(EARTH, 12, 14, 2)                    # gò đất: nhảy thường
    g.plank(24, 28, 3)                            # ván một chiều: nhảy xuyên lên / nhấn xuống để rơi
    g.plank(30, 34, 6)                            # bậc 2: từ 3 → 6
    g.entity(HOKORA, 38, 0)

    g.entity(ASHIGARU, 46, 0)                     # trận đầu: 1 lính, mặt phẳng rộng (tuần tra 42–50)

    g.pit(57, 62)                                 # hào ngoài rộng 6 → nhảy đôi

    g.ground(ISHIGAKI, 69, 86, 7)                 # tường thành cao 7 → nhảy đôi + bám mép
    g.entity(ASHIGARU, 79, 7)                     # lính gác trên tường

    # Sân trước cổng (x 87–112): rơi xuống từ tường cao 7.
    g.entity(ASHIGARU, 93, 0)
    g.entity(ASHIGARU, 104, 0)
    g.plank(97, 100, 4)                           # bục thoát / chém trên không

    # Cổng Ōte-mon: mái ngói nổi (đứng được), cột là tường nền không va chạm → đi xuyên qua cổng.
    g.backwall(101, 101, 0, 7)
    g.backwall(112, 112, 0, 7)
    g.fill(KAWARA, 99, 114, 8, 9)                 # mặt mái = 10. Đường tắt từ đầu tường (7) bay 13 ô sang
    g.entity(HOKORA, 119, 0)                      # cuối hồi 1


# ──────────────────────────────────────────────────────────────────────────────
# Hồi 2 — Vườn thành (Ninomaru: ao, cầu cong, tường vườn, trà thất, rừng tre)   x 124–245
# ──────────────────────────────────────────────────────────────────────────────
def act2(g):
    g.ground(EARTH, 124, 245, 0)

    # Ao đá bước: hố 4-3-3-4, trụ ishigaki 2 ô.
    g.pit(132, 151)
    for x in (136, 141, 146):
        g.ground(ISHIGAKI, x, x + 1, 0)

    g.entity(ASHIGARU, 158, 0)                    # 152–163

    # Ao thứ hai + cầu gỗ (ván một chiều cao 3) — đánh nhau trên cầu, rơi là về checkpoint.
    g.pit(166, 181)
    g.plank(164, 183, 3)
    g.entity(ASHIGARU, 174, 3)

    g.entity(HOKORA, 188, 0)

    # Tường vườn: ishigaki cao 5 + 1 hàng ngói → mặt 6.
    g.ground(ISHIGAKI, 194, 197, 5)
    g.fill(KAWARA, 194, 197, 5, 5)

    # Trà thất: mái ngói nổi (mặt 9) = đường lén phía trên; lối dưới có 2 lính.
    g.backwall(203, 203, 0, 6)
    g.backwall(217, 217, 0, 6)
    g.fill(KAWARA, 200, 220, 7, 8)
    g.entity(ASHIGARU, 206, 0)
    g.entity(ASHIGARU, 214, 0)
    g.entity(KUMIGASHIRA, 210, 9)                 # đội trưởng canh trên mái trà thất (207–213)

    # Rừng tre: hai trụ đất cao 4, hố 8 ô giữa → nhảy đôi hoặc dash.
    g.entity(HOKORA, 223, 0)
    g.ground(EARTH, 226, 228, 4)
    g.pit(229, 236)
    g.ground(EARTH, 237, 239, 4)
    g.entity(HOKORA, 243, 0)                      # trước cửa thành chính


# ──────────────────────────────────────────────────────────────────────────────
# Hồi 3 — Trong thành (Tenshu: 4 tầng, leo zig-zag bằng bậc chiếu nghỉ)   x 246–341
# ──────────────────────────────────────────────────────────────────────────────
FLOORS = (0, 8, 16, 24)


def act3(g):
    left, right = 248, 337
    g.ground(ISHIGAKI, 244, 341, 0)
    g.backwall(left, right, 0, 33)          # vách trong thành, che nền trời
    g.fill(ISHIGAKI, 246, 247, 3, 33)             # tường trái, cửa vào cao 3 ở chân
    g.fill(ISHIGAKI, 338, 341, 0, 33)             # tường phải
    g.fill(KAWARA, 244, 341, 34, 35)              # mái

    # Sàn tầng 2–4: ván một chiều suốt chiều ngang (nhảy xuyên lên, nhấn xuống để rơi).
    g.plank(left, right, FLOORS[1])
    g.plank(left, 275, FLOORS[2])                 # tầng 3 thủng 2 chỗ: rơi về tầng 2
    g.plank(284, 310, FLOORS[2])
    g.plank(318, right, FLOORS[2])
    g.plank(left, right, FLOORS[3])

    # Chiếu nghỉ: cao +4 so với sàn, đổi bên mỗi tầng (zig-zag) → nhảy đôi lên sàn trên.
    g.plank(326, 331, FLOORS[0] + 4)
    g.plank(252, 257, FLOORS[1] + 4)
    g.plank(328, 333, FLOORS[2] + 4)

    # Tầng 1: hai lính trong hành lang thấp.
    g.entity(ASHIGARU, 268, 0)
    g.entity(ASHIGARU, 300, 0)

    # Tầng 2: trụ đá chắn giữa (cao 4) → nhảy đôi / bám mép; hai lính hai bên.
    g.fill(ISHIGAKI, 289, 291, FLOORS[1], FLOORS[1] + 3)
    g.entity(ASHIGARU, 272, FLOORS[1])
    g.entity(ASHIGARU, 306, FLOORS[1])
    g.entity(HOKORA, 334, FLOORS[1])

    # Tầng 3: sàn thủng, một lính giữ đoạn giữa.
    g.entity(ASHIGARU, 297, FLOORS[2])

    # Tầng 4: đại sảnh — trận cuối 3 lính, mật đạo ở cuối bên trái.
    g.entity(HOKORA, 334, FLOORS[3])
    g.entity(ASHIGARU, 268, FLOORS[3])
    g.entity(ASHIGARU, 286, FLOORS[3])
    g.entity(ASHIGARU, 304, FLOORS[3])
    g.entity(KUMIGASHIRA, 258, FLOORS[3])         # đội trưởng chặn trước mật đạo
    g.entity(EXIT, 252, FLOORS[3])


def build():
    g = Grid()
    act1(g)
    act2(g)
    act3(g)
    return g


def serialize(g):
    lines = [
        "# Stage_01_CastleGate — sinh bởi Tools/LevelGen/stage01_castle.py (sửa script rồi chạy lại, đừng sửa tay).",
        "# 1 ký tự = 1 ô = 1 unit. Dòng đầu tiên của lưới là hàng trên cùng.",
        "# E đất · I ishigaki · K ngói · = ván một chiều · P spawn · A ashigaru · C kumigashira · H hokora · T cổng ra",
        "# @backwall x0 y0 x1 y1 = vách nền (Tilemap_Background, không va chạm), toạ độ ô world, gồm hai đầu.",
        "@name Stage_01_CastleGate",
        f"@origin 0 {Y_MIN}",
    ]
    lines += [f"@act {n} {name} {x}" for n, name, x in ACTS]
    lines += [f"@backwall {x0} {y0} {x1} {y1}" for x0, y0, x1, y1 in g.backwalls]
    lines.append("@grid")
    for y in range(Y_MAX, Y_MIN - 1, -1):
        lines.append("".join(g.get(x, y) for x in range(WIDTH)))
    return "\n".join(lines) + "\n"


def write_meta(path):
    guid = hashlib.md5(f"SecretMission/Data/Levels/{os.path.basename(path)}".encode()).hexdigest()
    with open(path + ".meta", "w", newline="\n") as f:
        f.write(f"fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n"
                "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


# ──────────────────────────────────────────────────────────────────────────────
# Kiểm tra thiết kế (chạy mỗi lần sinh)
# ──────────────────────────────────────────────────────────────────────────────
SOLID = (EARTH, ISHIGAKI, KAWARA)
STANDABLE = SOLID + (PLANK,)
PATROL_HALF = 4      # EnemyDataSO.PatrolDistance


def validate(g):
    errors = []
    found = {ch: [(x, y) for (x, y), c in g.cells.items() if c == ch] for ch in (SPAWN, EXIT, ASHIGARU, KUMIGASHIRA, HOKORA)}
    if len(found[SPAWN]) != 1:
        errors.append("cần đúng 1 P")
    if not found[EXIT]:
        errors.append("cần ít nhất 1 T")
    for x, y in found[ASHIGARU] + found[KUMIGASHIRA]:
        # Lính cần nền liền ≥ 3 ô mỗi bên để tuần tra không quay đầu liên tục.
        floor = [g.get(x + dx, y - 1) in STANDABLE for dx in range(-3, 4)]
        if not all(floor):
            errors.append(f"{g.get(x, y)}({x},{y}) thiếu nền tuần tra")
        if any(g.get(x, y + dy) in SOLID for dy in range(0, 3)):
            errors.append(f"{g.get(x, y)}({x},{y}) bị kẹt trần")
    for x, y in found[SPAWN] + found[HOKORA] + found[EXIT]:
        if any(g.get(x, y + dy) in SOLID for dy in range(0, 2)):
            errors.append(f"({x},{y}) bị kẹt trần")
    return errors, found


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", help="ghi ảnh PNG preview (vẽ bằng tileset thật)")
    parser.add_argument("--scale", type=int, default=1)
    args = parser.parse_args()

    g = build()
    errors, found = validate(g)
    if errors:
        print("\n".join("✘ " + e for e in errors))
        sys.exit(1)

    os.makedirs(os.path.dirname(LAYOUT_PATH), exist_ok=True)
    with open(LAYOUT_PATH, "w", newline="\n", encoding="utf-8") as f:
        f.write(serialize(g))
    write_meta(LAYOUT_PATH)
    print(f"✔ {os.path.relpath(LAYOUT_PATH, ROOT)}  {WIDTH}×{Y_MAX - Y_MIN + 1} ô, "
          f"{len(found[ASHIGARU])} ashigaru, {len(found[KUMIGASHIRA])} kumigashira, {len(found[HOKORA])} hokora")

    if args.preview:
        sys.path.insert(0, os.path.dirname(__file__))
        import layout_preview
        layout_preview.render(LAYOUT_PATH, args.preview, args.scale)
        print(f"✔ preview → {args.preview}")


if __name__ == "__main__":
    main()
