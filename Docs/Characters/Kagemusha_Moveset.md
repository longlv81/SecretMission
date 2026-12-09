# Kagemusha — bộ chiêu ba phase

Gói **sprite/animation và dữ liệu tích hợp Unity** cho boss sau Stage 02. Có 39 clip / 168 frame-slot cho boss, 5 clip / 10 frame-slot đấu trường riêng, PNG trong suốt, 3 Animator Controller, JSON timing/moveset, event bridge C# và preview. Chưa có boss AI, prefab chiến đấu hay scene arena. Damage, vùng đòn và nhịp chơi là ứng viên để playtest.

[Mở preview tương tác](Kagemusha_Moveset_Preview.html) · [Thiết kế nhân vật](Boss_Kagemusha.md)

## Sửa combo và thay chiêu đặc biệt — v6

Đã sửa **FastSweep frame 4**: anchor nguồn sai `(666, 768)` làm thân nhảy khoảng 80 px sang trái và chân cao hơn nền 10 px. Anchor đúng `(532, 751)` giữ pose hồi thế trên nền; nhịp combo thường vẫn 780 + 720 + 1260 ms. Dáng chạy giữ nguyên v5.

Chiêu đặc biệt trở thành **Tempest Barrage / Bão kiếm gió**. Thêm 6 FX mới: aura tụ lực, ba vệt lam định hướng, kiếm gió bay và tản gió. [Xem bảng hình kiểm tra](img/Kagemusha/Boss_Kagemusha_Tempest_Review.png).

**Nâng cấp v5 → v6:** giữ `.meta` để bảo toàn GUID. Chạy lại **Prepare Slash Trace** để thêm child `PowerAura` trong Editor (Awake cũng tự thêm). Moveset JSON lên schemaVersion 2: `phaseThree.iai` được thay bằng `phaseThree.tempestBarrage`, thêm `projectiles.windSlash`; cue ID 6 đổi tên thành `ReserveTempestEscape`. Attack 302 nay là nhát chém gần thứ hai, không còn làn chém arena. Cập nhật consumer theo dữ liệu mới; không dùng timing v5 với clip v6. Không cần xóa asset cũ vì slot `RisingIai` được cập nhật tại chỗ.

## Di chuyển theo phase — v5

Thêm **10 clip thân / 43 frame-slot** và **2 FX / 8 frame-slot**. Đi bộ giữ kiếm thấp, giáp nặng có độ nhún vừa phải; chạy không giáp nghiêng người và kéo đuôi đai/tóc. Chân thay phiên tiếp đất, không dịch cả sprite để giả chuyển động. Atlas nguồn: `MovementArmored.png`, `MovementUnarmored.png`, `TeleportImpact.png`. Căn theo root/pelvis và baseline cố định; frame co chân trên không giữ khoảng hở với nền.

| Phase | Hành động | Clip / nhịp | Tốc độ đề xuất |
|---|---|---|---:|
| 1–2 | Đi bộ | ArmoredWalk · 8 frame / 1120 ms, lặp | 1.8 units/s |
| 1–2 | Nhảy–giậm | Windup → Rise → Fall → Land | Tối đa 4 units ngang |
| 3 | Đi bộ | UnarmoredWalk · 8 frame / 800 ms, lặp | 2.34 units/s |
| 3 | Chạy | UnarmoredRun · 8 frame / 560 ms, lặp | 4.8 units/s |
| 3 | Dịch chuyển khói | Out 420 → Hidden 320 → In 420 ms | Tối đa 6 units |

Các tốc độ là **giá trị tuyệt đối đã gồm hệ số phase**, không nhân thêm ×1.3. Giữ `Animator.speed = 1`; Rigidbody2D/controller cung cấp chuyển động thực. Dừng gait khi bị tường chặn hoặc đã đứng yên, không bước hụt qua mép vực. Walk/Run không gây damage khi chạm thân. Decoy phase 2 dùng cùng gait/nhịp nhưng không gây damage; bóng sàn của bản thật phải được chiếu xuống nền bên dưới, không đi lên cùng thân lúc nhảy.

### Nhảy–giậm đất (phase 1–2)

