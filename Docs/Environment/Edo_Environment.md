# Môi trường Edo — Tileset địa hình & Nền parallax

> Nguồn art: `Tools/ArtGen/edo_environment.py` (procedural, chạy lại là build lại toàn bộ).
> Asset: `Assets/_Project/Art/Environment/Tilesets/Tileset_<Name>.png` (tile 16×16, cắt sẵn `Tileset_<Name>_00…`) và
> `Assets/_Project/Art/Environment/Backgrounds/BG_<Layer>.png` (rộng 480 px, nối liền ngang) · PPU 16 · Point · không nén.
> Manifest `Art/Environment/Environment_Edo.json`: rule láng giềng của từng tile + hệ số parallax từng lớp.

![Demo](img/Edo_Environment_Demo.png)

*Ảnh ghép thử ở độ phân giải gốc 480×270 (phóng ×3): ninja đứng trên đất cỏ, mái kawara và ván gỗ, tường ishigaki bên phải.*

## 1. Tileset địa hình (RuleTile tự nối)

| Tileset | Dùng cho | Tilemap / Layer | Ghi chú |
|---|---|---|---|
| `Earth` | Đất rừng tre, làng: mặt rêu cỏ, đất nâu lẫn sỏi | `Tilemap_Ground` / `Ground` | 3 biến thể tile đặc (Random) |
| `Ishigaki` | Tường đá thành, nền lâu đài | `Tilemap_Ground` / `Ground` | Đỉnh lát đá phẳng, biến thể rêu / nứt |
| `Kawara` | Mái ngói — chạy nhảy trên mái nhà | `Tilemap_Ground` / `Ground` | Nóc munagawara, mép hiên có đầu ngói tròn |
| `WoodPlatform` | Ván gỗ một chiều (nhảy xuyên từ dưới lên) | `Tilemap_OneWayPlatform` / `OneWayPlatform` | Chỉ xét láng giềng trái/phải |

Ba tileset địa hình dùng bộ **blob 47**: mỗi tile ứng với một tổ hợp 8 ô láng giềng (góc chéo chỉ tính khi hai cạnh kề đều liền),
nên vẽ hình gì cũng nối khớp — bậc thang, hố, cột, góc lõm. Collider của mọi tile là **Grid** (ô vuông đầy) → mặt đất phẳng,
không vấp vào ngọn cỏ; `CompositeCollider2D` trên tilemap gộp thành khối liền.

| Earth | Ishigaki | Kawara | WoodPlatform |
|---|---|---|---|
| ![](img/Tileset_Earth_Reference.png) | ![](img/Tileset_Ishigaki_Reference.png) | ![](img/Tileset_Kawara_Reference.png) | ![](img/Tileset_WoodPlatform_Reference.png) |

Vẽ đè thủ công: giữ nguyên vị trí ô 16×16 trong sheet (mỗi ô có viền đệm 1 px lặp pixel mép — chống hở khe khi render).

## 2. Nền parallax (đêm trăng)

![Layers](img/Edo_Background_Layers.png)

| Lớp (sau → trước) | Nội dung | Hệ số X / Y | Ghi chú |
|---|---|---|---|
| `BG_Sky_Moon` | Trời đêm chuyển màu dither, sao, trăng tròn | 1 / 1 | Dính theo camera |
| `BG_Clouds` | Dải mây mỏng, một dải vắt ngang trăng | 0.95 / 0.97 | Trôi chậm 0.12 unit/s |
| `BG_Mountains` | Núi Phú Sĩ phủ tuyết, dãy núi xa, sương chân núi | 0.9 / 0.94 | |
| `BG_CastleSilhouette` | Tenshu 3 tầng trên đồi, thông matsu, phố machiya có đèn lồng | 0.75 / 0.86 | |
| `BG_Bamboo` | Khóm tre gần, tông tối | 0.5 / 0.72 | Tắt ở màn trong lâu đài |

Hệ số 1 = đi cùng camera (xa vô tận), 0 = đứng yên như địa hình. Lớp núi/thành/tre cao 360 px (90 px dư ở đáy) để không lộ khe
khi camera đi xuống. `ParallaxLayer` (`Scripts/Gameplay/Level/`) dời lớp từng bước đúng 480 px nên lặp ngang vô hạn.

## 3. Props — hokora (checkpoint)

![Hokora](img/Prop_Hokora_Preview.png)

`python3 Tools/ArtGen/edo_props.py` sinh `Art/Environment/Props/Prop_Hokora.png` (thân đền) và `Prop_Hokora_Lantern.png`
(2 đèn lồng chōchin giấy trắng), cùng canvas 40×48 px (2.5 × 3 unit), pivot đáy giữa. Dùng lại bảng màu của tileset:
bệ đá `Ishigaki`, mái ngói `Kawara`, gỗ tối dưới trăng, viền chung với ninja; ánh trăng sáng từ phía phải.
Trong khoang thờ có gương thần, trước cửa lưới kōshi treo dây shimenawa và giấy shide.

Đèn lồng là sprite riêng vì `Checkpoint` tô màu nó (trái: chưa kích hoạt, phải: đã kích hoạt — màu lấy đúng từ `Checkpoint.cs`).
**SecretMission ▸ Level ▸ Build Stage 01** tự dùng hai sprite này (con `Shrine` + `Lantern` của mỗi `Checkpoint_Hokora_XX`);
thiếu PNG thì quay về khối greybox cũ.

### Đèn chōchin, đèn đá tōrō, cổng torii (Phase 5.3 / 5.5)

![Đèn + torii](img/Prop_Lights_Preview.png)

Cùng script sinh `Prop_Chochin.png` (12×22, giấy đỏ son đang cháy, mon mực giữa — pivot **trên** giữa để treo dưới mái/sàn),
`Prop_Toro.png` (18×32, đèn đá kiểu kasuga: bệ – trụ – đài – ô lửa – mái cong – ngọc hōju, pivot đáy) và
`Prop_Torii.png` (72×72, son đỏ, xà kasagi phủ đen vểnh hai đầu, biển gakuzuka giữa; lòng cổng 40 px ⊇ trigger cổng ra).
Phần lửa vẽ sẵn màu ấm; ánh sáng thật là **Light2D** do `StageLayoutBuilder` gắn (ký hiệu `c` / `t` trong layout),
chập chờn bằng `LanternFlicker`. Quầng sáng trong preview layout chỉ là mô phỏng.

## 4. Dựng trong Unity

1. **SecretMission ▸ Setup ▸ Build Edo Tiles + Palette (5.2)** → `Tilesets/Tiles/RuleTile_<Name>.asset` + `Tilesets/Palette_Edo.prefab`.
   Mở **Window ▸ 2D ▸ Tile Palette**, chọn `Palette_Edo`, vẽ lên `Tilemap_Ground` (ván gỗ lên `Tilemap_OneWayPlatform`).
2. **SecretMission ▸ Setup ▸ Add Edo Background + Terrain To Scene (5.3)** (scene đang mở) → `--- ENVIRONMENT ---/Parallax/BG_*`
   (Sprite-Unlit, Sorting Layer `Background`). Nếu `Tilemap_Ground` còn trống: vẽ địa hình mẫu, tạo `Tilemap_OneWayPlatform`
   (PlatformEffector2D) và tắt `Greybox_Floor`.
3. Chạy lại cả hai menu sau khi build lại art → asset cập nhật tại chỗ.
