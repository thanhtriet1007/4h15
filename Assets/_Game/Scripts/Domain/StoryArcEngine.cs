using System;
using System.Collections.Generic;

namespace Game4h15.Domain
{
    public enum StreetEventKind
    {
        None = 0,
        CoBaHospitalPlea = 1,       // Tuyến 1 (Ngày 8): Cháu cô Ba sốt xuất huyết xin ứng 500k
        CoBaGratefulReturn = 2,     // Tuyến 1 (Ngày 16): Cô Ba dẫn cả chợ nổi tới ủng hộ + tặng lộc
        AnhHaiProtectionRacket = 3, // Tuyến 2 (Ngày 10 & định kỳ): Anh Hai đòi 300k tiền bảo kê tuần
        AnhHaiGangVandalism = 4,    // Tuyến 2 (Ngày 13 nếu cứng đầu): Đàn em tới đập tủ kính!
        PawnWeddingRingOffer = 5,   // Tuyến 3 (Ngày 9): Gã nghiện số gạ cầm nhẫn cưới -> mở Haggle!
        PawnRingWifeCrying = 6,     // Tuyến 3 (Ngày 11 nếu đã cầm nhẫn): Vợ bế con ra quầy khóc xin chuộc!
        RivalShopConflict = 7,      // Tuyến 4 (Ngày 15): Sạp Cô Sáu Mập bên kia sông tung tin đồn xấu
        BayDaoLamScapegoat = 8,     // Tuyến 5 (Ngày 18 nếu theo Lão Bảy): Đàn em bị bắt, ép đổ tội cho người bán dạo!
        RiverSpiritOldTicket = 9,   // Tuyến 6 Tâm Linh (Ngày 21): Tìm thấy tờ vé Độc Đắc ố vàng sau bàn thờ!
        RiverSpiritFinalVow = 10,   // Tuyến 6 Tâm Linh (Ngày 27): Con cháu ông lái đò nghèo tới bến -> Giải Oan!
        FakeBill500kScam = 11,      // Biến cố Đời: Khách đưa tờ 500k giả đòi thối 400k tiền lẻ!
        SnatchThiefDistraction = 12,// Biến cố Đời: Dàn cảnh hỏi đường móc xấp vé -> 2.2s bấm Chụp Tay!
        DrunkCustomerScene = 13,    // Biến cố Đời: Khách say thua số chửi bới đập bàn!
        WanderingFortuneTeller = 14 // Biến cố Á Đông: Thầy bói dạo bán quẻ số (50% thật / 50% bịp!)
    }

    [Serializable]
    public class StreetEventData
    {
        public StreetEventKind Kind;
        public string Title;
        public string SpeakerName;
        public string PortraitPath;
        public string NarrativeText;
        public string HintText;
        public bool BillIsFake500k;     // For FakeBill500kScam (sometimes it's REAL 500k so player must inspect!)
        public string OptionALabel;
        public string OptionBLabel;
        public string OptionCLabel;
    }

    /// <summary>
    /// Orchestrates 5 multi-day Mekong Delta story arcs and 14 authentic gritty street events
    /// so Days 8..30+ escalate continuously without ever feeling repetitive.
    /// </summary>
    public class StoryArcEngine
    {
        private readonly Random _rng;

        public StoryArcEngine(int seed = 415)
        {
            _rng = new Random(seed + 109);
        }

        public StreetEventData PickDailyStoryOrStreetEvent(int day, SurvivalStats stats, StoryBlackboard bb, WeeklyModifierType mod)
        {
            // --- PRIORITY 1: SCRIPTED MULTI-DAY STORY ARCS (Days 8..28) ---
            if (day == 8 && bb.CoBaArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.CoBaHospitalPlea,
                    Title = "CHUYỆN XÓM SÔNG · CHÁU CÔ BA NHẬP VIỆN",
                    SpeakerName = "Cô Ba Bán Dạo",
                    PortraitPath = "Sprites/NPC/npc_coba",
                    NarrativeText = "Trời ơi cháu ơi, thằng cu Bi nhà cô sốt xuất huyết nằm ngoài trạm xá từ hôm qua tới giờ, còn thiếu đúng 500 ngàn đóng tiền truyền nước... Cháu cho cô ứng trước được hông, cô bán trả dần từng cọc!",
                    HintText = "Giúp cô Ba (-500k) sẽ mở nhánh ân tình về sau; từ chối hoặc ép trả lãi cao sẽ để lại tiếng xấu cả bến.",
                    OptionALabel = "CHO CÔ ỨNG 500K KHÔNG LÃI (+18 Karma, +Uy tín)",
                    OptionBLabel = "ÉP CÔ CẦM CỌC VÉ, TÍNH LÃI CẮT CỔ (+200k ngay, -15 Karma)",
                    OptionCLabel = "LẮC ĐẦU TỪ CHỐI ('Tui cũng đang nợ ngập đầu!')"
                };
            }