`JumpStompWindup` 600 ms: giữ thế 150, hạ trọng tâm 150, nén chân 300. Cue **LockStompTarget** ở 300 ms khóa marker điểm đáp; không bám theo player sau đó. Kiểm tra đường bay, trần, khoảng trống thân và nền đáp trước khi bật nhảy. Nếu không hợp lệ, hủy lấy đà và về idle, không gây damage.

`JumpStompRise` 410 ms (3 pose) phát **StompTakeoff** ở đầu. Khi vận tốc dọc hết dương, controller chọn `JumpStompFall` (1 pose giậm, lặp chờ chạm nền). Thông số thử: đỉnh 2.8 units, vận tốc đầu 13.66 units/s, trọng lực 33.3 units/s²; preview minh họa 820 ms trên không. **Không dùng thời lượng animation để quyết định chạm đất**. `Rise` giữ pose cuối nếu physics vẫn đang bay lên; `Fall` giữ tới contact thực. Nếu bị ngắt trên không, đóng hitbox và tiếp tục rơi bằng physics, không tạo impact gây damage của chiêu đã hủy.

Chỉ sau ground contact hợp lệ mới chọn `JumpStompLand`: 3 pose / 700 ms. Cue **StompImpact** cùng attack **105** mở tại 0 ms và đóng ở 120 ms; còn **580 ms** phản công. Damage đề xuất 28, vùng xung đất 4.8×0.7 units, một hit mỗi target, tôn trọng i-frame. `StompDust` 4 frame / 440 ms là bụi riêng, không có hitbox. Người chơi đọc marker để chạy/nhảy ra ngoài hoặc dash xuyên impact. Cooldown 6500 ms; chuyển phase phải chờ tiếp đất và hết hồi chiêu.

### Dịch chuyển khói (phase 3)

Chuỗi dài **1160 ms**, không gây damage và không nối một đòn chém tự động. Chọn điểm đến an toàn trước khi bắt đầu, cách player ít nhất 2 units; hiện marker từ đầu `Out`. Điểm đến phải nằm trên nền, đủ khoảng trống thân/trần, trong arena/camera, ngoài lửa và lối trú Tempest. Cooldown 5500 ms; không dùng teleport để cắt hồi đòn đang cam kết hoặc trốn phạt lunge hụt.

| Mốc tính từ đầu chuỗi | Cue / hành vi tích hợp |
|---:|---|
| 0 ms | TeleportWarning: marker điểm đến + khói ở điểm đi; thân vẫn nhận damage |
| 320 ms | TeleportVanish: chỉ còn khói; ẩn bóng sàn và bật cửa sổ bất tử |
| 420 ms | SmokeTeleportHidden: sprite thật sự trong suốt, clip một lần |
| 580 ms | TeleportRelocate: kiểm tra lại điểm đến rồi đổi vị trí đúng một lần, phát khói tại điểm đến |
| 740 ms | Bắt đầu SmokeTeleportIn, thân dần hiện trong khói |
| 940 ms | TeleportReveal: hiện thân/bóng sàn, khôi phục hurtbox, kết thúc bất tử |
| 1160 ms | Hết In; mới được chọn đòn kế tiếp (đã cho 220 ms đọc sau reveal) |

`TeleportSmoke` 4 frame / 520 ms là FX riêng: điểm đi ở 0 ms, điểm đến ở 580 ms. Khói điểm đến đã ở frame tàn khi thân reveal tại 940 ms, tránh che cue nhận diện. Không gắn nó vào root đang dịch chuyển. Điểm đến mất hợp lệ thì dùng vị trí đi nếu còn an toàn hoặc nền an toàn cuối đã kiểm tra; nếu không có phương án dự phòng thì hủy trước khi tan biến. Hidden có timeout 500 ms để khôi phục ở điểm an toàn, tránh kẹt vô hình. Khi ngắt/reset/disable: hủy relocation chờ, marker và vận tốc lệnh; phục hồi renderer, physics, cờ bất tử/hurtbox theo trạng thái (chết vẫn tắt hurtbox). **Event bridge chỉ phát cue; boss consumer phải thực hiện các bước này.**

