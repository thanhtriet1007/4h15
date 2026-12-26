using System;

namespace Game4h15.Domain
{
    public enum StreetEventKind
    {
        None = 0,
        CoBaHospitalPlea = 1,
        CoBaGratefulReturn = 2,
        AnhHaiProtectionRacket = 3,
        AnhHaiGangVandalism = 4,
        PawnWeddingRingOffer = 5,
        PawnRingWifeCrying = 6,
        RivalShopConflict = 7,
        BayDaoLamScapegoat = 8,
        RiverSpiritOldTicket = 9,
        RiverSpiritFinalVow = 10,
        FakeBill500kScam = 11,
        SnatchThiefDistraction = 12,
        DrunkCustomerScene = 13,
        WanderingFortuneTeller = 14
    }

    [Serializable]
    public class StreetEventData
    {
        public StreetEventKind Kind;
        public string Title;
        public string SpeakerName;
        public string PortraitPath;
        public string NarrativeText;
        public string HintText;         // Diegetic visual observation only — never spoiler stats!
        public bool BillIsFake500k;
        public string OptionALabel;
        public string OptionBLabel;
        public string OptionCLabel;
    }

    /// <summary>
    /// 5 multi-day Mekong Delta story arcs and gritty street events written in natural Southern Vietnamese,
    /// using diegetic character cues instead of immersion-breaking stat-spoiler tags.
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
            if (day == 8 && bb.CoBaArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.CoBaHospitalPlea,
                    Title = "Cháu Cô Ba Nhập Viện",
                    SpeakerName = "Cô Ba Bán Dạo",
                    PortraitPath = "Sprites/NPC/npc_coba",
                    NarrativeText = "Cháu ơi... thằng cu Bi nhà cô sốt xuất huyết nằm ngoài trạm xá từ hôm qua, còn thiếu đúng 500 ngàn đóng tiền truyền nước. Cho cô ứng trước được hông, cô đi bán trả góp lại từng cọc!",
                    HintText = "<i>Tay cô Ba run run bám mép gỗ, chiếc nón lá ướt nhẹp nước mưa.</i>",
                    OptionALabel = "Đưa cô 500 ngàn lo viện phí cho cháu",
                    OptionBLabel = "Giữ cọc vé thế chấp, tính lời nóng",
                    OptionCLabel = "Lắc đầu khất — sạp cũng đang kẹt nợ"
                };
            }

            if (day == 9 && bb.PawnRingArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.PawnWeddingRingOffer,
                    Title = "Chiếc Nhẫn Cưới 18K",
                    SpeakerName = "Anh Ba Ghiền Số",
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    NarrativeText = "Coi giùm tui chỉ vàng cưới này đi chủ quầy! Thua bốn bữa liền rồi, nay tui chiêm bao thấy Thần Tài chắc cú về 79. Cầm đỡ cho tui lấy tiền gỡ lại, chiều xổ xong tui chuộc liền!",
                    HintText = "<i>Mặt nhẫn vàng 18K còn khắc chữ kỷ niệm ngày cưới bên trong.</i>",
                    OptionALabel = "Ngã giá cầm chiếc nhẫn",
                    OptionBLabel = "Đẩy trả lại, khuyên anh đem về cho vợ",
                    OptionCLabel = ""
                };
            }

            if (day == 10 && bb.AnhHaiArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.AnhHaiProtectionRacket,
                    Title = "Luật Ngầm Bến Phà",
                    SpeakerName = "Anh Hai Bến Phà",
                    PortraitPath = "Sprites/NPC/npc_anhhai",
                    NarrativeText = "Làm ăn khúc bến này mà chưa thấy chào hỏi anh em tiếng nào ta? Khách khứa dạo này ra vô tấp nập đó. Mỗi tuần đóng 300 ngàn tiền trà nước giữ yên bến bãi, tính sao?",
                    HintText = "<i>Hai gã đàn em đứng khoanh tay ngay cầu gỗ phía sau.</i>",
                    OptionALabel = "Đóng 300 ngàn cho êm chuyện",
                    OptionBLabel = "Xin làm chân rết ghi đề cấp dưới cho ổng",
                    OptionCLabel = "Từ chối thẳng — sạp bán vé nhà nước!"
                };
            }

            if (day == 11 && bb.PawnRingArcStage == 1)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.PawnRingWifeCrying,
                    Title = "Người Vợ Bế Con Tìm Tới",
                    SpeakerName = "Chị Tư",
                    PortraitPath = "Sprites/NPC/npc_villager_f",
                    NarrativeText = "Anh ơi... ổng lại đem nhẫn cưới ra đây cầm đánh số nữa phải hông anh? Trong nhà em vét sạch còn đúng 400 ngàn tiền sữa của con... Anh thương tình cho em chuộc lại, đừng đem bán tiệm vàng!",
                    HintText = "<i>Đứa nhỏ ngủ gục trên vai mẹ, ngoài tiệm vàng trả chiếc nhẫn này hơn bốn triệu.</i>",
                    OptionALabel = "Nhận 400 ngàn, trả nhẫn lại cho chị",
                    OptionBLabel = "Đem ra tiệm vàng bán đứt lấy hơn bốn triệu",
                    OptionCLabel = "Giữ giấy hẹn cho chị trả góp 1 triệu rưỡi"
                };
            }

            if (day == 13 && bb.AnhHaiArcStage == 2)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.AnhHaiGangVandalism,
                    Title = "Đàn Em Tới Kiếm Chuyện",
                    SpeakerName = "Anh Hai Bến Phà",
                    PortraitPath = "Sprites/NPC/npc_anhhai",
                    NarrativeText = "Bữa trước nói ngọt mày hổng nghe! Tụi bây đâu, lật cái tủ kính sạp này coi nó cứng đầu được tới chiều không!",
                    HintText = "<i>Cây tuýp sắt gõ cạch cạch lên mặt kính kẹp vé.</i>",
                    OptionALabel = "Thổi còi gọi Công An xã xuống can thiệp",
                    OptionBLabel = "Đưa 600 ngàn dàn xếp tại chỗ",
                    OptionCLabel = ""
                };
            }

            if (day == 15 && bb.RivalShopArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.RivalShopConflict,
                    Title = "Tin Đồn Từ Bên Kia Sông",
                    SpeakerName = "Thằng Tí",
                    PortraitPath = "Sprites/NPC/npc_ti",
                    NarrativeText = "Chú ơi! Bà Sáu Mập mới mở đại lý bên kia bến phà, bả đi rêu rao khắp chợ là sạp mình toàn bán vé cạo sửa với tráo vé của khách! Bả còn chèo kéo mấy cô chú bán dạo bỏ qua bển nữa!",
                    HintText = "<i>Vài khách quen đi ngang đầu cầu cũng ngoái vô nhìn sạp với vẻ nghi ngại.</i>",
                    OptionALabel = "Châm bình trà đá miễn phí & treo bảng trả thưởng minh bạch",
                    OptionBLabel = "Thuê người tuồn vé giả sang sạp bả rồi mật báo Công An",
                    OptionCLabel = "Mặc kệ lời đồn, cứ bán như bình thường"
                };
            }

            if (day == 16 && bb.CoBaArcStage == 1)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.CoBaGratefulReturn,
                    Title = "Ghe Chợ Nổi Tấp Vô Ủng Hộ",
                    SpeakerName = "Cô Ba Bán Dạo",
                    PortraitPath = "Sprites/NPC/npc_coba",
                    NarrativeText = "Thằng cu Bi khỏe re xuất viện rồi cháu ơi! Cô đem trả đủ 500 ngàn, còn rủ mấy chị ghe trái cây chợ nổi ghé mua ủng hộ sạp cháu nguyên buổi sáng. Nải chuối xiêm đầu mùa này cô biếu cúng Ông Địa nè!",
                    HintText = "<i>Ba chiếc ghe đầy ắp xoài với chôm chôm đang neo chờ trước sạp.</i>",
                    OptionALabel = "Nhận lại tiền vốn và nải chuối cô biếu",
                    OptionBLabel = "Biếu luôn 500 ngàn đó cho cu Bi mua sữa uống",
                    OptionCLabel = ""
                };
            }

            if (day == 18 && stats.UnlockedCounterfeit)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.BayDaoLamScapegoat,
                    Title = "Đàn Em Lão Bảy Bị Bắt",
                    SpeakerName = "Lão Bảy 'Dao Lam'",
                    PortraitPath = "Sprites/NPC/npc_baydaolam",
                    NarrativeText = "Nguy rồi mày ơi! Thằng Đen đi đổi xấp vé cạo sửa bên thị trấn bị giữ lại trên đồn rồi! Giờ một là hùn 1 triệu rưỡi lo lót êm chuyện, hai là đẩy lẹ dấu vết qua một đứa bán dạo gánh giùm!",
                    HintText = "<i>Mồ hôi ướt đẫm cổ áo Lão Bảy, tay lão gõ liên hồi xuống bàn.</i>",
                    OptionALabel = "Chi 1 triệu rưỡi chạy chọt bưng bít",
                    OptionBLabel = "Đổ vấy sang người bán dạo để thoát thân",
                    OptionCLabel = "Đốt hết đồ nghề, cắt đứt với Lão Bảy và nộp phạt"
                };
            }

            if (day == 21 && bb.RiverSpiritArcStage == 0)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.RiverSpiritOldTicket,
                    Title = "Tờ Vé Ố Vàng Sau Khám Thờ",
                    SpeakerName = "Khám Thờ Ông Địa",
                    PortraitPath = "Sprites/Props/altar_cursed",
                    NarrativeText = "Dịch khám thờ Ông Địa ra, một tờ vé Độc Đắc ố vàng 10 năm trước rớt xuống cùng mảnh giấy: 'Tôi đã tráo vé ông Chín chèo đò... đêm đó ổng nhảy sông. Tội này sao trả hết...'",
                    HintText = "<i>Gió từ ngã ba sông thổi lạnh buốt qua khe ván gỗ.</i>",
                    OptionALabel = "Cất kỹ tờ vé cũ, dò hỏi tung tích con cháu ông Chín",
                    OptionBLabel = "Châm lửa đốt thành tro cho khuất mắt",
                    OptionCLabel = ""
                };
            }

            if (day == 27 && bb.RiverSpiritArcStage == 1)
            {
                return new StreetEventData
                {
                    Kind = StreetEventKind.RiverSpiritFinalVow,
                    Title = "Đứa Cháu Gái Ông Lái Đò Năm Xưa",
                    SpeakerName = "Cô Gái Bán Sen",
                    PortraitPath = "Sprites/NPC/npc_ghema",
                    NarrativeText = "Xuồng bông sen trắng cặp bến chiều muộn — cô bé chèo xuồng là cháu nội mồ côi ông Chín lái đò, sắp phải bỏ học đại học vì thiếu ba triệu học phí...",
                    HintText = "<i>Khói nhang Ông Địa chiều nay bỗng bay vòng quanh tờ vé ố vàng trong ngăn kéo.</i>",
                    OptionALabel = "Trao 3 triệu học phí và thắp nhang khấn tạ ông Chín",
                    OptionBLabel = "Làm thinh nhìn chiếc xuồng bông sen rời bến",
                    OptionCLabel = ""
                };
            }

            if (day >= 4)
            {
                double roll = _rng.NextDouble();
                bool allowFake500k = stats.FakeBillProtectionDays <= 0;
                if (allowFake500k && mod == WeeklyModifierType.FloodSeason && roll < 0.45)
                    return BuildFakeBill500kEvent();
                if (allowFake500k && roll < 0.26)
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
            bool isFake = _rng.NextDouble() < 0.60;
            // NEVER spoil fake vs real by portrait! Randomize portrait cleanly so UV inspection truly matters!
            string[] portraits = { "Sprites/NPC/npc_utmap", "Sprites/NPC/npc_villager_m", "Sprites/NPC/npc_villager_f", "Sprites/NPC/npc_chusau" };
            string portrait = portraits[_rng.Next(portraits.Length)];
            return new StreetEventData
            {
                Kind = StreetEventKind.FakeBill500kScam,
                Title = GameLocalization.T("Tờ 500 Ngàn Giờ Phà Chạy", "Rushed 500k Bill at Ferry Boarding"),
                SpeakerName = GameLocalization.T("Khách Vội Lên Phà", "Rushed Ferry Passenger"),
                PortraitPath = portrait,
                NarrativeText = GameLocalization.T(
                    "Lấy lẹ giùm tui 10 tờ đài nhà đi chủ quầy! Cầm tờ 500 ngàn thối lẹ tui 400 ngàn nghen, còi phà hú ngoài bến rồi kìa!",
                    "Quick, grab me 10 home-station tickets! Here's a 500k bill — hurry with my 400k change, the ferry horn is blowing!"),
                HintText = GameLocalization.T(
                    "<i>Tờ 500k đặt gấp đôi trên bàn — rọi Đèn UV soi dây bảo hiểm trước khi thối!</i>",
                    "<i>A folded 500k bill sits on the desk — sweep UV Lamp over the thread before giving change!</i>"),
                BillIsFake500k = isFake,
                OptionALabel = GameLocalization.T("Nhận tiền & thối 400 ngàn tiền lẻ", "Accept bill & give 400k change"),
                OptionBLabel = GameLocalization.T("Đẩy trả tờ tiền, không bán", "Push bill back & refuse"),
                OptionCLabel = GameLocalization.T("Giữ chặt tờ tiền & hô Công An bến phà!", "Hold bill & call pier police!")
            };
        }

        private StreetEventData BuildSnatchThiefEvent()
        {
            return new StreetEventData
            {
                Kind = StreetEventKind.SnatchThiefDistraction,
                Title = "Dàn Cảnh Chôm Vé!",
                SpeakerName = "Gã Hỏi Đường",
                PortraitPath = "Sprites/NPC/npc_baydaolam",
                NarrativeText = "Ủa chủ quầy! Ngoài cầu tàu có ai làm rớt cái bóp da xuống sông kìa... — KÌA! Bàn tay đồng bọn đang thò vô rút cọc vé trên bàn!!",
                HintText = "<i>Chộp ngay bàn tay đang rụt về trước khi nó nhảy lên xe máy!</i>",
                OptionALabel = "CHỤP CỔ TAY NÓ!!",
                OptionBLabel = "",
                OptionCLabel = ""
            };
        }

        private StreetEventData BuildDrunkCustomerEvent(bool hasAnhHaiProtection)
        {
            return new StreetEventData
            {
                Kind = StreetEventKind.DrunkCustomerScene,
                Title = "Khách Xỉn Rượu Quậy Sạp",
                SpeakerName = "Ông Bảy Xỉn",
                PortraitPath = "Sprites/NPC/npc_chusau",
                NarrativeText = "<i>(Nồng nặc mùi đế Gò Đen)</i> Sạp mày bán số xui tận mạng! Tao mua ba chiều trật cả ba, nay không đền tao đập bể cái tủ kính này!",
                HintText = "<i>Bà con đi ngang đứng lại coi đông nghẹt trước cửa sạp.</i>",
                OptionALabel = "Rót ly trà đá mát, biếu 2 tờ vé dỗ ổng về",
                OptionBLabel = hasAnhHaiProtection ? "Nháy mắt gọi mấy thằng đệ Anh Hai ra dắt đi" : "Nhờ dân phòng xã xuống giải tán",
                OptionCLabel = "Quát đuổi thẳng ra khỏi bến"
            };
        }

        private StreetEventData BuildFortuneTellerEvent()
        {
            return new StreetEventData
            {
                Kind = StreetEventKind.WanderingFortuneTeller,
                Title = "Ông Thầy Quẻ Xăm Dạo",
                SpeakerName = "Thầy Tư Quẻ Xăm",
                PortraitPath = "Sprites/NPC/npc_ongtu",
                NarrativeText = "Cho lão xin ngụm nước mưa đỡ khát... Lão ngó bàn thờ thấy chiều nay sạp có vận động. Gửi lão trăm bạc tiền nhang đèn, lão gieo quẻ chỉ cho con số sáng chiều 4h15!",
                HintText = "<i>Ống xăm tre cũ mòn bóng nước thời gian, chẳng rõ thầy linh thiệt hay thầy dạo.</i>",
                OptionALabel = "Gửi 100 ngàn xin một quẻ số chiều nay",
                OptionBLabel = "Rót ly trà mời thầy uống rồi thôi",
                OptionCLabel = ""
            };
        }
    }
}