            if (day == 9 && bb.PawnRingArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.PawnWeddingRingOffer,
                    Title = "CÁI ĐỜI BẾN PHÀ · CHIẾC NHẪN CƯỚI 18K",
                    SpeakerName = "Anh Ba Ghiền Số",
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    NarrativeText = "Chủ quầy coi giùm tui chiếc nhẫn cưới 1 chỉ vàng này! Thua thông 4 bữa rồi, chiều nay tui mơ thấy Thần Tài chắc chắn về 79! Cầm đỡ cho tui lấy tiền mua vé đi, chiều trúng tui chuộc liền!",
                    HintText = "Có thể MẶC CẢ ép giá cầm nhẫn siêu rẻ (lời lớn nếu không chuộc — nhưng cẩn thận chuyện gia đình người ta!).",
                    OptionALabel = "VÔ MẶC CẢ CẦM NHẪN CƯỚI! (Mini-Game Ép Giá)",
                    OptionBLabel = "KHUYÊN VỀ VỚI VỢ CON, KHÔNG NHẬN CẦM (+12 Karma)",
                    OptionCLabel = ""
                };
            }

            if (day == 10 && bb.AnhHaiArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.AnhHaiProtectionRacket,
                    Title = "GIANG HỒ BẾN PHÀ · TIỀN BẢO KÊ TUẦN",
                    SpeakerName = "Anh Hai Bến Phà",
                    PortraitPath = "Sprites/NPC/npc_anhhai",
                    NarrativeText = "Hừm... Làm ăn khúc bến này mà hổng biết điều với anh em bến phà hả mày? Mấy bữa nay khách khứa đông vui, xấp đề dưới gầm bàn hơi dày rồi đó nghe. Mỗi tuần xì ra 300 ngàn tiền 'giữ yên bến bãi', chịu hông?",
                    HintText = "Đóng bảo kê sẽ được giang hồ dẹp giùm khách quậy; cứng đầu sẽ bị đàn em tới phá; bắt tay làm Thư Ký Đề chia rủi ro bể hụi!",
                    OptionALabel = "ĐÓNG 300K BẢO KÊ (Yên ổn, giang hồ dẹp quậy)",
                    OptionBLabel = "BẮT TAY LÀM THƯ KÝ ĐỀ CẤP 2 (+500k vốn, +15 Heat, -10 Karma)",
                    OptionCLabel = "CỨNG ĐẦU KHÔNG ĐÓNG! ('Đất nhà nước, tao hổng sợ!')"
                };
            }

            if (day == 11 && bb.PawnRingArcStage == 1)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.PawnRingWifeCrying,
                    Title = "HỆ QUẢ · NGƯỜI VỢ BẾ CON TỚI QUẦY",
                    SpeakerName = "Chị Tư (Vợ Anh Ba)",
                    PortraitPath = "Sprites/NPC/npc_villager_f",
                    NarrativeText = "Anh ơi... chồng em nó lại mang chiếc nhẫn cưới ra đây cầm đánh số nữa hả anh?! Trong nhà còn đúng 400 ngàn mua hộp sữa cho con nhỏ... Em lạy anh cho em chuộc lại kỷ vật, đừng bán tiệm vàng tội nghiệp mẹ con em!",
                    HintText = "Nhẫn bán tiệm vàng thu lời ~4.2 triệu! Trả lại cho chị hay lạnh lùng bán đứt lấy tiền trả nợ?",
                    OptionALabel = "TRẢ LẠI NHẪN CHO CHỊ (+400k, +25 Karma, +15 Uy tín)",
                    OptionBLabel = "LẠNH LÙNG ĐEM BÁN TIỆM VÀNG (+4.2 tr tiền mặt! -35 Karma, -15 Uy tín)",
                    OptionCLabel = "CHO CHỊ TRẢ GÓP DẦN (+1.5 tr, +10 Karma)"
                };
            }

            if (day == 13 && bb.AnhHaiArcStage == 2)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.AnhHaiGangVandalism,
                    Title = "TRẢ ĐŨA · ĐÀN EM ANH HAI TỚI ĐẬP SẠP!",
                    SpeakerName = "Anh Hai Bến Phà",
                    PortraitPath = "Sprites/NPC/npc_anhhai",
                    NarrativeText = "Hôm trước tao nói nhẹ mày không nghe! Tụi bây đâu, hất đổ tủ kính nó cho tao coi thằng này gan tới cỡ nào!",
                    HintText = "Phải chọn: Cắn răng bồi thường 600k cho êm, hay gọi Trung Úy Hùng (giảm Heat nhưng mất sạch mối làm ăn ngầm hôm nay)!",
                    OptionALabel = "GỌI CÔNG AN XÃ TỚI DẸP! (-12 Heat, mất 200k sửa tủ kính)",
                    OptionBLabel = "XÌ 600K ĐỂ ÊM CHUYỆN (Mất 600k, thoát nạn)",
                    OptionCLabel = ""
                };
            }

            if (day == 15 && bb.RivalShopArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.RivalShopConflict,
                    Title = "CẠNH TRANH BẨN · SẠP CÔ SÁU MẬP BÊN KIA SÔNG",
                    SpeakerName = "Thằng Tí",
                    PortraitPath = "Sprites/NPC/npc_ti",
                    NarrativeText = "Chú ơi! Bà Sáu Mập mới mở đại lý bên kia bến phà, bả đi rêu rao khắp chợ là sạp mình toàn bán vé cạo sửa với tráo vé của khách! Bả còn dụ mấy người bán dạo bỏ qua bển nữa!",
                    HintText = "Cạnh tranh sạch bằng uy tín hay chơi bẩn gài vé giả sang sạp bả rồi báo Công An?",
                    OptionALabel = "CẠNH TRANH SẠCH: ĐÃI TRÀ ĐÁ & TREO BẢNG TRÚNG (-250k, +18 Uy tín, +10 Karma)",
                    OptionBLabel = "CHƠI BẨN: GÀI VÉ GIẢ SANG SẠP BẢ RỒI BÁO CỚM! (+1.2 tr thu khách, -22 Karma, +18 Heat)",
                    OptionCLabel = "KỆ BẢ, TẬP TRUNG BÁN HÀNG (Giảm -6 Uy tín)"
                };
            }

            if (day == 16 && bb.CoBaArcStage == 1)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.CoBaGratefulReturn,
                    Title = "Ở HIỀN GẶP LÀNH · CÔ BA DẪN CẢ CHỢ NỔI TỚI!",
                    SpeakerName = "Cô Ba Bán Dạo",
                    PortraitPath = "Sprites/NPC/npc_coba",
                    NarrativeText = "Thằng cu Bi xuất viện khỏe re rồi cháu ơi! Cô trả đủ 500 ngàn bữa trước, còn rủ nguyên mấy ghe trái cây chợ nổi ghé mua ủng hộ sạp cháu đó! Cô còn mang tặng nải chuối xiêm ngon nhất vườn cúng Ông Địa nữa nè!",
                    HintText = "Ân tình miền Tây trả về gấp bội!",
                    OptionALabel = "NHẬN LẠI VỐN & CẢM ƠN CÔ BA (+1.4 tr doanh thu chợ nổi, +15 Uy tín, Tàn Nhang Đại Cát!)",
                    OptionBLabel = "TẶNG LUÔN 500K CHO CU BI BỒI BỔ (+900k doanh thu, +25 Karma, +20 Uy tín!)",
                    OptionCLabel = ""
                };
            }

            if (day == 18 && stats.UnlockedCounterfeit)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.BayDaoLamScapegoat,
                    Title = "CHÁY DÂY · ĐÀN EM LÃO BẢY BỊ CÔNG AN BẮT!",
                    SpeakerName = "Lão Bảy 'Dao Lam'",
                    PortraitPath = "Sprites/NPC/npc_baydaolam",
                    NarrativeText = "Chết mẹ rồi mày ơi! Thằng Đen đi đổi xấp vé cạo sửa bên thị trấn bị Công An tóm rồi! Trước khi nó khai tới tụi mình, mày chọn đi: đẩy 1 người bán dạo ra làm tốt thí, hay hùn 1.5 triệu lo chạy án?",
                    HintText = "Cái giá thật sự khi bước chân vào đường dây làm giả!",
                    OptionALabel = "HÙN 1.5 TRIỆU CHẠY ÁN ÊM THẤM (-1.5 tr, giữ sạch đường dây, -10 Heat)",
                    OptionBLabel = "ĐỔ TỘI CHO NGƯỜI BÁN DẠO THẾ THÂN! (Không tốn tiền, -38 Karma, +12 Heat)",
                    OptionCLabel = "CẮT ĐỨT ĐƯỜNG DÂY, RA TỰ THÚ BỚT TỘI (-800k phạt, đóng Bàn Chế Vé, +12 Karma, -25 Heat)"
                };
            }

            if (day == 21 && bb.RiverSpiritArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.RiverSpiritOldTicket,
                    Title = "BÍ MẬT SAU BÀN THỜ · TỜ VÉ Ố VÀNG 10 NĂM TRƯỚC",
                    SpeakerName = "Bàn Thờ Ông Địa",
                    PortraitPath = "Sprites/Props/altar_cursed",
                    NarrativeText = "Khi lau bụi phía sau khung gỗ bàn thờ Ông Địa, tay bạn chạm phải một tờ vé số ố vàng từ 10 năm trước — TRÚNG GIẢI ĐẶC BIỆT — kèm mẩu giấy viết vội của người chủ quầy cũ: 'Tôi đã tráo tờ vé của ông Chín lái đò... ông ấy nhảy sông đêm đó. Xin tha thứ...'",
                    HintText = "Thì ra đó là lý do Ghe Ma vẫn lảng vảng ngã ba sông này! Tìm con cháu ông Chín trả nghiệp hay đốt đi phi tang?",
                    OptionALabel = "GIỮ LẠI TỜ VÉ, TÌM CON CHÁU ÔNG CHÍN GIẢI OAN (+15 Karma, Mở nhánh Kết Cục Bí Mật!)",
                    OptionBLabel = "ĐỐT PHI TANG CHUYỆN XƯA CHO YÊN THÂN (-15 Karma, Vía sông vẫn nặng)",
                    OptionCLabel = ""
                };
            }

            if (day == 27 && bb.RiverSpiritArcStage == 1)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.RiverSpiritFinalVow,
                    Title = "GIẢI OAN KHÚC SÔNG · ĐỨA CHÁU GÁI ÔNG LÁI ĐÒ",
                    SpeakerName = "Người Lái Ghe Ma",
                    PortraitPath = "Sprites/NPC/npc_ghema",
                    NarrativeText = "Sương chiều bỗng ấm lạ thường. Cô gái nghèo chèo xuồng bán bông sen cập bến — chính là cháu nội ông Chín năm xưa. Nếu bạn trích 3 triệu cúng giải oan và trao vốn cho cô ấy học tiếp đại học, lời nguyền bến đò sẽ hoàn toàn hóa giải...",
                    HintText = "Hoàn tất Giải Oan sẽ mở khóa KẾT CỤC BÍ MẬT: GIẢI OAN KHÚC SÔNG khi qua Ngày 30!",
                    OptionALabel = "TRAO 3 TRIỆU & THẮP NHANG GIẢI OAN! (-3 tr, +50 Karma, Xóa sạch lời nguyền Lộc Âm!)",
                    OptionBLabel = "TỪ CHỐI — GIỮ TIỀN LO THÂN MÌNH TRƯỚC (-20 Karma)",
                    OptionCLabel = ""
                };
            }

            // --- PRIORITY 2: DYNAMIC GRITTY STREET EVENTS (Keeps Days 4..30+ & Endless unpredictable!) ---
            if (day >= 4)
            {
                double roll = _rng.NextDouble();
                if (mod == WeeklyModifierType.FloodSeason && roll < 0.45)
                    return BuildFakeBill500kEvent();
                if (roll < 0.26)
                    return BuildFakeBill500kEvent();
                if (roll < 0.50)
                    return BuildSnatchThiefEvent();
                if (roll < 0.72)
                    return BuildDrunkCustomerEvent(bb.AnhHaiArcStage == 1);
                return BuildFortuneTellerEvent();
            }

            return null;
        }

        private StreetEventData BuildFakeBill500kEvent()
        {
            bool isFake = _rng.NextDouble() < 0.62;
            return new StreetEventData
            {
                Kind = StreetEventKind.FakeBill500kScam,
                Title = "BIẾN CỐ ĐỜI · TỜ 500 NGÀN ĐÒI THỐI LẸ!",
                SpeakerName = "Khách Vội Lên Phà",
                PortraitPath = isFake ? "Sprites/NPC/npc_utmap" : "Sprites/NPC/npc_villager_m",
                NarrativeText = "Bán lẹ giùm tui 10 tờ vé số đài nhà đi chủ quầy! Cầm tờ 500 ngàn này thối lại tui 400 ngàn lẹ lẹ, phà sắp nhổ neo rồi!",
                HintText = "BẬT ĐÈN UV SOI TỜ 500K TRƯỚC KHI THỐI! Dính tiền giả mất trắng 400.000đ; đuổi nhầm tiền thật mất uy tín!",
                BillIsFake500k = isFake,
                OptionALabel = "THỐI 400K & GIAO VÉ (+30k nếu thật / -400k nếu giả!)",
                OptionBLabel = "TRẢ LẠI TỜ TIỀN ('Tiền này có vấn đề!')",
                OptionCLabel = "GIỮ TỜ TIỀN GIẢ & GỌI CÔNG AN! (+200k thưởng nếu đúng giả!)"
            };
        }

        private StreetEventData BuildSnatchThiefEvent()
        {
            return new StreetEventData
            {
                Kind = StreetEventKind.SnatchThiefDistraction,
                Title = "DÀN CẢNH CƯỚP GIẬT · MÓC XẤP VÉ!",
                SpeakerName = "Gã Hỏi Đường",
                PortraitPath = "Sprites/NPC/npc_baydaolam",
                NarrativeText = "Ê chủ quầy! Ngoài bến kia có ai làm rớt cái bóp kìa, nhìn ra coi giùm... — KHOAN! Có bàn tay lạ đang thò vô chôm xấp vé trên mặt bàn!!",
                HintText = "PHẢN XẠ NHANH! Chụp tay kẻ trộm trước khi hết giờ kẻo mất 350.000đ tiền vé!",
                OptionALabel = "CHỤP TAY KẺ TRỘM NGAY!!",
                OptionBLabel = "",
                OptionCLabel = ""
            };
        }

        private StreetEventData BuildDrunkCustomerEvent(bool hasAnhHaiProtection)
        {
            return new StreetEventData
            {
                Kind = StreetEventKind.DrunkCustomerScene,
                Title = "BIẾN BẾN SÔNG · KHÁCH SAY QUẬY QUẦY!",
                SpeakerName = "Ông Bảy Xỉn Rượu",
                PortraitPath = "Sprites/NPC/npc_chusau",
                NarrativeText = "*Nồng nặc mùi rượu đế* Tụi bây bán vé kiểu gì mà tao mua 3 bữa trật sạch sành sanh hả?! Trả tiền lại đây hông tao lật cái bàn này bây giờ!!",
                HintText = hasAnhHaiProtection
                    ? "Bạn đang đóng tiền bảo kê cho Anh Hai Bến Phà — có thể gọi đàn em ra dẹp miễn phí!"
                    : "Xử lý khéo để khỏi mất khách quanh bến!",
                OptionALabel = "DỖ NGỌT MỜI LY TRÀ ĐÁ + TẶNG 2 TỜ VÉ (-20k, +5 Karma, +4 Uy tín)",
                OptionBLabel = hasAnhHaiProtection ? "NHÁY MẮT GỌI ĐÀN EM ANH HAI DẸP! (Miễn phí!)" : "GỌI CÔNG AN XÃ XUỐNG DẸP (-4 Heat, mất khách buổi đó)",
                OptionCLabel = "ĐUỔI THẲNG CỔ (-6 Uy tín, rủi ro vỡ tủ kính -150k)"
            };
        }

        private StreetEventData BuildFortuneTellerEvent()
        {
            return new StreetEventData
            {
                Kind = StreetEventKind.WanderingFortuneTeller,
                Title = "DUYÊN Á ĐÔNG · THẦY BÓI DẠO GHÉ XIN TRÀ",
                SpeakerName = "Thầy Tư Quẻ Xăm",
                PortraitPath = "Sprites/NPC/npc_ongtu",
                NarrativeText = "Thí chủ cho lão xin ngụm trà đá đỡ khát... Lão coi sắc mặt thấy quầy này chiều nay có vận động. Gửi lão 100 ngàn mua nhang đèn, lão bấm quẻ chỉ trước cho 2 số đuôi có thể nổ!",
                HintText = "55% thầy bấm đúng quẻ linh (cho biết số đuôi Giải 8 hôm nay!), 45% thầy bói dạo nói đại!",
                OptionALabel = "GỬI 100K XIN QUẺ SỐ CHIỀU NAY",
                OptionBLabel = "MỜI TRÀ MIỄN PHÍ NHƯNG KHÔNG MUA QUẺ (+4 Karma)",
                OptionCLabel = ""
            };
        }
    }
}
