# Kumigashira — đội trưởng đội giáo (Yari-gumi)

**Kumigashira** (組頭) chỉ huy tiểu đội lính giáo Ashigaru. Cả hai cùng thuộc **đội giáo Yari** (`EnemyCorps.Yari`): asset nằm chung trong các thư mục `…/Enemies/Yari/`, data có `_corps: Yari`.

Dáng và màu được giữ **gần với lính Ashigaru** để người chơi nhận ra cùng một đội. Cấp bậc thể hiện qua các chi tiết thêm vào:

![Ashigaru (trái) và Kumigashira (phải)](img/Kumigashira/Enemy_Kumigashira_VsAshigaru.png)

| Chi tiết | Ý nghĩa |
|---|---|
| **Sashimono** sau lưng: cờ đỏ thẫm có mon vàng | dấu hiệu chỉ huy, nhìn thấy từ xa |
| **Mon vàng + chóp vàng** trên nón jingasa | hàm đội trưởng |
| **Jūmonji-yari**: mũi giáo chữ thập có tua đỏ | vũ khí của người có cấp bậc trong đội giáo |
| Giáp sơn đỏ thẫm hơn, vải chàm tối hơn, viền vàng sáng hơn | cùng quân phục nhưng chất liệu tốt hơn |

Lá cờ nghiêng theo nón khi bị đánh, và nằm trên mặt đất khi xác đã nằm yên trong Death.

[Bảng toàn bộ frame](img/Kumigashira/Enemy_Kumigashira_ContactSheet.png) · [Chuỗi tấn công](img/Kumigashira/Enemy_Kumigashira_AttackCycle.gif) · [Sandanzuki](img/Kumigashira/Enemy_Kumigashira_Sandanzuki.gif) · [Idle](img/Kumigashira/Enemy_Kumigashira_Idle.gif) · [Death](img/Kumigashira/Enemy_Kumigashira_Death.gif)

## Bộ động tác (cấp cao)

Frame vẫn **320×192, PPU 48, pivot `(0.5, 0)`**, dùng nguyên AI chung `EnemyController` và đủ 10 state của `EnemyAnimation`.

| Clip | Frame | Thời lượng (ms) | So với Ashigaru |
|---|---:|---|---|
| Idle / Walk / Chase | 6 / 8 / 8 | như Ashigaru | — |
| Turn | 3 | 120 × 3 | nhanh hơn (480 → 360) |
| Telegraph | 4 | 100, 120, 140, 200 | ngắn hơn (640 → 560); **lóe sáng ở mũi giáo** 2 frame cuối để vẫn đọc được đòn |
| **Sandanzuki** (state `Attack`) | 10 | 80, 70, 60, 70, 60, 80, 70, 90, 110, 150 | thay cho 1 nhát đâm: **3 nhát đâm liên tiếp + hất giáo lên** |
| Recover | 4 | 110, 130, 150, 200 | nhanh hơn (800 → 590) |
| HurtLight / HurtHeavy / Death | 3 / 4 / 6 | như Ashigaru | — |

**Sandanzuki** (三段突き, "đâm ba tầng") → **Kiri-age** (hất lên):

| Cửa sổ | Thời điểm trong clip | `HitboxOpen(id)` | Số liệu |
|---|---|---|---|
| Đâm 1 | 80–150 ms | 1 | `EnemyDataSO.Attack`: 18 dmg, poise 20, vùng = đầu giáo như Ashigaru |
| Đâm 2 | 210–280 ms | 1 | như trên |
| Đâm 3 (mạnh nhất, có vệt gió dày + lóe sáng) | 340–420 ms | 1 | như trên |
| Hất giáo lên | 490–690 ms | 2 | `EnemyDataSO` ▸ *Extra Attacks* [0]: 30 dmg, poise 60, **đòn nặng** (đánh ngã), vùng phủ cung hất trước-trên đầu — bắt cả người chơi nhảy qua |

Mỗi lần mở cửa sổ, danh sách mục tiêu được reset, nên mỗi nhát trúng tối đa 1 lần. Nhát đâm vẽ thêm vệt gió; nhát hất chỉ lóe sáng ở mũi giáo (cung hất chỉ dùng để đo hitbox, không vẽ). Pose nối giữa các clip vẫn giống hệt nhau (cuối Telegraph = đầu Sandanzuki, cuối Sandanzuki = đầu Recover, cuối Recover/Hurt = Idle), nên đổi clip không bị giật.

Chu kỳ tấn công: Telegraph 560 + Sandanzuki 840 + Recover 590 ≈ **2 s**, nghỉ 0.7 s rồi mới đâm lại.

