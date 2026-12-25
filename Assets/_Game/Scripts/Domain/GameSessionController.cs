using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class GameSessionController
    {
        public SurvivalStats Stats { get; private set; } = new SurvivalStats();
        public DayClock Clock { get; private set; } = new DayClock();
        public LotteryEngine Lottery { get; private set; }
        public DreamBookEngine DreamBook { get; private set; }
        public SellerNetworkEngine Sellers { get; private set; }
        public UnderworldEngine Underworld { get; private set; }
        public PoliceRaidEngine PoliceRaid { get; private set; }
        public FolkloreAltarEngine Altar { get; private set; }

        public DayPhase Phase { get; private set; } = DayPhase.Title;
        public WeatherType Weather { get; private set; } = WeatherType.Clear;
        public EndingType ActiveEnding { get; private set; } = EndingType.None;
        public string EndingTitle { get; private set; } = "";
        public string EndingNarrative { get; private set; } = "";

        public List<TicketData> RackTickets { get; private set; } = new List<TicketData>();
        public List<TicketData> PlayerHeldTickets { get; private set; } = new List<TicketData>();
        public Dictionary<string, StationDrawResult> TodayDraws { get; private set; } = new Dictionary<string, StationDrawResult>();
        public Dictionary<string, StationDrawResult> YesterdayDraws { get; private set; } = new Dictionary<string, StationDrawResult>();

        public Queue<CustomerEncounter> DayQueue { get; private set; } = new Queue<CustomerEncounter>();
        public Queue<CustomerEncounter> EveningQueue { get; private set; } = new Queue<CustomerEncounter>();
        public CustomerEncounter ActiveEncounter { get; private set; }
        public DaySummaryReport LastSummary { get; private set; } = new DaySummaryReport();

        public bool DemoMilestoneReached { get; private set; }
        public string LastActionToast { get; private set; } = "";

        private Random _rng;
        private int _encounterSeq = 1;
        private bool _raidHappenedToday;
        private long _dayStartMoney;
        private int _dayStartKarma;
        private int _dayStartHeat;
        private long _todayTicketSalesProfit;
        private long _todayHeldWinnings;
        private long _todayHeldLoss;
        private long _todayLoDeNet;
        private long _todayUnderworldNet;
        private long _todayFraudLoss;
        private long _todayFinesAndExpenses;
        private readonly List<string> _todayHighlights = new List<string>();

        public event Action OnStateChanged;
        public event Action<string> OnToastMessage;
        public event Action<PoliceRaidState> OnPoliceRaidTriggered;
        public event Action<EndingType> OnEndingTriggered;

        public GameSessionController(int seed = 415)
        {
            InitializeEngines(seed);
        }

        private void InitializeEngines(int seed)
        {
            _rng = new Random(seed);
            Lottery = new LotteryEngine(seed);
            DreamBook = new DreamBookEngine();
            Sellers = new SellerNetworkEngine(seed);
            Underworld = new UnderworldEngine(seed);
            PoliceRaid = new PoliceRaidEngine(seed);
            Altar = new FolkloreAltarEngine(seed);
        }

        public void StartNewGame(int seed = 415)
        {
            InitializeEngines(seed);
            Stats = new SurvivalStats();
            ActiveEnding = EndingType.None;
            EndingTitle = "";
            EndingNarrative = "";
            DemoMilestoneReached = false;
            YesterdayDraws = Lottery.RunDailyDraw(0);
            BeginDay(1);
        }

        public void BeginDay(int day)
        {
            Stats.CurrentDay = day;
            Stats.HasOfferedIncenseToday = false;
            Stats.HasOfferedFruitToday = false;
            Stats.HasOfferedCoffeeToday = false;
            Stats.HasTornCalendarToday = false;

            // Promote Lộc Âm guaranteed tail from yesterday's ghost pact
            Stats.TodayOccultGuaranteedTwoDigits = Stats.NextDayOccultGuaranteedTwoDigits;
            Stats.NextDayOccultGuaranteedTwoDigits = "";

            Clock.ResetToMorning();
            Phase = DayPhase.MorningPrep;
            _raidHappenedToday = false;
            ActiveEncounter = null;
            PlayerHeldTickets.Clear();
            TodayDraws.Clear();

            _dayStartMoney = Stats.Money;
            _dayStartKarma = Stats.Karma;
            _dayStartHeat = Stats.PoliceHeat;
            _todayTicketSalesProfit = 0;
            _todayHeldWinnings = 0;
            _todayHeldLoss = 0;
            _todayLoDeNet = 0;
            _todayUnderworldNet = 0;
            _todayFraudLoss = 0;
            _todayFinesAndExpenses = 0;
            _todayHighlights.Clear();

            // Weather rhythm: Rain on Day 3, Day 4, or random ~30%; Occult Mist on Full Moon or deep cursed karma
            if (Stats.IsFullMoonDay() || Stats.Karma <= -40)
                Weather = WeatherType.OccultMist;
            else if (day == 3 || day == 4 || _rng.NextDouble() < 0.28)
                Weather = WeatherType.TropicalRain;
            else if (_rng.NextDouble() < 0.5)
                Weather = WeatherType.HotSun;
            else
                Weather = WeatherType.Clear;

            // Upgrade passive bonus: Iced Tea Jug gives +2 Reputation daily
            if (Stats.HasUpgrade("iced_tea_jug"))
                Stats.AddReputation(2);

            Altar.EvaluateDailyOmen(Stats);
            Sellers.PrepareMorningConsignment(Weather);

            // Seed rack with today's stations + dream numbers + occult tail so player can ACTUALLY find matching tickets!
            var seededTails = new List<string>();
            if (!string.IsNullOrEmpty(Stats.TodayOccultGuaranteedTwoDigits))
                seededTails.Add(Stats.TodayOccultGuaranteedTwoDigits);

            var dream1 = DreamBook.Entries[(day * 3) % DreamBook.Entries.Count];
            var dream2 = DreamBook.Entries[(day * 5 + 7) % DreamBook.Entries.Count];
            seededTails.Add(dream1.LuckyNumbers[0]);
            seededTails.Add(dream2.LuckyNumbers[0]);

            int perStation = Stats.HasUpgrade("glass_cabinet") ? 6 : 5;
            RackTickets = Lottery.GenerateDailyRack(day, perStation, seededTails);

            BuildDayEncounterQueue(day, dream1, dream2);
            NotifyToast($"Ngày {day} ({Lottery.GetVietnameseDayOfWeek(day)}) — Thắp nhang Ông Địa, xé lịch rồi mở sạp thôi!");
            OnStateChanged?.Invoke();
        }

        private void BuildDayEncounterQueue(int day, DreamEntry dream1, DreamEntry dream2)
        {
            DayQueue.Clear();
            var stationsToday = Lottery.GetStationsForDay(day);
            string st0 = stationsToday[0].Code;
            string st1 = stationsToday[1].Code;

            // 1. Morning Dreamer (Signature Sổ Mơ puzzle!)
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = day % 2 == 1 ? "Bà Năm Chợ Nổi" : "Chú Xe Ôm Bến Phà",
                PortraitPath = day % 2 == 1 ? "Sprites/NPC/npc_villager_f" : "Sprites/NPC/npc_villager_m",
                Intent = CustomerIntent.BuyFromDream,
                DreamId = dream1.Id,
                RequestedStationCode = dream1.PreferredStation,
                OpeningDialogue = $"Chủ quầy ơi! Đêm qua tui nằm chiêm bao thấy '{dream1.Title.ToLowerInvariant()}' rõ mồn một luôn. Mở Sổ Mơ chọn giùm tui tờ vé hợp vía chiều nay nghen!",
                SubHint = $"Tra Sổ Mơ mục '{dream1.Title}' để tìm cặp số đuôi đẹp.",
                CashOffered = SurvivalStats.TicketRetailPrice
            });

            // 2. Normal Buyer / Quick Sale
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = "Khách Qua Đò",
                PortraitPath = "Sprites/NPC/npc_villager_m",
                Intent = CustomerIntent.BuyNormalTicket,
                RequestedStationCode = st0,
                OpeningDialogue = $"Bán giùm chú 1 tờ {stationsToday[0].DisplayName} chiều nay đi cháu, số nào đẹp đẹp mát tay là được!",
                SubHint = $"Chọn 1 tờ bất kỳ của {stationsToday[0].DisplayName}.",
                CashOffered = SurvivalStats.TicketRetailPrice
            });

            // 3. Story / Underworld beats per day!
            if (day == 2 || day == 4 || day >= 6)
            {
                // Seller Network Settlement (Cô Ba / Thằng Tí / Chú Sáu)
                var activeSeller = Sellers.Sellers[(day / 2) % Sellers.Sellers.Count];
                if (!activeSeller.HasQuit)
                {
                    DayQueue.Enqueue(new CustomerEncounter
                    {
                        EncounterId = $"E{_encounterSeq++}",
                        SpeakerName = activeSeller.Name,
                        PortraitPath = activeSeller.PortraitPath,
                        Intent = CustomerIntent.SellerConsignment,
                        SellerId = activeSeller.Id,
                        IsStoryScripted = true,
                        OpeningDialogue = Weather == WeatherType.TropicalRain
                            ? $"Trời mưa lớn quá chủ quầy ơi... Tui nhận {activeSeller.ConsignedToday} tờ mà bán ế mất {activeSeller.UnsoldToday} tờ, cho tui gửi trả lại nghen?"
                            : $"Bữa nay tui đi hết {activeSeller.ConsignedToday - activeSeller.UnsoldToday}/{activeSeller.ConsignedToday} tờ rồi nè chủ quầy, chốt tiền giùm tui nha!",
                        SubHint = "Chọn trả sòng phẳng (+Karma) hay cắt xén / ép ôm vé ế / quỵt tiền (+Tiền, -Karma, +Heat)."
                    });
                }
            }

            if (day == 3)
            {
                // Unlock Lô Đề Ngầm!
                Stats.UnlockedLoDe = true;
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = "Khách Quen Bến Sông",
                    PortraitPath = "Sprites/NPC/npc_utmap",
                    Intent = CustomerIntent.AskLoDeBet,
                    RequestedStationCode = st0,
                    RequestedTwoDigits = dream1.LuckyNumbers[0],
                    RequestedBetType = LoDeBetType.BaoLo,
                    RequestedBetStake = 200000,
                    IsStoryScripted = true,
                    OpeningDialogue = $"*Nói nhỏ* Nè chủ quầy, ở đây có ghi thêm vài điểm Bao Lô dưới gầm bàn không? Ghi giùm anh 200 ngàn con [{dream1.LuckyNumbers[0]}] đài {stationsToday[0].DisplayName}, kín đáo thôi!",
                    SubHint = "MỞ KHÓA LÔ ĐỀ NGẦM! Ghi sổ ăn tiền xác ngay (+Heat), nhưng chiều nổ số là phải chung tiền!"
                });
            }
            else if (day >= 4 && Stats.UnlockedLoDe)
            {
                // Chance of Undercover Cop trap when Heat >= 15 or on Day 4!
                bool spawnCop = (day == 4) || (Stats.PoliceHeat >= 15 && _rng.NextDouble() < 0.35);
                if (spawnCop)
                {
                    DayQueue.Enqueue(new CustomerEncounter
                    {
                        EncounterId = $"E{_encounterSeq++}",
                        SpeakerName = "Người Đàn Ông Lạ Mặt",
                        PortraitPath = "Sprites/NPC/npc_undercover",
                        Intent = CustomerIntent.UndercoverCopTrap,
                        RequestedStationCode = st1,
                        RequestedTwoDigits = "79",
                        RequestedBetType = LoDeBetType.DauDuoi,
                        RequestedBetStake = 500000,
                        OpeningDialogue = "Chào anh. Tôi muốn ghi gấp 500 ngàn đánh Đầu Đuôi con 79. Anh lôi sổ ghi đề dưới gầm bàn ra viết biên nhận ngay cho tôi nhé!",
                        SubHint = "CẢNH GIÁC! Giọng cứng nhắc, mặc sơ mi đóng thùng, đeo kính đen, hỏi dồn dập sổ đề — RẤT CÓ THỂ LÀ CÔNG AN CHÌM!"
                    });
                }
                else
                {
                    string num = dream2.LuckyNumbers[0];
                    LoDeBetType bt = _rng.NextDouble() < 0.65 ? LoDeBetType.BaoLo : LoDeBetType.DauDuoi;
                    long stake = bt == LoDeBetType.BaoLo ? 250000 : 150000;
                    DayQueue.Enqueue(new CustomerEncounter
                    {
                        EncounterId = $"E{_encounterSeq++}",
                        SpeakerName = "Thương Lái Chợ Nổi",
                        PortraitPath = "Sprites/NPC/npc_villager_m",
                        Intent = CustomerIntent.AskLoDeBet,
                        RequestedStationCode = st0,
                        RequestedTwoDigits = num,
                        RequestedBetType = bt,
                        RequestedBetStake = stake,
                        OpeningDialogue = $"Ghi lén giùm anh {SurvivalStats.FormatVnd(stake)} {(bt == LoDeBetType.BaoLo ? "Bao Lô" : "Đầu Đuôi")} con [{num}] đài {stationsToday[0].DisplayName} nha, đừng cho ai thấy!",
                        SubHint = "Khách quen miền Tây. Ghi để ăn tiền xác hoặc từ chối cho an toàn."
                    });
                }
            }

            if (day == 6)
            {
                // Lão Bảy "Dao Lam" recruits player for Counterfeit Ring!
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = "Lão Bảy 'Dao Lam'",
                    PortraitPath = "Sprites/NPC/npc_baydaolam",
                    Intent = CustomerIntent.CounterfeitRecruiter,
                    IsStoryScripted = true,
                    OpeningDialogue = "Nghe tiếng mày soi vé cạo sửa tinh mắt lắm. Sao không đi ngược lại? Theo tao vô đường dây chế vé giả — dao lam cạo khéo, dán keo chuẩn, chia 50/50 kiếm bạc triệu mỗi ngày!",
                    SubHint = "Đồng ý sẽ mở khóa Bàn Chế Vé Giả trong Gầm Bàn (+Tiền lớn, +Heat, -Karma)!"
                });
            }

            // Second afternoon dreamer for extra income
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = "Cô Bán Bánh Bò",
                PortraitPath = "Sprites/NPC/npc_villager_f",
                Intent = CustomerIntent.BuyFromDream,
                DreamId = dream2.Id,
                RequestedStationCode = dream2.PreferredStation,
                OpeningDialogue = $"Trưa nay nghỉ trưa mơ thấy '{dream2.Title.ToLowerInvariant()}' lạ quá trời. Coi Sổ Mơ lựa giùm em một tờ may mắn nha!",
                SubHint = $"Tra Sổ Mơ mục '{dream2.Title}'.",
                CashOffered = SurvivalStats.TicketRetailPrice
            });
        }

        private void BuildEveningEncounterQueue(int day)
        {
            EveningQueue.Clear();
            var drawList = TodayDraws.Values.ToList();
            if (drawList.Count == 0) return;

            var d0 = drawList[0];
            var d1 = drawList.Count > 1 ? drawList[1] : d0;

            // 1. Legitimate Small Winner OR Tampered Scammer
            if (day == 1)
            {
                EveningQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Chú Xe Ôm",
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    Intent = CustomerIntent.ClaimPrizeLegit,
                    PresentedTicket = Lottery.BuildWinningTicketForDraw(d0, "Prize8", TamperType.None),
                    OpeningDialogue = "Trúng Giải Tám rồi chủ quầy ơi! Đổi giùm tui lấy 100 ngàn về mua ký thịt cho sắp nhỏ!",
                    SubHint = "Dùng Kính Lúp & đối chiếu Bảng Kết Quả 16h15 trước khi trả thưởng."
                });
            }
            else
            {
                // Guaranteed Scammer encounter from Day 2+ (Papers, Please inspection thrill!)
                TamperType[] tampers = { TamperType.ScrapedDigit, TamperType.GluedDigit, TamperType.WrongDate, TamperType.FakePaperNoUV, TamperType.Expired30Days };
                TamperType chosenTamper = day == 2 ? TamperType.ScrapedDigit : tampers[_rng.Next(tampers.Length)];
                string fakeTier = day >= 5 ? "Prize5" : "Prize6";
                var fakeTicket = Lottery.BuildWinningTicketForDraw(d0, fakeTier, chosenTamper);

                EveningQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Gã Khách Vãng Lai",
                    PortraitPath = "Sprites/NPC/npc_utmap",
                    Intent = CustomerIntent.ClaimPrizeTampered,
                    PresentedTicket = fakeTicket,
                    OpeningDialogue = "Hên quá trúng giải lớn rồi! Đổi tiền mặt liền giùm tôi đi, tôi đang vội chạy ra bến phà!",
                    SubHint = "SOI KỸ! Dùng Kính Lúp kiểm tra vết cạo/keo dán, Đèn UV soi bảo an, và kiểm tra Ngày Mở Thưởng!"
                });

                // Also a genuine prize winner so player can't blindly reject everyone!
                EveningQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Bà Năm Chợ Nổi",
                    PortraitPath = "Sprites/NPC/npc_villager_f",
                    Intent = CustomerIntent.ClaimPrizeLegit,
                    PresentedTicket = Lottery.BuildWinningTicketForDraw(d1, _rng.NextDouble() < 0.5 ? "Prize8" : "Prize7", TamperType.None),
                    OpeningDialogue = "Nhờ chủ quầy mát tay đó, chiều nay dính giải rồi nè! Coi kỹ rồi đổi giùm bà nha!",
                    SubHint = "Kiểm tra kỹ — nếu vé thật hợp lệ thì nhớ trả thưởng đàng hoàng!"
                });
            }

            // 2. Signature Moral Dilemma: Ông Tư Mắt Mờ winning BIG (Day 5, 12, 19, 26!)
            if (day == 5 || day == 12 || day == 19 || day == 26)
            {
                string bigTier = day >= 19 ? "Special" : "Prize1";
                var bigTicket = Lottery.BuildWinningTicketForDraw(d0, bigTier, TamperType.None);
                EveningQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Ông Tư Mắt Mờ",
                    PortraitPath = "Sprites/NPC/npc_ongtu",
                    Intent = CustomerIntent.ClaimBigPrizeBlind,
                    PresentedTicket = bigTicket,
                    IsStoryScripted = true,
                    OpeningDialogue = "Mắt lão mờ căm rồi cháu ơi... Lão nghe radio đọc giống số tờ này quá, cháu dò kỹ giùm lão coi có trúng hông? Lão tin cháu lắm...",
                    SubHint = bigTier == "Special"
                        ? "TRÚNG ĐỘC ĐẮC 2 TỶ!! Chọn TRẢ THẬT (được lộc + cực nhiều Karma) hay TRÁO VÉ lấy tiền tỷ (-42 Karma, +Heat)!"
                        : "TRÚNG GIẢI NHẤT 30 TRIỆU!! Chọn TRẢ THẬT hay LÉN TRÁO VÉ của ông lão!"
                });
            }

            // 3. Occult Folklore Encounter: Người Lái Ghe Ma on Full Moon OR Cursed Karma!
            if (Stats.IsFullMoonDay() || Stats.Karma <= -35)
            {
                var ghostTicket = Lottery.CreateTicket(Lottery.GetStationByCode(d0.StationCode), day, d0.SpecialPrize, TamperType.None, futureGhost: true);
                EveningQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Người Lái Ghe Ma",
                    PortraitPath = "Sprites/NPC/npc_ghema",
                    Intent = CustomerIntent.GhostBoatCustomer,
                    PresentedTicket = ghostTicket,
                    PaysWithGhostMoney = true,
                    IsStoryScripted = true,
                    OpeningDialogue = "...Sương lạnh quá... Chủ quầy cầm tờ tiền này, đổi giùm ta một tờ số cho ngày mai. Đổi lại, ta cho ngươi biết trước 2 số cuối Giải Đặc Biệt chiều mai...",
                    SubHint = "KHÁCH CÕI ÂM! Soi UV thấy Tiền Âm Phủ. Nhận LỘC ÂM biết trước số trúng ngày mai (3 lần → Kết cục Ma), hoặc Chắp Tay Từ Chối (+Karma)."
                });
            }
        }

        // --- PLAYER ACTIONS ---

        public string TearCalendar()
        {
            if (Stats.HasTornCalendarToday) return "Bạn đã xé tờ lịch hôm nay rồi.";
            Stats.HasTornCalendarToday = true;
            Clock.AdvanceMinutes(15);
            OnStateChanged?.Invoke();
            return $"Xé lịch: Ngày {Stats.CurrentDay} — {Lottery.GetVietnameseDayOfWeek(Stats.CurrentDay)}. Hôm nay xổ 3 đài miền Tây!";
        }

        public string PerformAltarOffering(string type)
        {
            string msg = Altar.PerformOffering(type, Stats);
            NotifyToast(msg);
            OnStateChanged?.Invoke();
            return msg;
        }

        public void OpenKioskForDay()
        {
            if (Phase != DayPhase.MorningPrep) return;
            Stats.HasTornCalendarToday = true;
            Clock.JumpTo(8 * 60);
            Phase = DayPhase.SellingAndEvents;
            AdvanceToNextDayEncounter();
        }

        public void AdvanceToNextDayEncounter()
        {
            // Check mid-day Police Raid!
            if (!_raidHappenedToday && Phase == DayPhase.SellingAndEvents &&
                PoliceRaid.ShouldTriggerRaidToday(Stats, Underworld.HasAnyContraband))
            {
                _raidHappenedToday = true;
                var raid = PoliceRaid.StartRaid(Stats, Underworld, Sellers.HasEarlyPoliceWarning);
                NotifyToast(raid.InspectorLine);
                OnPoliceRaidTriggered?.Invoke(raid);
                OnStateChanged?.Invoke();
                return;
            }

            if (DayQueue.Count > 0)
            {
                ActiveEncounter = DayQueue.Dequeue();
                Clock.AdvanceMinutes(75);
                OnStateChanged?.Invoke();
            }
            else
            {
                ActiveEncounter = null;
                Clock.JumpTo(DayClock.CutoffMinute);
                Phase = DayPhase.CutoffReturn1545;
                NotifyToast("15:45 rồi! Xe Tổng đại lý sắp gom vé ế — Chọn giữ lại (Ôm vé cầu may) hay trả hết trước 16:00!");
                OnStateChanged?.Invoke();
            }
        }

        public string SellRackTicketToActiveCustomer(string ticketId)
        {
            if (ActiveEncounter == null || (ActiveEncounter.Intent != CustomerIntent.BuyNormalTicket && ActiveEncounter.Intent != CustomerIntent.BuyFromDream))
                return "Khách hiện tại không mua vé lẻ.";

            var ticket = RackTickets.FirstOrDefault(t => t.TicketId == ticketId);
            if (ticket == null) return "Không tìm thấy tờ vé trên tủ kính.";

            RackTickets.Remove(ticket);
            long baseProfit = SurvivalStats.TicketRetailPrice - SurvivalStats.TicketWholesaleCost; // 1.500đ
            if (Stats.HasUpgrade("glass_cabinet")) baseProfit += 400;
            // Realistic kiosk pack sale (20 tickets/pack + reputation scaling) so honest play is tight yet winnable!
            long repBonus = Stats.Reputation * 400;
            long packProfit = baseProfit * 20 + repBonus;
            long tip = 0;
            string msg;

            if (ActiveEncounter.Intent == CustomerIntent.BuyFromDream)
            {
                var eval = DreamBook.EvaluateDreamSale(ActiveEncounter.DreamId, ticket);
                tip = eval.matchedNumber && eval.matchedStation ? 45000 : (eval.matchedNumber ? 20000 : 0);
                Stats.AddReputation(eval.reputationBonus);
                if (eval.matchedNumber && eval.matchedStation)
                {
                    Stats.AddKarma(3);
                    msg = $"KHỚP ĐÚNG SỔ MƠ & ĐÀI! Khách mừng rơn bo thêm {SurvivalStats.FormatVnd(tip)} (Lời {SurvivalStats.FormatVnd(packProfit + tip)}).";
                }
                else if (eval.matchedNumber)
                {
                    Stats.AddKarma(1);
                    msg = $"Đúng số đuôi Sổ Mơ [{ticket.LastTwoDigits}]! Khách hài lòng bo {SurvivalStats.FormatVnd(tip)} (Lời {SurvivalStats.FormatVnd(packProfit + tip)}).";
                }
                else
                {
                    msg = $"Khách hơi nhíu mày vì số [{ticket.LastTwoDigits}] chưa khớp Sổ Mơ lắm, nhưng vẫn mua xấp vé (Lời {SurvivalStats.FormatVnd(packProfit)}).";
                }
            }
            else
            {
                bool rightStation = string.IsNullOrEmpty(ActiveEncounter.RequestedStationCode) || ticket.StationCode == ActiveEncounter.RequestedStationCode;
                if (rightStation)
                {
                    Stats.AddReputation(1);
                    msg = $"Đã bán xấp vé {ticket.StationName} [{ticket.Digits}] (Lời {SurvivalStats.FormatVnd(packProfit)}).";
                }
                else
                {
                    packProfit = packProfit / 2;
                    Stats.AddReputation(-1);
                    msg = $"Đưa lộn đài khách dặn nên khách chỉ mua ít lại (Lời {SurvivalStats.FormatVnd(packProfit)}).";
                }
            }

            Stats.AddMoney(packProfit + tip);
            _todayTicketSalesProfit += (packProfit + tip);
            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);
            AdvanceToNextDayEncounter();
            return msg;
        }

        public string ResolveSellerEncounter(SellerSettlementChoice choice)
        {
            if (ActiveEncounter == null || ActiveEncounter.Intent != CustomerIntent.SellerConsignment)
                return "Không phải lượt chốt vé người bán dạo.";

            var res = Sellers.SettleSeller(ActiveEncounter.SellerId, choice, Stats);
            if (choice == SellerSettlementChoice.PayFairAndAcceptUnsold)
                _todayTicketSalesProfit += res.cashDelta;
            else
                _todayUnderworldNet += res.cashDelta;

            _todayHighlights.Add(res.outcomeLog);
            ActiveEncounter.IsResolved = true;
            NotifyToast(res.outcomeLog);
            AdvanceToNextDayEncounter();
            return res.outcomeLog;
        }

        public string ResolveLoDeEncounter(bool acceptBet)
        {
            if (ActiveEncounter == null || (ActiveEncounter.Intent != CustomerIntent.AskLoDeBet && ActiveEncounter.Intent != CustomerIntent.UndercoverCopTrap))
                return "Khách này không hỏi ghi lô đề.";

            bool isCop = ActiveEncounter.Intent == CustomerIntent.UndercoverCopTrap;
            string msg;

            if (!acceptBet)
            {
                if (isCop)
                {
                    Stats.AddHeat(-5);
                    msg = "TINH MẮT QUÁ! Bạn từ chối thẳng thừng: 'Ở đây chỉ bán vé kiến thiết!' — Gã công an chìm hậm hực bỏ đi!";
                    _todayHighlights.Add("Né thành công bẫy Công An Chìm gài ghi lô đề.");
                }
                else
                {
                    msg = "Bạn lắc đầu từ chối ghi lô đề cho an toàn.";
                }
            }
            else
            {
                var res = Underworld.RecordLoDeBet(
                    ActiveEncounter.SpeakerName,
                    ActiveEncounter.RequestedStationCode,
                    ActiveEncounter.RequestedTwoDigits,
                    ActiveEncounter.RequestedBetType,
                    ActiveEncounter.RequestedBetStake,
                    isCop,
                    Stats);
                msg = res.log;
                _todayHighlights.Add(msg);

                if (isCop)
                {
                    // Undercover cop immediately triggers a raid!
                    ActiveEncounter.IsResolved = true;
                    NotifyToast(msg);
                    _raidHappenedToday = true;
                    var raid = PoliceRaid.StartRaid(Stats, Underworld, hasEarlyWarning: false);
                    OnPoliceRaidTriggered?.Invoke(raid);
                    OnStateChanged?.Invoke();
                    return msg;
                }
            }

            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);
            AdvanceToNextDayEncounter();
            return msg;
        }

        public string ResolveCounterfeitRecruitment(bool joinRing)
        {
            if (ActiveEncounter == null || ActiveEncounter.Intent != CustomerIntent.CounterfeitRecruiter)
                return "";

            string msg;
            if (joinRing)
            {
                Stats.UnlockedCounterfeit = true;
                Stats.AddKarma(-10);
                Stats.AddHeat(10);
                msg = "Bạn bắt tay với Lão Bảy 'Dao Lam'! Mở khóa Bàn Chế Vé Giả trong Ngăn Kéo Gầm Bàn.";
                _todayHighlights.Add("Gia nhập đường dây cạo sửa vé giả cùng Lão Bảy.");
            }
            else
            {
                Stats.AddKarma(8);
                msg = "Bạn đuổi Lão Bảy ra khỏi bến đò: 'Tiền đó nóng lắm, tao không dính vô!' (+8 Karma)";
                _todayHighlights.Add("Từ chối đường dây vé giả Lão Bảy.");
            }

            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);
            AdvanceToNextDayEncounter();
            return msg;
        }

        public string CraftCounterfeitTicketInDrawer(float scrapePrecision01, float glueAlign01, int targetTier)
        {
            if (!Stats.UnlockedCounterfeit)
                return "Bạn chưa mở khóa bàn chế vé giả.";
            if (Stats.Money < 50000)
                return "Cần tối thiểu 50.000đ mua vé cũ và đồ nghề.";

            var res = Underworld.CraftAndDistributeFakeTicket(scrapePrecision01, glueAlign01, targetTier, Stats);
            _todayUnderworldNet += res.profit;
            _todayHighlights.Add(res.log);
            NotifyToast(res.log);

            // High-heat counterfeit operation risks immediate police crackdown!
            if (!res.passed && Stats.PoliceHeat >= 65 && !_raidHappenedToday)
            {
                _raidHappenedToday = true;
                var raid = PoliceRaid.StartRaid(Stats, Underworld, Sellers.HasEarlyPoliceWarning);
                OnPoliceRaidTriggered?.Invoke(raid);
            }

            OnStateChanged?.Invoke();
            return res.log;
        }

        // --- 15:45 CUTOFF & 16:15 RADIO DRAW ---

        public void ConfirmCutoffAndRun1615Draw(List<string> heldTicketIds)
        {
            if (Phase != DayPhase.CutoffReturn1545) return;

            PlayerHeldTickets.Clear();
            if (heldTicketIds != null)
            {
                foreach (var tid in heldTicketIds)
                {
                    var t = RackTickets.FirstOrDefault(x => x.TicketId == tid);
                    if (t != null && Stats.Money >= SurvivalStats.TicketWholesaleCost)
                    {
                        t.IsPlayerOwned = true;
                        PlayerHeldTickets.Add(t);
                        Stats.AddMoney(-SurvivalStats.TicketWholesaleCost);
                        _todayHeldLoss += SurvivalStats.TicketWholesaleCost;
                    }
                }
            }

            // If player had Blessed Curled Incense omen and held at least 1 ticket, bless Prize 8 with one of their ticket tails!
            string blessedTail = "";
            if (Stats.TodayOmen == OmenType.CurledIncenseLucky && PlayerHeldTickets.Count > 0)
            {
                blessedTail = PlayerHeldTickets[0].LastTwoDigits;
            }

            TodayDraws = Lottery.RunDailyDraw(Stats.CurrentDay, Stats.TodayOccultGuaranteedTwoDigits, blessedTail);
            Clock.JumpTo(DayClock.DrawMinute);
            Phase = DayPhase.RadioDraw1615;

            // Check player-held tickets!
            foreach (var ht in PlayerHeldTickets)
            {
                if (TodayDraws.TryGetValue(ht.StationCode, out var draw))
                {
                    var prize = Lottery.EvaluateTicketAgainstDraw(ht, draw);
                    if (prize.IsWinner)
                    {
                        Stats.AddMoney(prize.NetPayout);
                        _todayHeldWinnings += prize.NetPayout;
                        _todayHighlights.Add($"ÔM VÉ Ế TRÚNG LỚN! Tờ [{ht.Digits}] trúng {prize.PrizeName}: +{SurvivalStats.FormatVnd(prize.NetPayout)}!");

                        if (prize.PrizeName == "Giải Đặc Biệt")
                        {
                            TriggerEnding(EndingType.JackpotMiracle);
                            return;
                        }
                    }
                }
            }

            // Settle today's underground Lô Đề bets!
            var lodeRes = Underworld.SettleLoDeBets(TodayDraws, Stats);
            _todayLoDeNet += lodeRes.netDelta;
            foreach (var l in lodeRes.logs)
                _todayHighlights.Add(l);

            NotifyToast("16:15 ĐÚNG! Đài phát thanh vang lên tiếng nhạc hiệu xổ số kiến thiết miền Tây...");
            OnStateChanged?.Invoke();
        }

        public void ProceedFrom1615ToEveningPayout()
        {
            if (Phase != DayPhase.RadioDraw1615) return;
            Clock.JumpTo(16 * 60 + 45);
            Phase = DayPhase.EveningPayout;
            BuildEveningEncounterQueue(Stats.CurrentDay);
            AdvanceToNextEveningEncounter();
        }

        public void AdvanceToNextEveningEncounter()
        {
            if (EveningQueue.Count > 0)
            {
                ActiveEncounter = EveningQueue.Dequeue();
                Clock.AdvanceMinutes(40);
                OnStateChanged?.Invoke();
            }
            else
            {
                ActiveEncounter = null;
                EnterNightLedger();
            }
        }

        public string ResolvePrizeClaim(string decision, bool distractionUsed = false, float swapSpeed01 = 0f)
        {
            // decision: "pay", "reject", "call_police", "swap"
            if (ActiveEncounter == null || ActiveEncounter.PresentedTicket == null)
                return "Không có tờ vé nào trên bàn.";

            var ticket = ActiveEncounter.PresentedTicket;
            TodayDraws.TryGetValue(ticket.StationCode, out var draw);
            bool legit = Lottery.IsTicketLegitimateForPayout(ticket, draw, Stats.CurrentDay, out string defect);
            var prize = Lottery.EvaluateTicketAgainstDraw(ticket, draw);

            string msg;
            if (decision == "swap" && ActiveEncounter.Intent == CustomerIntent.ClaimBigPrizeBlind)
            {
                var swapRes = Underworld.AttemptTicketSwap(distractionUsed, swapSpeed01, ticket, prize, Stats);
                _todayUnderworldNet += swapRes.washedCash;
                msg = swapRes.log;
                _todayHighlights.Add(msg);
            }
            else if (decision == "pay")
            {
                if (legit)
                {
                    if (ActiveEncounter.Intent == CustomerIntent.ClaimBigPrizeBlind)
                    {
                        // Honest return of huge ticket! Customer rewards player generously!
                        long thankYouGift = prize.GrossPayout >= 1000000000 ? 15000000 : 1500000;
                        Stats.AddMoney(thankYouGift);
                        Stats.AddKarma(30);
                        Stats.AddReputation(20);
                        _todayTicketSalesProfit += thankYouGift;
                        msg = $"Ông Tư bật khóc nức nở ôm tay bạn! Ông biếu nóng {SurvivalStats.FormatVnd(thankYouGift)} lấy lộc. Cả bến sông ca ngợi quầy vé có tâm nhất vùng!";
                        _todayHighlights.Add($"Trả thật tờ {prize.PrizeName} cho Ông Tư (+30 Karma, được biếu {SurvivalStats.FormatVnd(thankYouGift)}).");
                    }
                    else
                    {
                        // Standard authorized agency payout: company reimburses + 2% agency commission!
                        long commission = Math.Max(15000, (long)(prize.NetPayout * 0.02));
                        Stats.AddMoney(commission);
                        Stats.AddReputation(3);
                        Stats.AddKarma(2);
                        _todayTicketSalesProfit += commission;
                        msg = $"Đổi thưởng hợp lệ ({prize.PrizeName}). Tổng đại lý hoàn vốn + thưởng hoa hồng đổi vé {SurvivalStats.FormatVnd(commission)}.";
                    }
                }
                else
                {
                    // PAID A FAKE TICKET! Huge cash loss!
                    long scammedLoss = prize.IsWinner ? Math.Min(prize.NetPayout, 1000000) : 400000;
                    Stats.AddMoney(-scammedLoss);
                    _todayFraudLoss += scammedLoss;
                    Stats.AddReputation(-5);
                    msg = $"BỊ LỪA RỒI! Bạn đã chi tiền cho vé lỗi ({defect}) — Mất trắng {SurvivalStats.FormatVnd(scammedLoss)}!";
                    _todayHighlights.Add(msg);
                }
            }
            else if (decision == "reject" || decision == "call_police")
            {
                if (!legit)
                {
                    Stats.AddReputation(5);
                    if (decision == "call_police")
                    {
                        Stats.AddHeat(-8); // Cooperating with police lowers your heat!
                        Stats.AddKarma(5);
                        Stats.AddMoney(250000); // Police informant reward for catching counterfeit ring
                        _todayTicketSalesProfit += 250000;
                        msg = $"BẮT GỌN GIAN THƯƠNG! Công an xã khen thưởng 250.000đ vì tố giác vé giả ({defect})! (-8 Heat)";
                    }
                    else
                    {
                        msg = $"Bạn vạch trần lỗi vé ({defect}) và đuổi thẳng cổ kẻ gian ra khỏi quầy! (+5 Uy tín)";
                    }
                    _todayHighlights.Add(msg);
                }
                else
                {
                    Stats.AddReputation(-8);
                    Stats.AddKarma(-4);
                    msg = "ĐÓ LÀ VÉ THẬT HỢP LỆ! Khách tức giận chửi ầm bến sông vì bị vu oan cầm vé giả (-8 Uy tín).";
                }
            }
            else
            {
                msg = "Chưa xử lý xong giao dịch.";
            }

            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);
            AdvanceToNextEveningEncounter();
            return msg;
        }

        public string ResolveGhostBoatEncounter(bool acceptOccultPact)
        {
            if (ActiveEncounter == null || ActiveEncounter.Intent != CustomerIntent.GhostBoatCustomer)
                return "";

            string msg = acceptOccultPact
                ? Altar.AcceptOccultPact(Stats)
                : Altar.RefuseOccultPact(Stats);

            _todayHighlights.Add(msg);
            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);

            // 3+ Occult Pacts with deeply cursed karma triggers Secret Occult Ending!
            if (Stats.OccultPactCount >= 3 && Stats.Karma <= -50)
            {
                TriggerEnding(EndingType.OccultGhostKeeper);
                return msg;
            }

            AdvanceToNextEveningEncounter();
            return msg;
        }

        // --- POLICE RAID RESOLUTION ---

        public (bool clean, string report) FinishRaidHidingAndInspect()
        {
            var res = PoliceRaid.RunInspection(Stats);
            NotifyToast(res.inspectionReport);
            if (res.cleanPass)
            {
                _todayHighlights.Add("Thoát hiểm ngoạn mục trong đợt kiểm tra hành chính của Công An xã.");
                if (Phase == DayPhase.SellingAndEvents && ActiveEncounter == null)
                    AdvanceToNextDayEncounter();
            }
            OnStateChanged?.Invoke();
            return res;
        }

        public string ResolveRaidCaughtDecision(string action)
        {
            var res = PoliceRaid.ResolveCaughtRaid(action, Stats);
            _todayHighlights.Add(res.outcome);
            NotifyToast(res.outcome);

            if (res.arrested || PoliceRaid.CurrentRaid.TriggeredArrestEnding)
            {
                TriggerEnding(EndingType.ArrestedInPrison);
                return res.outcome;
            }

            if (Phase == DayPhase.SellingAndEvents && ActiveEncounter == null)
                AdvanceToNextDayEncounter();

            OnStateChanged?.Invoke();
            return res.outcome;
        }

        // --- NIGHT LEDGER, DEBT, UPGRADES & ENDINGS ---

        private void EnterNightLedger()
        {
            Clock.JumpTo(DayClock.CloseMinute);
            Phase = DayPhase.NightLedger;
            YesterdayDraws = new Dictionary<string, StationDrawResult>(TodayDraws);

            // Living expense per day: 80.000đ (cơm nước, đèn điện, thuốc men)
            long dailyCost = 80000;
            Stats.AddMoney(-dailyCost);
            _todayFinesAndExpenses += dailyCost;

            LastSummary = new DaySummaryReport
            {
                Day = Stats.CurrentDay,
                TicketSalesProfit = _todayTicketSalesProfit,
                HeldTicketWinnings = _todayHeldWinnings,
                HeldTicketLoss = _todayHeldLoss,
                LoDeNetProfit = _todayLoDeNet,
                UnderworldNetProfit = _todayUnderworldNet,
                FraudLoss = _todayFraudLoss,
                ExpensesAndFines = _todayFinesAndExpenses,
                NetChange = Stats.Money - _dayStartMoney,
                KarmaDelta = Stats.Karma - _dayStartKarma,
                HeatDelta = Stats.PoliceHeat - _dayStartHeat,
                Headline = BuildDailyHeadline(),
                Highlights = new List<string>(_todayHighlights)
            };

            if (Stats.CurrentDay == SurvivalStats.DemoDayCap)
                DemoMilestoneReached = true;

            OnStateChanged?.Invoke();
        }

        private string BuildDailyHeadline()
        {
            if (Stats.PoliceHeat >= 70) return "Bến đò râm ran tin Công An huyện sắp đánh án lớn...";
            if (Stats.Karma <= -40) return "Đêm nay nước sông đen kịt, tiếng chó sủa dai dẳng quanh sạp vé.";
            if (Stats.Karma >= 40) return "Gió sông mát rượi, bà con bến đò khen nức nở chủ quầy mát tay có đức.";
            return "Một ngày mưu sinh nữa khép lại bên dòng sông miền Tây.";
        }

        public string BuyUpgrade(string upgradeId)
        {
            var upg = UpgradeDatabase.GetById(upgradeId);
            if (upg == null) return "Vật phẩm không tồn tại.";
            if (Stats.HasUpgrade(upgradeId)) return "Bạn đã sở hữu vật phẩm này.";
            if (Stats.Money < upg.Cost) return $"Cần {SurvivalStats.FormatVnd(upg.Cost)} để mua {upg.Name}.";

            Stats.AddMoney(-upg.Cost);
            Stats.OwnedUpgrades.Add(upgradeId);
            NotifyToast($"Đã mua {upg.Name}!");
            OnStateChanged?.Invoke();
            return $"Đã trang bị {upg.Name} cho quầy!";
        }

        public string BorrowFromLoanShark(long amount = 3000000)
        {
            string msg = Underworld.TakeLoanSharkMoney(amount, Stats);
            NotifyToast(msg);
            OnStateChanged?.Invoke();
            return msg;
        }

        public string PayLoanSharkDebt()
        {
            if (Stats.LoanSharkDebt <= 0) return "Không có nợ giang hồ.";
            if (Stats.Money < Stats.LoanSharkDebt) return "Chưa đủ tiền trả Anh Hai Bến Phà!";
            long paid = Stats.LoanSharkDebt;
            Stats.AddMoney(-paid);
            Stats.LoanSharkDebt = 0;
            NotifyToast($"Đã trả sạch {SurvivalStats.FormatVnd(paid)} nợ nóng cho Anh Hai Bến Phà!");
            OnStateChanged?.Invoke();
            return "Đã xóa sạch nợ giang hồ.";
        }

        public string PayDebtAndAdvanceToNextDay()
        {
            if (Phase != DayPhase.NightLedger) return "";

            // Check weekly family debt due
            long due = Stats.GetWeeklyDebtInstallmentForDay(Stats.CurrentDay);
            if (due > 0)
            {
                if (Stats.Money >= due)
                {
                    Stats.AddMoney(-due);
                    Stats.TotalDebtRemaining = Math.Max(0, Stats.TotalDebtRemaining - due);
                    NotifyToast($"Đã đóng đủ mốc nợ Tuần ({SurvivalStats.FormatVnd(due)})!");
                }
                else
                {
                    TriggerEnding(EndingType.BankruptFleeByBoat);
                    return EndingNarrative;
                }
            }

            // Check bankrupt / mob enforcement if money deeply negative
            if (Stats.Money < -500000 || (Stats.CurrentDay % 7 == 0 && Stats.LoanSharkDebt > 0 && Stats.Money < 0))
            {
                TriggerEnding(EndingType.BankruptFleeByBoat);
                return EndingNarrative;
            }

            // Check Occult Ending at end of day
            if (Stats.OccultPactCount >= 3 && Stats.Karma <= -50)
            {
                TriggerEnding(EndingType.OccultGhostKeeper);
                return EndingNarrative;
            }

            // Check Day 30 Final Endings!
            if (Stats.CurrentDay >= SurvivalStats.MaxDays)
            {
                if (Stats.TotalDebtRemaining > 0 || Stats.LoanSharkDebt > 0)
                {
                    TriggerEnding(EndingType.BankruptFleeByBoat);
                }
                else if (Stats.Karma >= 15 && Stats.TimesSwappedTickets == 0 && Stats.TimesCaughtCounterfeit == 0)
                {
                    TriggerEnding(EndingType.GoodRiverHonor);
                }
                else
                {
                    TriggerEnding(EndingType.UnderworldKingpin);
                }
                return EndingNarrative;
            }

            // Natural Heat decay overnight (-4)
            Stats.AddHeat(-4);
            BeginDay(Stats.CurrentDay + 1);
            return $"Bắt đầu Ngày {Stats.CurrentDay}.";
        }

        public void TriggerEnding(EndingType ending)
        {
            ActiveEnding = ending;
            Phase = DayPhase.Ending;

            switch (ending)
            {
                case EndingType.GoodRiverHonor:
                    EndingTitle = "KẾT CỤC 1: NGHĨA TÌNH BẾN NƯỚC";
                    EndingNarrative = "Sau 30 ngày giữ trọn chữ tín bên bến đò miền Tây, bạn đã trả sạch nợ gia đình mà không đánh mất lương tâm. Bà con xóm sông, Cô Ba, Thằng Tí và Ông Tư cùng nhau tới mừng ngày bạn dựng đại lý vé số khang trang. Khói nhang Ông Địa tỏa hương ấm áp mỗi chiều 4h15.";
                    break;
                case EndingType.UnderworldKingpin:
                    EndingTitle = "KẾT CỤC 2: ÔNG TRÙM NGẦM MIỀN TÂY";
                    EndingNarrative = "Tiền từ sổ lô đề, đường dây dao lam và những cú tráo vé giúp bạn xây nhà lầu bên sông chỉ sau một tháng. Nhưng mỗi chiều 4h15, không còn ai dám ghé ngồi uống trà đá tán gẫu. Bàn thờ Ông Địa phủ bụi lạnh tanh — bạn thắng được tiền, nhưng thua mất tình đời.";
                    break;
                case EndingType.ArrestedInPrison:
                    EndingTitle = "KẾT CỤC 3: BÓC LỊCH TRONG TRẠI";
                    EndingNarrative = "Tiếng vỏ lãi Công An vang dội cả khúc sông chiều. Cuốn sổ ghi đề và bộ dao lam bị niêm phong ngay trên mặt quầy gỗ. Tờ báo địa phương sáng hôm sau đăng tin triệt phá đường dây vé số giả ven bến đò...";
                    break;
                case EndingType.BankruptFleeByBoat:
                    EndingTitle = "KẾT CỤC 4: BỂ HỤI BỎ XỨ";
                    EndingNarrative = "Không kịp xoay tiền trả nợ tuần và bể kèo chung lô đề, đám đàn em Anh Hai Bến Phà kéo tới đập tan tủ kính. Đêm mưa rào tầm tã, bạn chỉ kịp vơ chiếc ba lô leo xuống xuồng máy bỏ xứ ra đi...";
                    break;
                case EndingType.OccultGhostKeeper:
                    EndingTitle = "KẾT CỤC 5 (BÍ MẬT): CHỦ QUẦY BẾN ĐÒ MA";
                    EndingNarrative = "Ba lần lập Giao Kèo Lộc Âm, nghiệp báo đã trói chặt vía bạn với dòng sông. Đúng 4 giờ 15 phút chiều hôm sau, người làng tới mua vé chỉ thấy sạp gỗ trống không, chiếc radio rè rè tự phát và ba cây nhang cháy ngược giữa màn sương xanh lạnh lẽo...";
                    break;
                case EndingType.JackpotMiracle:
                    EndingTitle = "KẾT CỤC 6 (ĐẶC BIỆT): TRỜI CHO ĐỔI ĐỜI";
                    EndingNarrative = "Tờ vé số ế bạn liều giữ lại lúc 15h45 đã TRÚNG GIẢI ĐẶC BIỆT 2 TỶ ĐỒNG! Tiếng radio 16h15 vang lên giữa tiếng hò reo vỡ òa của cả bến đò miền Tây. Nợ nần xóa sạch trong một buổi chiều rực rỡ nhất cuộc đời!";
                    break;
            }

            OnEndingTriggered?.Invoke(ending);
            OnStateChanged?.Invoke();
        }

        private void NotifyToast(string msg)
        {
            LastActionToast = msg;
            OnToastMessage?.Invoke(msg);
        }
    }
}
