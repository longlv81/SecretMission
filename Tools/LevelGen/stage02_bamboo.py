#!/usr/bin/env python3
"""
SecretMission – sinh layout Stage 02 "Bamboo Forest" — màn THANH TRỪNG (Purge) đầu tiên.

Bối cảnh: rừng tre chikurin ngoài thành, nơi một toán lính và ronin dựng trại trong ngôi chùa bỏ hoang.
Cổng torii cuối màn bị niêm phong — hạ HẾT kẻ địch (11 tên) thì bùa niêm phong cháy, bước qua cổng là qua màn.
Hồi 1 (rừng tre): dạy bẫy — makibishi, cửa sập tre, khúc gỗ lắc dưới chòi canh yagura (Samurai đầu tiên trên chòi).
Hồi 2 (trại trong chùa): cầu ván có cửa sập, chính điện (lính trên mái), sân cuối với Samurai + Kumigashira.

Chạy từ thư mục gốc repo:
    python3 Tools/LevelGen/stage02_bamboo.py                 # ghi layout (+ .meta GUID cố định)
    python3 Tools/LevelGen/stage02_bamboo.py --preview a.png # thêm ảnh preview (cần pillow + LFS)
Rồi trong Unity: SecretMission ▸ Level ▸ Build Stage 02 (Bamboo Forest).

Số đo di chuyển (PlayerStatsSO mặc định): nhảy 3.5 · nhảy đôi ~6 · bám mép thêm ~2 → tường ≤ 7
    khe ≤ 4 nhảy thường · ≤ 8 nhảy đôi · ≤ 10 nhảy đôi + dash trên không
"""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stage_grid import *  # noqa: E402,F401,F403 — ký hiệu + Grid dùng chung (khớp StageLayout.cs)
import stage_grid  # noqa: E402

LAYOUT_PATH = os.path.join(LEVELS_DIR, "Stage02_BambooForest_Layout.txt")

WIDTH = 222
Y_MIN = -8
Y_MAX = 22

ACTS = [
    (1, "Act1_BambooGrove", 0),
    (2, "Act2_TempleCamp", 110),
]


# ──────────────────────────────────────────────────────────────────────────────
# Hồi 1 — Rừng tre (x 0–109)
# ──────────────────────────────────────────────────────────────────────────────
def act1(g):
    g.ground(EARTH, 0, 109, 0)
    g.fill(ISHIGAKI, 0, 1, 0, 14)                 # mép trái map

    g.entity(SPAWN, 5, 0)
    g.entity(TORO, 9, 0)
    g.entity(HOKORA, 14, 0)

    g.entity(ASHIGARU, 26, 0)                     # trận mở màn (23–29)

    for x in (33, 34, 35):                        # bãi chông: nhảy qua hoặc dash xuyên
        g.entity(MAKIBISHI, x, 0)
    g.trapdoor(40, 0, count=2)                    # 2 cửa sập tre liền (40–43) trên hố: chạy thật nhanh qua
    g.entity(ONIGIRI, 46, 0)

    g.ground(EARTH, 48, 60, 3)                    # gò đất cao 3
    g.entity(ASHIGARU, 54, 3)                     # 51–57
    g.entity(KOBAN, 59, 3)
    g.pit(61, 66)                                 # khe 6 từ gò cao → nhảy đôi
    g.entity(TORO, 69, 0)
    g.entity(HOKORA, 72, 0)

    # Chòi canh yagura: sàn ván mặt 5 (x 76–92). Dưới chòi treo 2 khúc gỗ lắc (đi bộ phải canh nhịp / dash);
    # trên chòi là Samurai đầu tiên — thủ thế khi bị chém trực diện.
    g.plank(76, 92, 5)
    g.hang(LOG, 80, 4)
    g.hang(LOG, 88, 4)
    g.hang(CHOCHIN, 77, 4)
    g.hang(CHOCHIN, 91, 4)
    g.entity(SAMURAI, 84, 5)                      # 81–87
    g.entity(KOBAN, 78, 5)

    g.entity(ASHIGARU, 99, 0)                     # 96–102
    g.entity(HOKORA, 106, 0)


