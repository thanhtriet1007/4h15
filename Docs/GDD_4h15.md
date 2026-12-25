# Game Design Document (v1 — Solo Dev Edition)
**Working Title:** *Lộc Đời Bến Sông* / *Chiều 4 Giờ 15 (4:15 PM: Mekong Fortune)*  
**Thể loại:** 2D Tactile Desk-Sim × Đạo Đức Sinh Tồn (Gritty Life-Sim) × Tâm Linh Á Đông  
**Đồ họa:** Pixel Art (khuyên dùng cho solo) hoặc 2D Vẽ Tay  
**Nền tảng:** Mobile (Android/iOS) + itch.io (WebGL / Windows)  
**Engine:** Unity (URP 2D)

---

## 1. Xương Sống Ý Tưởng: "Sống Thật Hay Sống Lỗi Bên Bến Sông?"

> [!IMPORTANT]
> **Ý tưởng cốt lõi:** Sự giao thoa giữa **cái "đời" trần trụi** (cơm áo, nợ nần, mánh khóe, tội phạm, công an) và **tâm linh Á Đông** (*"Có thờ có thiêng, có kiêng có lành"*, *"Của thiên trả địa"*). Bạn không bị ép làm người tốt hay kẻ xấu — chính **áp lực sinh tồn** sẽ thử thách lương tâm của bạn mỗi ngày!

### Tiền đề (Premise — Động lực sinh tồn kiểu *Papers, Please*)
- Bạn quay về tiếp quản **quầy vé số ven bến đò** của gia đình sau khi ba đổ bệnh / gia đình gánh một **món nợ lớn** phải trả góp theo từng tuần trong **30 ngày**.
- **Bài toán đạo đức thực tế:**
  - Nếu làm ăn **100% lương thiện** (chỉ ăn hoa hồng vé kiến thiết, tử tế với người bán dạo, không tráo vé, không ghi đề): **Rất chật vật**, phải cực kỳ tinh ý giải Sổ Mơ, bắt vé giả chuẩn, biết tính toán ôm vé khéo và dựa vào lộc/uy tín tích lũy mới kịp trả nợ.
  - Nếu **dấn thân vào mặt tối** (quỵt người bán dạo, mở sổ lô đề ngầm, tráo vé khách trúng giải, tham gia đường dây cạo sửa vé giả): **Tiền vô cực nhanh**, trả nợ nhẹ tênh — nhưng kéo theo **2 cái giá cực đắt**: **Pháp luật & Giang hồ (Heat)** và **Nghiệp Báo / Vía Quán (Tâm linh Á Đông)**.

### Tam Giác Sinh Tồn (The 3-Axis Survival System)

```mermaid
flowchart TD
    P["Người Chơi\nQuầy Vé Bến Đò"] --> M["TIỀN & NỢ\nTrả góp định kỳ 7 ngày\nVốn nhập vé & chung đề"]
    P --> H["ĐỘ NÓNG PHÁP LUẬT (HEAT)\nCông an chìm, Mật báo\nVỏ lãi ập vô kiểm tra"]
    P --> K["NGHIỆP & VÍA QUÁN (KARMA)\nLòng dân bến sông\nBàn thờ Ông Địa & Cõi Âm"]

    M -- "Áp lực nợ nần\ndụ dỗ làm liều" --> H
    H -- "Đút lót / Bị phạt\nlàm hao hụt vốn" --> M
    K -- "Nghiệp nặng kéo\nLộc Âm & Ghe Ma tới" --> M
    K -- "Dân oán giận\nsẽ đi báo Công An" --> H
```

---

## 2. Hệ Thống "Cái Đời" — Từ Lương Thiện Đến Đường Dây Ngầm

Mọi yếu tố đời thực đều được thiết kế thành **cơ chế tương tác trực tiếp bằng tay** (không chỉ là chọn chữ A/B nhàm chán):

