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
                    if (!stats.HasRolledMorningOmenToday)
                        EvaluateDailyOmen(stats);
                    return DescribeOmen(stats.TodayOmen, stats.ClueDigitHint);

                case "coffee":
                    if (stats.HasOfferedCoffeeToday) return "Ly cà phê sữa đá vẫn còn đầy trên bàn thờ.";
                    if (!stats.TrySpend(15000)) return "Không đủ 15.000đ mua cà phê sữa đá.";
                    stats.HasOfferedCoffeeToday = true;
                    stats.AddKarma(4);
                    stats.AddReputation(2);
                    stats.TomorrowOmenBonusChance = Math.Min(0.35f, stats.TomorrowOmenBonusChance + 0.10f);
                    return "Bạn đặt ly cà phê sữa đá thơm lừng trước Ông Địa — hương khói ấm áp hẳn lên, vía sạp sáng thêm cho ngày mai!";

                case "banana":
                    if (stats.HasOfferedFruitToday) return "Đĩa chuối xiêm hôm nay vẫn còn tươi.";
                    if (!stats.TrySpend(35000)) return "Không đủ 35.000đ mua nải chuối xiêm.";
                    stats.HasOfferedFruitToday = true;
                    stats.AddKarma(6);
                    stats.TomorrowOmenBonusChance = Math.Min(0.40f, stats.TomorrowOmenBonusChance + 0.22f);
                    if (stats.HasUpgrade("ceramic_altar"))
                        stats.AddHeat(-2);
                    string clueMsg = !string.IsNullOrEmpty(stats.ClueDigitHint)
                        ? $" Khói nhang uốn thành hình giống cặp số [{stats.ClueDigitHint}]..."
                        : "";
                    return "Nải chuối xiêm chín vàng bày lên bàn thờ! Ông Địa mỉm cười, vía lành sẽ tụ mạnh hơn từ mai." + clueMsg;
            }
            return "";
        }

        public void EvaluateDailyOmen(SurvivalStats stats, bool boostBlessing = false)
        {
            stats.HasRolledMorningOmenToday = true;
            // Karma & Heat drive authentic East Asian omens!
            if (stats.Karma <= -30 || stats.OccultPactCount >= 2)
            {
                stats.CurrentAltarState = AltarState.Cursed;
                stats.TodayOmen = OmenType.ColdAshCurse;
                stats.TomorrowOmenBonusChance = 0f;
                return;
            }
            if (stats.PoliceHeat >= 40)
            {
                stats.CurrentAltarState = AltarState.Warning;
                stats.TodayOmen = OmenType.FlickeringPoliceAlert;
                stats.TomorrowOmenBonusChance = 0f;
                return;
            }

            double blessChance = 0.22 + (stats.Karma > 20 ? 0.15 : 0.0) + (boostBlessing ? 0.15 : 0.0)
                                 + stats.TomorrowOmenBonusChance + (stats.HasUpgrade("ceramic_altar") ? 0.18 : 0.0);
            stats.TomorrowOmenBonusChance = 0f;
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

        public string DescribeOmen(OmenType omen, string clueTail = "")
        {
            switch (omen)
            {
                case OmenType.CurledIncenseLucky:
                    string tailPart = !string.IsNullOrEmpty(clueTail)
                        ? $" Khói nhang lảng vảng quanh đuôi [{clueTail}] — 15:45 để ý giữ lại thử vận!"
                        : " Chiều 15:45 ôm vé ế dễ trúng lộc nhỏ!";
                    return "ĐẠI CÁT! Tàn nhang Ông Địa cuốn tròn vo!" + tailPart;
                case OmenType.ExtinguishedFraudAlert:
                    return "Điềm lạ: Nhang bỗng tắt ngang giữa chừng — coi chừng chiều nay có kẻ mang vé giả tới gài!";
                case OmenType.FlickeringPoliceAlert:
                    return "Đèn cà na bàn thờ chớp tắt liên hồi — gió sông bất an, coi chừng vỏ lãi Công An ghé bất ngờ!";
                case OmenType.ColdAshCurse:
                    return "Bát nhang lạnh ngắt, khói bay ngược vô trong... Vía sạp nặng nề lắm rồi, coi chừng Ghe Ma cập bến đêm nay!";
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

            return $"Người lái Ghe Ma khẽ cười từ trong màn sương: 'Ngày mai 4h15, giải Đặc Biệt chắc chắn về đuôi [{luckyTail}]... Nhưng nhớ lấy, nợ cõi âm phải trả bằng vía chủ quầy!'";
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
