# 4h15 — Art Direction, Palette & Audio Specification

## 1. Triết Lý Mỹ Thuật (Visual Pillars)
- **Độ phân giải gốc Pixel Art:** `480 × 270` (16:9 chuẩn pixel-perfect, integer scale lên 960×540 / 1440×810 / 1920×1080).
- **Filter:** `Point (No Filter)`, `Compression: None`, `MipMaps: Off`, `Pixels Per Unit: 16`.
- **Phong cách:** Hi-bit Indie Pixel Art (gợi nhớ *Papers, Please*, *Coffee Talk*, *A Space for the Unbound*) kết hợp màu sắc **Á Đông – Nam Bộ sông nước**.

## 2. Bảng Màu Chuẩn "Phù Sa & Hoàng Hôn 4h15" (Mekong 32 Palette)
| Nhóm màu | Mã Hex chính | Công dụng |
| :--- | :--- | :--- |
| **Gỗ & Quầy Xưa** | `#1A120E`, `#2E1E16`, `#4A3022`, `#734B34`, `#A37250` | Vách gỗ, mặt quầy, khung cửa, kệ vé |
| **Đỏ Son & Vàng Kim Á Đông** | `#7A1216`, `#B81D24`, `#E83B3B`, `#D49B27`, `#FFD55A` | Bàn thờ Ông Địa, biển hiệu, lịch bloc, tàn nhang |
| **Sông Phù Sa & Lục Bình** | `#1E2F2E`, `#2D4A43`, `#486B5A`, `#6B8E55`, `#8E6CA8` | Nước sông miền Tây, rừng bần, lục bình nở hoa tím |
| **Hoàng Hôn 16h15** | `#4A2038`, `#8F3237`, `#D96236`, `#F4A24E`, `#FFE394` | Bầu trời & phản chiếu mặt nước giờ vàng xổ số |
| **Giấy Vé & Sổ Cũ** | `#F2E5C6`, `#DEC89A`, `#BFA273`, `#3B2E26` | Giấy vé số, trang Sổ Mơ, sổ lô đề kẻ ô |
| **Tâm Linh / UV / Cảnh Báo** | `#0D1B1E`, `#184D47`, `#3EE8B5`, `#9D4EDD`, `#FF2A54` | Sương Ghe Ma, đèn UV soi giả, còi báo Công An |

## 3. Danh Mục Assets Đã Tạo (100% Trong `Assets/Resources/`)
- **Key Art (`Docs/Art/`):** Banner 16:9 & App Icon 1:1 cho itch.io / Mobile Store.
- **Backgrounds (`Resources/Sprites/Backgrounds/`):** 4 khung cảnh bến sông theo thời gian (`bg_morning`, `bg_noon`, `bg_sunset_415`, `bg_night_occult`) + lớp nước động + mưa rào + xuồng tam bản + vỏ lãi Công An + Ghe Ma.
- **Kiosk & Props (`Resources/Sprites/Props/`):** Mặt quầy gỗ, bàn thờ Ông Địa (4 trạng thái: thường, lộc cuốn tàn, tắt đèn cảnh báo, nứt/ám nghiệp), Radio 16:15, Lịch bloc, Kính lúp, Đèn UV, Dao lam, Hồ dán, Sổ Mơ, Sổ Lô Đề, Tờ Vé Số (6 màu theo 6 đài), Tiền Việt, **Tiền 500k thật & Tiền Giả 500k**, Tiền Âm Phủ, **Nhẫn Cưới 18K**, **Bàn Tay Kẻ Trộm Dàn Cảnh**, **Đèn Dầu Hột Vịt (Cúp Điện)**, **Báo Tin Xóm Sông**, **Bùa Vía Quán**.
- **Characters (`Resources/Sprites/NPC/`):** 10 chân dung Pixel Art riêng biệt + biến thể khách thường (Cô Ba, Thằng Tí, Chú Sáu, Bảy Dao Lam, Trung Úy Hùng, Công An Chìm, Ông Tư, Anh Hai Bến Phà, Ghe Ma, Khách Miền Tây).
- **Audio (`Resources/Audio/`):**
  - Ambient: `amb_river_day.wav`, `amb_rain_tinroof.wav`, `amb_occult_night.wav`
  - Music & Radio: `bgm_mekong_pentatonic.wav`, `jingle_radio_1615.wav`
  - SFX: 13 hiệu ứng thao tác tay & sự kiện (`paper`, `money`, `incense`, `drawer_open`, `drawer_slam`, `razor`, `siren`, `win`, `lose`, `ghost`, `click`, `calendar`, `stamp`).