Preview có chuỗi **Nhảy → giậm đất**, **Tan trong khói → dịch chuyển** và từng Walk/Run riêng. Checkbox **Di chuyển trong preview** bật đường di chuyển minh họa hoặc xem pose tại chỗ. Bóng sàn vẫn ở nền khi nhảy, biến mất trong đoạn teleport ẩn. GIF riêng của từng clip chỉ trình bày pose tại chỗ; physics không bake vào sprite. Marker trong canvas là hình minh họa, chưa phải prefab marker Unity.

[Xem bảng hình di chuyển](img/Kagemusha/Boss_Kagemusha_Movement_Review.png)

## Nhả kiếm nhanh và vệt chém — v4

Các đòn kiếm thường giữ **ba pose chính trong phần tấn công: nạp lực, cắt qua mục tiêu, theo đà**. Bỏ các góc kiếm trung gian làm động tác trôi chậm; vệt chém riêng diễn tả quãng đường giữa các pose. Nhả kiếm trong **50–80 ms**, rồi giữ thế theo đà để thấy sức nặng. Telegraph, tổng thời lượng, cửa sổ sát thương và cơ hội phản công sau lunge hụt giữ nguyên.

| Clip | Frame thân v3 → v4 | Đoạn nhả kiếm + vệt bắt đầu |
|---|---:|---:|
| HeavyCut1 / HeavyCut2 | 9 → 5 mỗi clip | 60 ms |
| WideSweep | 10 → 6 | 60 ms |
| Lunge | 7 → 5 | 80 ms |
| FastCut1 / FastCut2 | 9 → 5 mỗi clip | 50 ms |
| FastSweep | 9 → 6 | 50 ms |

Bốn lớp FX được tạo từ atlas `NodachiTraces.png`: **TraceDown** (đuôi trên, đầu chém đi xuống), **TraceUp** (đuôi dưới, đầu đi lên), **TraceSweep** (cung ngang sang phải) và **TraceThrust** (vệt đâm thẳng). Mỗi loại có bốn frame: xuất hiện, sáng mạnh, kéo đuôi, tan. Màu ngà/vàng nhạt theo tham chiếu; lõi rỗng để không che toàn thân boss. Mỗi track bắt đầu 20 ms trước cửa sổ hit, kết thúc khi cửa sổ hit tương ứng đóng, dài 140–200 ms. Vệt là hình ảnh, **không gây damage và không mở rộng hitbox**. Chiêu đặc biệt v6 có ba track vệt lam riêng, mô tả ở phần Bão kiếm gió.

Vệt chạy trên child renderer **SlashTrace**, cùng đồng hồ AnimationClip của thân nên pause, hit-stop và đổi tốc độ vẫn đồng bộ. PNG thân giữ sạch để chỉnh sửa; GIF và preview hiển thị thân cùng lớp vệt. Checkbox **Vệt chém** trong preview dùng để so sánh bật/tắt. Decoy dùng cùng vệt, màu và thời gian với boss thật; bóng sàn vẫn là dấu phân biệt duy nhất.

Có **25 clip thân / 115 frame-slot** và **14 clip FX / 53 frame-slot** cho boss. Đèn lồng/lửa vẫn là **5 clip / 10 frame-slot đấu trường riêng**; không có trong preview hoặc sprite của nhân vật. Idle chỉ giữ một pose, chân không rung.

Canvas **416×272, PPU 48**, gốc chân `(208, 256)`, pivot `(0.5, 0.05882353)`. Giữ lề cho lưỡi kiếm và vệt, không đổi scale nhân vật. Sheet thân lớn nhất 5408 px. Chiêu đặc biệt có `motionWindowsMs`, `trace` nhiều lần xóa/đổi clip và track `aura`. `motionWindowMs` mô tả nhả kiếm; `trace.keys` và `trace.clearAtMs` điều khiển lớp FX độc lập với số frame thân. Animation Events vẫn dùng `timeMs`, kể cả event nằm giữa một pose giữ.

[Xem vệt chém trên HeavyCut1](img/Kagemusha/Boss_Kagemusha_SlashTrace_Review.png)

## Nhịp trận đấu

