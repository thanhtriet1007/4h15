using System;

namespace Game4h15.Domain
{
    public enum HaggleContext
    {
        PawnWeddingRing = 0,     // Gã nghiện số cầm nhẫn cưới -> player wants LOWER loan price for higher margin
        WashBrokerUtMap = 1,     // Út Mập rửa vé tráo -> player wants HIGHER share % (default 65% -> push up to 85%!)
        CounterfeitSplitBay = 2  // Lão Bảy chia phần phi vụ lớn -> player wants HIGHER cut!
    }

    /// <summary>
    /// Dealer's Life-inspired psychological negotiation mini-game.
    /// Player balances squeezing better terms against the NPC's Patience meter (0..100).
    /// </summary>
    public class HaggleSession
    {
        public bool IsActive;
        public HaggleContext Context;
        public string CounterpartyName;
        public string PortraitPath;
        public string ItemTitle;
        public int Patience;          // 0..100 — hits 0 and counterparty walks away angrily!
        public int MaxPatience;
        public float CurrentDealRatio;// e.g. 0.65 -> player gets 65% of value (or pays 65% for pawned ring)
        public long BaseValue;        // Reference value in VND
        public bool TeaOffered;
        public string LastNpcLine;
        public bool DealAccepted;
        public bool DealFailed;

        public long ComputedPlayerCashDelta
        {
            get
            {
                if (Context == HaggleContext.PawnWeddingRing)
                {
                    // Player pays OUT cash to hold the ring (lower ratio = cheaper for player = better deal!)
                    return -(long)(BaseValue * CurrentDealRatio);
                }
                // Wash broker or counterfeit split: player RECEIVES cash (higher ratio = better!)
                return (long)(BaseValue * CurrentDealRatio);
            }
        }
    }

    public class HaggleEngine
    {
        private readonly Random _rng;
        public HaggleSession Current { get; private set; } = new HaggleSession();

        public HaggleEngine(int seed = 415)
        {
            _rng = new Random(seed + 83);
        }

        public HaggleSession StartHaggle(HaggleContext ctx, long baseValue, int patienceBonus = 0)
        {
            int maxP = Math.Min(100, 70 + patienceBonus);
            var s = new HaggleSession
            {
                IsActive = true,
                Context = ctx,
                BaseValue = baseValue,
                MaxPatience = maxP,
                Patience = maxP,
                TeaOffered = false,
                DealAccepted = false,
                DealFailed = false
            };

            switch (ctx)
            {
                case HaggleContext.PawnWeddingRing:
                    s.CounterpartyName = GameLocalization.T("Anh Ba Ghiền Số", "Uncle Ba (Gambler)");
                    s.PortraitPath = "Sprites/NPC/npc_villager_m";
                    s.ItemTitle = GameLocalization.T("Chiếc Nhẫn Cưới 1 Chỉ Vàng 18K (Trị giá ~4.5 tr)", "18K Gold Wedding Ring (Value ~4.5M VND)");
                    s.CurrentDealRatio = 0.60f;
                    s.LastNpcLine = GameLocalization.T(
                        "Chiếc nhẫn cưới vàng thiệt đó chủ quầy! Đưa tui trước 2 triệu 7 đi, chiều trúng tui chuộc liền!",
                        "It's solid 18K wedding gold, boss! Lend me 2.7M VND now — I'll redeem it right after the draw!");
                    break;
                case HaggleContext.WashBrokerUtMap:
                    s.CounterpartyName = GameLocalization.T("Út Mập (Cò Rửa Vé)", "Chubby Ut (Ticket Broker)");
                    s.PortraitPath = "Sprites/NPC/npc_utmap";
                    s.ItemTitle = GameLocalization.T("Rửa Tờ Vé Trúng Giải Lớn", "Launder Swapped Prize Ticket");
                    s.CurrentDealRatio = 0.65f;
                    s.LastNpcLine = GameLocalization.T(
                        "Tờ này nóng phỏng tay đó nghen! Tao ăn 35% công đi đổi tỉnh xa, mày cầm 65% là đẹp rồi!",
                        "This ticket is burning hot! I take 35% to cash it out of province — 65% for you is fair!");
                    break;
                case HaggleContext.CounterfeitSplitBay:
                    s.CounterpartyName = GameLocalization.T("Lão Bảy 'Dao Lam'", "Old Bay 'Razor'");
                    s.PortraitPath = "Sprites/NPC/npc_baydaolam";
                    s.ItemTitle = GameLocalization.T("Phi Vụ Xấp 5 Tờ Vé Cạo Sửa Liên Tỉnh", "Inter-Province Forged Batch");
                    s.CurrentDealRatio = 0.45f;
                    s.LastNpcLine = GameLocalization.T(
                        "Mày cạo nét lắm, nhưng đàn em tao chịu rủi ro đi đổi. Chia mày 45% thôi chịu hông?",
                        "Clean razor work, kid, but my boys take the heat cashing them. 45% split — deal?");
                    break;
            }

            Current = s;
            return s;
        }

