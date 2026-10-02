# Ninja tóc trắng — Thiết kế nhân vật & Combo Katana 5 đòn

> Nguồn art: `Tools/ArtGen/ninja_sprites.py` (procedural, chạy lại là build lại toàn bộ frame).
> Asset: `Assets/_Project/Art/Characters/Player/<Anim>/Player_Ninja_<Anim>_NN.png` · 96×64 px/frame · PPU 16 · pivot Bottom Center.

## 1. Thiết kế lại nhân vật

![Design](img/Player_Ninja_Design.png) ![Idle](img/Player_Ninja_Idle.gif)

| Chi tiết | Mô tả | Màu |
|---|---|---|
| Tóc | Trắng, vuốt ngược với 3 chỏm nhọn bay ra sau (đung đưa theo Idle / dạt mạnh khi lướt) | trắng ngà → xám lam |
| Khăn che mặt + khăn quàng | Khăn đỏ thẫm che từ mũi xuống, 2 đuôi khăn dài bay theo chuyển động — đọc hướng & tốc độ ngay cả khi sprite nhỏ | đỏ thẫm |
| Shinobi shōzoku | Áo chàm đêm, vạt áo chéo sáng, đai **obi** đỏ sẫm có nút thắt | chàm |
| **Katana đeo bên hông** | Bao **saya** sơn mài đen, chóp **kojiri** đồng, dây **sageo** đỏ; chuôi quấn dây + **tsuba** vàng chĩa ra trước, tay trái đặt hờ trên chuôi | đen / vàng |
| Tekko | Giáp bảo vệ cẳng tay bằng kim loại | thép |
| **Shuriken** | Giắt trên obi | thép |
| **Kunai** | Giắt đùi bằng dây da | thép / da |
| **Makimono** | Cuộn mật lệnh đeo chéo sau lưng (nhiệm vụ bí mật) | giấy / dây đỏ |
| Kyahan + tabi | Quấn ống chân, giày tabi đen | chàm |

Nhìn sang phải ⇒ người chơi thấy **bên trái** của nhân vật, nên katana (đeo hông trái) luôn hiện rõ, kể cả khi đã rút kiếm (bao kiếm rỗng vẫn ở hông).

## 2. Combo Katana 5 đòn — "Gekka" (月下, Dưới trăng)

Mỗi đòn khác nhau về **hướng chém** để đọc được và kết hợp được:
↘ chéo xuống → ↗ hất lên → ↔ ngang xoay → ↓ bổ dọc → ⇒ lướt xuyên.

![Contact sheet](img/Player_Ninja_ContactSheet.png)
*(hàng: Idle · Sheathe · Attack1 → Attack5)*

| # | Tên | Preview | Mô tả | Gameplay (`KatanaCombo_Gekka.asset`) |
|---|---|---|---|---|
| 1 | **Kesa-giri** 袈裟斬り | ![](img/Player_Ninja_Attack1.gif) | Rút kiếm, giơ qua vai, chém chéo một nhát từ vai xuống. Đòn đơn giản, nhanh nhất. | 1 hit, đẩy lùi nhẹ |
| 2 | **Kiri-age** 斬り上げ | ![](img/Player_Ninja_Attack2.gif) | Hạ thấp người, bước tới, hất kiếm từ dưới đất lên trời. | Lướt 0.5u, hất mục tiêu lên |
| 3 | **Yoko-ichimonji** 横一文字 | ![](img/Player_Ninja_Attack3.gif) | Xoay người trọn một vòng, vệt chém ngang hình vành khuyên. | **2 hit** (2 hitbox window) |
| 4 | **Kabuto-wari** 兜割り | ![](img/Player_Ninja_Attack4.gif) | Bật nhảy ngắn, vung kiếm qua đầu, bổ thẳng xuống đất — tia lửa + bụi hai bên. | Lướt 0.75u, 2 dmg, hit-stop dài nhất, phá thế đỡ |
| 5 | **Senkō Rengiri** 閃光連斬 | ![](img/Player_Ninja_Attack5.gif) | Tra kiếm, thủ thế **iai** (ánh loé ở tsuba) → **lướt xuyên qua đối thủ** để lại afterimage → dừng phía trước, vệt chém đan chéo hiện ra **phía sau** → tra kiếm "cạch", các vệt chém nổ cùng lúc. | Lướt **3.5u**, **i-frames**, **xuyên địch**, **5 hit**, knockback ngược lại |

