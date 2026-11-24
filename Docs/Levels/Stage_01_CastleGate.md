# Stage 01 — Castle Gate (Thành môn)

Màn đầu tiên: ninja đi từ hào ngoài thành, qua vườn Ninomaru, rồi leo 4 tầng tenshu tới mật đạo.
342 × 46 ô (1 ô = 1 unit), 16 Ashigaru + 2 Kumigashira (đội trưởng đội giáo), 7 checkpoint hokora.

| Hồi | Cột | Bối cảnh | Lính | Thử thách chính |
|---|---|---|---|---|
| 1 — Ngoài thành | 0–123 | Hào, tường ishigaki, cổng Ōte-mon | 4 | Nhảy, ván một chiều, nhảy đôi qua hào, bám mép leo tường, trận 2 lính |
| 2 — Vườn thành | 124–245 | Ao đá bước, cầu cong, trà thất, rừng tre | 4 + 1 | Nhảy chính xác, đánh trên cầu, đường lén trên mái (Kumigashira canh mái trà thất), khe 8 ô (nhảy đôi/dash) |
| 3 — Trong thành | 246–341 | Tenshu 4 tầng, leo zig-zag | 8 + 1 | Chiếu nghỉ + nhảy đôi, rơi xuyên sàn, trụ đá bám mép, sảnh cuối 3 lính + Kumigashira chặn trước mật đạo |

Đường tắt tuỳ chọn ở hồi 1: từ đỉnh tường bay lên mái cổng (13 ô) bằng nhảy đôi + dash, hoặc nhảy trong cú lướt của Attack 5.

![Hồi 1](img/Stage_01_Act1.png)
![Hồi 2](img/Stage_01_Act2.png)
![Hồi 3](img/Stage_01_Act3.png)

## Sửa màn

1. Sửa `Tools/LevelGen/stage01_castle.py` (hàm `act1/act2/act3`) rồi chạy
   `python3 Tools/LevelGen/stage01_castle.py --preview Docs/Levels/img/Stage_01_Full.png`.
   Script tự kiểm tra: đúng 1 spawn, lính có ≥ 3 ô nền mỗi bên, không entity nào kẹt trong tường.
2. Trong Unity: **SecretMission ▸ Level ▸ Build Stage 01 (Castle Gate)** → dựng lại `Scenes/Stages/Stage_01_CastleGate.unity`
   từ `Data/Levels/Stage01_CastleGate_Layout.txt`. Chỉnh tay trong scene sẽ bị ghi đè ở lần build sau.

Ký hiệu layout: `E` đất · `I` ishigaki · `K` ngói · `=` ván một chiều · `P` spawn · `A` Ashigaru · `C` Kumigashira · `H` hokora · `T` lối ra;
`^` makibishi · `D` cửa sập tre · `L` khúc gỗ lắc · `o` onigiri · `s` sake · `$` koban · `c` chōchin · `t` tōrō (bảng đủ: `Stage_02_BambooForest.md`);
`@backwall` = vách nền tối, không va chạm (trong thành, cột cổng).

Phase 5: màn có thêm chông (lối vào, trước trụ đá tầng 2), cửa sập trước tường vườn, khúc gỗ lắc ở hành lang tầng 1,
vật phẩm (2 onigiri, 2 sake, 3 koban — 1 koban trên mái cổng thưởng đường tắt) và 15 đèn chōchin / 3 đèn tōrō có Light2D.
Qua màn → tải Stage 02.

## Còn tạm / chưa có
- Hokora đã có art (`Tools/ArtGen/edo_props.py`, xem `Docs/Environment/Edo_Environment.md` mục 3); cửa mật đạo vẫn là khối greybox; chưa có tile nước, ao/hào là hố.
- Rơi xuống hố → `KillZone` đưa về hokora gần nhất (`StageRespawner`).
- Lính bị hất xuống hố rơi mãi (Enemy không va chạm layer Trap).
