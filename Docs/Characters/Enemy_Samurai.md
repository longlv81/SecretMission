# Samurai — đội kiếm (Phase 3.3)

Kẻ địch cận chiến cầm katana hai tay, thuộc đội mới `EnemyCorps.Katana`. Giáp ō-yoroi sơn mài đen buộc dây đỏ cam (hi-odoshi), kabuto có sừng kuwagata vàng, mặt nạ menpō đỏ ria trắng, hakama xám chàm, suneate sắt, đeo đủ daishō (katana + wakizashi).

**96×64 px/frame, PPU 16, pivot `(0.5, 0)`**, nhìn sang phải (lật bằng `flipX`). Cao ~37 px (≈2.3 unit) — cùng mật độ pixel với Ninja.

![Samurai](img/Samurai/Enemy_Samurai_Design.png)

[Bảng 50 frame](img/Samurai/Enemy_Samurai_ContactSheet.png) · [Chuỗi đòn](img/Samurai/Enemy_Samurai_AttackCycle.gif)

## Bộ động tác

| Clip | Frame | Thời lượng từng frame (ms) | Loop |
|---|---:|---|---|
| Idle | 6 | 400 × 6 (thở 1 px, chân khóa) | Có |
| Walk | 8 | 200, 160, 160, 200, 200, 160, 160, 200 (kiếm hạ thấp) | Có |
| Chase | 8 | 120, 100, 100, 120, 120, 100, 100, 120 | Có |
| Turn | 3 | 140, 140, 160 (frame cuối đã quay mặt) | Không |
| Telegraph | 4 | 140, 160, 180, 260 (giơ kiếm thế jōdan, lóe sáng mũi kiếm) | Không |
| Attack | 4 | 70, 70, 90, 220 — **Kesa-giri** chém chéo xuống | Không |
| Recover | 4 | 180, 200, 220, 260 (thu về chūdan) | Không |
| HurtLight | 3 | 100, 140, 210 | Không |
| HurtHeavy | 4 | 120, 180, 260, 280 (lùi, chống kiếm quỳ, đứng dậy) | Không |
| Death | 6 | 140, 200, 240, 260, 400, 600 (quỳ, ngã sấp, kiếm rơi) | Không |

Đòn: `Telegraph (740 ms) → Attack (450 ms) → Recover (860 ms)`. `HitboxOpen(1)` ở đầu frame 1 (70 ms), `HitboxClose` ở đầu frame 3 (230 ms). Vùng chém đo từ vệt kiếm, lưu trong `Enemy_Samurai_Moveset.json` và seed vào `EnemyData_Samurai.asset` (designer chỉnh sau đó). Chưa có đỡ đòn (Guard) — thêm khi làm AI 3.3.

## File

- Sheet + `.meta` cắt sẵn + manifest/moveset: `Assets/_Project/Art/Characters/Enemies/Katana/Samurai/`
- Clip + `Samurai_AC.controller`: `Assets/_Project/Animations/Enemies/Katana/Samurai/`
- Prefab (seed từ Ashigaru, chỉ tạo khi chưa có): `Assets/_Project/Prefabs/Enemies/Katana/Enemy_Samurai.prefab`
- Data (chỉ tạo khi chưa có): `Assets/_Project/Data/Enemies/Katana/EnemyData_Samurai.asset`
- **Bản vẽ tay được:** `Tools/ArtGen/Source/Samurai/Enemy_Samurai_<Clip>.sumi.json` — mở trong `Tools/PixelEditor/SumiPixel.html`, mỗi frame có layer `Back / Body / Saya / Arm / Katana / FX`.

## Sinh lại / vẽ tay

`python3 Tools/ArtGen/samurai_sprites.py` dựng lại tất cả (GUID và ID sprite cố định theo tên). Khi đã sửa tay trong Sumi Pixel và dùng **Save into Unity folder…** (giữ GUID), sheet PNG trở thành nguồn chính: đừng chạy lại script, hoặc chỉ chạy `--only-previews`. `--only-sumi` xuất lại các file `.sumi.json` mà không đụng sheet Unity.
