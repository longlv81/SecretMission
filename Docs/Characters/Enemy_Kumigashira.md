# Kumigashira — đội trưởng Ashigaru (kẻ địch tinh nhuệ)

Biến thể **tinh nhuệ** của Ashigaru: đội trưởng (組頭 *kumigashira*) mặc giáp sơn mài đen (*kuro-urushi*), vải đỏ thẫm, nón jingasa đen viền vàng có **huy hiệu mon** vàng ở mặt trước, và **viền đỏ 1 px** quanh dáng để người chơi nhận ra ngay trong màn tối.

![Ashigaru (trái) và Kumigashira (phải)](img/Kumigashira/Enemy_Kumigashira_VsAshigaru.png)

[Bảng 50 frame](img/Kumigashira/Enemy_Kumigashira_ContactSheet.png) · [Chuỗi đâm](img/Kumigashira/Enemy_Kumigashira_AttackCycle.gif) · [Idle](img/Kumigashira/Enemy_Kumigashira_Idle.gif) · [Chase](img/Kumigashira/Enemy_Kumigashira_Chase.gif) · [Death](img/Kumigashira/Enemy_Kumigashira_Death.gif)

## Giống Ashigaru ở điểm nào

Kumigashira được dựng **từng pose một** từ sheet Ashigaru đã xuất, nên mọi hợp đồng với code giữ nguyên:

- Frame **320×192, PPU 48, pivot `(0.5, 0)`**, mặt sang phải (lật bằng `flipX`).
- Cùng 10 clip / **50 frame**, cùng thời lượng từng frame, cùng loop: Idle, Walk, Chase, Turn, Telegraph, Thrust (state `Attack`), Recover, HurtLight, HurtHeavy, Death. Bảng timing: [Enemy_Ashigaru.md](Enemy_Ashigaru.md#bộ-động-tác).
- Cùng event `HitboxOpen(1)` / `HitboxClose`, cửa sổ sát thương 80–240 ms trong Thrust, cùng vùng đầu giáo (`Enemy_Kumigashira_Moveset.json` chép từ Ashigaru).
- Cùng pose chuyển tiếp (Idle↔Telegraph↔Thrust↔Recover, cuối Hurt → Idle) và pose nằm ổn định của Death — không giật khi đổi clip.
- Dùng **nguyên AI chung** `EnemyController` + `EnemyAnimator` + `EnemyAnimationEvents`; không có script riêng.

## Khác ở điểm nào

| | Ashigaru | Kumigashira |
|---|---|---|
| Giáp, nón, cán giáo | sơn đỏ nâu | sơn mài đen, giữ đinh/viền vàng |
| Khăn trùm, quần, tabi | chàm | đỏ thẫm |
| Dấu hiệu tinh nhuệ | — | mon vàng trên nón + viền đỏ quanh dáng |
| Máu / poise | 60 / 30 | **150 / 60** (hồi poise sau 1 s, 30/s) |
| Sát thương / poise damage | 20 / 25 | **30 / 40**, knockback 8 |
| Tốc độ đuổi | 4.5 | **5.2** (Ninja 8 — vẫn thoát được) |
| Tầm nhìn | 7 u, nón 60° | **8.5 u, nón 80°**, nhớ dấu 3 s, đuổi xa 18 u |
| Nghỉ giữa hai lần đâm | 0.8 s | **0.5 s** (telegraph vẫn 640 ms — vẫn đọc được đòn) |

Số liệu nằm trong `Data/Enemies/EnemyData_Kumigashira.asset`; designer chỉnh trực tiếp.

## Cách tạo

`Tools/ArtGen/kumigashira_sprites.py` đọc các sheet `Enemy_Ashigaru_*.png` và xử lý từng frame:

1. **Đổi bảng màu** theo nhóm màu: sơn đỏ nâu → đen (giữ sắc độ của từng phiến giáp), chàm → đỏ thẫm, vàng sáng hơn chút. Da, xà cạp, viền đen và thép giữ nguyên.
2. **Mon vàng trên nón:** tìm mảng sơn của nón ở frame đầu mỗi clip (mảng sơn cao nhất), theo dấu nón qua các frame sau. Khi nón quay đi (Death nằm sấp) thì bỏ mon thay vì vẽ nhầm lên giáp. Pose dùng chung giữa các clip luôn cho ra cùng một frame.
3. **Viền đỏ 1 px** quanh dáng (không đè lên pixel cũ).

```bash
python3 Tools/ArtGen/ashigaru_sprites.py      # nếu Ashigaru thay đổi
python3 Tools/ArtGen/kumigashira_sprites.py
python3 -m unittest discover -s Tools/ArtGen/tests -v
```

Khi Ashigaru được vẽ lại, chạy lại script này là Kumigashira cập nhật theo. Prefab và EnemyData **chỉ tạo khi chưa có** để giữ chỉnh sửa của designer. GUID và ID sprite cố định theo tên.

## File

- Sprite + slicing + manifest/moveset: `Assets/_Project/Art/Characters/Enemies/Kumigashira/`
- Clip + `Kumigashira_AC.controller`: `Assets/_Project/Animations/Enemies/Kumigashira/`
- Prefab: `Assets/_Project/Prefabs/Enemies/Enemy_Kumigashira.prefab`
- Data: `Assets/_Project/Data/Enemies/EnemyData_Kumigashira.asset`
- Menu Unity: **SecretMission ▸ Setup ▸ Build Kumigashira (Elite Ashigaru) Animations (5.4)** (`AshigaruArtSetup`). Chạy **Setup Combat (2.1)** để lưu Health/Hurtbox/Hitbox vào prefab (không bắt buộc — controller tự gắn khi chạy).

## Kiểm tra

`Tools/ArtGen/tests/test_kumigashira_assets.py` (8 kiểm tra): cùng kích thước/số frame/timing/event với Ashigaru, không mất pixel nào của pose gốc và chỉ thêm viền 1 px, pose chuyển tiếp không giật, hitbox giữ nguyên, clip/controller/prefab tham chiếu đúng GUID, data mạnh hơn Ashigaru, xuất lại cho kết quả giống hệt và giữ prefab/data đã chỉnh. `AshigaruArtTests` (EditMode) chạy cho cả Ashigaru và Kumigashira.

**Chưa chạy trong Unity** (môi trường cloud không có Unity Editor): cần mở project để Unity import, chạy `AshigaruArtTests` và kéo `Enemy_Kumigashira.prefab` vào sandbox để xem.
