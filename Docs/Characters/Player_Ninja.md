# Ninja tóc trắng — Thiết kế nhân vật & Combo Katana 5 đòn

> Nguồn art: `Tools/ArtGen/ninja_sprites.py` (procedural, chạy lại là build lại toàn bộ frame).
> Asset: `Assets/_Project/Art/Characters/Player/Player_Ninja_<Anim>.png` — mỗi animation 1 dải ngang, frame **256×192 px (HD)**, `.meta` cắt sẵn (`Player_Ninja_<Anim>_0…N`) · **PPU 48** · pivot Bottom Center `(0.5, 0)`.
> Bản HD (11/2026): vẽ ở ×3 so với bản 96×64 @ PPU 16 nên kích thước trong world **không đổi** (nhân vật ~2 unit, collider 0.75 × 1.875 unit, tay bám mép 2 unit, hitbox giữ nguyên) — chỉ thêm chi tiết.

## 1. Thiết kế lại nhân vật

![Design](img/Player_Ninja_Design.png) ![Idle](img/Player_Ninja_Idle.gif)

| Chi tiết | Mô tả | Màu |
|---|---|---|
| Tóc | Trắng, vuốt ngược thành từng lọn, 4 chỏm nhọn bay ra sau (đung đưa theo Idle / dạt mạnh khi lướt) | trắng ngà → xám lam |
| **Băng trán hachimaki + hachigane** | Băng vải chàm buộc trán, tấm thép bảo vệ ở giữa, đuôi băng bay sau đầu | chàm / thép |
| **Mắt & biểu cảm** | Mắt hổ phách, mày đậm. 7 biểu cảm theo frame: `calm` · `blink` (chớp mắt trong Idle) · `focus` (thủ thế) · `fierce` (khoảnh khắc chém / lướt) · `pain` (trúng đòn) · `strain` (bám/đu mép) · `ko` (gục) | hổ phách |
| Khăn che mặt + khăn quàng | Khăn đỏ thẫm che từ sống mũi xuống cổ, có nếp gấp; 2 đuôi khăn dày, thon dần, có mặt sáng / tối | đỏ thẫm |
| Shinobi shōzoku | Áo chàm đêm hai vạt bắt chéo (lộ áo lót **juban** đỏ ở cổ), nếp gấp; quần **tattsuke-bakama** phồng đùi; đai **obi** đỏ sẫm có nút thắt; quai da đeo makimono chéo ngực | chàm |
| **Katana đeo bên hông** | Bao **saya** sơn mài đen có vệt bóng, chóp **kojiri** đồng, núm **kurikata** + dây **sageo** đỏ buông xuống; chuôi quấn **hishi-maki** (hoa văn thoi), **kashira** vàng, **tsuba** bầu dục, **habaki** vàng; lưỡi có sống tối, lưỡi sắc sáng, đường **hamon** gợn sóng | đen / vàng / thép |
| Tekko | Giáp cẳng tay: các thanh thép trên nền vải, viền đỏ ở cổ tay, găng che mu bàn tay | thép |
| **Shuriken** | Giắt trên obi | thép |
| **Kunai** | Bao da trên đùi có dây buộc, cán quấn dây, vòng chuôi | thép / da |
| **Makimono** | Cuộn mật lệnh đeo chéo sau lưng (nhiệm vụ bí mật) | giấy / dây đỏ |
| Kyahan + tabi + waraji | Xà cạp quấn chéo ống chân, tabi đen xẻ ngón, đế dép rơm **waraji** có quai | vải mộc / đen / rơm |

**Dáng 3/4 (`turn`):** pose có tham số `turn` (0 = nghiêng hẳn, 1 = ngực quay ra camera). Thân rộng ra, hai vạt áo & nút obi dời vào giữa ngực, vai/hông tách sang hai bên nên thấy cả tay xa. Từ `turn ≥ 0.45` đầu đổi sang bản **3/4** (`HEAD_34`: thấy cả hai mắt, hachigane giữa trán) nhưng vẫn nhìn về hướng đi. Dùng cho Idle (0.8), thế chūdan giữa các đòn (0.5), Jump/Fall, Hurt, Death, cuối LedgeClimb và cuối Sheathe/Attack5 (về Idle). Các khoảnh khắc chém, lướt, chạy giữ dáng nghiêng để đọc rõ hướng đòn.

