#!/usr/bin/env python3
"""
SecretMission – phần dùng chung cho các script sinh layout stage (stage01_castle.py, stage02_bamboo.py...).

Layout là file text ký tự (1 ký tự = 1 ô tile = 1 unit), đọc bởi StageLayout.cs và dựng thành scene bởi
menu SecretMission ▸ Level ▸ Build Stage XX (StageLayoutBuilder.cs). Ký hiệu ở đây PHẢI khớp StageLayout.cs.

Quy ước toạ độ: ô (x, y) là ô world; "mặt đứng" (surface) s nghĩa là chân nhân vật ở y = s,
tức ô đặc cao nhất bên dưới là hàng s - 1.
"""
import hashlib
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
LEVELS_DIR = os.path.join(ROOT, "Assets", "_Project", "Data", "Levels")

# ── Ký hiệu (khớp StageLayout.cs) ──
EMPTY = "."
# địa hình
EARTH = "E"           # đất + cỏ          → Tilemap_Ground, RuleTile_Earth
ISHIGAKI = "I"        # tường đá thành     → Tilemap_Ground, RuleTile_Ishigaki
KAWARA = "K"          # mái ngói           → Tilemap_Ground, RuleTile_Kawara
PLANK = "="           # ván gỗ một chiều   → Tilemap_OneWayPlatform, RuleTile_WoodPlatform
# nhân vật & mốc
SPAWN = "P"           # PlayerSpawn (điểm A)
ASHIGARU = "A"        # Enemy_Ashigaru
KUMIGASHIRA = "C"     # Enemy_Kumigashira (đội trưởng đội giáo)
SAMURAI = "S"         # Enemy_Samurai (thủ thế + chém mạnh)
HOKORA = "H"          # Checkpoint_Hokora
EXIT = "T"            # ExitGate (điểm B)
# bẫy (Phase 4.4)
MAKIBISHI = "^"       # chông sắt trên mặt đất (đặt tại chân)
TRAPDOOR = "D"        # cửa sập tre — nằm Ở HÀNG SÀN, mỗi cửa rộng 2 ô (bản lề trái), bên dưới phải là hố
LOG = "L"             # khúc gỗ lắc — treo từ đáy ô đặc/ván ngay trên, dài 3 ô xuống dưới
# vật phẩm (Phase 4.5)
ONIGIRI = "o"         # +25 máu
SAKE = "s"            # +50 máu
KOBAN = "$"           # +10 mon
# đèn (Phase 5.3) — Light2D
CHOCHIN = "c"         # đèn lồng giấy chōchin — treo từ đáy ô đặc/ván ngay trên
TORO = "t"            # đèn đá tōrō — đứng trên mặt đất
# boss (Phase 5.6)
BOSS = "B"            # Boss Kagemusha — đứng trên mặt đất, cần nền rộng (đấu trường @arena)
HAZARD_LANTERN = "!"  # đèn lồng giấy treo dây trên đấu trường boss — rơi lửa ở phase 3 (không cần trần, treo ở mép trên ô)
# cuộn giấy kiến thức makimono (Codex) — KHÔNG nằm trong lưới: header "@scroll x y entryId" (Grid.scroll),
# vì mỗi cuộn mang id mục Codex riêng (Data/Codex/CodexLibrary_Edo.asset).

SOLID = (EARTH, ISHIGAKI, KAWARA)
STANDABLE = SOLID + (PLANK,)
ENEMIES = (ASHIGARU, KUMIGASHIRA, SAMURAI)
ITEMS = (ONIGIRI, SAKE, KOBAN)
GROUNDED = (SPAWN, HOKORA, EXIT, MAKIBISHI, TORO, BOSS) + ENEMIES + ITEMS     # đặt tại chân, cần nền bên dưới
HANGING = (LOG, CHOCHIN)                                                # treo từ trần
TRAPDOOR_WIDTH = 2
LOG_LENGTH = 3
PATROL_HALF = 3      # nền liền tối thiểu mỗi bên lính (EnemyDataSO.PatrolDistance = 4)

LEGEND = ("# E đất · I ishigaki · K ngói · = ván một chiều · P spawn · A ashigaru · C kumigashira · S samurai · "
          "H hokora · T cổng ra\n"
          "# ^ makibishi · D cửa sập tre (hàng sàn, 2 ô) · L khúc gỗ lắc (treo) · o onigiri · s sake · $ koban · "
          "c chōchin (treo) · t tōrō\n"
          "# B boss Kagemusha · ! đèn lồng nguy hiểm (treo dây, rơi lửa phase 3)")


