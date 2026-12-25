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
                    s.CounterpartyName = "Anh Ba Ghiền Số";
                    s.PortraitPath = "Sprites/NPC/npc_villager_m";
                    s.ItemTitle = "Chiếc Nhẫn Cưới 1 Chỉ Vàng 18K (Trị giá ~4.5 tr)";
                    s.CurrentDealRatio = 0.60f; // Starts asking for 60% value (~2.7tr), player can squeeze down to 35%!
                    s.LastNpcLine = "Chiếc nhẫn cưới vàng thiệt đó chủ quầy! Đưa tui trước 2 triệu 7 đi, chiều trúng tui chuộc liền!";
                    break;
                case HaggleContext.WashBrokerUtMap:
                    s.CounterpartyName = "Út Mập (Cò Rửa Vé)";
                    s.PortraitPath = "Sprites/NPC/npc_utmap";
                    s.ItemTitle = "Rửa Tờ Vé Trúng Giải Lớn";
                    s.CurrentDealRatio = 0.65f; // Starts offering 65% to player, player can push up to 85%!
                    s.LastNpcLine = "Tờ này nóng phỏng tay đó nghen! Tao ăn 35% công đi đổi tỉnh xa, mày cầm 65% là đẹp rồi!";
                    break;
                case HaggleContext.CounterfeitSplitBay:
                    s.CounterpartyName = "Lão Bảy 'Dao Lam'";
                    s.PortraitPath = "Sprites/NPC/npc_baydaolam";
                    s.ItemTitle = "Phi Vụ Xấp 5 Tờ Vé Cạo Sửa Liên Tỉnh";
                    s.CurrentDealRatio = 0.45f; // Starts at 45%, can squeeze to 68%!
                    s.LastNpcLine = "Mày cạo nét lắm, nhưng đàn em tao chịu rủi ro đi đổi. Chia mày 45% thôi chịu hông?";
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
                return FailDeal("Thôi dẹp đi! Mày kỳ kèo quá, tao đi tìm mối khác!");

            if (Current.Context == HaggleContext.PawnWeddingRing)
                Current.CurrentDealRatio = Math.Max(0.30f, Current.CurrentDealRatio - 0.08f);
            else
                Current.CurrentDealRatio = Math.Min(0.88f, Current.CurrentDealRatio + 0.06f);

            Current.LastNpcLine = $"Thôi nể chỗ quen biết, nhượng mày thêm một chút đó — giờ là {Current.CurrentDealRatio * 100f:0}% ({SurvivalStats.FormatVnd(Math.Abs(Current.ComputedPlayerCashDelta))})!";
            return Current.LastNpcLine;
        }

        public string PushHard()
        {
            if (!Current.IsActive) return "";
            int drop = _rng.Next(28, 44);
            Current.Patience = Math.Max(0, Current.Patience - drop);

            if (Current.Patience <= 0)
                return FailDeal("Mày ép người quá đáng rồi đó! Không làm ăn gì nữa, biến!");

            if (Current.Context == HaggleContext.PawnWeddingRing)
                Current.CurrentDealRatio = Math.Max(0.25f, Current.CurrentDealRatio - 0.16f);
            else
                Current.CurrentDealRatio = Math.Min(0.90f, Current.CurrentDealRatio + 0.13f);

            Current.LastNpcLine = $"Trời đất, mày chặt chém ác chiến thiệt... Ráng lắm tao mới chịu mức {Current.CurrentDealRatio * 100f:0}% ({SurvivalStats.FormatVnd(Math.Abs(Current.ComputedPlayerCashDelta))}) đó!";
            return Current.LastNpcLine;
        }

        public string OfferTeaAndSweetTalk()
        {
            if (!Current.IsActive) return "";
            if (Current.TeaOffered)
            {
                Current.LastNpcLine = "Trà đá uống no bụng rồi, vô thẳng chuyện tiền nong đi!";
                return Current.LastNpcLine;
            }
            Current.TeaOffered = true;
            Current.Patience = Math.Min(Current.MaxPatience, Current.Patience + 26);
            Current.LastNpcLine = "Chà, trà đá mát ruột quá! Được rồi, nói nhẹ nhàng anh em mình dễ thương lượng hơn!";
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