Nhìn sang phải ⇒ người chơi thấy **bên trái** của nhân vật, nên katana (đeo hông trái) luôn hiện rõ, kể cả khi đã rút kiếm (bao kiếm rỗng vẫn ở hông).

## 2. Di chuyển & Dash

| Clip | Preview | Mô tả |
|---|---|---|
| `Player_Run` (loop) | ![](img/Player_Ninja_Run.gif) | Chạy kiểu nhẫn giả: thân đổ về trước, hai tay vung ra sau, khăn & tóc dạt thẳng phía sau, bụi nhẹ mỗi bước. |
| `Player_Jump` | ![](img/Player_Ninja_Jump.gif) | Bật nhảy duỗi người, chân thu dần, khăn rủ về sau. |
| `Player_DoubleJump` | ![](img/Player_Ninja_DoubleJump.gif) | Vòng gió dưới chân rồi **lộn nhào** một vòng (xoay 90°/frame). |
| `Player_Fall` (loop) | ![](img/Player_Ninja_Fall.gif) | Tay mở giữ thăng bằng, khăn & tóc bị gió hất ngược lên. |
| `Player_Dash` | ![](img/Player_Ninja_Dash.gif) | **Kage-bashiri** 影走り — bật thấp người, lao ngang với kiếm trong vỏ, để lại **afterimage lam** + vệt gió; frame cuối phanh trượt tung bụi. |
| `Player_Hurt` | ![](img/Player_Ninja_Hurt.gif) | Giật ngửa, khăn hất về trước, chớp sáng chỗ trúng đòn. |
| `Player_Death` | ![](img/Player_Ninja_Death.gif) | Giật ngửa → khuỵu gối → đổ sấp, bụi tung hai bên. |

Pha lướt của Dash chỉ ~0.15 s (`PlayerStatsSO`) nên thường chỉ thấy frame 0–3; frame phanh hiện khi Dash dài hơn.

## 3. Combo Katana 5 đòn — "Gekka" (月下, Dưới trăng)

Mỗi đòn khác nhau về **hướng chém** để đọc được và kết hợp được:
↘ chéo xuống → ↗ hất lên → ↔ ngang xoay → ↓ bổ dọc → ⇒ lướt xuyên.

![Contact sheet](img/Player_Ninja_ContactSheet.png)
*(hàng: Idle · Run · Jump · DoubleJump · Fall · Dash · Sheathe · Attack1 → Attack5 · Hurt · Death)*

| # | Tên | Preview | Mô tả | Gameplay (`PlayerStats_Ninja.asset` ▸ Combo Steps) |
|---|---|---|---|---|
| 1 | **Kesa-giri** 袈裟斬り | ![](img/Player_Ninja_Attack1.gif) | Rút kiếm, giơ qua vai, chém chéo một nhát từ vai xuống. Đòn đơn giản, nhanh nhất. | 1 hit, đẩy lùi nhẹ |
| 2 | **Kiri-age** 斬り上げ | ![](img/Player_Ninja_Attack2.gif) | Hạ thấp người, bước tới, hất kiếm từ dưới đất lên trời. | Lướt ~0.5u (6 u/s), hất mục tiêu lên |
| 3 | **Yoko-ichimonji** 横一文字 | ![](img/Player_Ninja_Attack3.gif) | Xoay người trọn một vòng, vệt chém ngang hình vành khuyên. | **2 hit** (2 hitbox window) |
| 4 | **Kabuto-wari** 兜割り | ![](img/Player_Ninja_Attack4.gif) | Bật nhảy ngắn, vung kiếm qua đầu, bổ thẳng xuống đất — tia lửa + bụi hai bên. | Lướt ~0.75u (5 u/s), 2 dmg, hit-stop dài nhất, phá thế đỡ |
| 5 | **Senkō Rengiri** 閃光連斬 | ![](img/Player_Ninja_Attack5.gif) | Tra kiếm, thủ thế **iai** (ánh loé ở tsuba) → **lướt xuyên qua đối thủ** để lại afterimage → dừng phía trước, vệt chém đan chéo hiện ra **phía sau** → tra kiếm "cạch", các vệt chém nổ cùng lúc. | Lướt **3.5u** (35 u/s × 0.1 s), **i-frames**, **xuyên địch**, **5 hit**, knockback ngược lại |

