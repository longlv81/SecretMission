# Ashigaru — lính giáo gác thành

Bản thiết kế chi tiết theo ảnh Ashigaru được chọn: **320×192 px/frame, PPU 48, pivot `(0.5, 0)`**, mặt mặc định sang phải. Cơ thể đứng khoảng 110 px (xấp xỉ 2.3 units): mũ jingasa viền đồng, giáp phiến nâu đỏ với đinh/dây vàng, khăn trùm cổ chàm, quần rộng có nếp, băng quấn chân kem, tabi đen và giáo yari lưỡi thép lớn. Đây là ngoại lệ PPU cho asset chi tiết; Player và tileset hiện tại vẫn dùng PPU 16.

Art nguồn được vẽ lại bằng công cụ tạo ảnh từ preview đã chọn, lưu ở `Tools/ArtGen/Source/Ashigaru/`. Exporter tách từng pose theo `layout.json`, loại lớp alpha gần trong suốt, căn gốc/chân và dùng nearest-neighbor khi chuẩn hóa kích thước. Không dùng mẫu hình học đơn giản cũ để dựng lại. Mỗi nhóm nguồn dùng cùng hệ số tỷ lệ cho các pose để crouch/death không bị kéo cao bằng pose đứng.

[Xem animation tương tác](Ashigaru_Preview.html) · [Bảng 50 frame](img/Ashigaru/Enemy_Ashigaru_ContactSheet.png) · [Chuỗi đâm](img/Ashigaru/Enemy_Ashigaru_AttackCycle.gif)

![Ashigaru](img/Ashigaru/Enemy_Ashigaru_Design.png)

## Bộ động tác

| Clip | Frame | Thời lượng từng frame (ms) | Loop trong Unity |
|---|---:|---|---|
| Idle | 6 | 400 × 6 | Có |
| Walk | 8 | 200, 160, 160, 200, 200, 160, 160, 200 | Có |
| Chase | 8 | 130, 110, 110, 130, 130, 110, 110, 130 | Có |
| Turn | 3 | 160, 160, 160 | Không |
| Telegraph | 4 | 120, 140, 160, 220 | Không |
| Thrust | 4 | 80, 80, 80, 120 | Không |
| Recover | 4 | 160, 180, 200, 260 | Không |
| HurtLight | 3 | 100, 140, 210 | Không |
| HurtHeavy | 4 | 120, 180, 220, 280 | Không |
| Death | 6 | 140, 180, 220, 260, 400, 600 | Không |

10 clip / **50 frame slots** (các pose giữ được dùng lại có chủ ý). GIF/HTML/Unity tự lặp Idle, Walk, Chase; các clip một lần và chuỗi đâm dừng ở pose cuối. HTML có nút Phát lại và tùy chọn lặp để so sánh. Nguồn timing là `Enemy_Ashigaru_Animations.json`; không quy đổi về một FPS chung. Các key trong clip có thời điểm cộng dồn theo ms, gồm key cuối giữ đủ frame cuối.

## Ổn định chuyển động

- **Idle:** dùng một pose gốc mới trong `Idle_Stable.png`, tách lớp tại thắt lưng với 2 px chồng mép. Phần chân từ y=150 trở xuống giống hệt từng pixel trong cả 6 frame. Thân trên dịch tối đa 1 px theo nhịp `[0, 0, -1, -1, 0, 0]`, chu kỳ 2400 ms; frame cuối trùng frame đầu. Không đổi stance giữa các frame.
- **Walk / Chase:** bỏ cách căn tâm theo khoảng cách giữa hai bàn chân. Walk căn theo hông; Chase căn theo mốc thân trên với nhịp lên xuống 1 px, giữ các pha chân rời đất. Chu kỳ mới là 1440 / 960 ms, thay cho 880 / 600 ms. Walk vẫn có nhịp nâng người khi bước, không khóa chân như Idle.
- **Turn / combat / hurt:** căn theo gót sau khi chạm đất. Dùng chung pose tại Idle→Telegraph, Telegraph→Thrust, Thrust→Recover và cuối Recover/Hurt→Idle để tránh giật khi đổi clip. Hai frame đâm đang hoạt động giữ nguyên pose vươn giáo; sau khi ngã, Death giữ một pose nằm ổn định.
- **Timing:** đã làm chậm cả 10 clip trong manifest và Unity, không dùng hệ số giảm tốc riêng cho preview. Cửa sổ sát thương mới 80–240 ms trong Thrust; moveset và phần hiển thị đọc thời gian từ cùng dữ liệu.
- **Preview:** mở ở Idle, tốc độ mặc định 1× và phóng theo pixel nguyên 2×. Các clip một lần không tự khởi động lại; chọn “Lặp động tác một lần” nếu cần.

## Đòn Yari Thrust

`Telegraph (640 ms) → Thrust (360 ms) → Recover (800 ms)` — chu kỳ 1800 ms.