### 2.1. Quan Hệ Với Người Bán Dạo (Thương Người Hay Ăn Chặn?)
Mỗi sáng có 3–4 người bán dạo quen ghé lấy vé (VD: **Cô Ba** lớn tuổi đau chân, **Thằng Tí** nghỉ học phụ mẹ, **Chú Sáu** đi xuồng bán dọc sông).
- **Lối sống Đẹp (Tích cực):** Cho ứng vé không cần cọc, nhận lại hết vé ế những chiều mưa tầm tã, chia hoa hồng đầy đủ.
  - *Lợi ích:* Họ thương bạn, hay **chạy báo tin trước khi Công An tới**, mách nhỏ về mấy gã chuyên đi lừa vé giả, và giữ uy tín cho quầy.
- **Lối sống Lỗi (Tiêu cực):**
  - **Cắt xén / Ép ôm vé ế:** Trừ thẳng tiền vé ế vào tiền công của họ, ăn bớt vài ngàn mỗi xấp.
  - **Quỵt tiền trắng trợn:** Hôm nào họ gom được cục tiền lớn đưa bạn giữ/ứng vé mới, bạn giở trò ghi khống sổ nợ để **quỵt luôn**!
  - **Đẩy đi làm "tốt thí":** Trộn vé giả vào xấp vé của họ hoặc sai họ đi đổi vé cạo sửa hộ mình.
  - *Hệ quả:* Lời ngay lập tức, nhưng **Karma tụt thê thảm**, người bán dạo bỏ đi hoặc tố giác với công an xã; thậm chí có biến cố đau lòng khiến dân làng quay lưng & oán khí bám vào quầy!

### 2.2. Ghi Thêm Lô Đề Ngầm Dưới Gầm Bàn (Underground Betting)
Mở khóa từ **Ngày 3–4** khi một gã khách quen nháy mắt thì thầm: *"Quầy có nhận ghi thêm vài điểm bao lô không chủ quán?"*
- **Thao tác:** Kéo ngăn kéo **"Gầm Bàn"** lên → lấy **cuốn sổ phơi ghi đề**. Chọn đài, gõ/chọn 2 số đuôi, nhập tiền xác (VD: Bao lô 10k, Đầu đuôi 50k).
- **Cái "đời" siêu căng:**
  - **Ăn đậm khi khách trật:** 16h15 xổ không có số đó → bạn đút túi trọn tiền xác!
  - **Bể hụi / Cháy túi khi khách nổ lớn:** Lỡ chiều đó con số khách đánh về **2–3 nháy hoặc ngay Giải Độc Đắc**, bạn buộc phải móc tiền túi chung thưởng! Không đủ tiền chung → phải **vay nóng "Anh Hai Bến Phà"** (giang hồ lãi cắt cổ) hoặc bị đập quầy / bỏ trốn!
  - **Cảnh sát mật gài bẫy:** Khi `Heat` tăng, sẽ có **công an chìm giả làm khách vãng lai** ghé hỏi ghi đề. Dấu hiệu nhận biết nằm ở chi tiết đời thường: *nói giọng lạ không rành tiếng lóng miền Tây, mắt đảo liên tục nhìn xuống gầm bàn, hỏi mua rất gắt hoặc không mang tiền lẻ*. Nhận nhầm mà lôi sổ ra ghi → **Bị bắt quả tang tại trận!**

### 2.3. Công An Ập Vô Kiểm Tra Đột Xuất (Police Raid Mini-Game!)
Khi `Heat` đạt ngưỡng (hoặc bị ai đó mật báo), **sự kiện Truy Quét** sẽ nổ ra bất ngờ giữa ca bán!
- **Tín hiệu báo động (5–8 giây vàng):**
  - Nhìn ra cửa sổ bến sông thấy **xuồng máy/vỏ lãi Công An xã** rẽ nước chạy thẳng vô cầu tàu, HOẶC thằng Tí đạp xe ngang hét lớn: *"Chủ quầy ơi, mấy ổng tới!!"*
