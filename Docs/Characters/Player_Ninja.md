# Ninja tóc trắng — Bộ chiêu (art redesign): combo 3 đòn + Nhẫn thuật

> Nguồn art: `Assets/_Project/Art/Characters/Player/Redesign/` (43 PPU — Ninja cao ~2.6 u, hơi thấp hơn Kagemusha phase 1–2 ~2.9 u; Point, không nén — chi tiết + preview:
> `Docs/Characters/PlayerNinjaRedesign/README.md`). Map art → gameplay: `python3 Tools/ArtGen/player_redesign_gameplay.py`
> → `Art/Characters/Player/Player_Ninja_Redesign_Gameplay.json` (`--check` để kiểm tra manifest còn khớp art).
> Unity: **SecretMission ▸ Setup ▸ Build Player Animations (5.1)** dựng clip / `Player_AC` / VFX / prefab nhẫn thuật / `Player.prefab`.
>
> Bộ art procedural cũ (`ninja_sprites.py`, `Player_Ninja_<Anim>.png`, combo 5 đòn "Gekka") **không còn dùng** cho gameplay.

## 1. Ngoại hình

Giữ nguyên thiết kế (CLAUDE.md 1.2): tóc trắng vuốt ngược, khăn đỏ thẫm che mặt, shinobi shōzoku chàm, katana đeo hông
(saya đen, tsuba vàng). Bản redesign cao ~111 px, kiếm **trong vỏ** khi đứng yên / chạy — chỉ rút khi chém hoặc dùng Kuji.

## 2. Di chuyển

| State | Clip art | Ghi chú |
|---|---|---|
| `Idle` / `IdleCheck` | Breath / KatanaCheck | Đứng yên `IdleCheckDelay` giây (8 s) → rút nửa kiếm kiểm tra lưỡi rồi tra lại |
| `Run` | Run | |
| `Jump` → `JumpApex` → `Fall` | JumpRise / JumpApex / Fall | Apex khi \|vy\| < 1.5 u/s |
| `DoubleJump` | DoubleJump | Lộn vòng đã vẽ sẵn, giữ tới hết clip |
| `Land` | Land | Rơi đủ nhanh → khói `VFX_LandingSmoke` |
| `Dash` → (biến mất) → `DashBrake` | DashDepart / DashBrake | **Thoắt ẩn**: hết DashDepart thì Ninja tàng hình tới hết pha lướt, để lại bóng `VFX_DashSilhouette` mờ dần; hiện ra phanh lại + khói chân `VFX_DashFootSmoke`. Nhảy cắt Dash thì hiện ra ngay, không phanh |
| `Hurt` / `HurtDrawn` | HurtSheathed / HurtDrawn | Theo kiếm đang trong vỏ hay trên tay |
| `LedgeGrab` / `LedgeHang` / `LedgeClimb` | LedgeHang / LedgeClimb | **Chưa có art LedgeGrab** — tạm dùng LedgeHang. `LedgeGeometry` đo trên art mới: tay bám 112 px trên chân, đứng 22 px qua mặt tường sau khi leo (clip leo vẽ tại chỗ nên cuối clip Ninja nhảy lên mép) |

## 3. Combo Katana 3 đòn

Kiếm trong vỏ → bấm Attack phát **`Draw`** (rút kiếm, chạy 0.5×) rồi vào đòn 1. Hết combo / dừng giữa chừng →
`Sheathe` → `ReturnIdle` → `Idle`. Số liệu: `PlayerStats_Ninja.asset` ▸ *Combo Steps* + *Combo Finisher*.

| # | Tên | Hướng | Gameplay |
|---|---|---|---|
| 1 | **Yoko-giri** 横斬り | ↔ chém ngang | 1 hit, 12 dmg |
| 2 | **Kiri-age** 斬り上げ | ↗ hất lên | 1 hit, 12 dmg, hất mục tiêu lên |
| 3 | **Sandan-giri** 三段斬り | 3 nhát liên tiếp | 2 hit 9 dmg + nhát quét cuối `HitboxOpen(4)` = *Combo Finisher* (20 dmg, nặng → ngã khuỵu) |

Vệt kiếm là hai lớp con `FXBack` / `FXFront` dưới `Visual` (sheet `Attack*_FXBack/FXFront`, khớp 1–1 frame thân, clip
nào không có FX thì tắt). Vùng chém (`HitboxOffset/Size`) đo theo khung bao của sheet FX. Các đòn **không còn lướt tới**
(art không có root motion) — mất luôn cú nhảy được tăng tốc từ đoạn lướt của đòn 5 cũ.

