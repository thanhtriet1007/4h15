<p align="center">
  <img src="Docs/Art/cover_4h15_banner.png" alt="4h15 — Lộc Đời Bến Sông Banner" width="840"/>
</p>

<h1 align="center">4h15 — Lộc Đời Bến Sông</h1>

<p align="center">
  <b>Game Giả Lập Trông Quầy Vé Số 2D Pixel Art · Dân Gian Miền Tây × Hiện Thực Đời Thường</b><br/>
  Phát triển bằng <b>Unity 6.7 LTS (URP 2D + IL2CPP)</b> · Nền tảng <b>Mobile (Android / iOS)</b> &amp; <b>itch.io (WebGL / PC)</b><br/>
  🌐 <a href="README.md">English Version (README.md)</a> · <b>Tiếng Việt</b> · <i>Hỗ trợ đổi ngôn ngữ VI / EN trực tiếp trong game!</i>
</p>

<p align="center">
  <img src="Docs/Art/icon_4h15.png" alt="4h15 App Icon" width="140"/>
</p>

---

## Giới Thiệu
**4h15** là tựa game giả lập trông sạp vé số gỗ ven bến đò **miền Tây sông nước** kết hợp **tâm linh Á Đông** và **hiện thực "đời" trần trụi** (*Papers, Please* × *Strange Horticulture* × *văn hóa Nam Bộ*). Bạn phải xoay xở trả món nợ **25.000.000 đ** trong **30 ngày**, cạnh tranh thị phần với **Sạp Bà Sáu Mập**, né **Vỏ lãi Công An** và giữ **Vía sạp Ông Địa**.

> **Lưu ý:** Toàn bộ đài xổ số, nhân vật và 15 khách VIP parody đều là mô phỏng hư cấu. Game **không** có giao dịch đánh bạc bằng tiền thật.

## Điểm Nổi Bật
- **Song ngữ trực tiếp (`VI` / `EN`):** Đổi ngay giữa Tiếng Việt và Tiếng Anh từ Màn hình chính hoặc Menu Tạm dừng.
- **Sổ Mơ 30 mục · Thối tiền lẻ thực tế · Radio 16:15 đọc đủ 9 giải · Soi Kính Lúp 2× & Đèn UV** bắt 6 loại vé giả và tờ 500 ngàn giả.
- **15 Khách VIP Parody Bắt Trend** (15 chân dung pixel 72×84 riêng, 100% an toàn pháp lý, Sổ Lưu Bút 15/15 trong Tủ Kỷ Vật).
- **5 Tuyến truyện dài kỳ · 15 Vía Quán Roguelite · 8 Kết Cục · Endless tới Ngày 60 · Thử Thách Ngày (`UTC+7`) + nút Sao Chép Kết Quả.**
- **Bảo mật chống dịch ngược & chống clone:** 3 tầng `.asmdef`, IL2CPP Master, mã hóa 2 lớp `global-metadata.dat`, Beebyte + Honeypots, RAM shadow mirror, Save AES-256-CBC + HMAC-SHA256, Android PairIP/Anti-Frida và iOS FairPlay. Chi tiết tại [Docs/SECURITY_AND_ANTI_CLONE.md](Docs/SECURITY_AND_ANTI_CLONE.md).

## Kiểm Thử Nhanh (`.NET CLI`)
```powershell
dotnet build Tools/Verification/UnityCompileCheck/UnityCompileCheck.csproj
dotnet run --project Tools/Verification/Game4h15.Tests/Game4h15.Tests.csproj
```
