#!/usr/bin/env python3
"""
SecretMission – sinh layout Stage 03 "Kagemusha Courtyard" — màn BOSS đầu tiên (sau Stage 02 Bamboo Forest).

Bối cảnh (Docs/Characters/Boss_Kagemusha.md): bước qua cổng torii cuối rừng tre là sân trong của ngôi chùa — nền đá
tối, rừng tre và hàng đèn đá phía sau, trời đêm trăng tròn. Kẻ thế thân Kagemusha (giáp sơn mài đen, ōdachi, bom khói)
chờ giữa sân. Hạ hắn thì bùa niêm phong trên cổng torii phía bên kia sân cháy, bước qua là qua màn.

Bố cục (x tăng sang phải, mặt sân y = 0):
    • Thềm trái (mặt 5): PlayerSpawn, hokora (hồi sinh ngay trước trận), cổng chắn kekkai ở x 12 đóng khi vào trận.
    • Sân đá (mặt 0, x 17–45): đấu trường. Boss đứng ở x 38.
    • 3 chỗ trú Bão kiếm gió (phase 3, attack 301–303 + 3 kiếm gió bay ngang sát sân, cao ~3.4 ô):
        – mép thềm trái (bám mép đá ở mặt tường x 17), – ván gỗ giữa sân (mặt 5, x 29–33, nhảy đôi lên),
        – mép thềm phải (bám mép ở mặt tường x 46). Mọi điểm trên sân cách chỗ trú ≤ 6 ô (chạy 8 u/s → < 1 s, còn
        ~0.7 s để leo trong 1.7 s báo đòn).
    • Dây đèn lồng nguy hiểm '!' ngang trời (y 11): phase 3 thay nhau rơi lửa, chừa 2 ô quanh mọi chỗ trú.
    • Thềm phải (mặt 5): cổng torii ra (khóa tới khi boss chết).

Chạy từ thư mục gốc repo:
    python3 Tools/LevelGen/stage03_kagemusha.py                 # ghi layout (+ .meta GUID cố định)
    python3 Tools/LevelGen/stage03_kagemusha.py --preview a.png # thêm ảnh preview (cần pillow + LFS)
Rồi trong Unity: SecretMission ▸ Level ▸ Build All Stages (hoặc Build Stage 03 (Kagemusha Courtyard)).
"""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stage_grid import *  # noqa: E402,F401,F403 — ký hiệu + Grid dùng chung (khớp StageLayout.cs)
import stage_grid  # noqa: E402

LAYOUT_PATH = os.path.join(LEVELS_DIR, "Stage03_KagemushaCourtyard_Layout.txt")

WIDTH = 60
Y_MIN = -4
Y_MAX = 16

TERRACE = 5                 # mặt thềm hai bên = độ cao chỗ trú
LEFT_TERRACE_END = 16       # ô thềm trái cuối cùng (mặt tường bám mép ở x = 17)
RIGHT_TERRACE_START = 46    # ô thềm phải đầu tiên (mặt tường ở x = 46)
CENTER_PLANK = (29, 33)     # ván gỗ giữa sân, mặt 5
ARENA = (13, 49)            # cột đấu trường: vào x ≥ 13 là bắt đầu trận (cổng chắn ở x 12)
LANTERN_ROW = 10            # ký hiệu '!' ở hàng 10 → điểm treo y = 11
REFUGE_TOP = 12

ACTS = [
    (1, "Act1_Courtyard", 0),
]


def build():
    g = Grid(WIDTH, Y_MIN, Y_MAX)

    # Tường thành hai mép map.
    g.fill(ISHIGAKI, 0, 1, Y_MIN, Y_MAX - 2)
    g.fill(ISHIGAKI, 58, 59, Y_MIN, Y_MAX - 2)

    # Thềm trái (đất) + sân đá (ishigaki) + thềm phải (đất).
    g.ground(EARTH, 2, LEFT_TERRACE_END, TERRACE)
    g.ground(ISHIGAKI, LEFT_TERRACE_END + 1, RIGHT_TERRACE_START - 1, 0)
    g.ground(EARTH, RIGHT_TERRACE_START, 57, TERRACE)
    # Mặt tường thềm (bám mép được) bằng đá để đọc rõ là tường thành của sân.
    g.fill(ISHIGAKI, LEFT_TERRACE_END - 1, LEFT_TERRACE_END, Y_MIN, TERRACE - 1)
    g.fill(ISHIGAKI, RIGHT_TERRACE_START, RIGHT_TERRACE_START + 1, Y_MIN, TERRACE - 1)

    # Thềm trái: spawn, đèn đá, hokora (hồi sinh ngay trước trận).
    g.entity(SPAWN, 4, TERRACE)
    g.entity(TORO, 6, TERRACE)
    g.entity(HOKORA, 9, TERRACE)

    # Sân đá + ván gỗ giữa sân.
    g.plank(CENTER_PLANK[0], CENTER_PLANK[1], TERRACE)
    g.entity(TORO, 19, 0)
    g.entity(TORO, 43, 0)
    g.entity(BOSS, 38, 0)

    # Thềm phải: cổng torii ra + đèn đá hai bên.
    g.entity(TORO, 50, TERRACE)
    g.entity(EXIT, 53, TERRACE)
    g.entity(TORO, 56, TERRACE)

    # Chỗ trú Bão kiếm gió (tâm thân người chơi phải nằm trong): mép thềm + chỗ treo mép, ván giữa sân.
    g.refuge(13, 17, 3, REFUGE_TOP)
    g.refuge(CENTER_PLANK[0] - 1, CENTER_PLANK[1] + 1, 4, REFUGE_TOP)
    g.refuge(45, 49, 3, REFUGE_TOP)
    g.arena = ARENA

    # Dây đèn lồng nguy hiểm — chừa 2 ô quanh chỗ trú (validate kiểm tra).
    for x in (20, 24, 38, 42):
        g.put(HAZARD_LANTERN, x, LANTERN_ROW)

    # Cuộn makimono (Codex): 2 cuộn trên thềm trái trước trận, 1 cuộn thưởng trên thềm phải sau khi thắng boss.
    g.scroll("taiko_koto", 3, TERRACE)
    g.scroll("kagemusha", 11, TERRACE)
    g.scroll("hyoshigi", 51, TERRACE)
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

    text = stage_grid.serialize(g, "Stage_03_KagemushaCourtyard", "Tools/LevelGen/stage03_kagemusha.py", ACTS)
    # Cổng ra là torii; nền parallax riêng của sân chùa đêm (Tools/ArtGen/kagemusha_courtyard.py).
    text = text.replace("@grid\n", "@exit torii\n@background courtyard\n@grid\n", 1)
    stage_grid.write_layout(LAYOUT_PATH, text)
    summary = ", ".join(f"{n} {ch}" for ch, n in stage_grid.counts(g).items() if n)
    print(f"✔ {os.path.relpath(LAYOUT_PATH, ROOT)}  {WIDTH}×{Y_MAX - Y_MIN + 1} ô — {summary} "
          f"(Boss, đấu trường x {ARENA[0]}–{ARENA[1]}, {len(g.refuges)} chỗ trú)")

    if args.preview:
        import layout_preview
        layout_preview.render(LAYOUT_PATH, args.preview, args.scale)
        print(f"✔ preview → {args.preview}")


if __name__ == "__main__":
    main()
