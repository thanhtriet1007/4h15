using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public enum WeeklyModifierType
    {
        None = 0,
        FloodSeason = 1,          // Tuần 2: Mùa nước nổi — mưa dày, người bán dạo ế vé, rộ tiền giả 500k
        CountyCrackdown = 2,      // Tuần 3: Cao điểm truy quét — Heat tăng x1.4, Công An chìm nói giọng rặt
        PowerOutageStorm = 3,     // Cúp điện chiều mưa — quầy tối om chỉ soi đèn dầu
        GhostMonth = 4            // Tháng Cô Hồn — Ghe Ma xuất hiện dày, điềm tâm linh mạnh gấp đôi
    }

    public enum AgencyTier
    {
        Tier4_WoodenStall = 4,    // Sạp Gỗ Bến Đò (Ngày 1..30)
        Tier3_FloatingMarket = 3, // Quầy Chợ Nổi (Endless 31..45)
        Tier2_TownAgency = 2,     // Đại Lý Thị Trấn (Endless 46..60)
        Tier1_MekongMaster = 1    // Tổng Đại Lý Miền Tây (Endless 61+)
    }

    [Serializable]
    public class StoryBlackboard
    {
        public List<string> Flags = new List<string>();
        public int CoBaArcStage = 0;         // 0=Intro, 1=HelpedHospital, -1=RefusedOrScammed, 2=Rewarded
        public int AnhHaiArcStage = 0;       // 0=None, 1=PayingProtection, 2=RefusedFight, 3=PartneredSyndicate
        public int PawnRingArcStage = 0;     // 0=None, 1=HoldingRing, 2=ReturnedToWife, -1=KeptRingColdly
        public int RivalShopArcStage = 0;    // 0=None, 1=CompetedClean, 2=SabotagedRival
        public int RiverSpiritArcStage = 0;  // 0=None, 1=FoundOldTicket, 2=AppeasedSpirit, -1=EmbracedCurse

        public long HeldPawnRingLoan = 0;
        public bool ProtectionPaidThisWeek = false;
        public string YesterdayMajorEvent = "";

        public bool HasFlag(string key) => Flags.Contains(key);

        public void SetFlag(string key)
        {
            if (!string.IsNullOrEmpty(key) && !Flags.Contains(key))
                Flags.Add(key);
        }
    }

    [Serializable]
    public class MorningNewspaperEdition
    {
        public int Day;
        public string IssueTitle;
        public string LeadHeadline;
        public string ConsequenceBlurb;
        public string TodayForecastHint;
        public WeeklyModifierType ActiveModifier;
    }

    public static class MorningNewspaperEngine
    {
        public static WeeklyModifierType GetWeeklyModifier(int day, int ascensionLevel)
        {
            if (ascensionLevel >= 5 && day % 5 == 0) return WeeklyModifierType.GhostMonth;
            if (ascensionLevel >= 3 && day % 7 == 0) return WeeklyModifierType.GhostMonth;
            if (day <= 7) return WeeklyModifierType.None;
            if (day <= 14) return WeeklyModifierType.FloodSeason;
            if (day <= 21) return WeeklyModifierType.CountyCrackdown;
            if (day <= 28) return WeeklyModifierType.PowerOutageStorm;
            if (day <= 30) return WeeklyModifierType.GhostMonth;

            // Endless cycling harsh modifiers!
            int cycle = ((day - 1) / 7) % 4;
            switch (cycle)
            {
                case 0: return WeeklyModifierType.FloodSeason;
                case 1: return WeeklyModifierType.CountyCrackdown;
                case 2: return WeeklyModifierType.PowerOutageStorm;
                default: return WeeklyModifierType.GhostMonth;
            }
        }

        public static string GetModifierLabel(WeeklyModifierType mod)
        {
            switch (mod)
            {
                case WeeklyModifierType.FloodSeason:
                    return GameLocalization.T("MÙA NƯỚC NỔI (Mưa dày · Rộ tiền giả 500k)", "FLOOD SEASON (Heavy Rain · Fake 500k Bills)");
                case WeeklyModifierType.CountyCrackdown:
                    return GameLocalization.T("CAO ĐIỂM TRUY QUÉT (Vỏ lãi tuần tra dày · Công An chìm rặt giọng)", "CRACKDOWN WEEK (Heavy Patrols · Fluent Undercover Cops)");
                case WeeklyModifierType.PowerOutageStorm:
                    return GameLocalization.T("BÃO CÚP ĐIỆN (Chiều tối mù phải soi đèn dầu)", "STORM BLACKOUT (Dark Afternoon · Oil Lamp Only)");
                case WeeklyModifierType.GhostMonth:
                    return GameLocalization.T("THÁNG CÔ HỒN (Ghe Ma & Lộc Âm hiện diện dày đặc)", "GHOST MONTH (Frequent Ghost Boats & Dark Omens)");
                default:
                    return GameLocalization.T("Bến Đò Bình Thường", "Calm Ferry Pier");
            }
        }

        public static string GetAgencyTierName(AgencyTier tier)
        {
            switch (tier)
            {
                case AgencyTier.Tier3_FloatingMarket: return GameLocalization.T("Cấp 3 · Quầy Chợ Nổi", "Tier 3 · Floating Market Stall");
                case AgencyTier.Tier2_TownAgency: return GameLocalization.T("Cấp 2 · Đại Lý Thị Trấn", "Tier 2 · Town Agency");
                case AgencyTier.Tier1_MekongMaster: return GameLocalization.T("Cấp 1 · Tổng Đại Lý Miền Tây", "Tier 1 · Mekong Master Agency");
                default: return GameLocalization.T("Cấp 4 · Sạp Gỗ Bến Đò", "Tier 4 · Wooden Pier Stall");
            }
        }

        public static MorningNewspaperEdition GenerateMorningPaper(
            int day, SurvivalStats stats, StoryBlackboard bb, WeeklyModifierType mod, bool isPowerOutageToday)
        {
            bool en = GameLocalization.IsEnglish;
            string consequence;
            if (!string.IsNullOrEmpty(bb.YesterdayMajorEvent))
            {
                consequence = bb.YesterdayMajorEvent;
            }
            else if (stats.TimesSwappedTickets > 0 && bb.HasFlag("swapped_ongtu"))
            {
                consequence = en
                    ? "Pier neighbors whisper about Old Tu falling ill after missing a big prize — eyes glance suspiciously at your stall."
                    : "Xóm bến phà xôn xao chuyện ông Tư mắt mờ đổ bệnh vì hụt giải lớn — vài người bắt đầu liếc dò xét quầy vé của bạn.";
            }
            else if (bb.CoBaArcStage == 1)
            {
                consequence = en
                    ? "Auntie Ba tells the whole floating market how you lent money for little Bi — fruit boats stop by to buy tickets!"
                    : "Cô Ba đi khắp chợ nổi kể chuyện chủ quầy ứng tiền cứu thằng cu Bi — sáng nay mấy ghe trái cây ghé ủng hộ đông hơn hẳn!";
            }
            else if (bb.CoBaArcStage == -1)
            {
                consequence = en
                    ? "Market peddlers warn each other not to take consignment tickets here lest they get stuck with unsold losses."
                    : "Mấy cô bán rau ngoài cầu tàu kháo nhau đừng lấy vé ở sạp này kẻo bị ép ôm vé ế tới trắng tay.";
            }
            else if (bb.RivalShopArcStage == 2)
            {
                consequence = en
                    ? "Breaking: Rival Auntie Sau's stall across the river was cited by local police over suspected forged tickets!"
                    : "Tin nóng: Sạp Bà Sáu Mập bên kia sông vừa bị Công An xã lập biên bản vì nghi dính vé cạo sửa!";
            }
            else if (stats.PoliceHeat >= 50)
            {
                consequence = en
                    ? "Morning coffee regulars gossip about two new county patrol boats anchoring right by the river fork."
                    : "Cà phê sáng đầu cầu bàn tán chuyện Công An huyện mới điều hai chiếc vỏ lãi mới về chốt ngay ngã ba sông.";
            }
            else
            {
                consequence = en
                    ? "Early mist clings to the riverside mangroves as longtail fruit boats putt past the ferry pier."
                    : "Sáng sớm sương còn giăng ngang rặng bần, tiếng máy đuôi tôm chở trái cây rộn ràng chạy qua bến đò.";
            }

            string lead;
            string forecast;
            string rivalStatus = day < 4
                ? ""
                : (stats.MarketShare >= 68
                    ? (en ? " 4h15 Stall dominates the pier — customers leave Auntie Sau's booth in droves!" : " Sạp 4h15 đang áp đảo bến đò, khách bỏ Sạp Bà Sáu Mập kéo qua đây nườm nượp!")
                    : (stats.MarketShare <= 35
                        ? (en ? " WARNING: Auntie Sau across the bridge is stealing nearly all your regulars!" : " CẢNH BÁO: Sạp Bà Sáu Mập bên kia cầu đang giành gần hết khách quen bến phà!")
                        : (en ? " Rival Auntie Sau across the river keeps fighting closely for morning crowds." : " Sạp Bà Sáu Mập bên kia sông vẫn bám sát tranh khách từng buổi sáng.")));

            string clueHint = !string.IsNullOrEmpty(stats.ClueDigitHint) && !string.IsNullOrEmpty(stats.ClueStationCode)
                ? (en ? $" Market chatter tips station {stats.ClueStationCode} for ending [{stats.ClueDigitHint}]." : $" Dân chợ sáng nay rỉ tai nhau đài {stats.ClueStationCode} hay về đuôi [{stats.ClueDigitHint}].")
                : "";

            switch (mod)
            {
                case WeeklyModifierType.FloodSeason:
                    lead = en ? "FLOODWATERS RISING — COUNTERFEIT 500K BILLS CIRCULATING!" : "NƯỚC NỔI DÂNG CAO — CẢNH BÁO TIỀN GIẢ 500 NGÀN TRÔI NỔI!";
                    forecast = (en ? "Use your UV Lamp on 500k bills before handing back 400k change!" : "Khách trả tờ 500k đòi thối tiền lẻ nhớ bật ĐÈN UV soi dây bảo hiểm kẻo mất trắng 400k!") + rivalStatus + clueHint;
                    break;
                case WeeklyModifierType.CountyCrackdown:
                    lead = en ? "COUNTY LAUNCHES CRACKDOWN ON ILLEGAL BETTING & FAKE TICKETS!" : "HUYỆN MỞ ĐỢT CAO ĐIỂM TRUY QUÉT LÔ ĐỀ & VÉ SỐ GIẢ!";
                    forecast = (en ? "Patrol boats circle nonstop — undercover officers speak fluent local dialect this week!" : "Vỏ lãi tuần tra liên tục, ai làm ăn ngầm rất dễ bị sờ gáy. Công An chìm tuần này nói rặt giọng miền Tây!") + rivalStatus + clueHint;
                    break;
                case WeeklyModifierType.PowerOutageStorm:
                    lead = isPowerOutageToday
                        ? (en ? "SQUALL SNAPS RIVER POWER LINES — AFTERNOON BLACKOUT!" : "GIÓ LỐC ĐỨT DÂY ĐIỆN BẾN SÔNG — CHIỀU NAY CÚP ĐIỆN!")
                        : (en ? "HEAVY STORM — WATCH FOR DISTRACTION SNATCH-THIEVES!" : "MƯA BÃO LỚN — CẨN THẬN TỤI DÀN CẢNH MÓC VÉ!");
                    forecast = (isPowerOutageToday
                        ? (en ? "Your kiosk goes dark by afternoon under a flickering oil lamp (unless you own the Antique Oil Lamp)!" : "Chiều nay quầy sẽ tối om chỉ còn ánh đèn dầu lập lòe (trừ khi bạn có Đèn Dầu Hột Vịt Cổ)!")
                        : (en ? "If a stranger shouts about something in the river, guard the ticket stack on your desk!" : "Hễ có khách la lớn đánh rơi đồ hay chỉ ra sông, giữ chặt xấp vé trên mặt bàn!")) + rivalStatus + clueHint;
                    break;
                case WeeklyModifierType.GhostMonth:
                    lead = en ? "GHOST MONTH FULL MOON — GREEN LANTERN SEEN DRIFTING UPSTREAM" : "TRĂNG TRÒN THÁNG CÔ HỒN — DÂN CHÀI THẤY ĐÈN XANH TRÔI NGƯỢC DÒNG";
                    forecast = (en ? "Spirit energy surges. The Ghost Boat docks late — check eerie bills closely!" : "Vía sông động mạnh. Ghe Ma dễ cập bến chiều muộn — tiền âm phủ có thể trộn lẫn trong cọc tiền thật!") + rivalStatus + clueHint;
                    break;
                default:
                    lead = day == 1
                        ? (en ? "DAY 1 AT THE FERRY LOTTERY STALL — 25M VND DEBT LOOMS" : "NGÀY ĐẦU TIẾP QUẢN SẠP VÉ BẾN ĐÒ — MÓN NỢ 25 TRIỆU ĐÈ VAI")
                        : (en ? $"RIVERFRONT NEWS DAY {day} — WHO CHANGES THEIR FATE AT 4:15?" : $"TIN BẾN SÔNG NGÀY {day} — 4H15 CHIỀU NAY AI ĐỔI ĐỜI?");
                    forecast = (en ? "Check the Dream Book, count change fast before rivals steal buyers, and inspect winning claims at 16:45." : "Nhớ tra Sổ Mơ, đếm đúng tiền thối nhanh tay trước khi khách bỏ sang sạp đối thủ, và soi kỹ vé giả 16:45.") + rivalStatus + clueHint;
                    break;
            }

            return new MorningNewspaperEdition
            {
                Day = day,
                IssueTitle = en ? $"RIVERFRONT GAZETTE · #{day:00}" : $"TIN XÓM SÔNG · SỐ {day:00}",
                LeadHeadline = lead,
                ConsequenceBlurb = consequence,
                TodayForecastHint = forecast,
                ActiveModifier = mod
            };
        }
    }
}