- Các index frame bắt đầu từ **0**. `HitboxOpen(1)` ở đầu frame 1 (80 ms); `HitboxClose` ở đầu frame 3 (240 ms). Cửa sổ hoạt động dài **160 ms**; không có sát thương ở phần thu giáo.
- Hướng bị khóa trong Telegraph/Thrust và đến hết Recover. Ninja có thể dash hoặc dùng Attack5 xuyên qua; Ashigaru không xoay giáo theo giữa đòn.
- `Turn` là bước thu thế/quay thân; FSM gọi `Face(newDirection)` đúng một lần sau khi Turn hoàn thành. Sprite của cả clip được lưu trong hệ tọa độ nhìn phải, việc quay trái dùng `flipX`.
- Vùng đầu giáo được đo từ hai frame Thrust đang hoạt động: center `(2.52083, 1.1875)`, size `(0.75, 0.208333)` theo đơn vị Unity. Khi quay trái đổi dấu X của tâm collider; `flipX` không tự đổi collider.
- `EnemyAnimationEvents` phát `HitboxOpened(int)` và `HitboxClosed`. `EnemyAnimator.Play(...)` đóng cửa sổ cũ khi đổi/restart clip; `OnDisable` của event bridge cũng đóng cửa sổ.
- Consumer combat phải bật collider và deduplicate theo **attack instance + hit window + target**. Đòn đơn của Ashigaru chỉ trúng một lần/target/window; Ninja Attack3 có hai cửa sổ riêng, Attack5 có burst trễ. Không gộp cả combo thành một lần nhận damage.
- Các điều kiện truy đuổi: dừng trước vực, xét mặt sàn có thể tiếp cận, không đâm xuyên địa hình vào người đang treo dưới mép. HP, damage, tốc độ phải nằm trong `EnemyDataSO` khi triển khai AI/combat.

`Enemy_Ashigaru_Moveset.json` lưu hợp đồng trên để tích hợp. Bộ này cung cấp **art, clip, controller, prefab và event bridge**, chưa triển khai enemy AI, Health/Hitbox/Hurtbox hoặc sát thương. `Launched` / `GroundRecover` để bước sau khi cơ chế hất tung có thể kiểm thử.

## File và cách dùng

- Sprite + slicing + manifest: `Assets/_Project/Art/Characters/Enemies/Yari/Ashigaru/`.
- 10 clip và `Ashigaru_AC.controller`: `Assets/_Project/Animations/Enemies/Yari/Ashigaru/`.
- Prefab: `Assets/_Project/Prefabs/Enemies/Yari/Enemy_Ashigaru.prefab`.
- Runtime (dùng chung mọi kẻ địch): `Scripts/Gameplay/Enemies/EnemyController`, `EnemyAnimation`, `EnemyAnimator`, `EnemyAnimationEvents` + `Enemies/States/Enemy*State` (assembly `SecretMission.Gameplay`).
- Sheet/clip `Thrust` của Ashigaru được gắn vào state chung **`Attack`** trong `Ashigaru_AC` (`EnemyAnimation.Attack`); `AshigaruArtSetup` và `ashigaru_unity.py` tự map tên này.
- Menu: **SecretMission → Setup → Build Ashigaru Animations (5.4)**, class `AshigaruArtSetup` (assembly `SecretMission.Editor`).

Prefab có Rigidbody2D + CapsuleCollider2D 1×2 units trên root (layer Enemy), con Visual có SpriteRenderer (sorting Enemies), Animator, adapter và event bridge. Không có dependency vào PlayerController/InputReader. Animator mặc định Idle, không transition, không root motion.

Trong Unity kéo prefab vào sandbox, Play, đổi `Preview Animation` trên `EnemyAnimator` để xem từng clip. `EnemyAttackState` gọi `Play(EnemyAnimation.Telegraph)`, chờ `IsCurrentFinished`, rồi Attack (clip Thrust) và Recover.

## Tái tạo

```bash
python3 Tools/ArtGen/ashigaru_sprites.py
python3 -m unittest discover -s Tools/ArtGen/tests -v
```

Cần Pillow (đã kiểm tra với 12.3.0). Exporter đọc 5 atlas nguồn + `layout.json`, rồi ghi sprite, metadata, JSON, GIF, contact sheet, preview HTML, clip và controller bằng các template định dạng Unity 6 của dự án. Phải giữ thư mục `Source/Ashigaru` khi sao chép công cụ. Prefab **chỉ tạo nếu chưa tồn tại** để giữ chỉnh sửa của designer. GUID và ID frame cố định theo tên. Generator không sửa Player, môi trường hoặc scene. Có thể dùng `--output-root /tmp/ashigaru-review` để xuất riêng.

Sau khi chỉnh ảnh bằng tay, **không chạy lại generator** vì PNG sẽ được xuất lại từ atlas nguồn. Để thay đổi có thể tái tạo, sửa atlas nguồn và `layout.json`. Chạy menu Unity để cập nhật clip từ PNG/JSON hiện tại, giữ GUID và chỉnh sửa prefab. Khi chỉnh timing bằng code, sửa `TIMINGS` trong generator rồi chạy lại.

## Kiểm tra

11 kiểm tra Python bao gồm chân Idle bất biến, biên độ thở/nhịp chạy, pose chuyển tiếp/pose nằm ổn định, cùng với: frame count/slicing, transparency/bounds, khoảng hitbox so với đầu giáo, timeline/tham chiếu sprite, controller/prefab references, event receivers, thời lượng GIF và tái tạo có tính lặp lại/giữ prefab đã chỉnh. Browser regression trong `Tools/ArtGen/tests/ashigaru_preview.spec.cjs` kiểm tra chân trên canvas, thở, one-shot/replay/repeat và hitbox; chạy bằng `node` với Playwright và Chromium (`CHROMIUM_PATH` nếu cần chỉ định trình duyệt). Có thêm `AshigaruArtTests` để kiểm tra import/clip/event/prefab trong Unity EditMode.

**Unity Editor chưa có trong môi trường thực thi hiện tại:** chưa chạy import/compile/EditMode/PlayMode. Các asset YAML được kiểm tra cấu trúc và tham chiếu ngoài Unity; cần chạy `AshigaruArtTests` và xem animation trong sandbox trên Unity 6000.6.0f1 trước khi merge.