- **Thao tác sinh tử bằng tay:**
  1. Vuốt đóng **cuốn sổ lô đề** và nhét vào **khe rỗng sau bàn thờ Ông Địa** (hoặc vò tờ phơi ném thẳng vào **xô nước rửa tay** cho nhòe mực!).
  2. Gom **dao lam, keo dán, vé giả** quăng vô hộc khóa bí mật.
  3. Đóng sập ngăn kéo gầm bàn, quay lại tư thế ngồi bán vé kiến thiết hiền lành!
- **Đối chất tại quầy:**
  - Cán bộ sẽ hỏi 2–3 câu và **ngó nghiêng kiểm tra 1–2 vị trí**.
  - Nếu giấu kịp & không sót tang vật → Thoát hiểm trong gang tấc!
  - Nếu bị phát hiện tang vật → Chọn: **Năn nỉ đóng phạt (mất sạch tiền mặt + cảnh cáo)**, **Đút lót phong bì (rủi ro cao nếu gặp cán bộ cứng!)**, hoặc **Bị còng tay đưa về đồn (Ending: Bóc Lịch)**.

### 2.4. Tráo Vé Trúng Thưởng (The Sleight-of-Hand Scam)
Một câu chuyện có thật đầy ám ảnh ngoài đời:
- Một ông lão mắt mờ, cô bán rau hay anh công nhân say xỉn mang xấp vé ra nhờ bạn dò giùm. Bạn soi bảng kết quả → **Tờ vé của họ TRÚNG GIẢI NHẤT (30 triệu) hoặc ĐẶC BIỆT (2 tỷ)!**
- Bạn có 2 lựa chọn ngay tại mặt bàn:
  - **Làm người tử tế:** Báo trúng thật, hỗ trợ họ đổi thưởng → Nhận tiền lộc cảm ơn, **Karma tăng cực mạnh**, uy tín quầy bay cao, khách kéo tới đông nghẹt.
  - **TRÁO VÉ (Mini-Game lén lút):**
    1. Bấm câu đánh lạc hướng (*"Ủa chú ơi ghe ai trôi kìa!"* hoặc làm rớt tờ tiền).
    2. Trong 3 giây khách ngoái đầu nhìn ra sông, kéo tờ vé trúng giấu xuống gầm bàn và đặt **tờ vé trật (có dãy số gần giống)** thế chỗ lên mặt bàn!
    3. Nói dối khách: *"Tiếc quá chú ơi, trật mất con số cuối rồi!"*
- **Hệ lụy:**
  - Làm chậm tay khách quay lại thấy → **Bị vạch mặt ngay tại bến sông**, dân bu lại chửi, công an tới hốt!
  - Tráo trót lọt → Bạn không thể tự mang đi đổi công khai (vì sợ lộ), phải tìm **cò rửa vé** ăn chia 30%, VÀ **Nghiệp báo** sẽ giáng thẳng xuống bàn thờ Ông Địa đêm đó!

### 2.5. Gia Nhập Đường Dây Làm Giả & Cạo Sửa Vé Số (Counterfeit Crafting)
- **Giai đoạn đầu (Phòng thủ):** Dùng **Kính lúp** + **Đèn UV** để bắt bài tụi lừa đảo mang vé cắt dán/cạo số tới quầy mình đổi thưởng.
- **Giai đoạn sau (Tấn công — Tự chọn):** Từ khoảng **Ngày 7**, gã **Bảy "Dao Lam"** (đầu nậu đường dây vé giả miền Tây) tìm tới đặt vấn đề: *"Mày soi vé tinh lắm, giờ làm ngược lại với anh em tao, chia 50/50!"*
- **Mini-Game Chế Vé Giả (Cực sướng tay trên cảm ứng Mobile!):**
  1. Chọn một tờ vé cũ của kỳ trước có 5/6 số giống giải trúng hôm nay.
  2. **Cạo số:** Rê ngón tay điều khiển **lưỡi dao lam** cạo nhẹ lớp mực chữ số sai (lực/tốc độ quá mạnh sẽ **rách thủng tờ vé** → hỏng!).
  3. **Ghép số:** Cắt chữ số đúng từ tờ vé khác, chấm keo, **căn thẳng hàng** đặt lên vị trí vừa cạo (lệch pixel quá nhiều sẽ làm độ "Hoàn Hảo" thấp → dễ bị đại lý khác phát hiện!).
  4. **Tuồn hàng:** Giao cho đàn em của Bảy Dao Lam (hoặc ép người bán dạo) mang sang tỉnh khác đổi tiền. Độ hoàn hảo càng cao thì tỷ lệ trót lọt càng cao; bị phát hiện thì đàn em khai ra bạn → `Heat` tăng vọt!