| Phase | Điều kiện vào | Bộ chiêu / dấu hiệu |
|---|---|---|
| 1 — The Duel | Bắt đầu trận | Giáp đầy đủ, đi bộ, nhảy–giậm, combo chậm 3 hit, lunge có sơ hở khi hụt |
| 2 — Smoke and Shadows | HP **< 50%** | Bom khói, 2–3 thế thân; giữ đi bộ, nhảy–giậm và combo phase 1 |
| 3 — The Unmasked Blade | HP **< 20%** | Vỡ giáp, đi bộ/chạy, dịch chuyển khói, combo nhanh, Bão kiếm gió và lửa đèn lồng |

Đúng 50% vẫn phase 1; đúng 20% vẫn phase 2. Phase chỉ tiến, không lùi khi hồi HP. Xếp chuyển phase sau đòn đã cam kết **và hết hồi đòn**; không được cắt `LungeWhiff` để trốn cửa sổ phản công. Nếu một hit đi xuyên cả hai ngưỡng thì vào thẳng `ArmorBreak`. HP về 0 luôn ưu tiên chết, đóng hitbox, dọn decoy/lửa/cảnh báo. Death animation chưa thuộc gói này.

### Phase 1 — báo đòn rõ, phản công đúng nhịp

| Clip | Báo đòn | Cửa sổ gây sát thương | Hồi / tổng thời lượng |
|---|---:|---:|---:|
| HeavyCut1 | 850 ms | 850–1010 ms | 240 / 1250 ms |
| HeavyCut2 | 700 ms | 700–860 ms | 240 / 1100 ms |
| WideSweep | 900 ms | 900–1020 ms | 900 / 1920 ms |
| Lunge | 800 ms | 800–980 ms | Phanh 160 / 1140 ms, rồi chọn Recover hoặc Whiff |
| LungeRecover | — | Không | 800 ms |
| LungeWhiff | — | Không | **1600 ms**, giữ thế hở 1000 ms đầu |

Combo liền ba clip dài 4270 ms. Khóa hướng từ báo hiệu đầu đến hết chuỗi; không xoay theo player giữa nhát chém. Cửa sổ quét thứ ba 120 ms, ngắn hơn dash i-frame hiện tại 200 ms: người chơi có thể dash xuyên đòn nếu căn đúng thời điểm. Không bật cờ bỏ qua i-frame.

Lunge di chuyển bằng physics/controller tối đa 3.2 units trong cửa sổ 800–980 ms, kiểm tra tường/vực, không homing sau telegraph. Một hit chỉ được tính trúng khi `Health` thực sự chấp nhận sát thương; dash i-frame hoặc đâm vào tường tính là hụt. Khi hụt, nối `LungeWhiff`, không guard/counter hay cấp bất tử trong khoảng phạt.

### Phase 2 — nhận ra bản thật bằng bóng sàn

`SmokeBomb` dài 1600 ms: thả bom ở 500 ms, lộ các bản sao ở 1200 ms. Lần đầu 2 decoy, các lần sau 3; cooldown 10 giây, sống tối đa 8 giây. Sau khi lộ phải có ít nhất 700 ms để đọc vị trí trước đòn kế tiếp; vì clip còn 400 ms sau reveal, controller cần chờ thêm tối thiểu 300 ms.

Decoy dùng **chính xác sprite thân, tint, scale, hướng và animation clock** của boss thật. Chỉ bản thật có renderer `FloorShadow` riêng; không bake bóng xuống sheet thân và tắt cast shadow ở decoy. Giữ bóng thật nhìn thấy sau khi khói tan, kể cả lúc boss dash. Chỉ tráo vị trí trong khói; nút đổi vị trí trong preview là công cụ xem art.

Decoy có hurtbox, không có solid collider, không gây sát thương, không trừ HP boss, không tính Purge và không rơi loot. Hit đầu tắt hurtbox, phát `DecoyBurst` 450 ms rồi despawn. Spawn trên nền đã kiểm tra, cách player ít nhất 2 units và cách nhau 2.5 units. Không tấn công khi khói còn che kín.

### Phase 3 — nhanh hơn, vẫn có đường né

