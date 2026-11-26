# Stage 03 — Kagemusha Courtyard (Sân chùa) · màn Boss

Màn **Boss** đầu tiên (`Level_Stage03.asset`, `Level Type = Boss`), ngay sau Stage 02: bước qua cổng torii cuối rừng tre là
sân trong của ngôi chùa — nền đá tối, rừng tre, chính điện và tường sân có hàng tōrō phía sau, trời đêm trăng tròn
(`Docs/Characters/Boss_Kagemusha.md`). Kẻ thế thân **Kagemusha** chờ giữa sân. Hạ hắn thì bùa niêm phong trên cổng torii
bên kia sân cháy, bước qua cổng là qua màn (`DefeatBossCondition`). 60 × 21 ô, 1 hokora ngay trước trận.

![Stage 03](img/Stage03_KagemushaCourtyard_Preview.png)

## Bố cục

| Vùng | Cột | Nội dung |
|---|---|---|
| Thềm trái (mặt 5) | 2–16 | Spawn, tōrō, **hokora** (hồi sinh ngay trước trận), cổng chắn **kekkai** ở cột 12 (bật khi vào trận) |
| Sân đá (mặt 0) | 17–45 | Đấu trường. Kagemusha đứng ở x 38. Ván gỗ giữa sân x 29–33 (mặt 5) |
| Thềm phải (mặt 5) | 46–57 | Cổng torii ra (khóa tới khi boss gục) |

- **Vào trận**: Ninja bước qua x 14 → cổng kekkai bật (không lùi về thềm được), thanh máu boss hiện ở đáy màn hình.
- **Tử trận**: Kagemusha đứng yên; hồi sinh ở hokora → boss về đầy máu, phase 1, khoác giáp lại; bước vào lại là đánh lại.
- **Chỗ trú Bão kiếm gió** (phase 3, Tempest — tụ lực 1.7 s, sân hiện vùng cảnh báo đỏ đúng tầm đòn, rồi 3 nhát chém rộng + 3 kiếm gió bay sát sân cao ~3.4 ô): bám mép thềm trái (mặt
  tường x 17), nhảy đôi lên ván giữa sân, hoặc bám mép thềm phải (mặt tường x 46). Mọi điểm trên sân cách chỗ trú ≤ 6 ô.
  Làn chém chỉ thấp tới đáy chỗ trú nên nhìn là biết chỗ nào an toàn.
- **Đèn lồng** `!` treo trên dây ngang sân (y 11): phase 3 cứ 5 s thả đèn gần Ninja nhất (báo 1.2 s → rơi → cháy 1.8 s,
  12 sát thương / 0.6 s); chỉ 1 đèn báo cùng lúc, tối đa 2 đám lửa; ngưng thả trong lúc Tempest. Đèn cách mọi chỗ trú ≥ 2 ô.

## Kagemusha — ba phase

| Phase | Máu | Đòn | Cách đọc / phạt |
|---|---|---|---|
| 1 — Đấu tay đôi | 100–50% | Combo 3 nhát nặng (nhát 3 quét rộng), đâm lướt, nhảy dậm | Báo hiệu dài; nhát quét né bằng Dash i-frames; đâm hụt → thở dốc 1.6 s; dậm có dấu đỏ chỗ đáp, còn 580 ms phản công |
| 2 — Bom khói | < 50% | + Bom khói: 2 rồi 3 bóng thế thân diễn y hệt | Chỉ bản thật có **bóng sàn**; chém trúng bóng thì bóng vỡ |
| 3 — Vỡ giáp | < 20% | Combo nhanh, độn khói áp sát, Bão kiếm gió (3 nhát + 3 kiếm gió), đèn lồng rơi lửa | Thấy aura + vùng đỏ thì leo lên chỗ trú / ra khỏi vùng đỏ; dấu đỏ chỗ hiện ra sau khói |

Đổi phase chỉ diễn ra khi đã xong đòn đang cam kết; vượt cả hai ngưỡng bởi một đòn → vào thẳng phase 3. Mọi số liệu ở
`Data/Enemies/Katana/BossData_Kagemusha.asset` (`KagemushaDataSO`, mặc định chép từ `Boss_Kagemusha_Moveset.json`).

## Sửa màn

1. Sửa `Tools/LevelGen/stage03_kagemusha.py` rồi chạy
   `python3 Tools/LevelGen/stage03_kagemusha.py --preview Docs/Levels/img/Stage03_KagemushaCourtyard_Preview.png`.
   Kiểm tra thêm cho màn boss (`stage_grid.validate`): `B` cần `@arena` và 4 ô trống trên đầu, `!` cách chỗ trú ≥ 2 ô.
2. Nền: `python3 Tools/ArtGen/kagemusha_courtyard.py` (lớp parallax sân chùa + cổng kekkai, dây đèn, vùng cảnh báo Tempest, dấu đỏ).
3. Trong Unity: **SecretMission ▸ Level ▸ Build Stage 03 (Kagemusha Courtyard)** (hoặc Build All Stages) — dựng prefab
   `Boss_Kagemusha` (menu **Setup ▸ Build Kagemusha Boss (5.6)**), đấu trường, nền, rồi lưu `Scenes/Stages/Stage_03_KagemushaCourtyard.unity`.

Ký hiệu / header mới (thêm vào bảng của Stage 02):

| Ký hiệu | Nghĩa | Gốc đặt |
|---|---|---|
| `B` | boss Kagemusha (một con, trong `@arena`) | chân ô |
| `!` | đèn lồng nguy hiểm treo dây — rơi lửa ở phase 3 | mép trên ô |
| `@arena x0 x1` | cột đấu trường (gồm hai đầu); cổng kekkai ở cột x0 − 1 | — |
| `@refuge x0 y0 x1 y1` | chỗ trú Bão kiếm gió (ô world, gồm hai đầu) | — |
| `@background courtyard` | bộ nền parallax sân chùa đêm (mặc định `edo`) | — |