---

## 3. Linh Hồn Tâm Linh Á Đông (Hướng B) — Gắn Chặt Với Nghiệp & Đời

Yếu tố tâm linh không tách rời thành kinh dị jumpscare vô nghĩa, mà đóng vai trò **tấm gương phản chiếu nhân quả (Á Đông Folklore)**:

1. **Bàn Thờ Ông Địa – Thần Tài (Hệ thống Điềm Báo):**
   - Mỗi sáng thắp nhang, châm ly cà phê sữa đá, bày đĩa chuối/xoài.
   - **Tàn nhang cuốn tròn:** Hôm nay quầy có lộc lớn (ôm vé ế dễ trúng / khách sộp ghé).
   - **Nhang tự tắt / Đèn cà na nhấp nháy:** Điềm báo hôm nay có **kẻ mang vé giả** hoặc **Công An mật** tới!
   - **Khi Karma âm nặng (làm chuyện thất đức nhiều):** Bát nhang lạnh tanh, tượng Ông Địa bám bụi/rạn nứt nhẹ, màn hình chiều tối phủ sắc xanh lạnh ma mị.

2. **Cuốn Sổ Mơ Dân Gian (Puzzle hằng ngày):**
   - Khách kể giấc mơ đậm chất Nam Bộ (mơ thấy *cá sấu nổi giữa sông*, *cầu khỉ gãy*, *bà cố về cho nải chuối*). Bạn tra **Sổ Mơ** để lấy cặp số đẹp bán cho khách.

3. **Khách Cõi Âm & Ghe Ma (Ngày Rằm / Mùng 1 / Khi Nghiệp Quá Nặng):**
   - Vào chập choạng tối ngày Rằm hoặc khi bạn vừa làm chuyện thất đức lớn (như tráo vé ông lão), **mưa tạnh đột ngột, tiếng côn trùng im bặt, sương mù phủ mặt sông**.
   - Một **chiếc xuồng không tiếng chèo** lặng lẽ tấp vô bến. Vị khách trùm áo mưa/nón lá che kín mặt mua vé bằng **tiền thật trộn tiền âm phủ** (soi đèn mới thấy chữ *"Ngân Hàng Địa Phủ"*!), hoặc đưa bạn **tờ vé số ẩm ướt in ngày của ngày mai**.
   - **Giao Kèo "Lộc Âm":** Thực thể bí ẩn có thể thì thầm cho bạn biết **2 số đuôi giải Đặc Biệt ngày mai** (giúp bạn hốt đậm lô đề hoặc ôm vé trúng chắc!). Nhưng mỗi lần nhận **Lộc Âm**, không khí quầy ngày càng rợn người, vận xui giáng lên người xung quanh, và mở khóa nhánh **Secret Occult Ending**!

---

## 4. Hệ Thống 6 Kết Cục (Multiple Endings)

