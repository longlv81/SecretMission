# Stage 02 — Bamboo Forest (Rừng tre) · màn Thanh trừng

Màn **Purge** đầu tiên (`Level_Stage02.asset`, `Level Type = Purge`). Một toán lính và samurai đã dựng trại trong ngôi chùa
bỏ hoang giữa rừng tre. Cổng **torii** cuối màn bị niêm phong: hạ **hết 11 kẻ địch** (6 Ashigaru, 2 Kumigashira, 3 Samurai)
thì bùa niêm phong biến mất, bước qua cổng là qua màn (`KillAllEnemiesCondition`, Phase 4.3).
222 × 31 ô, 4 hokora. Qua Stage 01 thì `LevelManager` tự tải màn này (`Level_Stage01 ▸ Next Level`).

| Hồi | Cột | Bối cảnh | Địch | Thử thách chính |
|---|---|---|---|---|
| 1 — Rừng tre | 0–109 | Rừng tre, gò đất, chòi canh yagura | 3 Ashigaru + 1 Samurai | Bãi makibishi, 2 cửa sập tre trên hố, khe 6 ô, 2 khúc gỗ lắc ngược pha dưới chòi canh, Samurai đầu tiên (thủ thế) trên chòi |
| 2 — Trại trong chùa | 110–221 | Hào + cầu ván, chính điện, sân trước torii | 3 Ashigaru + 2 Kumigashira + 2 Samurai | Cửa sập giữa cầu, leo bậc ván lên mái chính điện (1 lính canh mái), Kumigashira + Samurai trong điện, trận cuối Samurai + Kumigashira trước cổng |

Màn Purge buộc người chơi quay lại tìm tên lính trên mái chính điện nếu bỏ sót: cổng chỉ mở khi đếm về 0
(`LevelManager.ObjectiveProgressChanged` sẽ hiện "còn lại" trên HUD ở 6.1).

![Hồi 1](img/Stage_02_Act1.png)
![Hồi 2](img/Stage_02_Act2.png)

## Sửa màn

1. Sửa `Tools/LevelGen/stage02_bamboo.py` (hàm `act1/act2`) rồi chạy
   `python3 Tools/LevelGen/stage02_bamboo.py --preview Docs/Levels/img/Stage_02_Full.png`.
   Script tự kiểm tra (chung với Stage 01, `Tools/LevelGen/stage_grid.py`): 1 spawn, có cổng ra, lính có ≥ 3 ô nền mỗi bên,
   vật phẩm / đèn đá có nền, chōchin / khúc gỗ có trần để treo, cửa sập đi theo cặp trên hố.
2. Trong Unity: **SecretMission ▸ Level ▸ Build Stage 02 (Bamboo Forest)** → dựng `Scenes/Stages/Stage_02_BambooForest.unity`
   và thêm vào Build Profiles. Prefab bẫy / vật phẩm còn thiếu thì builder tự chạy **Build Traps + Items (4.4, 4.5)**.

Ký hiệu layout (đủ, dùng chung mọi stage):

| Ký hiệu | Nghĩa | Gốc đặt |
|---|---|---|
| `E` `I` `K` | đất · ishigaki · ngói (địa hình rắn) | — |
| `=` | ván một chiều | — |
| `P` `H` `T` | spawn · hokora · cổng ra (`@exit torii` = cổng torii, mặc định mật đạo) | chân ô |
| `A` `C` `S` | Ashigaru · Kumigashira · Samurai | chân ô |
| `^` | chông makibishi | chân ô |
| `D` | cửa sập tre — ở **hàng sàn**, mỗi cửa 2 ô, hố bên dưới | mép trên-trái ô (bản lề) |
| `L` | khúc gỗ lắc — treo dưới trần, cần 3 ô trống bên dưới; các khúc kề nhau lắc ngược pha | mép trên ô |
| `o` `s` `$` | onigiri · sake · koban | chân ô |
| `c` | đèn lồng chōchin treo (Light2D) | mép trên ô |
| `t` | đèn đá tōrō (Light2D) | chân ô |

## Còn tạm / chưa có
- Chưa có tileset riêng cho rừng tre / chùa (dùng Earth + Ishigaki + Kawara của Stage 01; vách chính điện là ishigaki tô tối).
- Chưa có Ninja đối thủ ném shuriken (3.4 thiếu sprite thân) — sẽ thêm vào màn này khi có art.
- Chưa có Spawner theo đợt trong layout (3.5 dùng được nhưng phải đặt tay; đặt tay sẽ bị ghi đè khi build lại).