class Grid:
    def __init__(self, width, y_min, y_max):
        self.width, self.y_min, self.y_max = width, y_min, y_max
        self.cells = {}
        self.backwalls = []   # (x0, y0, x1, y1) — vách nền không va chạm, nằm sau mọi ô khác
        self.refuges = []     # (x0, y0, x1, y1) — chỗ trú Bão kiếm gió của boss (chém + kiếm gió không tới)
        self.arena = None     # (x0, x1) — cột đấu trường boss (gồm hai đầu)
        self.scrolls = []     # (x, y, entry_id) — cuộn makimono, chân tại ô (x, y)

    def backwall(self, x0, x1, y0, y1):
        """Tường trong thành / cột cổng → Tilemap_Background (tô tối, không va chạm)."""
        self.backwalls.append((x0, y0, x1, y1))

    def refuge(self, x0, x1, y0, y1):
        """Vùng trú (ô world, gồm hai đầu) — Bão kiếm gió (attack 301–303 + kiếm gió) bỏ qua người chơi có tâm thân ở đây."""
        self.refuges.append((x0, y0, x1, y1))

    def put(self, ch, x, y):
        assert 0 <= x < self.width and self.y_min <= y <= self.y_max, (ch, x, y)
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
        self.fill(ch, x0, x1, self.y_min, surface - 1)

    def plank(self, x0, x1, surface):
        self.fill(PLANK, x0, x1, surface - 1, surface - 1)

    def pit(self, x0, x1):
        """Hố tới đáy map — rơi vào là chạm KillZone, hồi sinh ở Hokora gần nhất."""
        self.clear(x0, x1, self.y_min, self.y_max)

    def entity(self, ch, x, surface):
        assert self.get(x, surface) == EMPTY, f"{ch} at ({x},{surface}) đè lên {self.get(x, surface)}"
        assert self.get(x, surface - 1) in STANDABLE, f"{ch} at ({x},{surface}) không có nền"
        self.put(ch, x, surface)

    def hang(self, ch, x, ceiling):
        """Treo `ch` (L / c) dưới trần: `ceiling` là hàng của ô đặc/ván phía trên → ký hiệu nằm ở ceiling - 1."""
        assert self.get(x, ceiling) in STANDABLE, f"{ch} at x={x}: hàng {ceiling} không có trần để treo"
        assert self.get(x, ceiling - 1) == EMPTY, f"{ch} at ({x},{ceiling - 1}) đè lên {self.get(x, ceiling - 1)}"
        self.put(ch, x, ceiling - 1)

    def scroll(self, entry_id, x, surface):
        """Cuộn makimono (mục Codex `entry_id`) đứng trên mặt `surface` tại cột x — ô phải trống, có nền bên dưới."""
        assert self.get(x, surface) == EMPTY, f"scroll {entry_id} at ({x},{surface}) đè lên {self.get(x, surface)}"
        assert self.get(x, surface - 1) in STANDABLE, f"scroll {entry_id} at ({x},{surface}) không có nền"
        assert all(e != entry_id for _, _, e in self.scrolls), f"scroll {entry_id} đặt 2 lần"
        self.scrolls.append((x, surface, entry_id))

    def trapdoor(self, x0, surface, count=1):
        """`count` cửa sập liền nhau ở hàng sàn (surface - 1), mỗi cửa 2 ô; khoét hố bên dưới."""
        x1 = x0 + TRAPDOOR_WIDTH * count - 1
        self.pit(x0, x1)
        self.fill(TRAPDOOR, x0, x1, surface - 1, surface - 1)


def serialize(g, name, header, acts):
    lines = [f"# {name} — sinh bởi {header} (sửa script rồi chạy lại, đừng sửa tay).",
             "# 1 ký tự = 1 ô = 1 unit. Dòng đầu tiên của lưới là hàng trên cùng."]
    lines += LEGEND.split("\n")
    lines += [
        "# @backwall x0 y0 x1 y1 = vách nền (Tilemap_Background, không va chạm), toạ độ ô world, gồm hai đầu.",
        "# @arena x0 x1 = cột đấu trường boss · @refuge x0 y0 x1 y1 = chỗ trú Bão kiếm gió (chỉ màn boss).",
        "# @scroll x y id = cuộn makimono (mục Codex id), chân tại ô world (x, y).",
        f"@name {name}",
        f"@origin 0 {g.y_min}",
    ]
    lines += [f"@act {n} {act} {x}" for n, act, x in acts]
    lines += [f"@backwall {x0} {y0} {x1} {y1}" for x0, y0, x1, y1 in g.backwalls]
    if g.arena is not None:
        lines.append(f"@arena {g.arena[0]} {g.arena[1]}")
    lines += [f"@refuge {x0} {y0} {x1} {y1}" for x0, y0, x1, y1 in g.refuges]
    lines += [f"@scroll {x} {y} {entry_id}" for x, y, entry_id in g.scrolls]
    lines.append("@grid")
    for y in range(g.y_max, g.y_min - 1, -1):
        lines.append("".join(g.get(x, y) for x in range(g.width)))
    return "\n".join(lines) + "\n"