`ArmorBreak` dài 1400 ms: dọn decoy ở đầu, tháo giáp ở 600 ms, pose không giáp sẵn sàng ở 950 ms. Cue `UnarmoredPoseReady` chỉ báo đổi hình; **đợi hết 1400 ms mới cho phép chiêu kế tiếp**. Giữ mặt nạ ngà, áo chàm, đai đỏ và kiếm; bỏ mũ và các mảng giáp. Không gọi thêm decoy trong phase 3.

| Clip | Báo đòn | Cửa sổ gây sát thương | Tổng |
|---|---:|---:|---:|
| FastCut1 | 480 ms | 480–600 ms | 780 ms |
| FastCut2 | 420 ms | 420–540 ms | 720 ms |
| FastSweep | 560 ms | 560–680 ms | 1260 ms |
| Bão kiếm gió (`RisingIai`) | **1700 ms** | 1700–1820, 2160–2280, 2620–2740 ms | 3840 ms |

Combo nhanh dài 2760 ms. Tốc độ di chuyển đề xuất ×1.3; giữ `Animator.speed = 1` vì timing đã nhanh hơn trong clip.

### Bão kiếm gió — Tempest Barrage (v6)

Thay chiêu chém toàn sân hai nhịp bằng **tụ lực + 3 nhát chém rộng + 3 kiếm gió di chuyển**. Giữ tên asset/state **`RisingIai`** và GUID cũ để các tham chiếu Unity vẫn trỏ đúng clip; tên hiển thị là **Tempest Barrage**, nội dung clip và hợp đồng gameplay đã đổi. Không còn hitbox làn chém hình chữ nhật toàn sân của v5.

| Mốc | Sprite / hiệu ứng / cue |
|---:|---|
| 0 ms | Khóa hướng, giữ chỗ trú; `ReserveTempestEscape` (ID 6), `PowerUpStarted` (22) |
| 0–1700 ms | Thu kiếm, hạ thế rồi giương kiếm; `PowerAura` tăng dần và nhấp nhô quanh thân |
| 1700–1820 ms | Chém xuống rộng, attack 301; `ReleaseWindSlashOne` (23) tại 1700 |
| 2160–2280 ms | Chém ngược lên rộng, attack 302; `ReleaseWindSlashTwo` (24) tại 2160 |
| 2620–2740 ms | Quét ngang rộng, attack 303; `ReleaseWindSlashThree` (25) tại 2620 |
| 2840 ms | Aura tắt, `PowerUpEnded` (26); bắt đầu **1000 ms hồi thế** |
| 3840 ms | Hết chiêu, kết thúc giữ đường trú và chặn đèn lồng |

13 frame thân giữ các pose nạp lực/cắt/theo đà, không kéo dài bằng frame trùng. Ba đoạn nhả kiếm **60 ms**: 1680–1740, 2140–2200, 2600–2660. `WindTraceDown`, `WindTraceUp`, `WindTraceSweep` là vệt lam 4 frame; mỗi vệt sống 160 ms rồi xóa giữa các nhát. `PowerAura` có bốn hình tích lực quanh cơ thể, tâm rỗng để nhìn rõ mặt và tay; cùng AnimationClip thân điều khiển child `PowerAura`, không bị lệch khi pause/hit-stop. Aura **không cấp bất tử** và không gây damage. Tắt ở 2840 ms chỉ kết thúc hiệu ứng tụ lực; **không** cho phép giải phóng vùng trú hoặc quên các projectile còn bay.

`WindSlash` là kiếm gió hình lưỡi liềm lam/trắng, 4 frame bay lặp / 280 ms; `WindImpact` là 4 frame tản gió / 360 ms. Mỗi nhát phát một projectile, tối đa 3 cùng lúc. Hướng bay ngang theo hướng boss đã khóa ở đầu chiêu, không đuổi player. Dữ liệu ứng viên: tốc độ 14 units/s, sống tối đa 1100 ms, xa tối đa 15.4 units, damage 22; chém gần damage 24. Root spawn cách boss 1.4 units phía trước, Y bằng root chân; do pivot chung, tâm hình gió nằm trên root **1.725 units**, collider ứng viên 2.4×3 units đặt ở tâm này. Consumer phải phản chiếu spawn X và vận tốc khi boss quay trái.