## Chỉ số

| | Ashigaru | Kumigashira |
|---|---|---|
| Máu / poise | 60 / 30 | **150 / 60** (hồi poise sau 1 s, 30/s) |
| Đòn | 1 nhát đâm 20 dmg | 3 nhát đâm 18 dmg + hất giáo 30 dmg (nặng) |
| Tốc độ đuổi | 4.5 | **5.2** (Ninja 8, vẫn thoát được) |
| Tầm nhìn | 7 u, nón 60° | **8.5 u, nón 80°**, nhớ dấu 3 s, đuổi xa 18 u |
| Nghỉ giữa hai chuỗi đòn | 0.8 s | 0.7 s |

Số liệu trong `Data/Enemies/Yari/EnemyData_Kumigashira.asset`, designer chỉnh trực tiếp.

## Code

- `EnemyCorps` (`Scripts/Data/EnemyCorps.cs`): đội binh chủng theo vũ khí. Hiện có `Yari`. Field `_corps` trong `EnemyDataSO`.
- `EnemyDataSO.GetAttack(id)`: `HitboxOpen(1)` dùng `Attack`, `HitboxOpen(2)` dùng `Extra Attacks[0]`, và cứ thế tiếp. `EnemyController` mở hitbox bằng hàm này, nên Ashigaru (chỉ có id 1) không thay đổi gì.
- `AshigaruArtSetup`: mỗi bộ art có tên clip đòn chính riêng (Ashigaru `Thrust`, Kumigashira `Sandanzuki`), đều gắn vào state `Attack`.

## Cách tạo

`Tools/ArtGen/kumigashira_sprites.py` đọc các sheet `Enemy_Ashigaru_*.png` rồi:

1. **Mặc quân phục đội trưởng** cho từng frame nguồn: đổi màu nhẹ; tìm nón (theo dấu qua từng clip, `HAT_SEEDS` cho frame nón văng quá xa); vẽ mon và chóp lên nón theo độ nghiêng của nón; vẽ cờ sau lưng (sau thân); tìm mũi giáo (PCA) để vẽ lưỡi chữ thập và tua theo đúng góc giáo.
2. **Ghép clip** theo bảng `CLIPS`: mỗi frame = (clip nguồn, frame nguồn, hiệu ứng: lóe sáng / vệt gió / cung hất chỉ đo, không vẽ).
3. Đo vùng hitbox của nhát hất từ cung mũi giáo quét qua, ghi vào moveset JSON và vào data khi tạo lần đầu.

```bash
python3 Tools/ArtGen/ashigaru_sprites.py      # nếu Ashigaru thay đổi
python3 Tools/ArtGen/kumigashira_sprites.py
python3 -m unittest discover -s Tools/ArtGen/tests -v
```

Prefab và EnemyData **chỉ tạo khi chưa có** để giữ chỉnh sửa của designer. GUID và ID sprite cố định theo tên.

## File

- Sprite + manifest/moveset: `Assets/_Project/Art/Characters/Enemies/Yari/Kumigashira/`
- Clip + `Kumigashira_AC.controller`: `Assets/_Project/Animations/Enemies/Yari/Kumigashira/`
- Prefab: `Assets/_Project/Prefabs/Enemies/Yari/Enemy_Kumigashira.prefab`
- Data: `Assets/_Project/Data/Enemies/Yari/EnemyData_Kumigashira.asset`
- Menu Unity: **SecretMission ▸ Setup ▸ Build Kumigashira (Elite Ashigaru) Animations (5.4)**. Chạy **Setup Combat (2.1)** để lưu Health/Hurtbox/Hitbox vào prefab (không bắt buộc, controller tự gắn khi chạy).

## Kiểm tra

`Tools/ArtGen/tests/test_kumigashira_assets.py` (11 kiểm tra): thư mục và `_corps` của đội Yari, khung frame và đủ state, chân giữ nguyên vị trí như Ashigaru, chi tiết cấp bậc có ở mọi frame đứng, màu gần Ashigaru, pose nối không giật, timing nhanh hơn nhưng Telegraph ≥ 500 ms, 4 cửa sổ đòn với id 1-1-1-2, nhát hất không có mảnh cung thừa và mũi giáo nằm trong hitbox, tham chiếu GUID, data mạnh hơn, xuất lại cho cùng kết quả. `AshigaruArtTests` (EditMode) chạy cho cả hai loại địch.

**Chưa chạy trong Unity** (môi trường cloud không có Unity Editor): cần mở project để Unity import, chạy `AshigaruArtTests`, và kéo `Enemy_Kumigashira.prefab` vào sandbox để xem.