### Vì sao đòn 5 tạo lợi thế

- Player ↔ Enemy không va chạm thân (CLAUDE.md 3.6) nên lướt **xuyên qua** địch: nhân vật kết thúc ở **sau lưng** mục tiêu, quay lưng lại các đòn của nó.
- **Bất tử** trong lúc lướt (frame 2–4) → dùng như một Dash tấn công để thoát vây.
- Sát thương tới **trễ** (prefab vệt chém nổ ở frame 6 của đòn = frame cue 2 của VFX), lúc nhân vật đã an toàn ở phía trước; knockback hướng **ngược** để đẩy địch ra xa.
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
| `Player_Attack5` | 80·90·**50·50**·70·80·100·100·110 | `LungeStart`·`HitboxOpen(5)`(2) · `HitboxClose`·`LungeEnd`·`SlashVfxSpawn`(4) · `AttackEnd`(8) |
| `VFX_SenkoSlash` (prefab) | 70·80·**100**·100·110 (= frame 4–8 của Attack5) | cue nổ `FinisherBurst`(2) |

Anticipation ngắn, frame smear 33 ms, follow-through dài → cảm giác **snappy** (CLAUDE.md 1.2).
Đòn 1–4 kết thúc ở thế **chūdan** (kiếm giữa) để nối đòn; hết combo window ⇒ phát `Sheathe` (tra kiếm) rồi về `Idle`.

### Cách code dùng timing này (`PlayerController`)

- Bấm Attack trong lúc chém = xếp hàng đòn kế. Đòn kế bắt đầu ngay khi clip phát event `ComboWindowOpen` (cắt phần follow-through), hoặc khi clip hết.
- Hết clip mà chưa bấm: còn `Combo Window` giây (theo từng đòn) để nối; đứng yên thì giữ thế chūdan. Quá hạn ⇒ `Sheathe` ⇒ `Idle`.
- `LungeStart` → `LungeEnd`: lướt tới với `Lunge Speed` của đòn; đòn 5 bật i-frames trong đoạn này (`IsInvulnerable`).
- `HitboxOpen/Close`, `SlashVfxSpawn`, `AttackEnd` được `PlayerAnimationEvents` phát lại thành C# event.
- `SlashVfxSpawn` (đòn 5): `VfxSpawner` trên root Player lấy một `VFX_SenkoSlash` từ pool, đặt tại chân (vị trí Rigidbody lúc dừng lướt), **không làm con của Player** → vệt chém đứng yên tại chỗ cho tới khi tan, nhiều instance sống cùng lúc. `SlashBurstDamage` trên prefab chụp lại các mục tiêu Hitbox đã trúng trong đoạn lướt và nổ `FinisherBurst` lên chúng ở frame cue — vẫn nổ kể cả khi Player Nhảy/Dash cắt ngang.
- Jump / Dash vẫn cắt ngang mọi đòn như trước.

## 4. Quy trình cập nhật art

```bash
pip install pillow
python3 Tools/ArtGen/ninja_sprites.py   # sinh PNG + JSON + preview trong Docs/
```

Rồi trong Unity: **SecretMission ▸ Setup ▸ Build Player Animations (5.1)** → tạo/cập nhật
`Assets/_Project/Animations/Player/Player_*.anim` (thời lượng từng frame + Animation Event theo manifest) và
`Player_AC.controller` (state không transition — FSM gọi `Animator.Play`). Tool cũng gắn `PlayerAnimationEvents`
cạnh `Animator` trong `Player.prefab` nếu thiếu. GUID sheet & ID frame cố định theo tên nên build lại không mất tham chiếu.

> VFX vệt chém đòn 1–4 vẫn **bake** vào sprite. Vệt chém đòn 5 đã **tách** ra `Art/VFX/VFX_SenkoSlash.png` (cùng canvas 256×192 & pivot chân với nhân vật) → prefab `Prefabs/VFX/VFX_SenkoSlash.prefab` (`SpriteFlipbook` + `SlashBurstDamage`), do cùng menu Build Player Animations (5.1) dựng và gán vào `VfxSpawner` của Player. Preview GIF trong Docs vẫn ghép VFX lên nhân vật.
