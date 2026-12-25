using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class SellerNetworkEngine
    {
        public readonly List<SellerProfile> Sellers;
        private readonly Random _rng;

        public SellerNetworkEngine(int seed = 415)
        {
            _rng = new Random(seed + 7);
            Sellers = new List<SellerProfile>
            {
                new SellerProfile
                {
                    Id = "coba",
                    Name = "Cô Ba Bán Dạo",
                    PortraitPath = "Sprites/NPC/npc_coba",
                    Bio = "Lớn tuổi, đau chân, đi bộ bán vé khắp chợ bến đò nuôi cháu nhỏ.",
                    Loyalty = 70,
                    DefaultTakeCount = 100
                },
                new SellerProfile
                {
                    Id = "ti",
                    Name = "Thằng Tí",
                    PortraitPath = "Sprites/NPC/npc_ti",
                    Bio = "Chạy xe đạp giao trà đá & bán dạo. Nếu thương nó, nó sẽ báo tin mỗi khi thấy vỏ lãi Công An!",
                    Loyalty = 75,
                    DefaultTakeCount = 80
                },
                new SellerProfile
                {
                    Id = "chusau",
                    Name = "Chú Sáu Xuồng Máy",
                    PortraitPath = "Sprites/NPC/npc_chusau",
                    Bio = "Chạy xuồng bán dọc 3 xã ven sông, lấy sỉ số lượng lớn.",
                    Loyalty = 65,
                    DefaultTakeCount = 150
                }
            };
        }

        public SellerProfile GetById(string id) => Sellers.FirstOrDefault(s => s.Id == id);

        public bool HasEarlyPoliceWarning => Sellers.Any(s => s.Id == "ti" && !s.HasQuit && s.Loyalty >= 40);

        public void PrepareMorningConsignment(WeatherType weather)
        {
            foreach (var s in Sellers)
            {
                s.SettledToday = false;
                if (s.HasQuit)
                {
                    s.ConsignedToday = 0;
                    s.UnsoldToday = 0;
                    continue;
                }
                s.ConsignedToday = s.DefaultTakeCount;
                // Rain causes more unsold tickets -> creates authentic moral pressure!
                int maxUnsold = weather == WeatherType.TropicalRain ? s.ConsignedToday / 2 : s.ConsignedToday / 5;
                int minUnsold = weather == WeatherType.TropicalRain ? s.ConsignedToday / 4 : 0;
                s.UnsoldToday = _rng.Next(minUnsold, Math.Max(minUnsold + 1, maxUnsold + 1));
            }
        }

        public (long cashDelta, int karmaDelta, int heatDelta, int repDelta, string outcomeLog) SettleSeller(
            string sellerId, SellerSettlementChoice choice, SurvivalStats stats)
        {
            var s = GetById(sellerId);
            if (s == null || s.HasQuit || s.SettledToday)
                return (0, 0, 0, 0, "Không có giao dịch người bán dạo cần chốt.");

            s.SettledToday = true;
            int sold = Math.Max(0, s.ConsignedToday - s.UnsoldToday);
            long fairProfit = sold * (SurvivalStats.TicketSellerPrice - SurvivalStats.TicketWholesaleCost); // 500đ/tờ

            switch (choice)
            {
                case SellerSettlementChoice.PayFairAndAcceptUnsold:
                {
                    long returnHandlingFee = s.UnsoldToday >= 15 ? s.UnsoldToday * 400 : 0; // Phí chạy ghe trả vé ế gấp giờ mưa
                    long net = Math.Max(0, fairProfit - returnHandlingFee);
                    s.Loyalty = Math.Min(100, s.Loyalty + 8);
                    stats.AddMoney(net);
                    stats.AddKarma(6);
                    stats.AddReputation(4);
                    stats.AddMarketShare(2);
                    string feeNote = returnHandlingFee > 0 ? $" (trừ {SurvivalStats.FormatVnd(returnHandlingFee)} phí ghe trả vé ế)" : "";
                    return (net, 6, 0, 4,
                        $"{s.Name} cảm kích cúi đầu: 'Cảm ơn chủ quầy thương người!' Nhận lại {s.UnsoldToday} vé ế, lời {SurvivalStats.FormatVnd(net)}{feeNote}.");
                }

                case SellerSettlementChoice.CutCommission:
                {
                    long extra = sold * 700; // Cắt xén 700đ/tờ từ phần cơm của họ
                    long total = fairProfit + extra;
                    s.Loyalty = Math.Max(0, s.Loyalty - 14);
                    stats.AddMoney(total);
                    stats.AddKarma(-7);
                    stats.AddReputation(-3);
                    stats.TimesScammedSellers++;
                    return (total, -7, 0, -3,
                        $"Bạn cắt xén tiền hoa hồng của {s.Name}. Họ ngậm ngùi cất tiền lẻ mà không dám cãi (Thu {SurvivalStats.FormatVnd(total)}).");
                }

                case SellerSettlementChoice.ForceUnsoldOnSeller:
                {
                    // Ép người bán dạo ôm luôn vé ế -> bạn ăn trọn giá sỉ cả vé ế!
                    long forcedCash = fairProfit + s.UnsoldToday * 2500;
                    s.Loyalty = Math.Max(0, s.Loyalty - 22);
                    stats.AddMoney(forcedCash);
                    stats.AddKarma(-14);
                    stats.AddReputation(-6);
                    stats.TimesScammedSellers++;
                    if (s.Loyalty <= 10) s.HasQuit = true;
                    return (forcedCash, -14, 2, -6,
                        $"Bạn lạnh lùng đẩy hết {s.UnsoldToday} tờ vé ế bắt {s.Name} chịu lỗ. Trời mưa mà mắt họ đỏ hoe (Thu {SurvivalStats.FormatVnd(forcedCash)}).");
                }

                case SellerSettlementChoice.ScamWithholdCash:
                {
                    // Quỵt trắng tiền doanh thu / tiền cọc của họ!
                    long stolen = Math.Max(250000, sold * 6500);
                    s.Loyalty = 0;
                    s.HasQuit = true;
                    stats.AddMoney(stolen);
                    stats.AddKarma(-28);
                    stats.AddHeat(14);
                    stats.AddReputation(-15);
                    stats.TimesScammedSellers++;
                    return (stolen, -28, 14, -15,
                        $"Bạn ghi khống sổ nợ rồi QUỴT TRẮNG {SurvivalStats.FormatVnd(stolen)} của {s.Name}! Họ khóc nức nở bỏ đi và thề sẽ báo lên xã!");
                }

                case SellerSettlementChoice.PushFakeTicketScapegoat:
                {
                    // Đưa vé giả cho người bán dạo đi đổi thế thân!
                    long gain = 900000;
                    s.Loyalty = Math.Max(0, s.Loyalty - 35);
                    if (s.Loyalty <= 15) s.HasQuit = true;
                    stats.AddMoney(gain);
                    stats.AddKarma(-32);
                    stats.AddHeat(22);
                    stats.AddReputation(-12);
                    stats.TimesScammedSellers++;
                    return (gain, -32, 22, -12,
                        $"Bạn trộn vé cạo sửa nhờ {s.Name} đi đổi giùm. Tiền về tay {SurvivalStats.FormatVnd(gain)}, nhưng họ bị đại lý tỉnh bên giữ lại tra hỏi — Công An bắt đầu để mắt!");
                }
            }
            return (0, 0, 0, 0, "");
        }
    }
}