**Không tính hai lần damage cho cùng một nhát:** đòn gần và projectile dùng chung khóa `(cast instance, strike index, target)`. Khi Health chấp nhận hit đầu, đánh dấu khóa; hit còn lại của chính nhát đó bỏ qua. Mỗi nhát mới có khóa riêng; hit bị i-frame từ chối không tính là đã gây damage. Projectile dùng swept cast/collider trong FixedUpdate để không xuyên tường; chạm tường hoặc trúng player được chấp nhận thì tắt damage ngay, phát `WindImpact` rồi trả pool. Impact chỉ là hình ảnh, không có collider gây damage. TTL hết cũng tắt damage. Hủy chiêu/chết/reset/disable phải hủy các lần spawn chờ và despawn gió đang bay.

Cần đường bám/ledge tới vùng trú cao trước 1700 ms; vùng trú đề xuất từ 4 units trở lên, cần kiểm tra đường tiếp cận với player thực tế. Chặn damage chém gần/projectile trong các volume trú đã đặt trước. Player hiện có ledge-grab/climb, nhảy từ ledge và double-jump; chưa có wall-jump từ tường thường. Không bật chiêu nếu không có refuge reachable. Giữ các vùng này đến 3840 ms: projectile cuối hết damage chậm nhất 3720 ms. Cooldown 8000 ms. Giữ dash i-frame; một dash đơn không phủ cả ba nhịp. Không thả đèn lồng hoặc chiếm đường trú trong suốt chiêu.

Trong preview, kiếm gió di chuyển tới biên sân và tản ra, có flip, pause và tua từng frame. Đây là minh họa đường bay; **pooling, physics collision, refuge filtering, spawn cues và damage deduplication chưa có runtime consumer Unity**. Gói bàn giao có sprite/clip FX, cue, dữ liệu và visual helper gắn aura; AI/arena Stage 03 đã được thêm vào develop theo v5. Runtime Unity đã chuyển sang hợp đồng v6: `KagemushaTempestState` + `KagemushaWindSlash` (pool, BoxCast không xuyên tường, tan thành WindImpact), khóa trúng chung chém gần/gió theo nhát (`KagemushaTempestLedger`), lọc chỗ trú và vùng cảnh báo đỏ lúc tụ lực (`KagemushaArena.ShowDangerZone`). Làn chém toàn sân v5 (khung vàng) đã bỏ.

Đèn lồng giấy bắt đầu cảnh báo sớm nhất 1200 ms sau khi kết thúc vỡ giáp. Khóa vị trí rơi khi bắt đầu cảnh báo; hiện marker nền 1200 ms, rơi 380 ms tới va chạm. Lửa tồn tại gây damage 1800 ms, 12 damage mỗi tick, cooldown riêng mỗi target 600 ms, tôn trọng i-frame. Chu kỳ 5000 ms, một cảnh báo cùng lúc, tối đa hai vùng lửa. `FireOut` tắt damage ở đầu rồi giữ tàn lửa 600 ms. Không nhắm vào chỗ trú Tempest hoặc đường tiếp cận; dọn tất cả khi boss chết/reset.

## Asset và tích hợp Unity

| Nội dung | Đường dẫn từ gốc repo |
|---|---|
| 25 sheet thân + manifest/moveset | `Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha/` |
| 14 FX: khói, bóng, bụi, vệt kiếm, aura và kiếm gió | Thư mục `Effects/` dưới art ở trên |
| 5 sheet đèn lồng/lửa + manifest | `Assets/_Project/Art/Environment/KagemushaArena/` |
| 25 clip thân + Kagemusha_AC | `Assets/_Project/Animations/Enemies/Katana/Kagemusha/` |
| 14 clip FX + KagemushaFX_AC | Thư mục `Effects/` dưới animations ở trên |
| 5 clip arena + KagemushaArena_AC | `Assets/_Project/Animations/Environment/KagemushaArena/` |
| Trace renderer / mirror | `Assets/_Project/Scripts/Gameplay/Enemies/Bosses/KagemushaTraceVisual.cs` |
| Event bridge | `Assets/_Project/Scripts/Gameplay/Enemies/Bosses/KagemushaAnimationEvents.cs` |
| GIF / contact sheet | `Docs/Characters/img/Kagemusha/` |
| Atlas nguồn, căn pose, timing, moveset | `Tools/ArtGen/Source/Kagemusha/` |

