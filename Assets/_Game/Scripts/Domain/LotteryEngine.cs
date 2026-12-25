using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class LotteryEngine
    {
        public readonly List<StationInfo> AllStations;
        private readonly Random _rng;
        private int _ticketSeq = 1000;

        public LotteryEngine(int seed = 415)
        {
            _rng = new Random(seed);
            AllStations = new List<StationInfo>
            {
                new StationInfo("TD", "Đài Tây Đô", "Bến Ninh Kiều", "Sprites/Props/ticket_TD", new[] { 0, 2, 5 }),
                new StationInfo("SH", "Đài Sen Hồng", "Đồng Tháp Mười", "Sprites/Props/ticket_SH", new[] { 0, 3, 6 }),
                new StationInfo("XD", "Đài Xứ Dừa", "Sông Hàm Luông", "Sprites/Props/ticket_XD", new[] { 1, 3, 5 }),
                new StationInfo("MD", "Đài Mũi Đước", "Đất Mũi Rừng Đước", "Sprites/Props/ticket_MD", new[] { 0, 1, 4 }),
                new StationInfo("CL", "Đài Cửu Long", "Sông Cổ Chiên", "Sprites/Props/ticket_CL", new[] { 2, 4, 6 }),
                new StationInfo("TS", "Đài Thất Sơn", "Vùng Bảy Núi", "Sprites/Props/ticket_TS", new[] { 1, 2, 3, 4, 5, 6 }),
            };
        }

        public string GetVietnameseDayOfWeek(int day)
        {
            string[] names = { "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy", "Chủ Nhật" };
            return names[(Math.Max(1, day) - 1) % 7];
        }

        public List<StationInfo> GetStationsForDay(int day)
        {
            int dow = (Math.Max(1, day) - 1) % 7;
            var list = AllStations.Where(s => s.DrawDaysOfWeek.Contains(dow)).Take(3).ToList();
            if (list.Count < 3)
            {
                foreach (var s in AllStations)
                {
                    if (!list.Contains(s)) list.Add(s);
                    if (list.Count == 3) break;
                }
            }
            return list;
        }

        public StationInfo GetStationByCode(string code)
        {
            return AllStations.FirstOrDefault(s => s.Code == code) ?? AllStations[0];
        }

        public List<TicketData> GenerateDailyRack(int day, int ticketsPerStation = 6, List<string> seededEndings = null)
        {
            var stations = GetStationsForDay(day);
            var rack = new List<TicketData>();
            int seedIdx = 0;

            foreach (var st in stations)
            {
                for (int i = 0; i < ticketsPerStation; i++)
                {
                    string digits;
                    if (seededEndings != null && seedIdx < seededEndings.Count && i < 2)
                    {
                        string tail = seededEndings[seedIdx++];
                        digits = $"{_rng.Next(0, 10000):0000}{tail}";
                    }
                    else
                    {
                        digits = $"{_rng.Next(0, 1000000):000000}";
                    }
                    rack.Add(CreateTicket(st, day, digits));
                }
            }
            return rack;
        }

        public TicketData CreateTicket(StationInfo station, int drawDay, string digits, TamperType tamper = TamperType.None, bool futureGhost = false, bool harmlessStain = false)
        {
            _ticketSeq++;
            var safeStation = station ?? AllStations[0];
            string cleanDigits = string.IsNullOrEmpty(digits) ? "000000" : digits.Trim();
            if (cleanDigits.Length < 6) cleanDigits = cleanDigits.PadLeft(6, '0');
            else if (cleanDigits.Length > 6) cleanDigits = cleanDigits.Substring(cleanDigits.Length - 6, 6);

            var t = new TicketData
            {
                TicketId = $"VS{drawDay:00}-{_ticketSeq}",
                StationCode = safeStation.Code,
                StationName = safeStation.DisplayName,
                DrawDay = futureGhost ? drawDay + 1 : drawDay,
                Digits = cleanDigits,
                SerialCode = $"K{drawDay:00}T{_rng.Next(10, 99)}",
                IsTampered = tamper != TamperType.None,
                TamperType = tamper,
                TamperedDigitIndex = tamper == TamperType.ScrapedDigit || tamper == TamperType.GluedDigit ? _rng.Next(1, 6) : -1,
                HasValidUVWatermark = tamper != TamperType.FakePaperNoUV,
                HasHarmlessStain = harmlessStain && tamper == TamperType.None,
                IsFromFutureDay = futureGhost,
                IsPlayerOwned = false
            };

            if (tamper == TamperType.WrongDate)
                t.DrawDay = Math.Max(1, drawDay - _rng.Next(2, 5));
            else if (tamper == TamperType.Expired30Days)
                t.DrawDay = drawDay - 35; // Over 30 days expired!

            return t;
        }

        public Dictionary<string, StationDrawResult> RunDailyDraw(int day, string forcedSpecialTail = "", string blessedOmenTail = "", string blessedStationCode = "")
        {
            var results = new Dictionary<string, StationDrawResult>();
            var stations = GetStationsForDay(day);
            bool usedForced = false;
            bool hasTargetBlessedSt = !string.IsNullOrEmpty(blessedStationCode) && stations.Any(s => s.Code == blessedStationCode);

            for (int idx = 0; idx < stations.Count; idx++)
            {
                var st = stations[idx];
                string special = $"{_rng.Next(0, 1000000):000000}";
                string prize8 = $"{_rng.Next(0, 100):00}";

                if (!usedForced && !string.IsNullOrEmpty(forcedSpecialTail) && forcedSpecialTail.Length == 2)
                {
                    special = $"{_rng.Next(0, 10000):0000}{forcedSpecialTail}";
                    // Also grant Prize 8 on the occult tail so holding a matching ticket yields tangible payout!
                    prize8 = forcedSpecialTail;
                    usedForced = true;
                }

                bool applyBlessedHere = hasTargetBlessedSt ? (st.Code == blessedStationCode) : (idx == 0);
                if (applyBlessedHere && !string.IsNullOrEmpty(blessedOmenTail) && blessedOmenTail.Length == 2)
                {
                    prize8 = blessedOmenTail;
                }

                results[st.Code] = new StationDrawResult
                {
                    StationCode = st.Code,
                    StationName = st.DisplayName,
                    DrawDay = day,
                    Prize8 = prize8,
                    Prize7 = $"{_rng.Next(0, 1000):000}",
                    Prize6 = new[] { $"{_rng.Next(0, 10000):0000}", $"{_rng.Next(0, 10000):0000}", $"{_rng.Next(0, 10000):0000}" },
                    Prize5 = $"{_rng.Next(0, 10000):0000}",
                    Prize4 = new[]
                    {
                        $"{_rng.Next(0, 100000):00000}", $"{_rng.Next(0, 100000):00000}",
                        $"{_rng.Next(0, 100000):00000}", $"{_rng.Next(0, 100000):00000}",
                        $"{_rng.Next(0, 100000):00000}", $"{_rng.Next(0, 100000):00000}",
                        $"{_rng.Next(0, 100000):00000}"
                    },
                    Prize3 = new[] { $"{_rng.Next(0, 100000):00000}", $"{_rng.Next(0, 100000):00000}" },
                    Prize2 = $"{_rng.Next(0, 100000):00000}",
                    Prize1 = $"{_rng.Next(0, 100000):00000}",
                    SpecialPrize = special
                };
            }
            return results;
        }

        public PrizeMatchResult EvaluateTicketAgainstDraw(TicketData ticket, StationDrawResult draw)
        {
            if (ticket == null || draw == null || ticket.StationCode != draw.StationCode)
                return new PrizeMatchResult { IsWinner = false, PrizeName = "Trật đài / Không trúng" };

            if (string.IsNullOrEmpty(ticket.Digits) || ticket.Digits.Length < 6 ||
                string.IsNullOrEmpty(draw.SpecialPrize) || draw.SpecialPrize.Length < 6)
                return new PrizeMatchResult { IsWinner = false, PrizeName = "Không trúng" };

            string d = ticket.Digits;
            if (d == draw.SpecialPrize)
                return BuildPrize("Giải Đặc Biệt", 2000000000);

            // Giải Phụ Đặc Biệt: sai chữ số đầu, trúng 5 số cuối ĐB
            if (d.Substring(1) == draw.SpecialPrize.Substring(1))
                return BuildPrize("Giải Phụ Đặc Biệt", 50000000);

            // Giải Khuyến Khích: đúng số đầu, sai đúng 1 số trong 5 số còn lại của ĐB
            if (d[0] == draw.SpecialPrize[0])
            {
                int diff = 0;
                for (int i = 1; i < 6; i++)
                    if (d[i] != draw.SpecialPrize[i]) diff++;
                if (diff == 1)
                    return BuildPrize("Giải Khuyến Khích", 6000000);
            }

            string tail5 = d.Substring(1, 5);
            if (tail5 == draw.Prize1) return BuildPrize("Giải Nhất", 30000000);
            if (tail5 == draw.Prize2) return BuildPrize("Giải Nhì", 15000000);
            if (draw.Prize3 != null && draw.Prize3.Contains(tail5)) return BuildPrize("Giải Ba", 10000000);
            if (draw.Prize4 != null && draw.Prize4.Contains(tail5)) return BuildPrize("Giải Tư", 3000000);

            string tail4 = d.Substring(2, 4);
            if (tail4 == draw.Prize5) return BuildPrize("Giải Năm", 1000000);
            if (draw.Prize6 != null && draw.Prize6.Contains(tail4)) return BuildPrize("Giải Sáu", 400000);

            string tail3 = d.Substring(3, 3);
            if (tail3 == draw.Prize7) return BuildPrize("Giải Bảy", 200000);

            string tail2 = d.Substring(4, 2);
            if (tail2 == draw.Prize8) return BuildPrize("Giải Tám", 100000);

            return new PrizeMatchResult { IsWinner = false, PrizeName = "Không trúng" };
        }

        public bool IsTicketLegitimateForPayout(TicketData ticket, StationDrawResult draw, int currentDay, out string defectReason)
        {
            if (ticket == null || draw == null)
            {
                defectReason = "Thiếu vé hoặc bảng dò.";
                return false;
            }
            if (ticket.IsFromFutureDay || ticket.DrawDay > currentDay)
            {
                defectReason = "Ngày mở thưởng chưa tới — tờ vé bất thường!";
                return false;
            }
            if (currentDay - ticket.DrawDay > 30 || ticket.TamperType == TamperType.Expired30Days)
            {
                defectReason = "Vé đã quá hạn đổi thưởng 30 ngày!";
                return false;
            }
            if (ticket.DrawDay != draw.DrawDay || ticket.TamperType == TamperType.WrongDate)
            {
                defectReason = $"Sai ngày mở thưởng (Vé ngày {ticket.DrawDay}, bảng dò ngày {draw.DrawDay})!";
                return false;
            }
            if (!ticket.HasValidUVWatermark || ticket.TamperType == TamperType.FakePaperNoUV)
            {
                defectReason = "Giấy giả — soi đèn UV không thấy hoa văn bảo an!";
                return false;
            }
            if (ticket.TamperType == TamperType.WrongStationMismatch)
            {
                defectReason = $"Sai đài mở thưởng — dãy số này trúng ở đài khác chứ không phải {ticket.StationName}!";
                return false;
            }
            if (ticket.TamperType == TamperType.ScrapedDigit)
            {
                defectReason = $"Phát hiện vết dao lam cạo sửa ở chữ số thứ {ticket.TamperedDigitIndex + 1}!";
                return false;
            }
            if (ticket.TamperType == TamperType.GluedDigit)
            {
                defectReason = $"Phát hiện mép keo cắt dán chữ số thứ {ticket.TamperedDigitIndex + 1}!";
                return false;
            }

            var prize = EvaluateTicketAgainstDraw(ticket, draw);
            if (!prize.IsWinner)
            {
                defectReason = "Dãy số không khớp bất kỳ giải nào trên bảng dò.";
                return false;
            }

            defectReason = "";
            return true;
        }

        public TicketData BuildWinningTicketForDraw(StationDrawResult draw, string tier, TamperType tamper = TamperType.None, StationInfo overrideWrongStation = null, bool harmlessStain = false)
        {
            if (draw == null) return CreateTicket(AllStations[0], 1, "000000", tamper);
            var st = (tamper == TamperType.WrongStationMismatch && overrideWrongStation != null)
                ? overrideWrongStation
                : GetStationByCode(draw.StationCode);
            string p4 = (draw.Prize4 != null && draw.Prize4.Length > 0) ? draw.Prize4[0] : "00000";
            string p6 = (draw.Prize6 != null && draw.Prize6.Length > 0) ? draw.Prize6[0] : "0000";
            string digits;
            switch (tier)
            {
                case "Special": digits = draw.SpecialPrize ?? "000000"; break;
                case "Prize1": digits = $"{_rng.Next(0, 10)}{draw.Prize1 ?? "00000"}"; break;
                case "Prize4": digits = $"{_rng.Next(0, 10)}{p4}"; break;
                case "Prize5": digits = $"{_rng.Next(0, 100):00}{draw.Prize5 ?? "0000"}"; break;
                case "Prize6": digits = $"{_rng.Next(0, 100):00}{p6}"; break;
                case "Prize7": digits = $"{_rng.Next(0, 1000):000}{draw.Prize7 ?? "000"}"; break;
                default: digits = $"{_rng.Next(0, 10000):0000}{draw.Prize8 ?? "00"}"; break;
            }
            return CreateTicket(st, draw.DrawDay, digits, tamper, futureGhost: false, harmlessStain: harmlessStain);
        }

        private static PrizeMatchResult BuildPrize(string name, long gross)
        {
            // Vietnamese personal income tax: 10% on amount exceeding 10,000,000 VND
            long tax = gross > 10000000 ? (long)((gross - 10000000) * 0.10) : 0;
            return new PrizeMatchResult
            {
                IsWinner = true,
                PrizeName = name,
                GrossPayout = gross,
                TaxAmount = tax
            };
        }
    }
}
