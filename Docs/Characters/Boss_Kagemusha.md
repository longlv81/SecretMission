# Kagemusha — Kẻ thế thân

Thiết kế boss cho màn đấu sau **Stage 02 — Bamboo Forest**. Cơ sở bối cảnh là `develop` tại `da35f3b`: Stage 02 là màn Purge, kết thúc ở cổng torii sau ngôi chùa có trại lính. Đề xuất trận boss ở **sân trong sau torii**, nền đá tối, rừng tre và đèn đá phía sau; đây là hướng thiết kế, chưa tạo scene hoặc nối Next Level.

![Kagemusha — sprite concept Idle](../../Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha/Boss_Kagemusha_Idle_PixelArt.png)

[Tải PNG nền trong suốt](../../Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha/Boss_Kagemusha_Idle_PixelArt.png)

Bản hiện tại đã chuyển sang pixel art với cụm pixel lớn, mảng giáp và nếp vải giản lược. Giữ nguyên mặt nạ, maedate, gia huy, tư thế và cách cầm kiếm. Ảnh concept chi tiết ban đầu vẫn được giữ trong `Boss_Kagemusha_Idle_Concept.png`.

## Ngoại hình

Kagemusha (影武者) là một **võ tướng đóng thế lãnh chúa**. Hắn giữ phong thái điềm tĩnh như đang diễn một vai đã tập thuộc; mặt nạ và gia huy đôi báo trước chủ đề thật–giả. Vẫn là hình người, cao khoảng 3 units tính cả mũ, lớn hơn samurai thường (~2.3 units).

- **Dáng:** vai giáp rộng, chân trụ vững, đầu nhìn phải, trường kiếm hạ thấp về phía trước. Phần thân và kiếm tách rõ ở cỡ gameplay.
- **Mặt nạ:** ngà nhạt, khe mắt tối và một vết rạn chéo; tạo điểm nhận diện sáng trên nền rừng tre tối.
- **Kabuto:** giáp chàm đen với maedate vàng cũ hình hai nửa mặt trời lệch nhau. Không dùng nón jingasa hoặc cờ sashimono của đội giáo.
- **Giáp:** phiến chàm đen, dây buộc đỏ rượu, viền vàng tiết chế; gia huy hai hình thoi chồng nhau trên ngực.
- **Trang phục:** jinbaori đỏ sẫm xẻ đôi ngắn, hakama xanh đá, giáp ống chân và băng kem. Áo giữ gần thân để không che vũ khí hoặc chân trụ.
- **Vũ khí:** ōdachi cong nhẹ, cầm hai tay sau tsuba; wakizashi trong vỏ ở hông xa. Kiếm dài là khác biệt chính về tầm với so với Samurai thường.

| Vai trò màu | Màu định hướng |
|---|---|
| Viền / giáp sâu | `#171725` |
| Vải / phản sáng giáp | `#454C68` |
| Áo / dây buộc | `#73313F` |
| Viền / gia huy | `#B59352` |
| Mặt nạ / băng chân | `#E1D8C5` |
| Lưỡi kiếm | `#BAC1D1` |

Bảng trên là định hướng art, không phải tuyên bố ảnh nguồn đã được lượng tử hóa về đúng sáu màu.

## Bộ chiêu ba phase

Đã có bộ sprite/animation và dữ liệu tích hợp: [hướng dẫn moveset](Kagemusha_Moveset.md), [preview tương tác](Kagemusha_Moveset_Preview.html).

- **Phase 1:** combo nặng 3 nhát, báo hiệu dài; dash xuyên nhát quét thứ ba. Lunge hụt để lộ 1.6 giây phản công.
- **Phase 2, dưới 50% HP:** ném bom khói, gọi 2–3 thế thân. Các thân hình dùng đúng cùng sprite, tint và đồng hồ animation; **chỉ bản thật có bóng trên sàn**. Không dùng màu, gia huy hay mặt nạ khác để phân biệt. Một hit làm bóng giả tan.
- **Phase 3, dưới 20% HP:** giáp và mũ vỡ, còn mặt nạ ngà, tóc buộc, áo chàm, đai đỏ và ōdachi. Combo nhanh hơn, thêm tụ lực rồi chém rộng ba lần và phóng kiếm gió; cần lên chỗ bám/đường thoát cao. Đèn lồng giấy cảnh báo rồi rơi lửa. Dọn decoy khi vào phase này để giữ khả năng đọc đòn.

## Animation và phạm vi bàn giao

39 clip nhân vật (25 thân, 14 hiệu ứng), 168 frame-slot. Phase 1–2 có đi bộ và nhảy–giậm; phase 3 có đi bộ, chạy và dịch chuyển bằng khói. Các đòn kiếm thường còn 5–6 frame thân với ba pose tấn công chính, nhả kiếm 50–80 ms; bốn loại vệt nodachi diễn tả hướng chém và tan trong 140–200 ms. Chiêu Tempest Barrage dùng 13 frame thân, aura tụ lực và 3 kiếm gió. Idle chỉ một pose tĩnh. Đèn lồng và lửa tách thành 5 clip / 10 frame-slot của môi trường, không thuộc sprite/Animator/preview boss.

Frame animation **416×272 RGBA, PPU 48**, pivot chân `(0.5, 0.05882353)`, Point, không nén, không mipmap. Canvas có lề cho kiếm vung qua nền nhưng gốc chân không đổi. Atlas tạo bằng công cụ ảnh; exporter cắt, căn gót chân và đóng gói. Hai controller cho thân/FX nhân vật và một controller đấu trường riêng, Animation Events, JSON, GIF và preview HTML đi kèm. Chưa có boss AI, prefab hoặc scene đấu trường; chưa chạy import/playtest trong Unity Editor.

Hai ảnh concept vẫn giữ nguyên để tham chiếu thiết kế: `Boss_Kagemusha_Idle_Concept.png` và bản pixel art `Boss_Kagemusha_Idle_PixelArt.png`. Bản concept pixel art **1536×1024**, Sprite Single, PPU 336, pivot `(0.37141927, 0.00878906)`; không dùng cấu hình concept này để thay metadata của bộ animation.

Nhánh làm việc: `feature/boss-kagemusha-design`.
