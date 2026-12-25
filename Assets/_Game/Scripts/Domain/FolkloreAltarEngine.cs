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
                    if (stats.HasOfferedIncenseToday) return GameLocalization.T("Sáng nay bạn đã thắp nhang Ông Địa rồi.", "You already lit incense for the Earth God this morning.");
                    stats.HasOfferedIncenseToday = true;
                    stats.AddKarma(3);
                    if (!stats.HasRolledMorningOmenToday)
                        EvaluateDailyOmen(stats);
                    return DescribeOmen(stats.TodayOmen, stats.ClueDigitHint);

                case "coffee":
                    if (stats.HasOfferedCoffeeToday) return GameLocalization.T("Ly cà phê sữa đá vẫn còn đầy trên bàn thờ.", "The iced milk coffee on the altar is still fresh.");
                    if (!stats.TrySpend(15000)) return GameLocalization.T("Không đủ 15.000đ mua cà phê sữa đá.", "Not enough cash (15,000 VND) for iced milk coffee.");
                    stats.HasOfferedCoffeeToday = true;
                    stats.AddKarma(4);
                    stats.AddReputation(2);
                    stats.TomorrowOmenBonusChance = Math.Min(0.35f, stats.TomorrowOmenBonusChance + 0.10f);
                    return GameLocalization.T(
                        "Bạn đặt ly cà phê sữa đá thơm lừng trước Ông Địa — hương khói ấm áp hẳn lên, vía sạp sáng thêm cho ngày mai!",
                        "You place a fragrant iced milk coffee before the Earth God — the altar warms up, blessing tomorrow's luck!");

                case "banana":
                    if (stats.HasOfferedFruitToday) return GameLocalization.T("Đĩa chuối xiêm hôm nay vẫn còn tươi.", "Today's banana offering is still fresh.");
                    if (!stats.TrySpend(35000)) return GameLocalization.T("Không đủ 35.000đ mua nải chuối xiêm.", "Not enough cash (35,000 VND) for Siamese bananas.");
                    stats.HasOfferedFruitToday = true;
                    stats.AddKarma(6);
                    stats.TomorrowOmenBonusChance = Math.Min(0.40f, stats.TomorrowOmenBonusChance + 0.22f);
                    if (stats.HasUpgrade("ceramic_altar"))
                        stats.AddHeat(-2);
                    string clueMsg = !string.IsNullOrEmpty(stats.ClueDigitHint)
                        ? GameLocalization.T($" Khói nhang uốn thành hình giống cặp số [{stats.ClueDigitHint}]...", $" The incense smoke curls into the digits [{stats.ClueDigitHint}]...")
                        : "";
                    return GameLocalization.T(
                        "Nải chuối xiêm chín vàng bày lên bàn thờ! Ông Địa mỉm cười, vía lành sẽ tụ mạnh hơn từ mai.",
                        "A ripe bunch of golden bananas graces the altar! The Earth God smiles, gathering luck for tomorrow.") + clueMsg;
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
                        ? GameLocalization.T($" Khói nhang lảng vảng quanh đuôi [{clueTail}] — 15:45 để ý giữ lại thử vận!", $" Smoke drifts around ending [{clueTail}] — watch for it at 15:45!")
                        : GameLocalization.T(" Chiều 15:45 ôm vé ế dễ trúng lộc nhỏ!", " Holding an unsold ticket at 15:45 looks auspicious!");
                    return GameLocalization.T("ĐẠI CÁT! Tàn nhang Ông Địa cuốn tròn vo!", "AUSPICIOUS! The incense ash curled into a lucky ring!") + tailPart;
                case OmenType.ExtinguishedFraudAlert:
                    return GameLocalization.T(
                        "Điềm lạ: Nhang bỗng tắt ngang giữa chừng — coi chừng chiều nay có kẻ mang vé giả tới gài!",
                        "Strange omen: The incense died halfway — watch for forged prize tickets this afternoon!");
                case OmenType.FlickeringPoliceAlert:
                    return GameLocalization.T(
                        "Đèn cà na bàn thờ chớp tắt liên hồi — gió sông bất an, coi chừng vỏ lãi Công An ghé bất ngờ!",
                        "The altar lamp flickers wildly — restless river wind warns of a surprise police boat inspection!");
                case OmenType.ColdAshCurse:
                    return GameLocalization.T(
                        "Bát nhang lạnh ngắt, khói bay ngược vô trong... Vía sạp nặng nề lắm rồi, coi chừng Ghe Ma cập bến đêm nay!",
                        "Ice-cold ash and inward-drifting smoke... Heavy spirit karma — the Ghost Boat may dock tonight!");
                default:
                    return GameLocalization.T(
                        "Khói nhang bay thẳng lên trời, bến sông sáng nay bình yên.",
                        "Incense smoke rises straight and steady — a peaceful morning on the river.");
            }
        }

        public string AcceptOccultPact(SurvivalStats stats)
        {
            stats.OccultPactCount++;
            stats.AddKarma(-22);
            stats.CurrentAltarState = AltarState.Cursed;
            string luckyTail = $"{_rng.Next(0, 100):00}";
            stats.NextDayOccultGuaranteedTwoDigits = luckyTail;

            return GameLocalization.T(
                $"Người lái Ghe Ma khẽ cười từ trong màn sương: 'Ngày mai 4h15, giải Đặc Biệt chắc chắn về đuôi [{luckyTail}]... Nhưng nhớ lấy, nợ cõi âm phải trả bằng vía chủ quầy!'",
                $"The Ghost Boatman chuckles through the mist: 'Tomorrow at 4:15, the draw is bound to end in [{luckyTail}]... Remember, spirit debts are paid with your soul!'");
        }

        public string RefuseOccultPact(SurvivalStats stats)
        {
            stats.AddKarma(10);
            return GameLocalization.T(
                "Bạn chắp tay từ chối tờ tiền âm phủ và lời hứa Lộc Âm. Chiếc ghe đèn xanh lặng lẽ trôi ngược dòng rồi tan biến trong sương...",
                "You bow and refuse the Ghost Money and dark bargain. The jade-lit sampan drifts upstream and vanishes into the fog...");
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