| # | Tên Ending | Điều kiện kích hoạt | Cảm xúc đọng lại |
| :--- | :--- | :--- | :--- |
| **1** | **Nghĩa Tình Bến Nước** *(True Good)* | Trả hết nợ sau 30 ngày, `Karma` cao, không dính án. | Ấm áp, tự hào — cả bến đò tới mừng tân gia quầy mới. |
| **2** | **Ông Trùm Ngầm Miền Tây** *(Kingpin)* | Siêu giàu nhờ lô đề/vé giả/tráo vé, đút lót qua hết các đợt kiểm tra. | Lạnh lẽo — nhà lầu xe hơi nhưng dân làng sợ hãi tránh mặt, bàn thờ tắt đèn. |
| **3** | **Bóc Lịch Trong Trại** *(Arrested)* | Bị Công An bắt quả tang tang vật nặng hoặc không đủ tiền lo lót khi bị lộ đường dây. | Kịch tính, răn đe — bài báo địa phương đăng tin phá án quầy vé ven sông. |
| **4** | **Bể Hụi Bỏ Xứ** *(Debt / Mob)* | Không trả nổi nợ cuối tuần hoặc vỡ nợ chung lô đề với giang hồ. | Đắng cay — đêm mưa vác ba lô xuống ghe đi biệt xứ. |
| **5** | **Chủ Quầy Bến Đò Ma** *(Occult Secret)* | Lạm dụng **Lộc Âm** quá 3 lần + `Karma` âm chạm đáy. | Rùng mình đậm chất Á Đông — đúng 4h15 chiều hôm sau, người làng thấy quầy trống không, chỉ còn tàn nhang cháy dở... |
| **6** | **Trời Cho Đổi Đời** *(Wildcard Lucky)* | Cố tình ôm vé ế và trúng Độc Đắc trả sạch nợ trong 1 nốt nhạc! | Hài hước, sảng khoái cực độ! |

---

## 5. Art Direction & Mobile/itch.io UX (Tối Ưu Cho Solo Dev)

### 5.1. Tại sao Pixel Art là lựa chọn số 1 cho bạn lúc này?
- **Siêu nhẹ cho WebGL (itch.io) & Mobile:** Build web tải trong vài giây, máy Android giá rẻ chạy mượt 60 FPS.
- **Tốc độ vẽ của Solo Dev nhanh gấp 3–4 lần vẽ tay full-res:**
  - Dùng độ phân giải gốc **`480×270` (Landscape 16:9)** — chuẩn pixel-perfect.
  - **Modular NPC (Paper-doll):** Vẽ bộ mảnh ghép rời (4 dáng người + 6 nón/tóc + 6 áo bà ba/đồ thường + 4 biểu cảm mặt) → ghép thành **hàng chục khách hàng** không trùng lặp chỉ trong vài ngày vẽ!
  - Kết hợp **Unity URP 2D Lights** (ánh hoàng hôn 16h15 chiếu xiên mặt quầy, đèn cà na đỏ bàn thờ Ông Địa, ánh đèn UV tím soi vé) → Pixel Art đơn giản nhưng trông **xịn như game Steam hàng chục đô**!
- **Giải quyết nhược điểm chữ nhỏ của Pixel Art:** Background, sông nước, nhân vật dùng Pixel Art; nhưng khi mở **Tờ Vé Số, Sổ Mơ, Tờ Kết Quả, Sổ Lô Đề**, hiển thị bằng **Crisp High-Res Pixel/Bitmap Font** của TextMeshPro để đọc cực rõ trên điện thoại!

### 5.2. Bố Cục Màn Hình Cho Cảm Ứng Mobile & Chuột PC (Landscape 16:9)

```text
+-------------------------------------------------------------------+
| [Ngày 12 - Thứ Tư] [14:30] | Tiền: 2.4M | Nợ: 15M | Heat | Vía   | <-- Top HUD (Gọn)
+-------------------------------------------------------------------+
|  (BẾN SÔNG MIỀN TÂY — Xuồng ghe trôi, mưa/nắng, Vỏ lãi Công An!)  |
|   [Bàn thờ Ông Địa]      [KHÁCH ĐỨNG QUẦY]       [Khung Thoại]    | <-- Tầng 1: 42%
+-------------------------------------------------------------------+
|                                                                   |
|        MẶT QUẦY GỖ TƯƠNG TÁC (Kéo vé, Soi kính lúp, Thối tiền)    | <-- Tầng 2: 43%
|   [Xấp Vé Đang Bán]   [Vùng Đặt Vé / Soi]   [Khay Tiền / UV]      |
+-------------------------------------------------------------------+
| [Tủ Vé]  [Sổ Mơ & Dò Số]  [Gầm Bàn: Đề/Chế Vé]  [!! GIẤU ĐỒ !!]  | <-- Tầng 3: 15%
+-------------------------------------------------------------------+
```