# ──────────────────────────────────────────────────────────────────────────────
# Hồi 2 — Trại trong chùa bỏ hoang (x 110–221)
# ──────────────────────────────────────────────────────────────────────────────
def act2(g):
    g.ground(EARTH, 110, 221, 0)
    g.entity(ONIGIRI, 109, 0)

    # Hào + cầu ván (mặt 3) với 2 cửa sập ở giữa cầu: rơi là về hokora 106.
    g.pit(114, 127)
    g.plank(112, 129, 3)
    g.trapdoor(119, 3, count=2)                   # 119–122

    g.entity(ASHIGARU, 133, 0)                    # 130–136
    g.plank(136, 139, 4)                          # bậc lên mái chính điện: 4 → 8 → mái 11
    g.plank(141, 143, 8)
    g.entity(ASHIGARU, 142, 0)                    # 139–145

    # Chính điện: vách nền (đi xuyên), mái ngói mặt 11. Lính trên mái, 2 tên mạnh trong điện.
    g.backwall(146, 176, 0, 8)
    g.fill(KAWARA, 144, 178, 9, 10)
    for x in (150, 161, 172):
        g.hang(CHOCHIN, x, 9)
    g.entity(KUMIGASHIRA, 155, 0)                 # 152–158
    g.entity(SAMURAI, 167, 0)                     # 164–170
    g.entity(ASHIGARU, 161, 11)                   # 158–164 trên mái
    g.entity(SAKE, 176, 11)

    # Sân cuối: hokora + chông, rồi trận cuối Samurai + Kumigashira trước cổng torii (bị niêm phong).
    g.entity(HOKORA, 183, 0)
    g.entity(SAKE, 185, 0)
    g.entity(TORO, 188, 0)
    g.entity(MAKIBISHI, 191, 0)
    g.entity(MAKIBISHI, 192, 0)
    g.entity(SAMURAI, 199, 0)                     # 196–202
    g.entity(KUMIGASHIRA, 207, 0)                 # 204–210
    g.entity(TORO, 211, 0)
    g.entity(EXIT, 215, 0)
    g.entity(TORO, 219, 0)
    g.fill(ISHIGAKI, 220, 221, 0, 14)             # mép phải map


# ──────────────────────────────────────────────────────────────────────────────
# Cuộn makimono (Codex — kiến thức Edo). Không chặn đường: mỗi cuộn hơi lệch lối chính.
# ──────────────────────────────────────────────────────────────────────────────
def scrolls(g):
    g.scroll("makibishi", 37, 0)                  # giữa bãi chông và cửa sập — đúng chỗ học về chông
    g.scroll("shakuhachi", 49, 3)                 # mép gò đất giữa rừng tre
    g.scroll("samurai", 91, 5)                    # cuối sàn chòi canh, sau Samurai đầu tiên
    g.scroll("shinobi", 148, 11)                  # đường mái chính điện (lối lén phía trên)
    g.scroll("torii", 213, 0)                     # ngay trước cổng torii ra


def build():
    g = Grid(WIDTH, Y_MIN, Y_MAX)
    act1(g)
    act2(g)
    scrolls(g)
    return g


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", help="ghi ảnh PNG preview (vẽ bằng tileset thật)")
    parser.add_argument("--scale", type=int, default=1)
    args = parser.parse_args()

    g = build()
    errors = stage_grid.validate(g)
    if errors:
        print("\n".join("✘ " + e for e in errors))
        sys.exit(1)

    text = stage_grid.serialize(g, "Stage_02_BambooForest", "Tools/LevelGen/stage02_bamboo.py", ACTS)
    # Cổng ra là torii (StageLayoutBuilder dựng sprite Prop_Torii thay khung mật đạo).
    text = text.replace("@grid\n", "@exit torii\n@grid\n", 1)
    stage_grid.write_layout(LAYOUT_PATH, text)
    summary = ", ".join(f"{n} {ch}" for ch, n in stage_grid.counts(g).items() if n)
    enemies = sum(len(stage_grid.find(g, ch)) for ch in ENEMIES)
    print(f"✔ {os.path.relpath(LAYOUT_PATH, ROOT)}  {WIDTH}×{Y_MAX - Y_MIN + 1} ô — {summary} "
          f"(Purge: {enemies} địch)")

    if args.preview:
        import layout_preview
        layout_preview.render(LAYOUT_PATH, args.preview, args.scale)
        print(f"✔ preview → {args.preview}")


if __name__ == "__main__":
    main()
