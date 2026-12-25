using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    [Serializable]
    public class ViralCameoDefinition
    {
        public string Id;
        public string DisplayName;
        public string TitleBadge;
        public string PortraitPath;
        public string LuckyTwoDigits;
        public int TicketsRequested;
        public long CashOffered;
        public string OpeningDialogue;
        public string SubHint;
        public long ViralTipAmount;
        public int GoodMarketShareDelta;
        public int GoodReputationDelta;
        public int GoodKarmaDelta;
        public int BadMarketShareDelta;
        public int BadReputationDelta;
        public string GoodReactionLine;
        public string BadReactionLine;
        public string GoodNewsHeadline;
        public string BadNewsHeadline;
        public bool GrantsFakeBillImmunity;
        public bool BoostsAllSellersLoyalty;

        public ViralCameoDefinition(
            string id, string displayName, string titleBadge, string portraitPath,
            string luckyTwoDigits, int ticketsRequested, long cashOffered,
            string openingDialogue, string subHint,
            long viralTipAmount, int goodMs, int goodRep, int goodKarma,
            int badMs, int badRep,
            string goodReaction, string badReaction,
            string goodNews, string badNews,
            bool grantsFakeBillImmunity = false, bool boostsAllSellersLoyalty = false)
        {
            Id = id;
            DisplayName = displayName;
            TitleBadge = titleBadge;
            PortraitPath = portraitPath;
            LuckyTwoDigits = luckyTwoDigits;
            TicketsRequested = ticketsRequested;
            CashOffered = cashOffered;
            OpeningDialogue = openingDialogue;
            SubHint = subHint;
            ViralTipAmount = viralTipAmount;
            GoodMarketShareDelta = goodMs;
            GoodReputationDelta = goodRep;
            GoodKarmaDelta = goodKarma;
            BadMarketShareDelta = badMs;
            BadReputationDelta = badRep;
            GoodReactionLine = goodReaction;
            BadReactionLine = badReaction;
            GoodNewsHeadline = goodNews;
            BadNewsHeadline = badNews;
            GrantsFakeBillImmunity = grantsFakeBillImmunity;
            BoostsAllSellersLoyalty = boostsAllSellersLoyalty;
        }
    }

    /// <summary>
    /// 15 legally safe, affectionate Vietnamese internet &amp; pop-culture parody VIP Cameos.
    /// Zero real names, zero trademarks, 100% PG-13 Southern Mekong humor, unique LuckyTwoDigits.
    /// </summary>
    public static class ViralCameoEngine
    {
        public static readonly List<ViralCameoDefinition> Catalog = new List<ViralCameoDefinition>
        {
            new ViralCameoDefinition(
                "cameo_toc_truong", "Tộc Trưởng Bến Đò", "Kênh Đêm Miền Sông",
                "Sprites/NPC/npc_cameo_toc_truong", "89", 2, 200000,
                "Ê chủ sạp ơi, anh vừa tắt buổi tâm sự đêm khuya ghé xuống miền Tây hóng gió sông. Lựa giùm anh <b>2 tờ</b> đuôi <b>[89]</b> đẹp đẹp coi — tối nay anh lên sóng khen sạp em cho cả xóm biết luôn!",
                "<i>Tai nghe đèn đỏ, tay cầm hũ khô bò — đặt tờ 200 ngàn.</i>",
                90000, 8, 6, 2, -6, -5,
                "Tộc Trưởng cười khà giơ ngón cái: 'Sạp này uy tín thiệt chớ! Tối anh nhắc tên cho cả bộ tộc ghé mua!'",
                "Tộc Trưởng cau mày lắc đầu: 'Ủa chọn trật số với thối kỳ vậy em? Thôi để tối anh kể chuyện cảnh giác vậy!'",
                "Clip 'Tộc Trưởng Bến Đò review sạp vé 4h15 mát tay' leo top thịnh hành — khách kéo tới đông nghịt!",
                "Dân mạng xôn xao vụ Tộc Trưởng Bến Đò than sạp 4h15 đếm lộn tiền thối ngay trên sóng đêm!"),

            new ViralCameoDefinition(
                "cameo_hoa_khoi_live", "Hoa Khôi Đèn Tròn", "Chiến Thần Chốt Đơn",
                "Sprites/NPC/npc_cameo_hoa_khoi_live", "02", 3, 200000,
                "Chào cả nhà yêu ơi! Em đang quay thử thách đi chợ nổi miền Tây săn số đẹp. Chủ sạp rút nhanh giùm em <b>3 tờ</b> đuôi <b>[02]</b> nha, đúng chuẩn em tặng liền chục chai trà xanh!",
                "<i>Vòng đèn tròn sáng trưng, tay cầm ly matcha — đặt tờ 200 ngàn.</i>",
                85000, 9, 5, 1, -7, -6,
                "Hoa Khôi Đèn Tròn vỗ tay: 'Mười điểm không có nhưng! Chốt đơn sạp vé 4h15 uy tín nhất bến phà nha cả nhà!'",
                "Hoa Khôi tắt đèn tròn phụng phịu: 'Trời ơi chọn số chậm với sai rồi, em phải review công tâm là hơi tụt mood đó!'",
                "Video 'Chốt đơn 3 tờ vé 4h15 tại bến đò miền Tây' đạt triệu view — Sạp Bà Sáu Mập xanh mặt!",
                "Cư dân mạng bàn tán clip Hoa Khôi Đèn Tròn chấm sạp 4h15 chưa tròn điểm phục vụ!"),

            new ViralCameoDefinition(
                "cameo_nu_game_thu", "Nữ Game Thủ Tai Mèo", "Cao Thủ Chảo Gang",
                "Sprites/NPC/npc_cameo_nu_game_thu", "00", 2, 100000,
                "Hú hú chủ sạp! Em mới leo hạng xong rủ cả hội xuống miệt vườn ăn trái cây. Tìm giùm em <b>2 tờ</b> đuôi <b>[00]</b> tròn trĩnh lấy hên vòng bo cuối nha!",
                "<i>Tai nghe tai mèo hồng, móc khóa chảo gang — đưa tờ 100 ngàn.</i>",
                70000, 7, 5, 2, -5, -4,
                "Nữ Game Thủ cười tít mắt: 'Đỉnh nóc kịch trần! Lần sau em kéo nguyên đội chạy ghe qua mua tiếp!'",
                "Nữ Game Thủ xịu mặt: 'Ôi đưa trật đuôi [00] rồi, hụt mất pha bo cuối đẹp của em luôn!'",
                "Hội game thủ miền Tây rủ nhau check-in sạp vé 4h15 theo lời khen của Nữ Game Thủ Tai Mèo!",
                "Tin bên lề: Nữ Game Thủ Tai Mèo than bị nhầm vé ở bến đò khiến vài bạn trẻ quay xe."),

            new ViralCameoDefinition(
                "cameo_dua_vang", "Anh Út Đũa Vàng", "Cơ Thủ Miệt Vườn",
                "Sprites/NPC/npc_cameo_dua_vang", "11", 2, 100000,
                "Chào ông bạn! Tui vừa đánh giao lưu vài cơ ngoài thị trấn ghé ngang làm ly trà đá. Lấy tui <b>2 tờ</b> đuôi <b>[11]</b> thẳng tắp như cặp đũa tre coi, ăn may chiều nay đãi cả bến!",
                "<i>Nón kéo thấp, kính mát đen, túi cài đôi đũa tre — đưa 100 ngàn.</i>",
                75000, 7, 5, 2, -5, -4,
                "Anh Út Đũa Vàng gật đầu sắc lẹm: 'Chuẩn từng milimet như bi băng ba! Khéo tay lắm chủ sạp!'",
                "Anh Út lắc đầu: 'Lệch cơ rồi bạn hiền ơi, chọn sai số là trật lỗ mười ngay!'",
                "Cả CLB bida thị trấn kéo xuống bến đò mua vé sau khi Anh Út Đũa Vàng khen sạp 4h15 chuẩn chỉ!",
                "Anh Út Đũa Vàng kể chuyện bị thối lệch ở bến phà làm mấy anh em thị trấn hơi e dè."),

            new ViralCameoDefinition(
                "cameo_ong_hoang_nhac", "Ông Hoàng Kim Sa", "Giọng Ca Ánh Đèn",
                "Sprites/NPC/npc_cameo_ong_hoang_nhac", "99", 3, 200000,
                "Quý vị ơi, chiều bến sông gió mát mà thiếu chút lộc thì uổng lắm! Lựa riêng cho anh <b>3 tờ</b> đuôi <b>[99]</b> lấp lánh nhất kệ, hát xong đêm hội chợ anh đãi cả xóm!",
                "<i>Tóc mái ánh bạc, áo vest kim sa khăn lụa — đặt tờ 200 ngàn.</i>",
                120000, 8, 6, 2, -6, -6,
                "Ông Hoàng Kim Sa xoay khăn cười vang: 'Tuyệt vời! Sạp nhỏ mà phong thái rất nghệ sĩ — gửi em chút lộc cà phê!'",
                "Ông Hoàng nhíu mày chỉnh cổ áo: 'Đếm lộn vậy là mất nhịp rồi cưng ơi, phải chuẩn từng phách chứ!'",
                "Đêm nhạc hội chợ xã bùng nổ khi Ông Hoàng Kim Sa khen sạp vé 4h15 trên sân khấu!",
                "Khán giả hội chợ xì xào chuyện Ông Hoàng Kim Sa chê sạp bến đò phục vụ lúng túng."),

            new ViralCameoDefinition(
                "cameo_anh_ba_ca_si", "Anh Ba Đại Gia Đình", "Giọng Ca Tình Quê",
                "Sprites/NPC/npc_cameo_anh_ba_ca_si", "68", 2, 100000,
                "Chào đại gia đình bến đò thân thương! Anh Ba ghé thăm bà con tiện mua <b>2 tờ</b> đuôi <b>[68]</b> Lộc Phát lấy duyên — chủ sạp lựa giúp anh Ba nha, thương bà con nhiều lắm!",
                "<i>Sơ mi trắng ghi-lê bạc, chắp tay cúi chào — đưa tờ 100 ngàn.</i>",
                95000, 8, 8, 5, -5, -6,
                "Anh Ba cúi chào cảm kích: 'Quý hóa quá! Chúc sạp làm ăn phát tài, có đức mặc sức mà ăn nha đại gia đình!'",
                "Anh Ba mỉm cười hiền nhưng hơi buồn: 'Chắc em mệt nên nhầm chút xíu, lần sau cẩn thận hơn cho bà con vui nha!'",
                "Anh Ba Đại Gia Đình ghé tặng gạo từ thiện ngay trước sạp 4h15 — mấy cô chú bán dạo phấn khởi hẳn!",
                "Bà con xóm sông nhắc nhau chủ sạp hôm qua hơi lơ đễnh lúc Anh Ba ghé thăm.",
                grantsFakeBillImmunity: false, boostsAllSellersLoyalty: true),

            new ViralCameoDefinition(
                "cameo_mua_quat", "Cậu Ba Múa Quạt", "Dân Chơi Xóm Cầu",
                "Sprites/NPC/npc_cameo_mua_quat", "93", 2, 100000,
                "Ối giời ơi bến sông nay vui thế! Chủ sạp lên nhạc lấy cho cậu <b>2 tờ</b> đuôi <b>[93]</b> chất chơi coi, chiều trúng cậu múa một đường quạt cho cả chợ nổi lác mắt luôn!",
                "<i>Tóc bờm ngựa, áo khoác rượu vang, tay múa quạt — đưa 100 ngàn.</i>",
                65000, 7, 3, 0, -5, -4,
                "Cậu Ba làm một đường quạt mượt mà: 'Ảo thật đấy! Chủ sạp nhanh tay ghê, tối nay bến này là nhất!'",
                "Cậu Ba khựng tay quạt: 'Ô kìa trật đuôi [93] rồi ông giáo ơi, tụt hết cả cảm hứng!'",
                "Clip thanh niên bến đò nhảy múa quạt ăn mừng trúng lộc nhỏ trước sạp 4h15 gây bão xóm chợ!",
                "Đám thanh niên xóm cầu trêu nhau sạp 4h15 chọn lệch số của Cậu Ba Múa Quạt."),

            new ViralCameoDefinition(
                "cameo_thay_dao_ly", "Thầy Đạo Lý Hoa Hồng", "Triết Gia Mạng Xã Hội",
                "Sprites/NPC/npc_cameo_thay_dao_ly", "86", 2, 100000,
                "Xã hội này chỉ có làm, chịu khó, cần cù thì bù siêng năng... nhưng 4h15 chiều cũng phải có <b>2 tờ</b> đuôi <b>[86]</b> Phát Lộc nha em! Chọn chuẩn giùm thầy coi!",
                "<i>Áo hoa, dây chuyền vàng, cài cành hoa hồng — đưa 100 ngàn.</i>",
                80000, 6, 4, 1, -6, -4,
                "Thầy gật gù giơ cành hoa hồng: 'Có làm thì mới có ăn! Sạp em nhanh nhạy vậy sớm muộn cũng lên tổng đại lý!'",
                "Thầy lắc đầu nghiêm giọng: 'Không làm kỹ mà đòi có ăn thì chỉ có ăn... mắng của khách thôi em nhé!'",
                "Câu nói 'Muốn đổi đời 4h15 phải ghé đúng sạp có tâm' của Thầy Đạo Lý Hoa Hồng lan truyền khắp chợ!",
                "Thầy Đạo Lý Hoa Hồng quay clip giảng đạo ngay bờ sông về chuyện đếm tiền thiếu tập trung."),

            new ViralCameoDefinition(
                "cameo_hai_vung_cao", "Anh Hai Vùng Cao", "Thợ Săn Đặc Sản",
                "Sprites/NPC/npc_cameo_hai_vung_cao", "24", 2, 100000,
                "Chào anh em miền Tây sông nước nhé! Anh Hai từ núi cao xuống quay món cá lóc nướng trui, ghé thử vận may <b>2 tờ</b> đuôi <b>[24]</b> coi duyên Bắc-Nam thế nào!",
                "<i>Áo gile rêu, tay cầm máy quay chống rung — đưa 100 ngàn.</i>",
                85000, 8, 6, 3, -5, -5,
                "Anh Hai giơ điện thoại quay sạp: 'Tuyệt vời ông mặt trời! Người miền Tây vừa thật thà vừa hào sảng — tặng em gói thịt trâu gác bếp!'",
                "Anh Hai cười gượng tắt máy quay: 'Ối hơi nhầm số rồi em ơi, thôi coi như kỷ niệm vui chuyến đi vậy!'",
                "Tập vlog 'Ẩm thực bến đò & sạp vé 4h15 hiếu khách' của Anh Hai Vùng Cao hút khách du lịch ùn ùn!",
                "Khách phương xa xem vlog thấy sạp 4h15 hơi bối rối khi chọn số nên ghé sang sạp đối diện."),

            new ViralCameoDefinition(
                "cameo_thoat_bay_bien_gioi", "Tư Bơi Về Quê", "Người Thoát Bẫy Biên Giới",
                "Sprites/NPC/npc_cameo_thoat_bay_bien_gioi", "49", 1, 50000,
                "May quá về tới đất quê mình rồi chú ơi... Hồi tháng trước tui nghe lời dụ 'việc nhẹ lương cao' suýt kẹt luôn bên kia biên giới, phải lội sông trốn về. Bán giùm tui <b>1 tờ</b> đuôi <b>[49]</b> giải hạn đi chú!",
                "<i>Áo thun lấm bùn sông, mắt rưng rưng — xòe tờ 50 ngàn nhàu.</i>",
                45000, 6, 9, 10, -4, -8,
                "Anh Tư rưng rưng cảm ơn rồi ghé tai dặn nhỏ: 'Cảm ơn chú tử tế! Tui mới thấy tụi lừa đảo rải tiền 500 ngàn giả ngoài bến — tui đi báo dân phòng dọn sạch tụi nó hai bữa nay cho chú yên tâm!'",
                "Anh Tư thở dài buồn bã: 'Về tới quê mà cũng gặp cảnh tính nhầm... Thôi tui đi báo công an bến rồi về nhà mẹ vậy.'",
                "Câu chuyện anh Tư thoát bẫy 'việc nhẹ lương cao' được chủ sạp 4h15 tiếp đón tử tế khiến cả bến đò cảm động — tụi rải tiền giả dạt sạch!",
                "Bà con xót xa khi nghe anh Tư mới thoát nạn về quê ghé sạp lại bị tính lộn tiền.",
                grantsFakeBillImmunity: true, boostsAllSellersLoyalty: false),

            new ViralCameoDefinition(
                "cameo_so_muoi_soc_xanh", "Anh Mười Sọc Xanh", "Huyền Thoại Bóng Tròn",
                "Sprites/NPC/npc_cameo_so_muoi_soc_xanh", "10", 2, 200000,
                "Xin chào bạn! Tui đi du lịch sông nước thích quá chừng, nghe nói ở đây 4h15 vui như đá chung kết. Lấy giùm tui <b>2 tờ</b> đuôi <b>[10]</b> số áo kỷ niệm nha — gracias!",
                "<i>Áo sọc xanh trắng số 10, cầm bình trà thảo mộc — đặt 200 ngàn.</i>",
                110000, 10, 8, 3, -6, -5,
                "Anh Mười Sọc Xanh mỉm cười vỗ ngực áo số 10: 'Muy bien! Sạp vé nhỏ mà tinh tế như pha kiến tạo — tặng bạn tiền cà phê nhé!'",
                "Anh Mười nhún vai cười hiền: 'Ối chưa đúng đuôi [10] rồi bạn ơi, hẹn trận lượt về nha!'",
                "Bức ảnh Anh Mười Sọc Xanh uống trà đá trước sạp vé 4h15 gây sốt toàn quốc — khách kéo tới chụp ảnh nườm nượp!",
                "Dân mạng tiếc hùi hụi khi chủ sạp bến đò hồi hộp chọn nhầm số áo của Anh Mười Sọc Xanh!"),

            new ViralCameoDefinition(
                "cameo_so_bay_ao_do", "Anh Bảy Nước Lọc", "Vua Ghi Bàn Kỷ Luật",
                "Sprites/NPC/npc_cameo_so_bay_ao_do", "07", 2, 200000,
                "Nước ngọt dẹp qua một bên, uống nước lọc mới khỏe! Chủ sạp lấy thật nhanh giùm tôi <b>2 tờ</b> đuôi <b>[07]</b> chuẩn chỉnh — chiều nay nổ giải là tôi hô vang cả bến đò luôn!",
                "<i>Áo đỏ thẫm số 07, cầm chai nước lọc trong veo — đưa 200 ngàn.</i>",
                110000, 10, 7, 2, -7, -5,
                "Anh Bảy xoay người bật nhảy vung tay: 'SIUUU!! Rất kỷ luật, rất chuyên nghiệp — sạp 4h15 số một bến sông!'",
                "Anh Bảy lắc đầu chỉ chai nước lọc: 'Thiếu tập trung rồi bạn ơi! Phải rèn luyện thêm độ chính xác mới vô địch được!'",
                "Khoảnh khắc Anh Bảy Nước Lọc hô 'SIUUU!' ngay cầu tàu trước sạp 4h15 phủ sóng khắp mọi mặt báo!",
                "Anh Bảy Nước Lọc lắc đầu rời sạp vì chủ quầy tính toán chưa đủ tốc độ kỷ luật."),

            new ViralCameoDefinition(
                "cameo_du_khach_kinh_tron", "Cô Bé Kính Tròn", "Du Khách Xứ Hoa Anh Đào",
                "Sprites/NPC/npc_cameo_du_khach_kinh_tron", "39", 2, 100000,
                "Xin chào! Em từ xứ hoa anh đào sang miền Tây đi chợ nổi chụp ảnh bằng máy phim. Nghe bảo số <b>[39]</b> đọc giống lời cảm ơn lại là số Thần Tài nhỏ — lựa giùm em <b>2 tờ</b> nha!",
                "<i>Nón cói, kính tròn vàng, đeo máy ảnh phim — đưa 100 ngàn.</i>",
                90000, 9, 7, 3, -5, -5,
                "Cô Bé Kính Tròn giơ máy phim chụp một tấm ảnh kỷ niệm rồi cúi đầu: 'San-kyuu! Cảm ơn chủ sạp rất nhiều, bến sông đẹp quá!'",
                "Cô Bé Kính Tròn chỉnh lại cặp kính tròn: 'Ơ... hình như nhầm đuôi [39] mất rồi, tiếc quá đi!'",
                "Bộ ảnh phim 'Hoàng hôn 4h15 bên bến đò miền Tây' của Cô Bé Kính Tròn lên trang bìa tạp chí du lịch!",
                "Cô Bé Kính Tròn ghi chú trong nhật ký du lịch rằng sạp bến đò hôm nay hơi nhầm lẫn khi giao vé."),

            new ViralCameoDefinition(
                "cameo_chu_tiem_banh_mi", "Anh Chủ Tiệm Bánh Mì", "Tư Vấn Tình Cảm Bến Phà",
                "Sprites/NPC/npc_cameo_chu_tiem_banh_mi", "91", 2, 100000,
                "Không sao em ơi, cuộc đời có lúc trật lúc trúng, quan trọng là cứ sống đàng hoàng! Lấy cho anh <b>2 tờ</b> đuôi <b>[91]</b> đi, anh mua hộ mấy đứa nhân viên tiệm bánh mì dưới phố!",
                "<i>Kính vuông, tạp dề đỏ trắng, ôm túi bánh mì — đưa 100 ngàn.</i>",
                80000, 7, 7, 4, -5, -5,
                "Anh Chủ Tiệm Bánh Mì dúi tặng thêm ổ bánh mì nóng: 'Chuẩn bài luôn em! Làm ăn có tâm thế này khách không bỏ đi đâu được!'",
                "Anh Chủ Tiệm thở dài vỗ vai: 'Úi chà lộn rồi em ơi, bình tĩnh đếm kỹ lại chút chứ đừng cuống!'",
                "Anh Chủ Tiệm Bánh Mì lên sóng kể chuyện sạp vé 4h15 thật thà, dân văn phòng đặt mua ké rần rần!",
                "Anh Chủ Tiệm Bánh Mì nhắc nhẹ chuyện tính nhầm ở bến đò khiến vài khách quen hỏi thăm."),

            new ViralCameoDefinition(
                "cameo_ca_si_tap_ta", "Cô Nàng Tạ Hồng", "Giọng Ca Phòng Tập",
                "Sprites/NPC/npc_cameo_ca_si_tap_ta", "55", 2, 100000,
                "Chào chủ sạp! Em mới chạy bộ dọc bờ sông tập thể lực xong, ghé mua <b>2 tờ</b> đuôi <b>[55]</b> cho cân đối đôi bên. Lấy chuẩn giùm em kẻo em phải gánh thêm chục cái tạ nha!",
                "<i>Tóc buộc cao, áo bạc hà, cầm quả tạ hồng — đưa 100 ngàn.</i>",
                85000, 8, 6, 2, -5, -4,
                "Cô Nàng Tạ Hồng cười giòn tan nâng nhẹ quả tạ hồng: 'Nhanh gọn nhẹ! Quá ưng cái bụng luôn chủ sạp ơi!'",
                "Cô Nàng Tạ Hồng chống nạnh trêu: 'Ê chọn lộn đuôi [55] rồi đó nha, coi chừng mất khách mối đó!'",
                "Cô Nàng Tạ Hồng đăng ảnh check-in cầm vé 4h15 sau buổi chạy bộ — cả xóm kéo nhau ra bến mua ủng hộ!",
                "Cô Nàng Tạ Hồng kể vui chuyện sạp 4h15 chọn lệch đôi số [55] làm bà con cười ồ.")
        };

        public static ViralCameoDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Catalog.FirstOrDefault(c => c.Id == id);
        }

        /// <summary>
        /// Deterministically selects one VIP cameo on even days (Days 2, 4, 6, 8...)
        /// prioritizing cameos the player hasn't met yet so all 15 rotate cleanly across runs!
        /// </summary>
        public static ViralCameoDefinition PickForDay(int day, int runSeed, List<string> metCameoIds)
        {
            if (day < 2 || day % 2 != 0) return null;
            int slotIndex = (day / 2) - 1;
            var unmet = metCameoIds != null
                ? Catalog.Where(c => !metCameoIds.Contains(c.Id)).ToList()
                : new List<ViralCameoDefinition>(Catalog);
            var pool = unmet.Count > 0 ? unmet : Catalog;
            int hash = unchecked(Math.Abs(runSeed * 486187739 ^ (slotIndex + 1) * 16777619));
            return pool[hash % pool.Count];
        }
    }
}