> [!TIP]
> **Mẹo UX sống còn cho Mobile:**
> - **Finger Offset cho Kính Lúp & Dao Lam:** Khi người chơi chạm ngón tay kéo kính lúp soi vé giả hoặc dùng dao lam cạo số, luôn đẩy tâm kính lúp / mũi dao **lệch lên phía trên ngón tay khoảng 60–80px** để ngón tay không che mất dãy số!
> - **Nút `[!! GIẤU ĐỒ !!]`** bình thường ẩn hoặc mờ; khi mở đồ cấm (Sổ đề / Bộ chế vé) hoặc nghe còi Công An thì sáng đỏ lên ở góc phải gần ngón cái để bấm cất cực nhanh!

---

## 6. Lưu Ý Pháp Lý & Chiến Lược Phát Hành (Mobile & itch.io)

Để game đi đường dài an toàn, không bị Google Play / App Store gỡ bài:
1. **Dùng tên đài tỉnh hư cấu mang âm hưởng miền Tây:**
   - Thay vì ghi nguyên tên Công ty XSKT thật, hãy đặt tên gợi nhớ cực duyên: **Đài Tây Đô** *(Cần Thơ)*, **Đài Sen Hồng** *(Đồng Tháp)*, **Đài Xứ Dừa** *(Bến Tre)*, **Đài Mũi Đước** *(Cà Mau)*, **Đài Cửu Long** *(Vĩnh Long)*, **Đài Thất Sơn** *(An Giang)*.
2. **Disclaimer rõ ràng:** Màn hình khởi động ghi rõ đây là **trò chơi mô phỏng hư cấu**, không có giao dịch tiền thật, không cổ xúy hành vi vi phạm pháp luật (và chính các kết cục bị công an bắt / nghiệp báo cũng khẳng định giá trị nhân văn này!).
3. **Phân loại độ tuổi (IARC):** Chọn nhãn **Simulated Gambling (16+ / Teen-Mature)** khi đẩy lên Google Play, **tuyệt đối không** có tính năng nạp tiền thật để mua vé/quay thưởng.
4. **Chiến lược phát hành Solo cực hiệu quả:**
   - **Bước 1:** Làm **Demo 7 ngày miễn phí** → up thẳng lên **itch.io (chơi ngay trên trình duyệt WebGL + tải APK Android)**. Gửi cho các cộng đồng game Việt & streamer/TikToker review (vibe miền Tây + tráo vé + công an rượt + ghe ma là **mồi cực thơm cho nội dung viral**!).
   - **Bước 2:** Dựa trên feedback để hoàn thiện bản **Full 30 ngày + 6 Endings** → bán bản Premium giá mềm hoặc Free-to-Try (chơi miễn phí 5 ngày đầu, trả 1 lần mở khóa full) trên Mobile & itch.io.

---

## 7. Kiến Trúc Kỹ Thuật Unity & Lộ Trình Solo Dev (8–10 Tuần Ra Demo)