### Vì sao đòn 5 tạo lợi thế

- Player ↔ Enemy không va chạm thân (CLAUDE.md 3.6) nên lướt **xuyên qua** địch: nhân vật kết thúc ở **sau lưng** mục tiêu, quay lưng lại các đòn của nó.
- **Bất tử** trong lúc lướt (frame 2–4) → dùng như một Dash tấn công để thoát vây.
- Sát thương tới **trễ** (event `FinisherBurst` ở frame 6), lúc nhân vật đã an toàn ở phía trước; knockback hướng **ngược** để đẩy địch ra xa.
- Quãng lướt 3.5u ≈ khoảng cách Dash → nối tiếp di chuyển (vượt bẫy, áp sát nhóm địch kế tiếp).

### Timing & Animation Events

Nguồn duy nhất: `Assets/_Project/Art/Characters/Player/Player_Ninja_Animations.json` (sinh cùng sprite).

| Clip | Frame (ms) | Events (frame) |
|---|---|---|
| `Player_Idle` (loop) | 6 × 160 | — |
| `Player_Sheathe` | 60·60·90·80 | `AttackEnd`(3) |
| `Player_Attack1` | 50·50·**33**·50·70·80·90 | `HitboxOpen(1)`(2) · `HitboxClose`(4) · `ComboWindowOpen`(4) · `AttackEnd`(6) |
| `Player_Attack2` | 60·**33**·50·70·80·90 | `LungeStart`·`HitboxOpen(2)`(1) · `HitboxClose`·`LungeEnd`·`ComboWindowOpen`(3) · `AttackEnd`(5) |
| `Player_Attack3` | 70·40·50·50·80·90 | `HitboxOpen(3)`(1) · `HitboxClose`(2) · `HitboxOpen(3)`(3) · `HitboxClose`·`ComboWindowOpen`(4) · `AttackEnd`(5) |
| `Player_Attack4` | 70·60·60·**33**·90·70·80·90 | `LungeStart`(1) · `HitboxOpen(4)`(3) · `LungeEnd`(4) · `HitboxClose`(5) · `ComboWindowOpen`(6) · `AttackEnd`(7) |
| `Player_Attack5` | 80·90·**50·50**·70·80·100·100·110 | `LungeStart`·`HitboxOpen(5)`(2) · `HitboxClose`·`LungeEnd`(4) · `FinisherBurst`(6) · `AttackEnd`(8) |

Anticipation ngắn, frame smear 33 ms, follow-through dài → cảm giác **snappy** (CLAUDE.md 1.2).
Đòn 1–4 kết thúc ở thế **chūdan** (kiếm giữa) để nối đòn; hết combo window ⇒ phát `Sheathe` (tra kiếm) rồi về `Idle`.

## 3. Quy trình cập nhật art

```bash
pip install pillow
python3 Tools/ArtGen/ninja_sprites.py   # sinh PNG + JSON + preview trong Docs/
```

Rồi trong Unity: **SecretMission ▸ Art ▸ Build Player Animations** → tạo/cập nhật
`Assets/_Project/Animations/Player/Player_*.anim` và `Player_AC.controller` (state không transition — FSM gọi `Animator.Play`).
Gắn `PlayerAnimationEvents` cạnh `Animator` để nhận event.

> VFX vệt chém đang **bake** vào sprite (đủ cho prototype). Phase 8 có thể tách vệt nổ của đòn 5 thành VFX pooled riêng.