| Clip | Frame (ms) | Events (frame) |
|---|---|---|
| `Attack1` | 70·100·90·45·45·70·60·70 | `HitboxOpen(1)`(3) · `HitboxClose`(6) · `ComboWindowOpen`(6) |
| `Attack2` | 50·100·45·45·60·70·60·70 | `HitboxOpen(2)`(2) · `HitboxClose`(5) · `ComboWindowOpen`(6) |
| `Attack3` | 60·45·45·60·75·45·55·60·75·45·65·100 | `HitboxOpen(3)`(1) · `HitboxClose`(4) · `HitboxOpen(3)`(5) · `HitboxClose`(8) · `HitboxOpen(4)`(9) · `HitboxClose`(11) |

## 4. Nhẫn thuật (Ninjutsu) + thanh Ki

Art chỉ vẽ **hai** thuật — Gama và Kuji — nên chỉ hai thuật này được làm (không có Utsusemi).

**Ki** (`PlayerStatsSO` ▸ *Ki & Ninjutsu*): trần 100, **đầy khi bắt đầu mỗi màn**. Hồi +1/10 trần (`KiPerHitRatio` 0.1) mỗi
nhát Katana trúng một kẻ địch, và **hồi liên tục** khi đứng trong `ShrineKiRegenRadius` (3 u) quanh đền checkpoint
(hokora) — `ShrineKiRegenRatio` (0.2 trần/giây). `KiPerDamageTaken` mặc định 0 (tắt). Ki chỉ bị trừ **lúc thuật phóng
ra** — bị đánh trước đó thì không mất. HUD: thanh Ki màu chàm dưới thanh thể lực; khi kết ấn hiện 4 ô ấn (giấy washi + mũi tên mực `UI_Seal_*`, ô trống sơn mài = ấn kế) cạnh thanh Ki.

**Kết ấn** (HandSeal_State.json): bấm **Ninjutsu** (**I** / LB) khi đứng trên đất, kiếm trong vỏ → `HandSealEnter` →
`HandSealHold` (kiếm đang trên tay thì chỉ chờ `Sheathe`, bỏ `ReturnIdle`), và **giữ thế** cho tới khi bấm lại Ninjutsu (`HandSealExit`) hoặc nhập đúng chuỗi một thuật. Mỗi lần
bấm hướng (WASD / mũi tên / D-pad / analog) = một ấn `HandSealInput` (360 ms), bấm dồn thì xếp hàng. Không di chuyển
được khi kết ấn. Ấn sai chuỗi, hoặc khớp chuỗi mà thiếu Ki → chuỗi xóa về đầu, vẫn ở thế kết ấn, không phạt Ki.

| Thuật | Ấn | Ki | Hiệu ứng |
|---|---|---|---|
| **Gama no Jutsu** 蝦蟇の術 | ↓ ↑ ↓ | 1/2 thanh | `GamaCast` áp tay xuống đất (event `NinjutsuRelease`) → `Jutsu_Gama` (khói → cóc khổng lồ rơi xuống cách 4.9 u phía trước → chấn động). Lúc cóc chạm đất: vùng 8.5 × 1.45 u, nặng (ngã khuỵu), poise 200 |
| **Kuji-kiri** 九字切り | ↑ ↓ ← → | 2/3 thanh | `KujiDraw` rút kiếm → `KujiSlash` nhảy lùi (recoil theo `KujiRecoilKeys`) và phóng `Jutsu_Kuji`: lưới **9 nhát** (5 dọc + 4 ngang) bay 9.2 u trong 0.9 s, xuyên địa hình, trúng mỗi địch một lần: 40 dmg, poise 120, **phá thế thủ** (`AttackData.BreaksGuard` — Samurai đang đỡ bị ngã khuỵu, nhận đủ sát thương) |

Số liệu (chuỗi ấn, giá Ki, sát thương / vùng) ở `PlayerStatsSO` ▸ *Gama* / *Kuji*.

## 5. Phím

| Action | Bàn phím | Gamepad |
|---|---|---|
| Ninjutsu (kết ấn / hủy) | **I** (trước là E) | LB |
| Interact (giữ) | **F** (trước là E) | North (Y) |

Đổi được trong Main Menu ▸ Controls.

## 6. Quy trình cập nhật art

```bash
python3 Tools/ArtGen/player_redesign_gameplay.py          # đọc Redesign/*.json → manifest gameplay
python3 Tools/ArtGen/player_redesign_gameplay.py --check  # CI: manifest còn khớp art?
```

Rồi trong Unity: **Build Player Animations (5.1)** → **Build All Stages** (dựng lại HUD có thanh Ki + Controls có hàng Ninjutsu).