### 7.1. Cấu trúc thư mục Unity gợi ý (Gọn, sạch, dễ bảo trì 1 mình)
```text
Assets/
├── _Game/
│   ├── Art/ (Sprites, Tilemaps, ModularNPC, Shaders)
│   ├── Audio/ (Ambient_River, SFX_Paper, Radio_1615, Music)
│   ├── Data/ (ScriptableObjects: Stations, DreamBook, Events, NPCs)
│   ├── Prefabs/ (TicketPrefab, MoneyPrefab, NPC_Base, Tools)
│   ├── Scenes/ (Boot, MainMenu, KioskGameplay)
│   └── Scripts/
│       ├── Core/ (GameManager, DayClock, SaveSystem, SurvivalStats)
│       ├── Tickets/ (TicketData, TicketGenerator, TicketInspector, CounterfeitCraft)
│       ├── Underworld/ (LoDeLedger, SleightOfHandSwap, PoliceRaidController)
│       ├── Folklore/ (AltarSystem, DreamBookUI, GhostCustomerDirector)
│       ├── NPC/ (CustomerSpawner, DialogueRunner, SellerNetwork)
│       └── UI/ (DrawerController, MobileTouchOffset, Radio1615Panel)
```

### 7.2. Packages Unity nên cài ngay từ đầu
- **Universal RP (2D)** + **2D Pixel Perfect**
- **Input System** (hỗ trợ cả Touch Mobile lẫn Mouse PC mượt mà qua 1 hệ thống pointer duy nhất)
- **TextMeshPro** (kèm font tiếng Việt không vỡ dấu)
- **PrimeTween** *(miễn phí, hiệu năng cực cao trên Mobile/WebGL, thay DOTween)*
- **Ink Unity Integration** *(miễn phí, cực mạnh để viết hội thoại phân nhánh đời thường & công an chìm)*

### 7.3. Lộ trình thực chiến ra Bản Demo 7 Ngày (Solo Dev)

| Giai đoạn | Thời lượng dự kiến | Mục tiêu bàn giao (Playable Milestone) |
| :--- | :--- | :--- |
| **Milestone 1: Greybox Core Loop** | Tuần 1–2 | Dựng bàn quầy, hệ thống đồng hồ (7h→16h15→19h), sinh 3 đài tỉnh, bán vé nhận/thối tiền, trả vé ế 15h45 vs ôm vé, bảng dò số radio 16h15. *(Chưa cần art đẹp!)* |
| **Milestone 2: Soi Vé Giả & Sổ Mơ** | Tuần 3–4 | Làm Kính lúp + Đèn UV (có Touch Offset cho Mobile), 4 loại lỗi vé giả, cuốn Sổ Mơ 20 mục, hệ thống người bán dạo (trả đủ vs ăn chặn/quỵt tiền). |
| **Milestone 3: Mảng Tối & Tâm Linh** | Tuần 5–6 | Thêm Ngăn kéo Gầm Bàn: **Ghi lô đề**, **Mini-game Tráo vé**, **Mini-game Cạo sửa vé**, **Police Raid (giấu đồ trong 7 giây)**, và **Bàn thờ Ông Địa + 1 sự kiện Ghe Ma ngày Rằm**. |
| **Milestone 4: Pixel Art, Audio & Build** | Tuần 7–9 | Thay art Pixel Art hoàn chỉnh + URP 2D Lights hoàng hôn/mưa rào + âm thanh miền Tây + cân bằng kinh tế 7 ngày → **Build WebGL (itch.io) & APK (Android) test thực tế!** |

---

## Bước Tiếp Theo Đề Xuất

Nếu bạn ưng bản GDD v1 này, mình có thể bắt tay ngay vào **1 trong 3 việc tiếp theo** (hoặc làm tuần tự):
1. **Lập danh sách dữ liệu cốt lõi (Content Design):** Soạn bộ 30 mục **Sổ Mơ miền Tây**, dàn 6–8 **NPC chủ chốt** (cô Ba bán dạo, Bảy Dao Lam, Công an chìm, Anh Hai Bến Phà, Khách Ghe Ma...) và kịch bản 7 ngày Demo.
2. **Thiết kế kỹ thuật chi tiết cho 2 mini-game khó nhất:** Hệ thống **Shader/Mask Soi Vé Giả + Cạo Sửa Vé** và **State Machine Police Raid**.
3. **Khởi tạo kiến trúc Code C# / Unity Project** ngay trong thư mục `d:\Something` để bạn có sẵn bộ khung Core Loop + Data ScriptableObjects sạch sẽ mà mở lên code luôn!
