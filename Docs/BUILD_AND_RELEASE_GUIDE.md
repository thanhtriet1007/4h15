# 4h15 — Build & Release Guide (Unity 6 · Mobile Android/iOS · itch.io WebGL)

## 1. Mở Project Trong Unity
1. Cài **Unity 6 LTS (`6000.0.32f1` trở lên)** hoặc **Unity 6.x** qua Unity Hub (kèm các module **Android Build Support** và **WebGL Build Support**).
2. Chọn **Add → Add project from disk** → trỏ tới thư mục gốc repo `4h15`.
3. Đợi Unity import packages (`URP 2D`, `Input System`, `uGUI`, `2D Pixel Perfect`) và chạy tự động `ProjectSetupTool`.
4. Mở scene `Assets/_Game/Scenes/Main.unity` → nhấn **Play** để chơi ngay lập tức!
   - *(Ghi chú: `GameBootstrap` có cơ chế tự khởi tạo an toàn và tự dựng toàn bộ hệ thống UI, Audio, Pixel Art, Save/Load, nên bạn có thể test ngay mà không cần nối tay từng reference!)*
5. Nếu muốn chạy lại cấu hình Sprite Pixel Art hoặc kiểm tra dữ liệu: trên thanh menu chọn **`4h15 → Configure All Pixel Art Sprites`** hoặc **`4h15 → Verify Project Assets`**.

---

## 2. Build Lên itch.io (WebGL — Chơi Trực Tiếp Trên Trình Duyệt)
1. `File → Build Profiles → Web (WebGL) → Switch Platform`.
2. Vào `Project Settings → Player → Web`:
   - **Resolution:** `960 × 540` (giữ nguyên tỉ lệ 16:9).
   - **Compression Format:** `Gzip` (hoặc `Disabled` nếu itch.io báo lỗi decompression trên trình duyệt cũ; bật `Decompression Fallback`!).
   - **Template:** Minimal hoặc Default Responsive.
3. Chọn **Build** vào thư mục `Builds/WebGL/`.
4. Nén toàn bộ nội dung bên trong thư mục `Builds/WebGL/` thành file **`4h15-webgl.zip`** (file `index.html` phải nằm ngay ở thư mục gốc của file zip).
5. Trên **itch.io**:
   - Tạo project mới tên **4h15** → Kind of project: **HTML**.
   - Upload `4h15-webgl.zip` → tích chọn **"This file will be played in the browser"**.
   - Viewport dimensions: **`960 × 540`**, bật **Fullscreen button** & **Mobile friendly**.
   - Dùng `Docs/Art/cover_4h15_banner.png` làm Cover Image và `Docs/Art/icon_4h15.png` làm Thumbnail.

---

## 3. Build Lên Mobile (Android APK / AAB & iOS)
1. `File → Build Profiles → Android → Switch Platform`.
2. Vào `Project Settings → Player → Android`:
   - **Default Orientation:** `Landscape Left` + `Landscape Right` (Auto Rotation Landscape).
   - **Package Name:** `com.studio4h15.mekonglottery`
   - **Minimum API Level:** Android 8.0 (API 26) · **Target API Level:** Automatic (highest installed).
   - **Scripting Backend:** `IL2CPP` · **Target Architectures:** tích `ARM64` (bắt buộc cho Google Play).
   - **Graphics APIs:** OpenGLES3 / Vulkan.
   - **Icon:** Gán `Assets/Resources/Sprites/UI/app_icon.png`.
3. Chế độ Save: Game tự dùng `Application.persistentDataPath` trên Android/iOS/PC và tự chuyển sang `PlayerPrefs` trên WebGL.
4. **Checklist Google Play / App Store:**
   - Chọn nhãn độ tuổi IARC: **Simulated Gambling (16+)** (hoặc tương đương), xác nhận **không có nạp tiền thật để đánh bạc/rút tiền**.
   - Màn hình khởi động đã tích hợp sẵn **Disclaimer hư cấu** rõ ràng.
   - Khuyến nghị mô hình phát hành: **Miễn phí Demo 7 ngày** trên itch.io / Android APK để gom cộng đồng & streamer, bản Full 30 ngày bán Premium hoặc 1 lần mở khóa không quảng cáo.

---

## 4. Chạy Kiểm Thử Tự Động Không Cần Mở Unity (`.NET CLI`)
Toàn bộ lõi logic game (kinh tế, vé số, soi vé giả, 15 khách VIP parody, lô đề, tráo vé, công an ập vô, tâm linh, mật mã bảo mật & cả 8 kết cục) được tách sạch và kiểm chứng tự động bằng `.NET`:

```powershell
# Kiểm tra biên dịch cả Core Domain, Unity Presentation lẫn Editor Scripts
dotnet build Tools/Verification/UnityCompileCheck/UnityCompileCheck.csproj

# Chạy toàn bộ 36 Unit Test & Mô phỏng 30–60 ngày cho cả 8 Kết Cục
dotnet run --project Tools/Verification/Game4h15.Tests/Game4h15.Tests.csproj
```