25 clip thân: `ArmoredIdle`, `HeavyCut1`, `HeavyCut2`, `WideSweep`, `Lunge`, `LungeRecover`, `LungeWhiff`, `SmokeBomb`, `DecoyBurst`, `ArmorBreak`, `UnarmoredIdle`, `FastCut1`, `FastCut2`, `FastSweep`, `RisingIai`, `ArmoredWalk`, `JumpStompWindup`, `JumpStompRise`, `JumpStompFall`, `JumpStompLand`, `UnarmoredWalk`, `UnarmoredRun`, `SmokeTeleportOut`, `SmokeTeleportHidden`, `SmokeTeleportIn`.

14 clip FX nhân vật: `SmokePuff`, `FloorShadow`, `TraceDown`, `TraceUp`, `TraceSweep`, `TraceThrust`, `StompDust`, `TeleportSmoke`, `PowerAura`, `WindTraceDown`, `WindTraceUp`, `WindTraceSweep`, `WindSlash`, `WindImpact`. 5 clip đấu trường: `LanternWarning`, `LanternDrop`, `FireIgnite`, `FireLoop`, `FireOut`. `LanternDrop` dài 540 ms, nhưng chạm đất ở 380 ms; frame vỡ còn lại là hình impact. Spawn lửa tại cue impact, không đợi hết clip. Idle, ba gait Walk/Run, JumpStompFall, FireLoop, FloorShadow và WindSlash tự lặp; clip thân một lần giữ frame cuối cho tới khi consumer chọn state mới; các clip FX một lần (trừ SmokePuff) tự xóa sprite ở cuối để không lưu lại vệt.

Mỗi frame **416×272 RGBA, PPU 48**, pivot chân `(0.5, 0.05882353)`, Point, không mipmap, không nén. Hai Idle chỉ có một pose tĩnh, không dịch chân hoặc lắc thân. Các đòn kiếm chỉ giữ pose chính và chuyển trọng tâm; lớp vệt riêng nối đường kiếm, không thêm bản sao thân để làm dài clip. Lunge cần controller dịch root; clip không có root motion.

1. Import cả `.png.meta`, `.anim.meta`, `.controller.meta` để giữ GUID và sprite ID. Đặt `SpriteRenderer`, `Animator`, `KagemushaAnimationEvents` và `KagemushaTraceVisual` cùng GameObject visual. Trong context menu của `KagemushaTraceVisual`, chọn **Prepare Slash Trace** để có child trong Editor; component cũng chuẩn bị child khi Awake trong Play Mode. Hai child tên chính xác `SlashTrace` và `PowerAura`, local position/rotation bằng 0, scale 1, có SpriteRenderer và không có Animator riêng. Gán controller thân; gọi state theo tên clip, ví dụ `Animator.Play("HeavyCut1", 0, 0)`.
2. Controller không có transition tự động. Boss consumer chịu trách nhiệm chọn phase, nối combo/recovery và chờ hoàn tất clip theo thời gian game (không dùng thời gian tường khi hit-stop). Không dùng `EnemyAnimator` chung: enum 10 state và mô hình một Attack không đủ cho boss này.
3. Subscribe `HitboxOpened(int attackId)`, `HitboxClosed` và `CueRaised(KagemushaCue)`. Các Animation Event private `HitboxOpen`, `HitboxClose`, `BossCue` là receiver cho Animator; tên và intArg nằm trong manifest. ID 101–104: đòn kiếm có giáp; 105: giậm đất (chỉ mở sau ground contact); 201–203: combo không giáp; 301–303: ba nhát Bão kiếm gió. Các cue phóng projectile 23–25 không mở hitbox trên thân; consumer spawn object FX/collision riêng.
4. Dùng C# event để bật/tắt hitbox tương ứng, theo dõi damage được Health chấp nhận để phân nhánh lunge. Trước khi đổi state/ngắt đòn/chết, gọi `CancelAttack()`; `OnDisable` cũng đóng cửa sổ đang mở. CancelAttack cũng xóa vệt hiện tại và aura; bridge không tự gây damage, di chuyển hoặc hủy hiệu ứng arena. Gọi CancelAttack rồi chuyển state trong cùng lượt xử lý ngắt đòn.
5. Bốn vệt kiếm được điều khiển trực tiếp bởi curve `SlashTrace/m_Sprite` trong clip thân, có key null đầu/cuối và ở mọi state không tấn công. Không chạy thêm Animator FX trên child này. `KagemushaTraceVisual` tự sao chép flipX/flipY, tint và sorting layer, đặt vệt trước thân một sorting order và aura sau thân một sorting order; dùng cùng material của thân (có thể thay sang material unlit trong cấu hình mỹ thuật sau). Smoke/FloorShadow và hiệu ứng arena có Animator/renderer riêng và receiver riêng nếu cần cue. Controller FX mặc định SmokePuff; consumer phải chọn đúng state khi spawn. FloorShadow chỉ ở boss thật, không ở decoy; đặt offset Y khoảng -0.1667 units để tâm ellipse nằm trên mặt nền (pivot chung nằm ở gốc chân). Khi flipX, consumer phải phản chiếu cả offset hitbox, không chỉ sprite.
6. Duy trì vùng trú Tempest tới lúc kết thúc clip 3840 ms bằng controller; không giải phóng khi aura tắt. Hủy đòn/death phải hủy chuyển động lunge, đóng damage window và dọn hiệu ứng theo `cleanup` trong moveset JSON.

