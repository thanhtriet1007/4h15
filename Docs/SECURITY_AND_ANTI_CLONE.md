# 4h15 — Kiến Trúc Bảo Mật, Chống Reverse Engineering & Chống Clone Game

Tài liệu này tổng hợp toàn bộ các lớp bảo vệ đã tích hợp sẵn trong mã nguồn **4h15 — Lộc Đời Bến Sông** cùng checklist phát hành cho **Android (Google Play AAB)**, **iOS (App Store)** và **PC / WebGL (itch.io)**.

---

## 1. Kiến Trúc 3 Tầng Tách Biệt (`.asmdef`)
- `Game4h15.Domain.asmdef` (`noEngineReferences: true`): Toàn bộ logic game, kinh tế, Xổ Số, Sổ Mơ, 15 VIP Cameo và lớp mật mã (`ProtectedValues`, `MetadataTwoLayerCipher`, `SaveCryptoCodec`) chạy độc lập không phụ thuộc UnityEngine — dễ unit test, khó mò theo MonoBehaviour.
- `Game4h15.Unity.asmdef`: Lớp hiển thị pixel UI, Safe Area mobile, âm thanh và `RuntimeIntegrityGuard`.
- `Game4h15.Editor.asmdef` (`Editor` only): Công cụ setup, verify asset và `ReleaseSecurityBuildPipeline` không bao giờ lọt vào bản build phát hành.
- `Assets/_Game/link.xml`: Giữ lại đúng các DTO cần `JsonUtility`, cho phép bật `ManagedStrippingLevel.High` để xóa sạch reflection/symbol thừa.

## 2. Biên Dịch Native IL2CPP + Tối Ưu Master + R8 Minify
- Đã cấu hình sẵn trong `ProjectSettings/ProjectSettings.asset` và menu **`4h15 → Security → 1. Apply Full IL2CPP + Anti-RE Hardening`**:
  - **Scripting Backend:** `IL2CPP` cho Android (ARM64 `.aab`), iOS và Standalone (không xuất ra file `Assembly-CSharp.dll` dạng IL dễ mở bằng dnSpy/ILSpy).
  - **C++ Compiler Configuration:** `Master` + `ManagedStrippingLevel.High` + `stripEngineCode = true`.
  - **Android R8/ProGuard:** Bật `AndroidMinifyRelease = 1`, `AndroidEnableArmv9SecurityFeatures = 1` (PAC/BTI trên chip ARMv9), kèm `Assets/Plugins/Android/proguard-user.txt` và `AndroidManifest.xml` khóa `debuggable="false"`, `allowBackup="false"`, `usesCleartextTraffic="false"`.

## 3. Mã Hóa 2 Lớp `global-metadata.dat` (Chống Il2CppDumper / Il2CppInspector)
File `global-metadata.dat` là mục tiêu số 1 của tool dump ngược IL2CPP. Dự án đã có sẵn cặp mã hóa/giải mã 2 lớp khớp nhau **100% từng byte**:
- **Lớp 1 (Xáo trộn Header 16-byte & Hoán vị Block 4KB):** XOR 16 byte đầu (`buildKey32[i] ^ (0xA7 + i * 13)`) phá hủy chữ ký `AF 1B B1 FA` của `Il2CppDumper`, sau đó hoán vị toàn bộ các block 4KB bằng Fisher-Yates xorshift64 theo khóa build 32-byte.
- **Lớp 2 (SHA-256 CTR Keystream + FNV-1a Integrity):** Mã hóa toàn bộ payload bằng dòng khóa `SHA-256(key32 || uint32 LE counter)` (counter = 1, 2, ...), đóng gói với container header **12 byte** (`0x34483135` + `OriginalLength` + mã kiểm toàn vẹn `FNV-1a`).
- **File triển khai:**
  - Build-time C#: `Assets/_Game/Scripts/Domain/Security/ProtectedValues.cs` (`MetadataTwoLayerCipher`) + `Assets/_Game/Scripts/Editor/ReleaseSecurityBuildPipeline.cs` (tự bỏ qua nếu đã mã hóa, chống double-encrypt).
  - Runtime C++: `Tools/Security/NativeMetadataDecryptor/il2cpp_metadata_layer2.h` (tích hợp sẵn FIPS 180-4 SHA-256 không cần OpenSSL/CommonCrypto).
- **Cách bật khi build Release:** Chèn 3 dòng gọi `game4h15::DecryptTwoLayerMetadata(...)` vào `MetadataLoader.cpp` của Unity IL2CPP trước dòng kiểm tra magic `0xFAB11BAF`, sau đó bấm menu `4h15 → Security → 2. Toggle 2-Layer global-metadata.dat Encryption`.

