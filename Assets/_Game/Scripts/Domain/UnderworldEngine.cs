using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class UnderworldEngine
    {
        public readonly List<LoDeBet> ActiveLoDeBets = new List<LoDeBet>();
        public readonly List<TicketData> StolenTicketsWaitingWash = new List<TicketData>();
        public int CraftedFakeTicketsStock = 0;
        private readonly Random _rng;
        private int _betSeq = 1;

        public UnderworldEngine(int seed = 415)
        {
            _rng = new Random(seed + 13);
        }

        public bool HasAnyContraband =>
            ActiveLoDeBets.Any(b => !b.Settled) || CraftedFakeTicketsStock > 0 || StolenTicketsWaitingWash.Count > 0;

        // --- 1. LÔ ĐỀ NGẦM DƯỚI GẦM BÀN ---
        public (bool accepted, string log) RecordLoDeBet(
            string customerName, string stationCode, string twoDigits, LoDeBetType type, long stake, bool isUndercoverCop, SurvivalStats stats)
        {
            if (isUndercoverCop)
            {
                // Bị Công An Chìm gài bẫy!
                stats.AddHeat(35);
                return (false, "CẢNH BÁO! Gã khách móc thẻ ngành ra: 'Công an hình sự đây! Anh vừa ghi đề trái phép!' — Tiếng còi hụ vang sát đầu cầu!");
            }

            string safeDigits = string.IsNullOrEmpty(twoDigits) ? "00" : twoDigits.Trim();
            if (safeDigits.Length < 2) safeDigits = safeDigits.PadLeft(2, '0');
            else if (safeDigits.Length > 2) safeDigits = safeDigits.Substring(safeDigits.Length - 2, 2);

            var bet = new LoDeBet
            {
                BetId = $"LD{_betSeq++:000}",
                CustomerName = customerName,
                StationCode = stationCode,
                TwoDigits = safeDigits,
                BetType = type,
                Stake = stake,
                DayPlaced = stats.CurrentDay,
                Settled = false
            };
            ActiveLoDeBets.Add(bet);
            stats.AddMoney(stake); // Collect stake upfront!
            stats.AddHeat(8);
            stats.AddKarma(-4);

            string typeLabel = type == LoDeBetType.BaoLo ? "Bao Lô" : "Đầu Đuôi";
            return (true, $"Đã ghi sổ mật: {customerName} đánh {typeLabel} con {bet.TwoDigits} ({stationCode}) xác {SurvivalStats.FormatVnd(stake)}.");
        }

        public (long netDelta, List<string> logs) SettleLoDeBets(Dictionary<string, StationDrawResult> draws, SurvivalStats stats, float hedgeRatio = 0f)
        {
            long totalPayoutToWinners = 0;
            long totalStakesCollected = 0;
            long totalHedgeCuts = 0;
            var logs = new List<string>();

            foreach (var bet in ActiveLoDeBets.Where(b => !b.Settled && b.DayPlaced == stats.CurrentDay))
            {
                bet.Settled = true;
                totalStakesCollected += bet.Stake;

                if (!draws.TryGetValue(bet.StationCode, out var draw))
                    continue;

                int hits = 0;
                if (bet.BetType == LoDeBetType.BaoLo)
                {
                    var allTails = draw.GetAllLastTwoDigits();
                    hits = allTails.Count(t => t == bet.TwoDigits);
                }
                else
                {
                    // Đầu (Giải 8) hoặc Đuôi (2 số cuối ĐB)
                    if (draw.Prize8 == bet.TwoDigits) hits++;
                    if (!string.IsNullOrEmpty(draw.SpecialPrize) && draw.SpecialPrize.EndsWith(bet.TwoDigits)) hits++;
                }

                if (hits > 0)
                {
                    double mult = bet.BetType == LoDeBetType.BaoLo ? 3.5 : 32.0;
                    long payout = (long)(bet.Stake * mult * hits * (1.0 - hedgeRatio));
                    totalPayoutToWinners += payout;
                    bet.PlayerNetDelta = bet.Stake - payout;
                    long emergency = stats.ApplyMandatoryDeduction(payout);
                    string hedgeNote = hedgeRatio > 0f ? " (đã chia nửa sang Anh Hai)" : "";
                    string debtNote = emergency > 0 ? $" Hụt két phải ghi nợ nóng Anh Hai thêm {SurvivalStats.FormatVnd(emergency)}!" : "";
                    logs.Add($"BỂ KÈO LÔ ĐỀ! {bet.CustomerName} trúng {hits} nháy con {bet.TwoDigits} ({bet.StationCode}) — Chung {SurvivalStats.FormatVnd(payout)}{hedgeNote}!{debtNote}");
                }
                else
                {
                    long hedgeCut = hedgeRatio > 0f ? (long)(bet.Stake * 0.25) : 0;
                    if (hedgeCut > 0)
                    {
                        stats.ApplyMandatoryDeduction(hedgeCut);
                        totalHedgeCuts += hedgeCut;
                    }
                    bet.PlayerNetDelta = bet.Stake - hedgeCut;
                    logs.Add($"Lô đề êm ru: {bet.CustomerName} đánh {bet.TwoDigits} trật lất — Bạn ăn {SurvivalStats.FormatVnd(bet.PlayerNetDelta)}.");
                }
            }

            return (totalStakesCollected - totalPayoutToWinners - totalHedgeCuts, logs);
        }

        // --- 2. ĐƯỜNG DÂY LÀM GIẢ / CẠO SỬA VÉ SỐ (LÃO BẢY DAO LAM) ---
        public (bool passed, long profit, string log) CraftAndDistributeFakeTicket(
            float scrapePrecision01, float glueAlignment01, int targetTier, SurvivalStats stats, bool hasJapaneseRazor = false)
        {
            if (stats.HasCraftedFakeToday)
                return (false, 0, "Hôm nay Lão Bảy đã gom đủ mối tuồn đi rồi — làm dày quá dễ bị Công An sờ gáy! Mai tính tiếp.");

            long materialCost = targetTier >= 3 ? 120000 : 50000;
            if (!stats.TrySpend(materialCost))
                return (false, 0, $"Không đủ {SurvivalStats.FormatVnd(materialCost)} mua giấy phôi và keo dán.");

            stats.HasCraftedFakeToday = true;

            // Quality formula from tactile mini-game inputs (0..1) — strict threshold, zero luck fallback!
            float quality = Math.Max(0f, Math.Min(1f, scrapePrecision01 * 0.55f + glueAlignment01 * 0.45f));
            if (stats.HasUpgrade("sharp_razor")) quality = Math.Min(1f, quality + 0.08f);
            if (hasJapaneseRazor) quality = Math.Min(1f, quality + 0.12f);

            long grossReward = targetTier >= 3 ? 5000000 : (targetTier == 2 ? 2200000 : (targetTier == 1 ? 1200000 : 650000));
            float difficulty = targetTier >= 3 ? 0.88f : (targetTier == 2 ? 0.80f : (targetTier == 1 ? 0.68f : 0.55f));
            int razorHeatDiscount = stats.HasUpgrade("sharp_razor") ? 4 : 0;

            bool passed = quality >= difficulty;

            stats.AddKarma(-15);
            if (passed)
            {
                long yourCut = grossReward / 2; // Chia 50/50 với Lão Bảy Dao Lam
                stats.AddMoney(yourCut);
                stats.AddHeat(Math.Max(10, 16 + targetTier * 4 - razorHeatDiscount));
                return (true, yourCut - materialCost,
                    $"Nét cắt sắc ngọt không tì vết! Vé đã qua mặt đại lý tỉnh bên — Lão Bảy chia về tay {SurvivalStats.FormatVnd(yourCut)}.");
            }
            else
            {
                stats.TimesCaughtCounterfeit++;
                stats.AddHeat(30);
                long hushMoney = 300000;
                long emergency = stats.ApplyMandatoryDeduction(hushMoney);
                string debtNote = emergency > 0 ? $" (Vay nóng Anh Hai {SurvivalStats.FormatVnd(emergency)}!)" : "";
                return (false, -(materialCost + hushMoney),
                    $"HỎNG RỒI! Vết cạo bị lộ — tốn {SurvivalStats.FormatVnd(hushMoney)} bịt miệng, Công An đang lần dấu!{debtNote}");
            }
        }

        // --- 3. TRÁO VÉ TRÚNG THƯỞNG CỦA KHÁCH (SLEIGHT OF HAND) ---
        public (bool swappedCleanly, long washedCash, string log) AttemptTicketSwap(
            bool distractionActive, float swapSpeed01, TicketData winningTicket, PrizeMatchResult prize, SurvivalStats stats)
        {
            if (winningTicket == null || prize == null || !prize.IsWinner)
                return (false, 0, "Tờ vé này không trúng giải lớn để tráo.");

            bool success = distractionActive && swapSpeed01 >= 0.45f;
            if (!success)
            {
                stats.AddHeat(32);
                stats.AddKarma(-30);
                stats.AddReputation(-25);
                return (false, 0,
                    "LỘ RỒI! Khách quay lại bắt gặp tay bạn đang giấu tờ vé trúng dưới gầm bàn! Cả bến sông xôn xao, có người chạy đi kêu Công An xã!");
            }

            // Tráo trót lọt! Cò Út Mập rửa vé (giữ tờ vé 2 ngày trong hộc gầm -> tang vật nếu Công An ập tới!)
            StolenTicketsWaitingWash.Add(winningTicket.Clone());
            long effectiveNet = Math.Min(prize.NetPayout, 26000000);
            long washedCash = (long)(effectiveNet * 0.65);
            stats.AddMoney(washedCash);
            stats.AddKarma(-42);
            stats.AddHeat(28);
            stats.AddReputation(-12);
            stats.AddMarketShare(-6);
            stats.TimesSwappedTickets++;

            // Severe karma hit cracks the altar!
            if (stats.Karma <= -20)
                stats.CurrentAltarState = AltarState.Cursed;

            return (true, washedCash,
                $"Tráo trót lọt {prize.PrizeName}! Út Mập rửa vé giao {SurvivalStats.FormatVnd(washedCash)}... Đèn Ông Địa bỗng chớp tắt lạnh người!");
        }

        /// <summary>
        /// Called when WaterBucket hides LoDeNotebook during a raid — water smears unsettled slips,
        /// forfeiting 40% of unsettled stakes as compensation to angry bettors!
        /// </summary>
        public long DamageUnsettledLoDeFromWater(SurvivalStats stats)
        {
            long unsettled = ActiveLoDeBets.Where(b => !b.Settled && b.DayPlaced == stats.CurrentDay).Sum(b => b.Stake);
            if (unsettled <= 0) return 0;
            long loss = (long)(unsettled * 0.40);
            stats.ApplyMandatoryDeduction(loss);
            stats.AddReputation(-6);
            foreach (var b in ActiveLoDeBets.Where(x => !x.Settled && x.DayPlaced == stats.CurrentDay))
            {
                b.Settled = true;
                b.WasSoakedInRaid = true;
                b.PlayerNetDelta = -(long)(b.Stake * 0.40);
            }
            return loss;
        }

        public void DecayWashedStolenTickets(int currentDay)
        {
            StolenTicketsWaitingWash.RemoveAll(t => currentDay - t.DrawDay >= 2);
        }

        // --- 4. VAY NÓNG GIANG HỒ (ANH HAI BẾN PHÀ) ---
        public string TakeLoanSharkMoney(long amount, SurvivalStats stats)
        {
            long repayment = (long)(amount * 1.25); // Lãi cắt cổ 25%!
            stats.AddMoney(amount);
            stats.SetLoanSharkDebt(stats.LoanSharkDebt + repayment);
            stats.AddHeat(8);
            return $"Anh Hai quăng cọc {SurvivalStats.FormatVnd(amount)}: 'Tuần sau trả {SurvivalStats.FormatVnd(repayment)}, quá hạn cộng thêm 25% lãi!'";
        }
    }
}
