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
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stage_grid import *  # noqa: E402,F401,F403 — ký hiệu + Grid dùng chung (khớp StageLayout.cs)
import stage_grid  # noqa: E402

LAYOUT_PATH = os.path.join(LEVELS_DIR, "Stage01_CastleGate_Layout.txt")

WIDTH = 342
Y_MIN = -8
Y_MAX = 37            # hàng trên cùng (gồm)

ACTS = [
    (1, "Act1_OutsideCastle", 0),
    (2, "Act2_CastleGarden", 124),
    (3, "Act3_CastleKeep", 246),
]


# ──────────────────────────────────────────────────────────────────────────────
# Hồi 1 — Ngoài thành (Sotobori: hào ngoài, tường ishigaki, cổng Ōte-mon)   x 0–123
# ──────────────────────────────────────────────────────────────────────────────
def act1(g):
    g.ground(EARTH, 0, 123, 0)
    g.fill(ISHIGAKI, 0, 1, 0, 20)                 # mép trái map

    g.entity(SPAWN, 5, 0)
    g.entity(TORO, 8, 0)                          # đèn đá cạnh điểm xuất phát
    g.entity(MAKIBISHI, 18, 0)                    # chông đầu tiên: dạy nhảy qua (Dash i-frames lướt qua được)
    g.entity(MAKIBISHI, 19, 0)
    g.ground(EARTH, 12, 14, 2)                    # gò đất: nhảy thường
    g.plank(24, 28, 3)                            # ván một chiều: nhảy xuyên lên / nhấn xuống để rơi
    g.plank(30, 34, 6)                            # bậc 2: từ 3 → 6
    g.entity(KOBAN, 32, 6)                        # thưởng cho người leo lên bậc 2
    g.entity(TORO, 35, 0)
    g.entity(HOKORA, 38, 0)

    g.entity(ASHIGARU, 46, 0)                     # trận đầu: 1 lính, mặt phẳng rộng (tuần tra 42–50)

    g.pit(57, 62)                                 # hào ngoài rộng 6 → nhảy đôi

    g.ground(ISHIGAKI, 69, 86, 7)                 # tường thành cao 7 → nhảy đôi + bám mép
    g.entity(ASHIGARU, 79, 7)                     # lính gác trên tường
    g.entity(ONIGIRI, 71, 7)                      # hồi máu sau khi leo tường

    # Sân trước cổng (x 87–112): rơi xuống từ tường cao 7.
    g.entity(ASHIGARU, 93, 0)
    g.entity(ASHIGARU, 104, 0)
    g.plank(97, 100, 4)                           # bục thoát / chém trên không

    # Cổng Ōte-mon: mái ngói nổi (đứng được), cột là tường nền không va chạm → đi xuyên qua cổng.
    g.backwall(101, 101, 0, 7)
    g.backwall(112, 112, 0, 7)
    g.fill(KAWARA, 99, 114, 8, 9)                 # mặt mái = 10. Đường tắt từ đầu tường (7) bay 13 ô sang
    g.hang(CHOCHIN, 104, 8)                       # đèn lồng treo dưới mái cổng
    g.hang(CHOCHIN, 109, 8)
    g.entity(KOBAN, 106, 10)                      # trên mái cổng (đường tắt)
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
    g.entity(KOBAN, 141, 0)

    g.entity(ASHIGARU, 158, 0)                    # 152–163

    # Ao thứ hai + cầu gỗ (ván một chiều cao 3) — đánh nhau trên cầu, rơi là về checkpoint.
    g.pit(166, 181)
    g.plank(164, 183, 3)
    g.entity(ASHIGARU, 174, 3)

    g.entity(HOKORA, 188, 0)
    g.entity(TORO, 185, 0)
    g.trapdoor(190, 0)                            # cửa sập tre trước tường vườn: rung rồi sập xuống hố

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
    g.entity(SAKE, 219, 9)                        # phần thưởng đường mái
    g.hang(CHOCHIN, 205, 7)                       # đèn lồng hiên trà thất
    g.hang(CHOCHIN, 215, 7)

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

    # Tầng 1: hai lính trong hành lang thấp; giữa hành lang một khúc gỗ lắc treo dưới xà thấp (mặt 5).
    g.plank(282, 286, 5)
    g.hang(LOG, 284, 4)
    g.entity(ASHIGARU, 268, 0)
    g.entity(ASHIGARU, 300, 0)

    # Tầng 2: trụ đá chắn giữa (cao 4) → nhảy đôi / bám mép; hai lính hai bên.
    g.fill(ISHIGAKI, 289, 291, FLOORS[1], FLOORS[1] + 3)
    g.entity(ASHIGARU, 272, FLOORS[1])
    g.entity(ASHIGARU, 306, FLOORS[1])
    g.entity(HOKORA, 334, FLOORS[1])
    g.entity(ONIGIRI, 336, FLOORS[1])
    g.entity(MAKIBISHI, 286, FLOORS[1])           # chông trước trụ đá
    g.entity(MAKIBISHI, 287, FLOORS[1])

    # Tầng 3: sàn thủng, một lính giữ đoạn giữa.
    g.entity(ASHIGARU, 297, FLOORS[2])

    # Tầng 4: đại sảnh — trận cuối 3 lính, mật đạo ở cuối bên trái.
    g.entity(HOKORA, 334, FLOORS[3])
    g.entity(ASHIGARU, 268, FLOORS[3])
    g.entity(ASHIGARU, 286, FLOORS[3])
    g.entity(ASHIGARU, 304, FLOORS[3])
    g.entity(KUMIGASHIRA, 258, FLOORS[3])         # đội trưởng chặn trước mật đạo
    g.entity(EXIT, 252, FLOORS[3])
    g.entity(SAKE, 330, FLOORS[3])                # trước trận cuối

    # Đèn lồng treo dưới mỗi sàn — hành lang trong thành tối, đèn dẫn đường.
    for floor, xs in ((FLOORS[1], (262, 296, 320)), (FLOORS[2], (270, 300, 330)),
                      (FLOORS[3], (264, 294, 324)), (35, (280, 310))):
        for x in xs:
            g.hang(CHOCHIN, x, floor - 1)


