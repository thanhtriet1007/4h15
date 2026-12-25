using System;

namespace Game4h15.Domain
{
    public class FolkloreAltarEngine
    {
        private readonly Random _rng;

        public FolkloreAltarEngine(int seed = 415)
        {
            _rng = new Random(seed + 41);
        }

        public string PerformOffering(string offeringType, SurvivalStats stats)
        {
            switch (offeringType)
            {
                case "incense":
                    if (stats.HasOfferedIncenseToday) return "Sáng nay bạn đã thắp nhang Ông Địa rồi.";
                    stats.HasOfferedIncenseToday = true;
                    stats.AddKarma(3);
                    EvaluateDailyOmen(stats);
                    return DescribeOmen(stats.TodayOmen);

                case "coffee":
                    if (stats.HasOfferedCoffeeToday) return "Ly cà phê sữa đá vẫn còn đầy trên bàn thờ.";
                    if (stats.Money < 15000) return "Không đủ 15.000đ mua cà phê sữa đá.";
                    stats.AddMoney(-15000);
                    stats.HasOfferedCoffeeToday = true;
                    stats.AddKarma(4);
                    stats.AddReputation(2);
                    return "Bạn đặt ly cà phê sữa đá thơm lừng trước Ông Địa — hương khói ấm áp hẳn lên!";

                case "banana":
                    if (stats.HasOfferedFruitToday) return "Đĩa chuối xiêm hôm nay vẫn còn tươi.";
                    if (stats.Money < 35000) return "Không đủ 35.000đ mua nải chuối xiêm.";
                    stats.AddMoney(-35000);
                    stats.HasOfferedFruitToday = true;
                    stats.AddKarma(6);
                    EvaluateDailyOmen(stats, boostBlessing: true);
                    return "Nải chuối xiêm chín vàng bày lên bàn thờ! " + DescribeOmen(stats.TodayOmen);
            }
            return "";
        }

        public void EvaluateDailyOmen(SurvivalStats stats, bool boostBlessing = false)
        {
            // Karma & Heat drive authentic East Asian omens!
            if (stats.Karma <= -30 || stats.OccultPactCount >= 2)
            {
                stats.CurrentAltarState = AltarState.Cursed;
                stats.TodayOmen = OmenType.ColdAshCurse;
                return;
            }
            if (stats.PoliceHeat >= 40)
            {
                stats.CurrentAltarState = AltarState.Warning;
                stats.TodayOmen = OmenType.FlickeringPoliceAlert;
                return;
            }

            double blessChance = 0.25 + (stats.Karma > 20 ? 0.25 : 0.0) + (boostBlessing ? 0.25 : 0.0) + (stats.HasUpgrade("ceramic_altar") ? 0.15 : 0.0);
            if (_rng.NextDouble() < blessChance)
            {
                stats.CurrentAltarState = AltarState.Blessed;
                stats.TodayOmen = OmenType.CurledIncenseLucky;
            }
            else if (_rng.NextDouble() < 0.35)
            {
                stats.CurrentAltarState = AltarState.Warning;
                stats.TodayOmen = OmenType.ExtinguishedFraudAlert;
            }
            else
            {
                stats.CurrentAltarState = AltarState.Normal;
                stats.TodayOmen = OmenType.Calm;
            }
        }

        public string DescribeOmen(OmenType omen)
        {
            switch (omen)
            {
                case OmenType.CurledIncenseLucky:
                    return "ĐẠI CÁT! Tàn nhang Ông Địa cuốn tròn vo — hôm nay ôm vé ế dễ trúng giải!";
                case OmenType.ExtinguishedFraudAlert:
                    return "Điềm lạ: Nhang bỗng tắt ngang giữa chừng — coi chừng hôm nay có kẻ mang vé giả tới lừa!";
                case OmenType.FlickeringPoliceAlert:
                    return "Đèn cà na bàn thờ chớp tắt liên hồi — lòng bất an, coi chừng Công An xã ghé kiểm tra!";
                case OmenType.ColdAshCurse:
                    return "Bát nhang lạnh ngắt, khói bay ngược vào trong... Nghiệp nặng quá rồi, coi chừng Ghe Ma cập bến đêm nay!";
                default:
                    return "Khói nhang bay thẳng lên trời, bến sông sáng nay bình yên.";
            }
        }

        public string AcceptOccultPact(SurvivalStats stats)
        {
            stats.OccultPactCount++;
            stats.AddKarma(-22);
            stats.CurrentAltarState = AltarState.Cursed;
            string luckyTail = $"{_rng.Next(0, 100):00}";
            stats.NextDayOccultGuaranteedTwoDigits = luckyTail;

            return $"Người lái Ghe Ma khẽ cười từ trong màn sương: 'Ngày mai 4h15, giải Đặc Biệt chắc chắn về đuôi [{luckyTail}]... Nhưng nhớ lấy, nợ cõi âm phải trả bằng vía chủ quầy!' (Đã lập Giao Kèo Lộc Âm lần {stats.OccultPactCount}/3)";
        }

        public string RefuseOccultPact(SurvivalStats stats)
        {
            stats.AddKarma(10);
            return "Bạn chắp tay từ chối tờ tiền âm phủ và lời hứa Lộc Âm. Chiếc ghe đèn xanh lặng lẽ trôi ngược dòng rồi tan biến trong sương...";
        }

        public static string GetAltarSpritePath(AltarState state)
        {
            switch (state)
            {
                case AltarState.Blessed: return "Sprites/Props/altar_blessed";
                case AltarState.Warning: return "Sprites/Props/altar_warning";
                case AltarState.Cursed: return "Sprites/Props/altar_cursed";
                default: return "Sprites/Props/altar_normal";
            }
        }
    }
}
