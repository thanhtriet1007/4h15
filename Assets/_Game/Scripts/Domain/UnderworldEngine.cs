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
                return (false, "CẢNH BÁO! Gã khách móc thẻ ngành ra: 'Công an hình sự đây! Anh vừa ghi đề trái phép!' — Độ nóng pháp luật tăng vọt!");
            }

            var bet = new LoDeBet
            {
                BetId = $"LD{_betSeq++:000}",
                CustomerName = customerName,
                StationCode = stationCode,
                TwoDigits = twoDigits.PadLeft(2, '0').Substring(0, 2),
                BetType = type,
                Stake = stake,
                DayPlaced = stats.CurrentDay,
                Settled = false
            };
            ActiveLoDeBets.Add(bet);
            stats.AddMoney(stake); // Collect stake upfront!
            stats.AddHeat(6);
            stats.AddKarma(-4);

            string typeLabel = type == LoDeBetType.BaoLo ? "Bao Lô" : "Đầu Đuôi";
            return (true, $"Đã ghi sổ mật: {customerName} đánh {typeLabel} con {bet.TwoDigits} ({stationCode}) xác {SurvivalStats.FormatVnd(stake)}.");
        }

        public (long netDelta, List<string> logs) SettleLoDeBets(Dictionary<string, StationDrawResult> draws, SurvivalStats stats, float hedgeRatio = 0f)
        {
            long totalPayoutToWinners = 0;
            long totalStakesCollected = 0;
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
                    if (draw.SpecialPrize.EndsWith(bet.TwoDigits)) hits++;
                }

                if (hits > 0)
                {
                    double mult = bet.BetType == LoDeBetType.BaoLo ? 3.5 : 14.0;
                    long payout = (long)(bet.Stake * mult * hits * (1.0 - hedgeRatio));
                    totalPayoutToWinners += payout;
                    bet.PlayerNetDelta = bet.Stake - payout;
                    stats.AddMoney(-payout);
                    string hedgeNote = hedgeRatio > 0f ? " (đã đẩy 50% sang Anh Hai!)" : "";
                    logs.Add($"BỂ KÈO LÔ ĐỀ! {bet.CustomerName} trúng {hits} nháy con {bet.TwoDigits} ({bet.StationCode}) — Chung {SurvivalStats.FormatVnd(payout)}{hedgeNote}!");
                }
                else
                {
                    long hedgeCut = hedgeRatio > 0f ? (long)(bet.Stake * 0.25) : 0;
                    if (hedgeCut > 0) stats.AddMoney(-hedgeCut);
                    bet.PlayerNetDelta = bet.Stake - hedgeCut;
                    logs.Add($"Lô đề êm ru: {bet.CustomerName} đánh {bet.TwoDigits} trật lất — Bạn ăn {SurvivalStats.FormatVnd(bet.PlayerNetDelta)}.");
                }
            }

            return (totalStakesCollected - totalPayoutToWinners, logs);
        }

        // --- 2. ĐƯỜNG DÂY LÀM GIẢ / CẠO SỬA VÉ SỐ (LÃO BẢY DAO LAM) ---
        public (bool passed, long profit, string log) CraftAndDistributeFakeTicket(
            float scrapePrecision01, float glueAlignment01, int targetTier, SurvivalStats stats, bool hasJapaneseRazor = false)
        {
            long materialCost = targetTier >= 3 ? 120000 : 50000;
            stats.AddMoney(-materialCost);

            // Quality formula from tactile mini-game inputs (0..1)
            float quality = Math.Max(0f, Math.Min(1f, scrapePrecision01 * 0.55f + glueAlignment01 * 0.45f));
            if (stats.HasUpgrade("sharp_razor")) quality = Math.Min(1f, quality + 0.12f);
            if (hasJapaneseRazor) quality = Math.Min(1f, quality + 0.14f);

            // Tier 3 (Giải Ba - 5tr gross -> 2.5tr cut) unlocked by Japanese Razor relic!
            long grossReward = targetTier >= 3 ? 5000000 : (targetTier == 2 ? 2200000 : (targetTier == 1 ? 1200000 : 650000));
            float difficulty = targetTier >= 3 ? 0.78f : (targetTier == 2 ? 0.72f : (targetTier == 1 ? 0.55f : 0.40f));

            double roll = _rng.NextDouble();
            bool passed = quality >= difficulty || roll < quality * 0.85f;

            stats.AddKarma(-15);
            if (passed)
            {
                long yourCut = grossReward / 2; // Chia 50/50 với Lão Bảy Dao Lam
                stats.AddMoney(yourCut);
                stats.AddHeat(15 + targetTier * 4);
                return (true, yourCut - materialCost,
                    $"Vé cạo sửa (Độ tinh xảo {quality * 100:0}%) đã qua mặt đại lý tỉnh bên! Lão Bảy chia cho bạn {SurvivalStats.FormatVnd(yourCut)}.");
            }
            else
            {
                stats.TimesCaughtCounterfeit++;
                stats.AddHeat(28);
                long hushMoney = 300000;
                stats.AddMoney(-hushMoney);
                return (false, -(materialCost + hushMoney),
                    $"HỎNG RỒI! Vết dao cạo quá lộ (Độ tinh xảo {quality * 100:0}%), đại lý bên kia phát hiện! Bạn phải tốn {SurvivalStats.FormatVnd(hushMoney)} bịt miệng đàn em, Công An đang lần theo dấu!");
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

            // Tráo trót lọt! Cò Út Mập rửa vé (lấy 30% hoa hồng rửa, cap reasonable gameplay payout for balance)
            long effectiveNet = Math.Min(prize.NetPayout, 45000000); // Even for 2 tỷ ticket, cò rửa trả trước đợt 1 cực khủng 45tr đủ trả sạch nợ!
            long washedCash = (long)(effectiveNet * 0.70);
            stats.AddMoney(washedCash);
            stats.AddKarma(-42);
            stats.AddHeat(26);
            stats.AddReputation(-10);
            stats.TimesSwappedTickets++;

            // Severe karma hit cracks the altar!
            if (stats.Karma <= -20)
                stats.CurrentAltarState = AltarState.Cursed;

            return (true, washedCash,
                $"Bạn nhanh tay tráo tờ {prize.PrizeName} rồi nói dối 'trật mất 1 nút'. Út Mập rửa vé giao bạn {SurvivalStats.FormatVnd(washedCash)} tiền mặt... Nhưng đèn bàn thờ Ông Địa bỗng chớp tắt lạnh người!");
        }

        // --- 4. VAY NÓNG GIANG HỒ (ANH HAI BẾN PHÀ) ---
        public string TakeLoanSharkMoney(long amount, SurvivalStats stats)
        {
            long repayment = (long)(amount * 1.25); // Lãi cắt cổ 25%!
            stats.AddMoney(amount);
            stats.LoanSharkDebt += repayment;
            stats.AddHeat(8);
            return $"Anh Hai Bến Phà quăng cọc {SurvivalStats.FormatVnd(amount)} lên bàn: 'Tuần sau trả đủ {SurvivalStats.FormatVnd(repayment)}, thiếu một cắc tao đốt sạp!'";
        }
    }
}