## 4. Beebyte Obfuscator + Decoy Honeypot Chống Dịch Ngược
- **Cấu hình sẵn sàng:** `Assets/Beebyte/Obfuscator/BeebyteOptions.json` (bật `obfuscateStrings`, `injectFakeCode` 35%, giữ an toàn các DTO `SavePayload`/`SurvivalStats`/`MetaProfile`). Khi mua & import gói Beebyte từ Asset Store, chỉ cần nạp file cấu hình này.
- **Lớp mồi nhử (Honeypot):** `Assets/_Game/Scripts/Domain/Security/DecoyAntiReverseTraps.cs` cài sẵn các class/hàm giả mạo có tên cực kỳ hấp dẫn với hacker (`CheatEconomyManager`, `DebugUnlockAllEndings`, `PlaintextPrizeOverride`). Nếu ai dùng Frida/hook gọi vào, `SecurityTamperBus` lập tức đánh dấu phiên bị can thiệp.

## 5. Bảo Vệ RAM & Save Mã Hóa AES-256-CBC + HMAC-SHA256
- **Anti-Memory-Scan (`ProtectedLong` / `ProtectedInt`):** `SurvivalStats` duy trì bản sao ẩn được XOR xoay vòng kèm prime checksum cho `Money`, `TotalDebtRemaining`, `LoanSharkDebt`, `PoliceHeat`, `Karma`, `MarketShare`. Dùng Cheat Engine / GameGuardian sửa thẳng RAM sẽ bị phát hiện ngay khi giao dịch.
- **Save File mã hóa + xác thực (Encrypt-then-MAC):** `UnitySaveBridge` lưu file nguyên tử (`.tmp` → `.bak` → rename) với phong bì `4H15SEC1:` dùng **AES-256-CBC + HMAC-SHA256** ràng buộc salt thiết bị, chia khóa thành nhiều shard XOR. Tương thích ngược đọc file save JSON cũ 1 lần rồi tự nâng cấp mã hóa.
- **Chống Save-Scum buổi sáng:** `BeginDay()` khóa seed RNG theo công thức `Hash(RunSeed, CurrentDay, AscensionLevel)` nên load lại đầu ngày không đổi được thời tiết, điềm nhang hay khay vé.

## 6. Android PairIP & Anti-Frida / iOS FairPlay & Anti-Tamper
### Android (`Assets/Plugins/Android/AntiFridaGuard.java` + Google Play PairIP)
1. **Runtime RASP (`AntiFridaGuard.java` + `RuntimeIntegrityGuard.cs`):**
   - Kiểm tra `Debug.isDebuggerConnected()`, `TracerPid` trong `/proc/self/status`.
   - Quét `/proc/self/maps` chặn `frida`, `gadget`, `gum-js-loop`, `xposed`, `lsposed`, `substrate`, `magisk`, `zygisk`.
   - Kiểm tra port mặc định Frida (`127.0.0.1:27042`, `27043`).
   - Đối chiếu SHA-256 chữ ký APK (`EXPECTED_RELEASE_CERT_SHA256`) chống đóng gói lại APK crack.
2. **Google Play App Protection (PairIP):**
   - Khi upload file `.aab` lên Google Play Console → vào **Release → App Integrity → Play App Signing & Automatic Integrity Protection** bật **PairIP** (Google tự bọc lớp `com.pairip.*` chống repackage/Frida). File `proguard-user.txt` đã giữ sẵn rule `-keep class com.pairip.** { *; }`.

### iOS (`Assets/Plugins/iOS/FairPlayAntiFrida.mm` + Apple FairPlay DRM)
1. **`PT_DENY_ATTACH` động qua `dlsym("ptrace")`:** Chặn gắn debugger LLDB/Frida mà không bị Apple App Store reject static symbol.
2. **`sysctl(P_TRACED)` + `_dyld_image_name`:** Phát hiện `FridaGadget`, `CydiaSubstrate`, `Substitute`, `libhooker`, `iGameGod`.
3. **Kiểm tra Apple FairPlay DRM (`LC_ENCRYPTION_INFO_64`):** Xác minh cờ `cryptid != 0` trên bản App Store (chỉ kích hoạt khi không có `embedded.mobileprovision` để không cản TestFlight/Dev), phát hiện ngay file `.ipa` bị dump giải mã lậu bằng Clutch/frida-ios-dump.

## 7. Checklist Chống Clone & Pháp Lý Khi Publish
1. Chuyển repository GitHub sang **Private** trước ngày phát hành thương mại chính thức (hoặc tách nhánh phát hành riêng).
2. Điền mã SHA-256 chứng chỉ Play App Signing vào `EXPECTED_RELEASE_CERT_SHA256` trong `AntiFridaGuard.java`.
3. Upload bản Android `.aab` bật **Google Play Automatic Integrity Protection (PairIP)**; bản iOS bật Strip Symbols (`DEPLOYMENT_POSTPROCESSING=YES`) và upload dSYM riêng lên Crashlytics/Xcode Organizer.
4. Đăng ký quyền tác giả phần mềm & bộ pixel art/nhân vật tại Cục Bản quyền tác giả (hoặc ghi dấu timestamp git + itch.io release).