# ──────────────────────────────────────────────────────────────────────────────
# Cuộn makimono (Codex — kiến thức Edo). Không chặn đường: mỗi cuộn hơi lệch lối chính để thưởng người tò mò.
# ──────────────────────────────────────────────────────────────────────────────
def scrolls(g):
    g.scroll("edo_period", 10, 0)                 # cuộn đầu tiên: ngay cạnh điểm xuất phát, dạy rằng có cuộn để nhặt
    g.scroll("ishigaki", 85, 7)                   # đầu tường ishigaki cao 7 (sau lính gác)
    g.scroll("ashigaru", 99, 4)                   # bục thoát giữa 2 lính ở sân trước cổng
    g.scroll("hokora", 122, 0)                    # cạnh hokora cuối hồi 1
    g.scroll("kumigashira", 254, FLOORS[1] + 4)   # chiếu nghỉ tầng 2 trong thành (lệch lối zig-zag)


def build():
    g = Grid(WIDTH, Y_MIN, Y_MAX)
    act1(g)
    act2(g)
    act3(g)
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

    stage_grid.write_layout(LAYOUT_PATH, stage_grid.serialize(g, "Stage_01_CastleGate",
                                                              "Tools/LevelGen/stage01_castle.py", ACTS))
    summary = ", ".join(f"{n} {ch}" for ch, n in stage_grid.counts(g).items() if n)
    print(f"✔ {os.path.relpath(LAYOUT_PATH, ROOT)}  {WIDTH}×{Y_MAX - Y_MIN + 1} ô — {summary}")

    if args.preview:
        import layout_preview
        layout_preview.render(LAYOUT_PATH, args.preview, args.scale)
        print(f"✔ preview → {args.preview}")


if __name__ == "__main__":
    main()