`Boss_Kagemusha_Animations.json` chứa sheet, thời lượng từng frame và event. `Boss_Kagemusha_Moveset.json` chứa ngưỡng phase, attack ID, geometry/damage đề xuất, quy tắc decoy, lantern, `phaseThree.tempestBarrage`, `projectiles.windSlash` và `movement` (gait, jump-stomp, smoke teleport). `Arena_Kagemusha_Animations.json` chứa riêng clip trang trí/nguy cơ đấu trường. Đây là TextAsset JSON, chưa có ScriptableObject/loader runtime.

## Tái xuất và kiểm tra

```bash
python3 Tools/ArtGen/kagemusha_moveset.py
python3 -m unittest discover -s Tools/ArtGen/tests -p 'test_kagemusha_assets.py' -v
node Tools/ArtGen/tests/kagemusha_preview.cjs
```

Exporter cần Python 3 và Pillow (bản đã dùng: 12.3), dùng `kagemusha_traces.py`, template `KagemushaTraceVisual.cs.txt`, cùng `ninja_sprites.py`, `ashigaru_unity.py` và `templates/ashigaru/`. Browser check cần Node, Playwright và Chromium. Tái xuất ghi đè các sheet/clip đã sinh; chỉnh atlas/registration/spec nguồn trước nếu muốn giữ thay đổi. `--output-root /tmp/kagemusha-export` cho phép kiểm tra riêng không chạm repo.

Kiểm tra tự động bao gồm biên sprite, Idle ổn định, timing/Animation Events, curve vệt và key xóa, sprite references và GUID, GIF, xuất lặp lại và thao tác preview. Preview mở offline, có phase theo HP, từng frame, tốc độ, flip, decoy 2/3, nhấp để tan, gait và chuỗi di chuyển. Tests kiểm tra phase của các move mới, shadow trên nền, cửa sổ impact và ẩn/hiện/đổi vị trí teleport; thêm regression cho pose hồi FastSweep, ba nhát Tempest, aura, cue phóng gió, mirror và dọn FX khi kết thúc/ngắt. Các vùng đòn trong preview chỉ là hình minh họa ứng viên; không chứng minh khả năng né trong physics.

**Chưa kiểm thử trong Unity Editor/Play Mode** ở môi trường này. Cần import bằng Unity 6000.6.0f1, dựng boss consumer/arena, kiểm tra pixel-perfect, tỉ lệ collider, shadow sorting, dash xuyên sweep, lunge hụt, ngưỡng HP, lối ledge và fire trước khi đưa vào màn chơi.
