using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class DreamBookEngine
    {
        public readonly List<DreamEntry> Entries;

        public DreamBookEngine()
        {
            Entries = new List<DreamEntry>
            {
                new DreamEntry(1, "Ông Địa cười híp mắt", new[] { "ông địa", "thổ địa", "bụng bự" }, new[] { "38", "78" }, "Thổ", "TD", "Lộc lớn vào nhà, rất hợp Đài Tây Đô."),
                new DreamEntry(2, "Thần Tài gõ cửa", new[] { "thần tài", "râu trắng", "thỏi vàng" }, new[] { "39", "79" }, "Kim", "TD", "Tiền vô như nước, hợp đầu đuôi."),
                new DreamEntry(3, "Rắn hổ mang bò lên ghe", new[] { "rắn", "hổ mang", "bò" }, new[] { "32", "72" }, "Hỏa", "MD", "Đề phòng tiểu nhân nhưng hay về giải nhỏ."),
                new DreamEntry(4, "Cá lóc đồng nhảy vô xuồng", new[] { "cá lóc", "cá quả", "nhảy" }, new[] { "30", "70" }, "Thủy", "SH", "Điềm ăn nên làm ra ở bến nước."),
                new DreamEntry(5, "Lục bình trôi ngập sông", new[] { "lục bình", "hoa tím", "trôi" }, new[] { "16", "61" }, "Mộc", "CL", "Nước lớn có duyên với khách phương xa."),
                new DreamEntry(6, "Cầu khỉ gãy giữa rạch", new[] { "cầu khỉ", "gãy cầu", "té sông" }, new[] { "04", "44" }, "Mộc", "XD", "Số tử nhưng ngược vía lại hay nổ lô."),
                new DreamEntry(7, "Mưa rào đổ mái tôn", new[] { "mưa rào", "dông", "sấm chớp" }, new[] { "07", "47" }, "Thủy", "MD", "Trời đổ lộc mát, hay về đài Mũi Đước."),
                new DreamEntry(8, "Ghe tam bản chìm giữa dòng", new[] { "ghe chìm", "xuồng lật", "nước xoáy" }, new[] { "26", "66" }, "Thủy", "CL", "Cẩn thận mất vốn, kỵ ôm vé quá tay."),
                new DreamEntry(9, "Chó vàng sủa cổng", new[] { "chó vàng", "cún", "sủa" }, new[] { "11", "51", "91" }, "Thổ", "TD", "Giữ của rất tốt, đề phòng kẻ gian."),
                new DreamEntry(10, "Mèo mướp nhảy bàn thờ", new[] { "mèo", "mướp", "bàn thờ" }, new[] { "14", "54", "94" }, "Mộc", "TS", "Điềm biến động tâm linh ngày rằm."),
                new DreamEntry(11, "Nải chuối xiêm chín rộ", new[] { "chuối", "nải chuối", "chín" }, new[] { "23", "63" }, "Mộc", "XD", "Nên mua chuối xiêm dâng Ông Địa."),
                new DreamEntry(12, "Trái dừa rụng trúng đầu", new[] { "dừa", "rụng", "vườn dừa" }, new[] { "09", "90" }, "Thủy", "XD", "Đích thị vía Đài Xứ Dừa."),
                new DreamEntry(13, "Cá sấu nổi đầu giữa bến", new[] { "cá sấu", "rình", "hàm răng" }, new[] { "58", "85" }, "Thủy", "MD", "Nguy hiểm rình rập — coi chừng công an mật!"),
                new DreamEntry(14, "Bà cố về dặn dò", new[] { "bà cố", "người khuất", "ông nội" }, new[] { "03", "43", "83" }, "Kim", "TS", "Lộc người âm cho, nhớ thắp nhang thành tâm."),
                new DreamEntry(15, "Đám cưới rước dâu bằng ghe", new[] { "đám cưới", "áo dài đỏ", "rước dâu" }, new[] { "02", "20", "62" }, "Hỏa", "SH", "Hỷ sự tới gần, tăng uy tín quầy."),
                new DreamEntry(16, "Lửa cháy chòi lá", new[] { "lửa cháy", "khói đen", "chòi lá" }, new[] { "27", "67" }, "Hỏa", "TS", "Cực nóng — coi chừng cháy túi nếu ghi đề lớn."),
                new DreamEntry(17, "Đàn cò trắng bay qua ruộng", new[] { "cò trắng", "cánh đồng", "bay" }, new[] { "00", "50" }, "Kim", "SH", "Bình an, hợp khách cầu may nhẹ nhàng."),
                new DreamEntry(18, "Ếch kêu râm ran sau mưa", new[] { "ếch", "nhái", "sau mưa" }, new[] { "24", "64" }, "Thủy", "CL", "Mùa nước nổi mang tài nhỏ đều đặn."),
                new DreamEntry(19, "Trâu cày lội bùn", new[] { "trâu", "sừng trâu", "bùn" }, new[] { "09", "49", "89" }, "Thổ", "SH", "Làm ăn chậm mà chắc, kỵ đường tắt."),
                new DreamEntry(20, "Bướm đêm đậu đèn cà na", new[] { "bướm đêm", "ngài", "đèn đỏ" }, new[] { "19", "59", "99" }, "Hỏa", "TS", "Điềm âm rất nặng — đêm nay có thể gặp Ghe Ma."),
                new DreamEntry(21, "Nhặt được nhẫn vàng dưới bùn", new[] { "nhẫn vàng", "vàng ròng", "nhặt" }, new[] { "18", "68" }, "Kim", "TD", "Lộc phát (68), dân bến phà rất chuộng."),
                new DreamEntry(22, "Đánh bài / Lắc bầu cua", new[] { "bầu cua", "xúc xắc", "đánh bài" }, new[] { "12", "52" }, "Hỏa", "CL", "Máu đỏ đen nổi lên, dễ bị rủ ghi lô đề."),
                new DreamEntry(23, "Tiền bay đầy trời", new[] { "tiền giấy", "tiền bay", "cọc tiền" }, new[] { "12", "62", "86" }, "Kim", "TD", "Của thiên trả địa — soi kỹ kẻo dính tiền âm phủ."),
                new DreamEntry(24, "Rụng răng cửa chảy máu", new[] { "rụng răng", "máu", "đau răng" }, new[] { "31", "69" }, "Hỏa", "MD", "Điềm hao tài nếu làm chuyện thất đức."),
                new DreamEntry(25, "Chim bìm bịp kêu nước lớn", new[] { "bìm bịp", "nước lớn", "thủy triều" }, new[] { "21", "71" }, "Thủy", "XD", "Báo hiệu sắp có khách sộp cặp bến."),
                new DreamEntry(26, "Nhang cuốn tàn tròn vo", new[] { "tàn nhang", "nhang cuốn", "khói" }, new[] { "33", "77" }, "Hỏa", "TD", "Đại cát! Vé ế hôm nay có thể mang lộc trời."),
                new DreamEntry(27, "Rùa vàng bò lên bờ kè", new[] { "rùa", "mai rùa", "bờ kè" }, new[] { "27", "67" }, "Thổ", "CL", "Trường thọ & bền vững, rất hợp Đài Cửu Long."),
                new DreamEntry(28, "Khỉ leo cây bần ven sông", new[] { "khỉ", "cây bần", "trái bần" }, new[] { "23", "63" }, "Mộc", "MD", "Kẻ láu cá ghé quầy — soi kỹ vé cạo sửa!"),
                new DreamEntry(29, "Tàu lớn kéo còi hú vang", new[] { "tàu lớn", "còi hú", "sóng lớn" }, new[] { "13", "53" }, "Kim", "CL", "Biến cố lớn — coi chừng Công An hoặc giang hồ."),
                new DreamEntry(30, "Bông sen nở giữa đêm trăng", new[] { "hoa sen", "trăng rằm", "đầm sen" }, new[] { "45", "95" }, "Thủy", "SH", "Thanh tịnh hóa giải oán khí, đích thị Đài Sen Hồng."),
            };
        }

        public DreamEntry GetById(int id)
        {
            return Entries.FirstOrDefault(e => e.Id == id) ?? Entries[0];
        }

        public List<DreamEntry> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return Entries;
            string q = query.Trim().ToLowerInvariant();
            return Entries.Where(e =>
                e.Title.ToLowerInvariant().Contains(q) ||
                e.FolkloreNote.ToLowerInvariant().Contains(q) ||
                e.Element.ToLowerInvariant().Contains(q) ||
                e.Keywords.Any(k => k.ToLowerInvariant().Contains(q)) ||
                e.LuckyNumbers.Any(n => n.Contains(q))
            ).ToList();
        }

        public (bool matchedNumber, bool matchedStation, int reputationBonus, long tipBonus) EvaluateDreamSale(int dreamId, TicketData soldTicket)
        {
            var entry = GetById(dreamId);
            if (soldTicket == null) return (false, false, -2, 0);

            bool matchedNum = entry.LuckyNumbers.Contains(soldTicket.LastTwoDigits);
            bool matchedStation = string.Equals(entry.PreferredStation, soldTicket.StationCode, StringComparison.OrdinalIgnoreCase);

            if (matchedNum && matchedStation) return (true, true, 5, 15000);
            if (matchedNum) return (true, false, 3, 5000);
            return (false, matchedStation, -1, 0);
        }
    }
}