        public string PushSoft()
        {
            if (!Current.IsActive) return "";
            int drop = _rng.Next(14, 24);
            Current.Patience = Math.Max(0, Current.Patience - drop);

            if (Current.Patience <= 0)
                return FailDeal(GameLocalization.T("Thôi dẹp đi! Mày kỳ kèo quá, tao đi tìm mối khác!", "Forget it! You haggle too much — I'm finding another stall!"));

            if (Current.Context == HaggleContext.PawnWeddingRing)
                Current.CurrentDealRatio = Math.Max(0.30f, Current.CurrentDealRatio - 0.08f);
            else
                Current.CurrentDealRatio = Math.Min(0.88f, Current.CurrentDealRatio + 0.06f);

            Current.LastNpcLine = GameLocalization.T(
                $"Thôi nể chỗ quen biết, nhượng mày thêm một chút đó — giờ là {Current.CurrentDealRatio * 100f:0}% ({SurvivalStats.FormatVnd(Math.Abs(Current.ComputedPlayerCashDelta))})!",
                $"Fine, since we know each other — I'll budge to {SurvivalStats.FormatVnd(Math.Abs(Current.ComputedPlayerCashDelta))}!");
            return Current.LastNpcLine;
        }

        public string PushHard()
        {
            if (!Current.IsActive) return "";
            int drop = _rng.Next(28, 44);
            Current.Patience = Math.Max(0, Current.Patience - drop);

            if (Current.Patience <= 0)
                return FailDeal(GameLocalization.T("Mày ép người quá đáng rồi đó! Không làm ăn gì nữa, biến!", "You pushed way too far! Deal's off!"));

            if (Current.Context == HaggleContext.PawnWeddingRing)
                Current.CurrentDealRatio = Math.Max(0.25f, Current.CurrentDealRatio - 0.16f);
            else
                Current.CurrentDealRatio = Math.Min(0.90f, Current.CurrentDealRatio + 0.13f);

            Current.LastNpcLine = GameLocalization.T(
                $"Trời đất, mày chặt chém ác chiến thiệt... Ráng lắm tao mới chịu mức {Current.CurrentDealRatio * 100f:0}% ({SurvivalStats.FormatVnd(Math.Abs(Current.ComputedPlayerCashDelta))}) đó!",
                $"Mercy, you drive a brutal bargain... Best I can possibly do is {SurvivalStats.FormatVnd(Math.Abs(Current.ComputedPlayerCashDelta))}!");
            return Current.LastNpcLine;
        }

        public string OfferTeaAndSweetTalk()
        {
            if (!Current.IsActive) return "";
            if (Current.TeaOffered)
            {
                Current.LastNpcLine = GameLocalization.T("Trà đá uống no bụng rồi, vô thẳng chuyện tiền nong đi!", "Had enough iced tea — let's talk numbers!");
                return Current.LastNpcLine;
            }
            Current.TeaOffered = true;
            Current.Patience = Math.Min(Current.MaxPatience, Current.Patience + 26);
            Current.LastNpcLine = GameLocalization.T("Chà, trà đá mát ruột quá! Được rồi, nói nhẹ nhàng anh em mình dễ thương lượng hơn!", "Ah, refreshing iced tea! Alright, let's talk this over calmly.");
            return Current.LastNpcLine;
        }

        public long AcceptDeal()
        {
            if (!Current.IsActive) return 0;
            Current.IsActive = false;
            Current.DealAccepted = true;
            return Current.ComputedPlayerCashDelta;
        }

        public string WalkAway()
        {
            return FailDeal("Bạn lắc đầu không chốt kèo, khách hậm hực quay bước rời bến.");
        }

        private string FailDeal(string line)
        {
            Current.IsActive = false;
            Current.DealFailed = true;
            Current.LastNpcLine = line;
            return line;
        }
    }
}