def write_layout(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", newline="\n", encoding="utf-8") as f:
        f.write(text)
    guid = hashlib.md5(f"SecretMission/Data/Levels/{os.path.basename(path)}".encode()).hexdigest()
    with open(path + ".meta", "w", newline="\n") as f:
        f.write(f"fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n"
                "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


# ──────────────────────────────────────────────────────────────────────────────
# Kiểm tra thiết kế (chạy mỗi lần sinh) — khớp StageLayoutTests.cs
# ──────────────────────────────────────────────────────────────────────────────
def find(g, ch):
    return sorted((x, y) for (x, y), c in g.cells.items() if c == ch)


def validate(g):
    errors = []
    if len(find(g, SPAWN)) != 1:
        errors.append("cần đúng 1 P")
    if not find(g, EXIT):
        errors.append("cần ít nhất 1 T")
    for ch in ENEMIES:
        for x, y in find(g, ch):
            # Lính cần nền liền ≥ 3 ô mỗi bên để tuần tra không quay đầu liên tục.
            if not all(g.get(x + dx, y - 1) in STANDABLE for dx in range(-PATROL_HALF, PATROL_HALF + 1)):
                errors.append(f"{ch}({x},{y}) thiếu nền tuần tra")
            if any(g.get(x, y + dy) in SOLID for dy in range(0, 3)):
                errors.append(f"{ch}({x},{y}) bị kẹt trần")
    for ch in GROUNDED:
        for x, y in find(g, ch):
            if g.get(x, y - 1) not in STANDABLE:
                errors.append(f"{ch}({x},{y}) không có nền")
            if ch in (SPAWN, HOKORA, EXIT) and any(g.get(x, y + dy) in SOLID for dy in range(0, 2)):
                errors.append(f"{ch}({x},{y}) bị kẹt trần")
    for ch in HANGING:
        for x, y in find(g, ch):
            if g.get(x, y + 1) not in STANDABLE:
                errors.append(f"{ch}({x},{y}) không có trần để treo")
    bosses = find(g, BOSS)
    if bosses and g.arena is None:
        errors.append("có B nhưng thiếu @arena")
    for x, y in bosses:
        if g.arena and not g.arena[0] <= x <= g.arena[1]:
            errors.append(f"B({x},{y}) nằm ngoài @arena")
        if any(g.get(x, y + dy) in SOLID for dy in range(0, 4)):
            errors.append(f"B({x},{y}) bị kẹt trần (boss cao 3 ô)")
    for x, y in find(g, HAZARD_LANTERN):
        for x0, y0, x1, y1 in g.refuges:
            if x0 - 2 <= x <= x1 + 2:
                errors.append(f"!({x},{y}) treo trên / sát chỗ trú Tempest ({x0}..{x1}) — lửa phải chừa lối trú")
    for x, y in find(g, LOG):
        if any(g.get(x, y - dy) in STANDABLE for dy in range(0, LOG_LENGTH)):
            errors.append(f"L({x},{y}) khúc gỗ chạm sàn — cần {LOG_LENGTH} ô trống bên dưới")
    seen = set()
    for x, y, entry_id in g.scrolls:
        if entry_id in seen:
            errors.append(f"scroll {entry_id} trùng id")
        seen.add(entry_id)
        if g.get(x, y) != EMPTY or g.get(x, y - 1) not in STANDABLE:
            errors.append(f"scroll {entry_id}({x},{y}) phải nằm trên nền, ở ô trống")
        if any(g.get(x, y + dy) in SOLID for dy in range(1, 2)):
            errors.append(f"scroll {entry_id}({x},{y}) bị kẹt trần")
    # Cửa sập: dải liền nhau dài bội số của 2, bên dưới là hố (không có nền để đứng chờ).
    doors = set(find(g, TRAPDOOR))
    for x, y in doors:
        if (x - 1, y) not in doors:
            run = 0
            while (x + run, y) in doors:
                run += 1
            if run % TRAPDOOR_WIDTH:
                errors.append(f"D({x},{y}) dải dài {run}, cần bội số {TRAPDOOR_WIDTH}")
        if g.get(x, y - 1) != EMPTY:
            errors.append(f"D({x},{y}) bên dưới không phải hố")
    return errors


def counts(g):
    return {ch: len(find(g, ch)) for ch in ENEMIES + (BOSS, HOKORA, MAKIBISHI, TRAPDOOR, LOG, CHOCHIN, TORO,
                                                  HAZARD_LANTERN) + ITEMS}
