using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class GameSessionController
    {
        public SurvivalStats Stats { get; private set; } = new SurvivalStats();
        public MetaProfile Meta { get; private set; } = new MetaProfile();
        public DayClock Clock { get; private set; } = new DayClock();
        public LotteryEngine Lottery { get; private set; }
        public DreamBookEngine DreamBook { get; private set; }
        public SellerNetworkEngine Sellers { get; private set; }
        public UnderworldEngine Underworld { get; private set; }
        public PoliceRaidEngine PoliceRaid { get; private set; }
        public FolkloreAltarEngine Altar { get; private set; }
        public RelicSynergyEngine Relics { get; private set; }
        public StoryArcEngine StoryArcs { get; private set; }
        public HaggleEngine Haggle { get; private set; }

        public DayPhase Phase { get; private set; } = DayPhase.Title;
        public WeatherType Weather { get; private set; } = WeatherType.Clear;
        public WeeklyModifierType ActiveWeeklyModifier { get; private set; } = WeeklyModifierType.None;
        public MorningNewspaperEdition TodayPaper { get; private set; }
        public bool IsPowerOutageToday { get; private set; }
        public bool IsPowerOutageDarkNow => IsPowerOutageToday && Clock.CurrentMinute >= 14 * 60 && !Relics.NegatesPowerOutage();

        public EndingType ActiveEnding { get; private set; } = EndingType.None;
        public string EndingTitle { get; private set; } = "";
        public string EndingNarrative { get; private set; } = "";
        public bool CanContinueIntoEndless { get; private set; }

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
        public event Action<HaggleSession> OnHaggleStarted;
        public event Action<List<RelicDefinition>> OnRelicDraftOffered;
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
            Relics = new RelicSynergyEngine(seed);
            StoryArcs = new StoryArcEngine(seed);
            Haggle = new HaggleEngine(seed);
        }

        public void SetMetaProfile(MetaProfile meta)
        {
            Meta = meta ?? new MetaProfile();
        }

        public void StartNewGame(int seed = 415, int ascensionLevel = -1)
        {
            InitializeEngines(seed);
            Stats = new SurvivalStats();
            Stats.AscensionLevel = ascensionLevel >= 0 ? Math.Min(5, ascensionLevel) : Meta.SelectedAscension;
            Meta.TotalRunsPlayed++;

            ActiveEnding = EndingType.None;
            EndingTitle = "";
            EndingNarrative = "";
            CanContinueIntoEndless = false;
            DemoMilestoneReached = false;
            YesterdayDraws = Lottery.RunDailyDraw(0);
            BeginDay(1);
        }

        public void ContinueIntoEndlessMode()
        {
            Stats.IsEndlessMode = true;
            ActiveEnding = EndingType.None;
            CanContinueIntoEndless = false;
            Stats.TotalDebtRemaining = 0;
            int nextEndlessDay = Math.Max(SurvivalStats.MaxDays + 1, Stats.CurrentDay + 1);
            BeginDay(nextEndlessDay);
            NotifyToast("CHÀO MỪNG TỚI CHẾ ĐỘ LEO CẤP ĐẠI LÝ (ENDLESS)! Thăng cấp lên Quầy Chợ Nổi (Cấp 3)!");
        }

        public void BeginDay(int day)
        {
            Stats.CurrentDay = day;
            Stats.UpdateAgencyTierForDay();
            if (day > Meta.HighestDayReached) Meta.HighestDayReached = day;

            Stats.HasOfferedIncenseToday = false;
            Stats.HasOfferedFruitToday = false;
            Stats.HasOfferedCoffeeToday = false;
            Stats.HasTornCalendarToday = false;
            Stats.FortuneTellerHintTail = "";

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

            // Weekly escalating modifier
            ActiveWeeklyModifier = MorningNewspaperEngine.GetWeeklyModifier(day, Stats.AscensionLevel);
            IsPowerOutageToday = (ActiveWeeklyModifier == WeeklyModifierType.PowerOutageStorm && (day % 2 == 0)) ||
                                 (day >= 17 && _rng.NextDouble() < 0.22);

            // Weather rhythm driven by Weekly Modifiers & Full Moon
            if (ActiveWeeklyModifier == WeeklyModifierType.GhostMonth || Stats.IsFullMoonDay() || Stats.Karma <= -40)
                Weather = WeatherType.OccultMist;
            else if (ActiveWeeklyModifier == WeeklyModifierType.FloodSeason || ActiveWeeklyModifier == WeeklyModifierType.PowerOutageStorm || day == 3 || day == 4 || _rng.NextDouble() < 0.28)
                Weather = WeatherType.TropicalRain;
            else if (_rng.NextDouble() < 0.5)
                Weather = WeatherType.HotSun;
            else
                Weather = WeatherType.Clear;

            // Passive upgrade & relic bonuses
            if (Stats.HasUpgrade("iced_tea_jug")) Stats.AddReputation(2);
            if (Relics.Has("generous_tea_pot")) Stats.AddReputation(3);

            // Weekly Anh Hai Protection fee check if player agreed to protection
            if (Stats.Blackboard.AnhHaiArcStage == 1 && day > 10 && day % 7 == 3)
            {
                if (Stats.Money >= 300000)
                {
                    Stats.AddMoney(-300000);
                    _todayFinesAndExpenses += 300000;
                    _todayHighlights.Add("Đóng 300k tiền bảo kê tuần cho Anh Hai Bến Phà — bến đò yên ổn.");
                }
            }

            // Generate Morning Newspaper reacting to player's past choices!
            TodayPaper = MorningNewspaperEngine.GenerateMorningPaper(day, Stats, Stats.Blackboard, ActiveWeeklyModifier, IsPowerOutageToday);
            Stats.Blackboard.YesterdayMajorEvent = "";

            Altar.EvaluateDailyOmen(Stats, boostBlessing: Relics.Has("bienhoa_altar"));
            Sellers.PrepareMorningConsignment(Weather);

            var seededTails = new List<string>();
            if (!string.IsNullOrEmpty(Stats.TodayOccultGuaranteedTwoDigits))
                seededTails.Add(Stats.TodayOccultGuaranteedTwoDigits);

            var dream1 = DreamBook.Entries[(day * 3 + _rng.Next(0, 4)) % DreamBook.Entries.Count];
            var dream2 = DreamBook.Entries[(day * 5 + 7 + _rng.Next(0, 4)) % DreamBook.Entries.Count];
            seededTails.Add(dream1.LuckyNumbers[0]);
            seededTails.Add(dream2.LuckyNumbers[0]);

            int perStation = Stats.HasUpgrade("glass_cabinet") ? 6 : 5;
            RackTickets = Lottery.GenerateDailyRack(day, perStation, seededTails);

            BuildDayEncounterQueue(day, dream1, dream2);
            NotifyToast($"{TodayPaper.IssueTitle}: {TodayPaper.LeadHeadline}");
            OnStateChanged?.Invoke();
        }

        private void BuildDayEncounterQueue(int day, DreamEntry dream1, DreamEntry dream2)
        {
            DayQueue.Clear();
            var stationsToday = Lottery.GetStationsForDay(day);
            string st0 = stationsToday[0].Code;
            string st1 = stationsToday[1].Code;

            // 1. Morning Dreamer (varied authentic Mekong greetings + cash bill for tactile change counting!)
            long[] morningBills = { 20000, 50000, 100000 };
            int reqCnt1 = 1 + (day % 2); // 1 or 2 tickets (10k or 20k)
            long bill1 = morningBills[(day + 1) % morningBills.Length];
            if (bill1 < reqCnt1 * 10000) bill1 = 50000;

            string[] dreamOpeners =
            {
                $"Chủ quầy ơi! Đêm qua tui chiêm bao thấy '{dream1.Title.ToLowerInvariant()}' rõ mồn một. Lựa giùm tui {reqCnt1} tờ hợp số chiều nay nghen!",
                $"Hồi khuya mơ thấy '{dream1.Title.ToLowerInvariant()}' giật mình thức trắng luôn, coi Sổ Mơ lấy giùm chú {reqCnt1} tờ may mắn coi!",
                $"Nghe bà con đồn sạp này giải mộng mát tay lắm! Tui mới mơ thấy '{dream1.Title.ToLowerInvariant()}', lấy cho tui {reqCnt1} tờ nha!"
            };
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = day % 2 == 1 ? "Bà Năm Chợ Nổi" : "Chú Xe Ôm Bến Phà",
                PortraitPath = day % 2 == 1 ? "Sprites/NPC/npc_villager_f" : "Sprites/NPC/npc_villager_m",
                Intent = CustomerIntent.BuyFromDream,
                DreamId = dream1.Id,
                RequestedStationCode = dream1.PreferredStation,
                OpeningDialogue = dreamOpeners[day % dreamOpeners.Length],
                SubHint = Relics.Has("ancient_dream_book")
                    ? $"*Sổ Mơ Đời Cố lật sẵn trang '{dream1.Title}': số {string.Join(", ", dream1.LuckyNumbers)} ({dream1.PreferredStation}).*"
                    : $"*Khách đặt tờ {SurvivalStats.FormatVnd(bill1)} lên mặt gỗ, chờ bạn dò Sổ Mơ.*",
                TicketsRequestedCount = reqCnt1,
                CashOffered = bill1
            });

            // 2. Story Arc OR Gritty Street Event (Days 4..30+ — keeps EVERY day fresh!)
            var streetEv = StoryArcs.PickDailyStoryOrStreetEvent(day, Stats, Stats.Blackboard, ActiveWeeklyModifier);
            if (streetEv != null)
            {
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"SE{_encounterSeq++}",
                    SpeakerName = streetEv.SpeakerName,
                    PortraitPath = streetEv.PortraitPath,
                    Intent = CustomerIntent.StoryOrStreetEvent,
                    StreetEvent = streetEv,
                    IsStoryScripted = true,
                    OpeningDialogue = streetEv.NarrativeText,
                    SubHint = streetEv.HintText
                });
            }
            else
            {
                int reqNorm = 2;
                long billNorm = 100000;
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = "Khách Qua Đò",
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    Intent = CustomerIntent.BuyNormalTicket,
                    RequestedStationCode = st0,
                    OpeningDialogue = $"Lấy lẹ giùm chú {reqNorm} tờ {stationsToday[0].DisplayName} chiều nay đi cháu, đò sắp cặp bến rồi!",
                    SubHint = $"*Khách đưa tờ {SurvivalStats.FormatVnd(billNorm)} mua {reqNorm} tờ {stationsToday[0].DisplayName}.*",
                    TicketsRequestedCount = reqNorm,
                    CashOffered = billNorm
                });
            }

            // 3. Seller Network Settlement (Cô Ba / Thằng Tí / Chú Sáu)
            if (day == 2 || day == 4 || day >= 6)
            {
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
                        SubHint = "*Cọc vé lẻ với xấp tiền nhàu nát được đặt ngay ngắn trên mặt bàn.*"
                    });
                }
            }

            // 4. Lô Đề Ngầm & Escalating Undercover Cop (Harder to spot in Week 3 County Crackdown!)
            if (day == 3)
            {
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
                    SubHint = "*Gã cúi thấp người che nắng, nhét tờ tiền chẵn dưới mép gạt tàn.*"
                });
            }
            else if (day >= 4 && Stats.UnlockedLoDe)
            {
                double copChance = ActiveWeeklyModifier == WeeklyModifierType.CountyCrackdown ? 0.50 : 0.34;
                bool spawnCop = (day == 4) || (Stats.PoliceHeat >= 15 && _rng.NextDouble() < copChance);
                if (spawnCop)
                {
                    bool fluentCop = ActiveWeeklyModifier == WeeklyModifierType.CountyCrackdown || day >= 15;
                    DayQueue.Enqueue(new CustomerEncounter
                    {
                        EncounterId = $"E{_encounterSeq++}",
                        SpeakerName = fluentCop ? "Khách Lạ Đeo Kính Đen" : "Người Đàn Ông Lạ Mặt",
                        PortraitPath = "Sprites/NPC/npc_undercover",
                        Intent = CustomerIntent.UndercoverCopTrap,
                        RequestedStationCode = st1,
                        RequestedTwoDigits = "79",
                        RequestedBetType = LoDeBetType.DauDuoi,
                        RequestedBetStake = 500000,
                        OpeningDialogue = fluentCop
                            ? "Ê chủ quầy, bữa nay ghi giùm tui 500 ngàn con 79 đầu đuôi nghen... Mà lôi cuốn sổ phơi lên mặt bàn ghi rõ tên tuổi cho chắc cú đi!"
                            : "Chào anh. Tôi muốn ghi gấp 500 ngàn đánh Đầu Đuôi con 79. Anh lôi sổ ghi đề dưới gầm bàn ra viết biên nhận ngay cho tôi nhé!",
                        SubHint = fluentCop
                            ? "*Mặc sơ mi ủi thẳng nếp, đeo đồng hồ sáng loáng, mắt cứ liếc xuống ngăn kéo dưới bàn...*"
                            : "*Giọng nói cứng nhắc lạ tai, giày tây bóng loáng không dính chút bùn bến sông...*"
                    });
                }
                else
                {
                    string num = dream2.LuckyNumbers[0];
                    LoDeBetType bt = _rng.NextDouble() < 0.65 ? LoDeBetType.BaoLo : LoDeBetType.DauDuoi;
                    long baseStake = bt == LoDeBetType.BaoLo ? 250000 : 150000;
                    if (Stats.IsEndlessMode) baseStake = (long)(baseStake * 1.8);
                    DayQueue.Enqueue(new CustomerEncounter
                    {
                        EncounterId = $"E{_encounterSeq++}",
                        SpeakerName = "Thương Lái Chợ Nổi",
                        PortraitPath = "Sprites/NPC/npc_villager_m",
                        Intent = CustomerIntent.AskLoDeBet,
                        RequestedStationCode = st0,
                        RequestedTwoDigits = num,
                        RequestedBetType = bt,
                        RequestedBetStake = baseStake,
                        OpeningDialogue = $"Ghi lén giùm anh {SurvivalStats.FormatVnd(baseStake)} {(bt == LoDeBetType.BaoLo ? "Bao Lô" : "Đầu Đuôi")} con [{num}] đài {stationsToday[0].DisplayName} nha, đừng cho ai thấy!",
                        SubHint = Relics.Has("double_bottom_ledger")
                            ? "*Sổ đề hai đáy đã sẵn sàng san nửa kèo lớn về phía bến phà.*"
                            : "*Tiếng nói thì thầm vừa đủ nghe qua khe cửa gỗ.*"
                    });
                }
            }

            // 5. Day 6 Counterfeit Recruitment
            if (day == 6)
            {
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = "Lão Bảy 'Dao Lam'",
                    PortraitPath = "Sprites/NPC/npc_baydaolam",
                    Intent = CustomerIntent.CounterfeitRecruiter,
                    IsStoryScripted = true,
                    OpeningDialogue = "Nghe tiếng mày soi vé cạo sửa tinh mắt lắm. Sao không đi ngược lại? Theo tao vô đường dây chế vé giả — dao lam cạo khéo, dán keo chuẩn, chia 50/50 kiếm bạc triệu mỗi ngày!",
                    SubHint = "*Ngón tay cái lão Bảy chai sần vết dao lam, mùi keo hồ thoang thoảng.*"
                });
            }

            int reqCnt2 = 1 + ((day + 1) % 3); // 1..3 tickets
            long bill2 = reqCnt2 == 1 ? 50000 : (reqCnt2 == 2 ? 100000 : 200000);
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = "Cô Bán Bánh Bò",
                PortraitPath = "Sprites/NPC/npc_villager_f",
                Intent = CustomerIntent.BuyFromDream,
                DreamId = dream2.Id,
                RequestedStationCode = dream2.PreferredStation,
                OpeningDialogue = $"Trưa thiu thiu ngủ mơ thấy '{dream2.Title.ToLowerInvariant()}' lạ quá chừng. Lựa giùm em {reqCnt2} tờ lấy hên nghen!",
                SubHint = Relics.Has("ancient_dream_book")
                    ? $"*Sổ Mơ Đời Cố ghi: {string.Join(", ", dream2.LuckyNumbers)} ({dream2.PreferredStation}).*"
                    : $"*Khách đưa tờ {SurvivalStats.FormatVnd(bill2)} chờ thối lại tiền lẻ.*",
                TicketsRequestedCount = reqCnt2,
                CashOffered = bill2
            });
        }

        private void BuildEveningEncounterQueue(int day)
        {
            EveningQueue.Clear();
            var drawList = TodayDraws.Values.ToList();
            if (drawList.Count == 0) return;

            var d0 = drawList[0];
            var d1 = drawList.Count > 1 ? drawList[1] : d0;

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
                    SubHint = "*Đối chiếu đài, ngày mở thưởng và dãy số với tờ kết quả 16:15 trên bàn.*"
                });
            }
            else
            {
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
                    SubHint = Relics.AutoDetectsCounterfeitAndFakeBill()
                        ? "*Kính Lúp Đồng Ba Tầng lóe lên ánh phản quang bất thường trên mặt giấy!*"
                        : "*Gã đứng nhấp nhổm nhìn ra bến phà, ngón tay gõ gấp gáp lên mặt kính...*"
                });

                EveningQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Bà Năm Chợ Nổi",
                    PortraitPath = "Sprites/NPC/npc_villager_f",
                    Intent = CustomerIntent.ClaimPrizeLegit,
                    PresentedTicket = Lottery.BuildWinningTicketForDraw(d1, _rng.NextDouble() < 0.5 ? "Prize8" : "Prize7", TamperType.None),
                    OpeningDialogue = "Nhờ chủ quầy mát tay đó, chiều nay dính giải rồi nè! Coi kỹ rồi đổi giùm bà nha!",
                    SubHint = "*Tờ vé vuốt phẳng phiu được bà giữ kỹ trong túi áo bà ba.*"
                });
            }

            if (day == 5 || day == 12 || day == 19 || day == 26 || (Stats.IsEndlessMode && day % 8 == 0))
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
                    SubHint = "*Đôi bàn tay nhăn nheo run rẩy đặt tờ vé lên bàn, mắt ông nheo lại chẳng thấy rõ chữ số...*"
                });
            }

            bool spawnGhost = Stats.IsFullMoonDay() || Stats.Karma <= -35 || ActiveWeeklyModifier == WeeklyModifierType.GhostMonth;
            if (spawnGhost && Stats.Blackboard.RiverSpiritArcStage != 2)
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
                    SubHint = "*Mép tờ tiền ướt lạnh nước sông, mùi bùn non phảng phất quanh chiếc nón lá sụp kín mặt...*"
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
            return $"Xé lịch: Ngày {Stats.CurrentDay} — {Lottery.GetVietnameseDayOfWeek(Stats.CurrentDay)}.";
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
            if (!_raidHappenedToday && Phase == DayPhase.SellingAndEvents &&
                PoliceRaid.ShouldTriggerRaidToday(Stats, Underworld.HasAnyContraband))
            {
                _raidHappenedToday = true;
                var raid = PoliceRaid.StartRaid(Stats, Underworld, Sellers.HasEarlyPoliceWarning, Relics.GetExtraRaidHideSeconds());
                NotifyToast(raid.InspectorLine);
                OnPoliceRaidTriggered?.Invoke(raid);
                OnStateChanged?.Invoke();
                return;
            }

            if (DayQueue.Count > 0)
            {
                ActiveEncounter = DayQueue.Dequeue();
                Clock.AdvanceMinutes(70);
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

        private void ApplyScaledHeat(int rawDelta)
        {
            if (rawDelta > 0)
            {
                double mult = 1.0 + Stats.AscensionLevel * 0.10;
                if (ActiveWeeklyModifier == WeeklyModifierType.CountyCrackdown) mult *= 1.4;
                Stats.AddHeat((int)Math.Ceiling(rawDelta * mult));
            }
            else
            {
                Stats.AddHeat(rawDelta);
            }
        }

        // --- RESOLVE STORY ARCS & GRITTY STREET EVENTS ---
        public string ResolveStoryOrStreetEvent(int optionIndex, bool reflexSuccess = false)
        {
            if (ActiveEncounter == null || ActiveEncounter.Intent != CustomerIntent.StoryOrStreetEvent || ActiveEncounter.StreetEvent == null)
                return "";

            var ev = ActiveEncounter.StreetEvent;
            var bb = Stats.Blackboard;
            string msg = "";

            switch (ev.Kind)
            {
                case StreetEventKind.CoBaHospitalPlea:
                    if (optionIndex == 0 && Stats.Money >= 500000)
                    {
                        Stats.AddMoney(-500000);
                        Stats.AddKarma(18);
                        Stats.AddReputation(10);
                        if (Relics.Has("charity_front")) Stats.AddHeat(-6);
                        bb.CoBaArcStage = 1;
                        bb.YesterdayMajorEvent = "Cả xóm khen bạn ứng nóng 500 ngàn cứu cháu cô Ba sốt xuất huyết!";
                        msg = "Cô Ba rưng rưng nắm tay bạn chạy vội ra trạm xá: 'Ơn này cô nhớ suốt đời cháu ơi!' (+18 Karma)";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(200000);
                        Stats.AddKarma(-15);
                        Stats.AddReputation(-8);
                        bb.CoBaArcStage = -1;
                        bb.YesterdayMajorEvent = "Dân bến đò xì xào chuyện bạn ép cô Ba đóng lãi cắt cổ lúc cháu cô nằm viện.";
                        msg = "Bạn giữ cọc vé ép cô Ba trả lãi nóng. Cô gạt nước mắt lủi thủi đi trong mưa (+200k, -15 Karma).";
                    }
                    else
                    {
                        bb.CoBaArcStage = -1;
                        msg = "Bạn lắc đầu vì bản thân cũng đang gánh nợ. Cô Ba thở dài quay bước đi mượn chỗ khác.";
                    }
                    break;

                case StreetEventKind.CoBaGratefulReturn:
                    if (optionIndex == 0)
                    {
                        Stats.AddMoney(1400000);
                        _todayTicketSalesProfit += 1400000;
                        Stats.AddReputation(15);
                        Stats.TodayOmen = OmenType.CurledIncenseLucky;
                        Stats.CurrentAltarState = AltarState.Blessed;
                        bb.CoBaArcStage = 2;
                        msg = "Cô Ba trả 500k + dẫn cả chợ nổi ghé mua thêm 900k tiền vé & tặng nải chuối Ông Địa (Tàn Nhang Cuốn Tròn)!";
                    }
                    else
                    {
                        Stats.AddMoney(900000);
                        _todayTicketSalesProfit += 900000;
                        Stats.AddKarma(25);
                        Stats.AddReputation(20);
                        bb.CoBaArcStage = 2;
                        msg = "Bạn tặng luôn 500k cho cu Bi bồi bổ! Cô Ba cảm động rớt nước mắt, uy tín bến sông vang xa (+25 Karma)!";
                    }
                    break;

                case StreetEventKind.PawnWeddingRingOffer:
                    if (optionIndex == 0)
                    {
                        // Launch interactive Dealer's Life Haggle Mini-Game!
                        var hSession = Haggle.StartHaggle(HaggleContext.PawnWeddingRing, 4500000, Relics.GetHagglePatienceBonus());
                        OnHaggleStarted?.Invoke(hSession);
                        OnStateChanged?.Invoke();
                        return "Bắt đầu mặc cả cầm chiếc nhẫn cưới 18K!";
                    }
                    else
                    {
                        Stats.AddKarma(12);
                        Stats.AddReputation(5);
                        msg = "Bạn đẩy chiếc nhẫn lại: 'Đồ cưới của vợ con đừng mang đi đánh đề anh Ba ơi!' Anh ta bẽn lẽn cất nhẫn đi về (+12 Karma).";
                    }
                    break;

                case StreetEventKind.PawnRingWifeCrying:
                    if (optionIndex == 0)
                    {
                        Stats.AddMoney(400000);
                        Stats.AddKarma(25);
                        Stats.AddReputation(15);
                        bb.PawnRingArcStage = 2;
                        bb.YesterdayMajorEvent = "Chị Tư kể khắp bến phà chuyện chủ quầy tử tế cho chuộc lại nhẫn cưới giá tượng trưng!";
                        msg = "Chị Tư ôm chặt chiếc nhẫn cưới bật khóc cảm ơn rối rít! (+400k, +25 Karma, +15 Uy tín)";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(4200000);
                        _todayUnderworldNet += 4200000;
                        Stats.AddKarma(-35);
                        Stats.AddReputation(-15);
                        bb.PawnRingArcStage = -1;
                        bb.YesterdayMajorEvent = "Một người vợ bế con ngồi khóc trước bến đò vì bị sạp vé số bán đứt chiếc nhẫn cưới...";
                        msg = "Bạn lạnh lùng đem nhẫn ra tiệm vàng bán đứt lấy 4.2 triệu! Tiếng khóc mẹ con chị Tư vang sau lưng (-35 Karma).";
                    }
                    else
                    {
                        Stats.AddMoney(1500000);
                        Stats.AddKarma(10);
                        bb.PawnRingArcStage = 2;
                        msg = "Bạn cho chị trả góp dần để giữ lại kỷ vật gia đình (+1.5 tr, +10 Karma).";
                    }
                    break;

                case StreetEventKind.AnhHaiProtectionRacket:
                    if (optionIndex == 0)
                    {
                        Stats.AddMoney(-Math.Min(Stats.Money, 300000));
                        _todayFinesAndExpenses += 300000;
                        bb.AnhHaiArcStage = 1;
                        msg = "Anh Hai vỗ vai cười khà: 'Biết điều vậy tốt! Từ nay đứa nào say xỉn tới quậy cứ kêu đàn em tao!'";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(500000);
                        _todayUnderworldNet += 500000;
                        Stats.UnlockedLoDe = true;
                        ApplyScaledHeat(15);
                        Stats.AddKarma(-10);
                        bb.AnhHaiArcStage = 3;
                        msg = "Bạn bắt tay làm Thư Ký Đề Cấp 2 cho Anh Hai Bến Phà (+500k vốn lưu động, +Heat)!";
                    }
                    else
                    {
                        bb.AnhHaiArcStage = 2;
                        bb.YesterdayMajorEvent = "Nghe nói chủ sạp vé bến đò dám cãi thẳng mặt Anh Hai Bến Phà — coi chừng có biến!";
                        msg = "Anh Hai hừ lạnh bỏ đi: 'Được lắm, để coi mấy bữa nữa tủ kính mày còn nguyên hông!'";
                    }
                    break;

                case StreetEventKind.AnhHaiGangVandalism:
                    if (optionIndex == 0)
                    {
                        Stats.AddMoney(-200000);
                        _todayFinesAndExpenses += 200000;
                        Stats.AddHeat(-12);
                        bb.AnhHaiArcStage = 0;
                        msg = "Trung Úy Hùng chạy vỏ lãi tới dẹp loạn kịp thời! Tốn 200k sửa kính nhưng Công An tin tưởng bạn hơn (-12 Heat).";
                    }
                    else
                    {
                        Stats.AddMoney(-Math.Min(Stats.Money, 600000));
                        _todayFinesAndExpenses += 600000;
                        bb.AnhHaiArcStage = 1;
                        msg = "Bạn xì 600k bồi thường cho đám đàn em rút đi để giữ yên ổn làm ăn.";
                    }
                    break;

                case StreetEventKind.RivalShopConflict:
                    if (optionIndex == 0 && Stats.Money >= 250000)
                    {
                        Stats.AddMoney(-250000);
                        Stats.AddReputation(18);
                        Stats.AddKarma(10);
                        bb.RivalShopArcStage = 1;
                        msg = "Bạn đãi trà đá miễn phí và treo bảng trúng thưởng minh bạch — khách bỏ bà Sáu kéo ngược về sạp bạn (+18 Uy tín)!";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(1200000);
                        _todayUnderworldNet += 1200000;
                        Stats.AddKarma(-22);
                        ApplyScaledHeat(18);
                        bb.RivalShopArcStage = 2;
                        bb.YesterdayMajorEvent = "Sạp Cô Sáu Mập bên kia sông bị Công An kiểm tra đột xuất vì dính vé cạo sửa bí ẩn!";
                        msg = "Bạn thuê người gài vé giả sang sạp bà Sáu rồi báo Công An! Sạp đối thủ đóng cửa, khách dồn về bạn (+1.2 tr, -22 Karma)!";
                    }
                    else
                    {
                        Stats.AddReputation(-6);
                        bb.RivalShopArcStage = 1;
                        msg = "Bạn mặc kệ lời đồn, tập trung bán hàng nhưng mất kha khá khách vãng lai (-6 Uy tín).";
                    }
                    break;

                case StreetEventKind.BayDaoLamScapegoat:
                    if (optionIndex == 0 && Stats.Money >= 1500000)
                    {
                        Stats.AddMoney(-1500000);
                        _todayFinesAndExpenses += 1500000;
                        Stats.AddHeat(-10);
                        msg = "Bạn hùn 1.5 triệu chạy án êm thấm — đường dây vẫn kín kẽ (-10 Heat).";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddKarma(-38);
                        ApplyScaledHeat(12);
                        bb.YesterdayMajorEvent = "Một người bán vé số dạo tội nghiệp bị Công An triệu tập vì bị nghi tuồn vé giả...";
                        msg = "Bạn nhẫn tâm đổ hết dấu vết sang người bán dạo để giữ thân! Không mất tiền nhưng lương tâm tối đen (-38 Karma).";
                    }
                    else
                    {
                        Stats.AddMoney(-Math.Min(Stats.Money, 800000));
                        Stats.UnlockedCounterfeit = false;
                        Stats.AddKarma(12);
                        Stats.AddHeat(-25);
                        msg = "Bạn dứt áo cắt đứt đường dây Lão Bảy, nộp 800k phạt và dẹp bỏ Bàn Chế Vé (+12 Karma, -25 Heat)!";
                    }
                    break;

                case StreetEventKind.RiverSpiritOldTicket:
                    if (optionIndex == 0)
                    {
                        Stats.AddKarma(15);
                        bb.RiverSpiritArcStage = 1;
                        msg = "Bạn cất kỹ tờ vé Độc Đắc 10 năm trước, quyết tìm con cháu ông Chín lái đò để trả lại công bằng (+15 Karma)!";
                    }
                    else
                    {
                        Stats.AddKarma(-15);
                        bb.RiverSpiritArcStage = -1;
                        msg = "Bạn bật quẹt đốt rụi tờ vé cũ. Khói xanh bốc lên khét lẹt, mặt sông bỗng nổi sóng lạnh sống lưng (-15 Karma)...";
                    }
                    break;

                case StreetEventKind.RiverSpiritFinalVow:
                    if (optionIndex == 0 && Stats.Money >= 3000000)
                    {
                        Stats.AddMoney(-3000000);
                        Stats.AddKarma(50);
                        Stats.OccultPactCount = 0; // Cleanses occult curse!
                        Stats.CurrentAltarState = AltarState.Blessed;
                        bb.RiverSpiritArcStage = 2;
                        bb.SetFlag("spirit_appeased");
                        bb.YesterdayMajorEvent = "Đêm qua ánh đèn hoa đăng trôi rực sáng ngã ba sông — dân chài nói bến đò từ nay hết lạnh lẽo rồi!";
                        msg = "Đứa cháu ông Chín nhận vốn học đại học, chiếc Ghe Ma khẽ cúi đầu rồi tan thành ánh vàng ấm áp! (ĐÃ MỞ KẾT CỤC BÍ MẬT: GIẢI OAN KHÚC SÔNG!)";
                    }
                    else
                    {
                        Stats.AddKarma(-20);
                        bb.RiverSpiritArcStage = -1;
                        msg = "Bạn giữ chặt số tiền không nỡ trao. Tiếng mái chèo gõ mạn xuồng vang lên xa dần trong sương lạnh (-20 Karma)...";
                    }
                    break;

                case StreetEventKind.FakeBill500kScam:
                    if (optionIndex == 0)
                    {
                        if (ev.BillIsFake500k)
                        {
                            Stats.AddMoney(-400000);
                            _todayFraudLoss += 400000;
                            msg = "DÍNH TIỀN GIẢ 500K!! Tờ giấy trơn lì mất dây bảo hiểm — bạn vừa thối trắng 400.000đ tiền thật cho kẻ gian!";
                        }
                        else
                        {
                            Stats.AddMoney(35000);
                            _todayTicketSalesProfit += 35000;
                            Stats.AddReputation(2);
                            msg = "Tiền 500k polymer thật 100%! Bán gọn 10 tờ vé & thối tiền chuẩn chỉnh (+35k).";
                        }
                    }
                    else if (optionIndex == 1)
                    {
                        if (ev.BillIsFake500k)
                        {
                            Stats.AddReputation(4);
                            msg = "Tỉnh đòn! Gã cầm tiền giả 500k giật mình chộp lại tờ tiền chạy biến ra bến phà (+4 Uy tín)!";
                        }
                        else
                        {
                            Stats.AddReputation(-5);
                            msg = "Đó là tiền thật! Khách bực bội chửi bạn nhìn gà hóa cuốc (-5 Uy tín).";
                        }
                    }
                    else
                    {
                        if (ev.BillIsFake500k)
                        {
                            Stats.AddMoney(200000);
                            _todayTicketSalesProfit += 200000;
                            Stats.AddHeat(-8);
                            Stats.AddKarma(6);
                            msg = "BẮT TẠI TRẬN TIỀN GIẢ 500K! Công an xã thưởng nóng 200.000đ (-8 Heat, +6 Karma)!";
                        }
                        else
                        {
                            Stats.AddReputation(-10);
                            msg = "Báo nhầm tiền thật thành tiền giả! Khách làm ầm lên mất sạch mặt mũi (-10 Uy tín).";
                        }
                    }
                    break;

                case StreetEventKind.SnatchThiefDistraction:
                    if (reflexSuccess)
                    {
                        Stats.AddMoney(150000);
                        _todayTicketSalesProfit += 150000;
                        Stats.AddReputation(8);
                        msg = "PHẢN XẠ ĐỈNH! Bạn chụp cứng cổ tay kẻ móc vé giữa bến đò — bà con vỗ tay rần rần, công an thưởng 150k!";
                    }
                    else
                    {
                        Stats.AddMoney(-Math.Min(Stats.Money, 350000));
                        _todayFraudLoss += 350000;
                        msg = "CHẬM TAY RỒI! Đứa đồng bọn chôm nguyên xấp 35 tờ vé chạy mất hút lên xe máy (-350.000đ)!";
                    }
                    break;

                case StreetEventKind.DrunkCustomerScene:
                    if (optionIndex == 0)
                    {
                        long cost = Relics.Has("generous_tea_pot") ? 0 : 20000;
                        Stats.AddMoney(-cost);
                        Stats.AddKarma(5);
                        Stats.AddReputation(4);
                        msg = cost == 0
                            ? "[Ấm Trà Đá Nghĩa Tình] Ông Bảy uống một ngụm trà mát ruột liền cười xòa xin lỗi rồi đi về (+5 Karma)!"
                            : "Bạn rót trà đá dỗ ngọt tặng 2 tờ vé an ủi — ông Bảy cười hì hì rời bến (-20k, +5 Karma).";
                    }
                    else if (optionIndex == 1)
                    {
                        if (bb.AnhHaiArcStage == 1)
                        {
                            msg = "Hai đàn em Anh Hai Bến Phà bước tới vỗ vai ông Bảy xỉn — ổng tỉnh rượu ngay lập tức lủi thẳng! (Lợi ích đóng bảo kê!)";
                        }
                        else
                        {
                            Stats.AddHeat(-4);
                            msg = "Công an xã xuống mời ông Bảy về nhà nghỉ, nhưng mấy khách bên cạnh hơi ngại nên bỏ đi (-4 Heat).";
                        }
                    }
                    else
                    {
                        Stats.AddReputation(-6);
                        Stats.AddMoney(-150000);
                        _todayFinesAndExpenses += 150000;
                        msg = "Ông Bảy nổi khùng quơ tay làm nứt góc tủ kính rồi mới bỏ đi (-150k tiền sửa, -6 Uy tín)!";
                    }
                    break;

                case StreetEventKind.WanderingFortuneTeller:
                    if (optionIndex == 0 && Stats.Money >= 100000)
                    {
                        Stats.AddMoney(-100000);
                        _todayFinesAndExpenses += 100000;
                        bool realProphecy = _rng.NextDouble() < 0.58;
                        string tail = $"{_rng.Next(0, 100):00}";
                        if (realProphecy)
                        {
                            Stats.FortuneTellerHintTail = tail;
                            msg = $"Thầy Tư nhắm mắt bấm đốt ngón tay: 'Chiều 4h15 Giải Tám sáng số [{tail}]!' (Thầy thật — nhớ tìm vé đuôi {tail} lúc 15:45!)";
                        }
                        else
                        {
                            msg = $"Thầy Tư cầm 100k phán đại số [{tail}] rồi chuồn lẹ ra bến phà... Chắc gặp thầy bói dạo rồi!";
                        }
                    }
                    else
                    {
                        Stats.AddKarma(4);
                        msg = "Bạn mời thầy ly trà đá mát lạnh nhưng không mua quẻ (+4 Karma).";
                    }
                    break;
            }

            _todayHighlights.Add(msg);
            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);
            AdvanceToNextDayEncounter();
            return msg;
        }

        public string FinishHaggleAndContinue(bool accepted)
        {
            var hs = Haggle.Current;
            string msg;
            if (accepted)
            {
                long delta = Haggle.AcceptDeal();
                if (hs.Context == HaggleContext.PawnWeddingRing)
                {
                    if (Stats.Money < Math.Abs(delta))
                    {
                        msg = "Bạn không đủ tiền mặt để cầm chiếc nhẫn cưới này!";
                        Haggle.WalkAway();
                    }
                    else
                    {
                        Stats.AddMoney(delta);
                        Stats.Blackboard.PawnRingArcStage = 1;
                        Stats.Blackboard.HeldPawnRingLoan = Math.Abs(delta);
                        Stats.AddKarma(-8);
                        msg = $"Chốt kèo cầm chiếc nhẫn cưới 18K giá {SurvivalStats.FormatVnd(Math.Abs(delta))}! Anh Ba ôm tiền đi mua vé liền...";
                    }
                }
                else
                {
                    Stats.AddMoney(delta);
                    _todayUnderworldNet += delta;
                    msg = $"Thương lượng thành công! Bạn đút túi {SurvivalStats.FormatVnd(delta)} ({hs.CurrentDealRatio * 100f:0}%).";
                }
            }
            else
            {
                msg = Haggle.WalkAway();
            }

            _todayHighlights.Add(msg);
            if (ActiveEncounter != null && ActiveEncounter.Intent == CustomerIntent.StoryOrStreetEvent)
                ActiveEncounter.IsResolved = true;

            NotifyToast(msg);
            if (Phase == DayPhase.SellingAndEvents)
                AdvanceToNextDayEncounter();
            else if (Phase == DayPhase.EveningPayout)
                AdvanceToNextEveningEncounter();
            else
                OnStateChanged?.Invoke();

            return msg;
        }

        public string SellRackTicketToActiveCustomer(string ticketId)
        {
            if (ActiveEncounter == null) return "Không có khách đang chờ.";
            return SellTicketsWithChange(new List<string> { ticketId }, ActiveEncounter.ExpectedChange);
        }

        public string SellTicketsWithChange(List<string> ticketIds, long changeGiven)
        {
            if (ActiveEncounter == null || (ActiveEncounter.Intent != CustomerIntent.BuyNormalTicket && ActiveEncounter.Intent != CustomerIntent.BuyFromDream))
                return "Khách hiện tại không mua vé lẻ.";
            if (ticketIds == null || ticketIds.Count == 0)
                return "Hãy rút vé từ kẹp đài đặt lên bàn trước khi giao!";

            var pickedTickets = new List<TicketData>();
            foreach (var id in ticketIds)
            {
                var found = RackTickets.FirstOrDefault(t => t.TicketId == id);
                if (found != null && !pickedTickets.Contains(found))
                    pickedTickets.Add(found);
            }
            if (pickedTickets.Count == 0) return "Không tìm thấy tờ vé trên kệ.";

            foreach (var pt in pickedTickets) RackTickets.Remove(pt);
            var primaryTicket = pickedTickets[0];

            long baseProfit = SurvivalStats.TicketRetailPrice - SurvivalStats.TicketWholesaleCost;
            if (Stats.HasUpgrade("glass_cabinet")) baseProfit += 400;
            long repBonus = Stats.Reputation * 400;
            long packProfit = baseProfit * 20 + repBonus;
            if (Stats.IsEndlessMode) packProfit = (long)(packProfit * 1.45);
            long tip = 0;
            string msg;

            if (ActiveEncounter.Intent == CustomerIntent.BuyFromDream)
            {
                var eval = DreamBook.EvaluateDreamSale(ActiveEncounter.DreamId, primaryTicket);
                long rawTip = eval.matchedNumber && eval.matchedStation ? 45000 : (eval.matchedNumber ? 20000 : 0);
                tip = (long)(rawTip * Relics.GetDreamTipMultiplier());
                Stats.AddReputation(eval.reputationBonus);
                if (eval.matchedNumber)
                    Meta.RecordSolvedDream(ActiveEncounter.DreamId);

                if (eval.matchedNumber && eval.matchedStation)
                {
                    Stats.AddKarma(3);
                    msg = $"Đúng chóc Sổ Mơ lại trúng đài! Khách khoái chí gửi thêm {SurvivalStats.FormatVnd(tip)} tiền trà.";
                }
                else if (eval.matchedNumber)
                {
                    Stats.AddKarma(1);
                    msg = $"Khớp số đuôi [{primaryTicket.LastTwoDigits}] trong Sổ Mơ! Khách gật gù gửi thêm {SurvivalStats.FormatVnd(tip)}.";
                }
                else
                {
                    msg = $"Số [{primaryTicket.LastTwoDigits}] trật quẻ giấc mơ rồi, khách thở dài cầm đỡ lấy hên.";
                }
            }
            else
            {
                bool rightStation = string.IsNullOrEmpty(ActiveEncounter.RequestedStationCode) || primaryTicket.StationCode == ActiveEncounter.RequestedStationCode;
                if (rightStation)
                {
                    packProfit = (long)(packProfit * Relics.GetStationProfitMultiplier());
                    Stats.AddReputation(1);
                    msg = $"Giao gọn vé {primaryTicket.StationName} [{primaryTicket.Digits}].";
                }
                else
                {
                    packProfit = packProfit / 2;
                    Stats.AddReputation(-1);
                    msg = "Đưa lộn đài khách dặn! Khách càu nhàu chỉ lấy nửa cọc.";
                }
            }

            // Evaluate tactile change-counting accuracy / short-changing ("thối thiếu / thối dư")!
            long expectedChange = Math.Max(0, ActiveEncounter.CashOffered - pickedTickets.Count * SurvivalStats.TicketRetailPrice);
            long changeDiff = changeGiven - expectedChange;
            long extraChangeDelta = 0;

            if (changeDiff < 0)
            {
                long shorted = Math.Abs(changeDiff);
                // Small short-change (<= 20k) might slip past hurried customers, brazen short-change gets caught!
                bool slippedPast = shorted <= 20000 && _rng.NextDouble() < 0.55;
                if (slippedPast)
                {
                    extraChangeDelta = shorted;
                    Stats.AddKarma(-4);
                    msg += $" Khách vội chạy đò không đếm lại — bạn ỉm luôn {SurvivalStats.FormatVnd(shorted)} tiền thối thiếu!";
                }
                else
                {
                    Stats.AddReputation(-6);
                    Stats.AddKarma(-3);
                    msg += $" Khách đếm lại tiền quát lớn: 'Thối thiếu {SurvivalStats.FormatVnd(shorted)} kìa chủ quầy!' — phải bù đủ tại chỗ!";
                }
            }
            else if (changeDiff > 0)
            {
                extraChangeDelta = -changeDiff;
                Stats.AddKarma(2);
                msg += $" Bạn thối dư mất {SurvivalStats.FormatVnd(changeDiff)}!";
            }

            long finalNet = packProfit + tip + extraChangeDelta;
            Stats.AddMoney(finalNet);
            _todayTicketSalesProfit += finalNet;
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
            {
                _todayTicketSalesProfit += res.cashDelta;
                if (Relics.Has("charity_front")) Stats.AddHeat(-6);
            }
            else
            {
                _todayUnderworldNet += res.cashDelta;
                if (res.heatDelta > 0 && ActiveWeeklyModifier == WeeklyModifierType.CountyCrackdown)
                    ApplyScaledHeat(4);
            }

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
                    ActiveEncounter.IsResolved = true;
                    NotifyToast(msg);
                    _raidHappenedToday = true;
                    var raid = PoliceRaid.StartRaid(Stats, Underworld, hasEarlyWarning: false, extraHideSeconds: Relics.GetExtraRaidHideSeconds());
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
                ApplyScaledHeat(10);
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
            if (!Stats.UnlockedCounterfeit) return "Bạn chưa mở khóa bàn chế vé giả.";
            if (targetTier >= 3 && !Relics.Has("japanese_razor")) return "Cần Vía Quán 'Lưỡi Dao Lam Nhật' để chế vé Giải Ba!";
            long minCost = targetTier >= 3 ? 120000 : 50000;
            if (Stats.Money < minCost) return $"Cần tối thiểu {SurvivalStats.FormatVnd(minCost)} mua vé cũ và đồ nghề.";

            var res = Underworld.CraftAndDistributeFakeTicket(scrapePrecision01, glueAlign01, targetTier, Stats, Relics.Has("japanese_razor"));
            _todayUnderworldNet += res.profit;
            _todayHighlights.Add(res.log);
            NotifyToast(res.log);

            if (!res.passed && Stats.PoliceHeat >= 65 && !_raidHappenedToday)
            {
                _raidHappenedToday = true;
                var raid = PoliceRaid.StartRaid(Stats, Underworld, Sellers.HasEarlyPoliceWarning, Relics.GetExtraRaidHideSeconds());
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
            var heldSet = new HashSet<string>(heldTicketIds ?? new List<string>());
            int returnedCount = 0;

            foreach (var t in RackTickets)
            {
                if (heldSet.Contains(t.TicketId) && Stats.Money >= SurvivalStats.TicketWholesaleCost)
                {
                    t.IsPlayerOwned = true;
                    PlayerHeldTickets.Add(t);
                    Stats.AddMoney(-SurvivalStats.TicketWholesaleCost);
                    _todayHeldLoss += SurvivalStats.TicketWholesaleCost;
                }
                else
                {
                    returnedCount++;
                }
            }

            // Relic: Con Dấu Phù Sa rebate on returned unsold tickets
            if (Relics.Has("alluvial_stamp") && returnedCount > 0)
            {
                long rebate = returnedCount * 2000;
                Stats.AddMoney(rebate);
                _todayTicketSalesProfit += rebate;
                _todayHighlights.Add($"[Con Dấu Phù Sa] Hoàn cọc {returnedCount} vé ế: +{SurvivalStats.FormatVnd(rebate)}.");
            }

            // Blessed omen OR Fortune Teller genuine prophecy boosts Prize 8!
            string blessedTail = "";
            if (!string.IsNullOrEmpty(Stats.FortuneTellerHintTail))
                blessedTail = Stats.FortuneTellerHintTail;
            else if (Stats.TodayOmen == OmenType.CurledIncenseLucky && PlayerHeldTickets.Count > 0)
                blessedTail = PlayerHeldTickets[0].LastTwoDigits;

            TodayDraws = Lottery.RunDailyDraw(Stats.CurrentDay, Stats.TodayOccultGuaranteedTwoDigits, blessedTail);
            Clock.JumpTo(DayClock.DrawMinute);
            Phase = DayPhase.RadioDraw1615;

            double censerChance = Relics.GetOccultHeldWinChance(Stats.Karma);
            foreach (var ht in PlayerHeldTickets)
            {
                if (TodayDraws.TryGetValue(ht.StationCode, out var draw))
                {
                    var prize = Lottery.EvaluateTicketAgainstDraw(ht, draw);
                    // Relic: BienHoa Altar upgrades Prize 8 -> 200k Prize 7!
                    if (prize.IsWinner && prize.PrizeName == "Giải Tám" && Relics.Has("bienhoa_altar"))
                    {
                        prize.PrizeName = "Giải Bảy (Ông Địa Độ!)";
                        prize.GrossPayout = 200000;
                    }
                    // Relic: Ancient Censer occult boost for deeply negative Karma gamblers!
                    if (!prize.IsWinner && censerChance > 0 && _rng.NextDouble() < censerChance)
                    {
                        prize.IsWinner = true;
                        prize.PrizeName = "Giải Sáu (Lư Hương Đá Cổ)";
                        prize.GrossPayout = 400000;
                    }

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

            var lodeRes = Underworld.SettleLoDeBets(TodayDraws, Stats, Relics.GetLoDeHedgeRatio());
            _todayLoDeNet += lodeRes.netDelta;
            foreach (var l in lodeRes.logs) _todayHighlights.Add(l);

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
                if (swapRes.swappedCleanly)
                {
                    Stats.Blackboard.SetFlag("swapped_ongtu");
                    Stats.Blackboard.YesterdayMajorEvent = "Ông Tư mắt mờ ngã quỵ ngoài bến đò khi nghe tờ vé của mình trật mất một nút...";
                }
                msg = swapRes.log;
                _todayHighlights.Add(msg);
            }
            else if (decision == "pay")
            {
                if (legit)
                {
                    if (ActiveEncounter.Intent == CustomerIntent.ClaimBigPrizeBlind)
                    {
                        long thankYouGift = prize.GrossPayout >= 1000000000 ? 15000000 : 1500000;
                        Stats.AddMoney(thankYouGift);
                        Stats.AddKarma(30);
                        Stats.AddReputation(20);
                        if (Relics.Has("charity_front")) Stats.AddHeat(-8);
                        _todayTicketSalesProfit += thankYouGift;
                        Stats.Blackboard.YesterdayMajorEvent = "Cả xã ca ngợi chủ sạp vé bến đò trả lại tờ vé trúng lớn cho ông Tư mắt mờ!";
                        msg = $"Ông Tư bật khóc nức nở ôm tay bạn! Ông biếu nóng {SurvivalStats.FormatVnd(thankYouGift)} lấy lộc (+30 Karma)!";
                        _todayHighlights.Add($"Trả thật tờ {prize.PrizeName} cho Ông Tư (+30 Karma, được biếu {SurvivalStats.FormatVnd(thankYouGift)}).");
                    }
                    else
                    {
                        long commission = Math.Max(15000, (long)(prize.NetPayout * 0.02));
                        Stats.AddMoney(commission);
                        Stats.AddReputation(3);
                        Stats.AddKarma(2);
                        if (Relics.Has("charity_front")) Stats.AddHeat(-6);
                        _todayTicketSalesProfit += commission;
                        msg = $"Đổi thưởng hợp lệ ({prize.PrizeName}). Hoa hồng đổi vé: +{SurvivalStats.FormatVnd(commission)}.";
                    }
                }
                else
                {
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
                        Stats.AddHeat(-8);
                        Stats.AddKarma(5);
                        Stats.AddMoney(250000);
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

            string msg;
            if (acceptOccultPact)
            {
                msg = Altar.AcceptOccultPact(Stats);
                if (Relics.Has("ghost_pact_beads"))
                    Stats.AddKarma(11); // Halves the -22 Karma loss!
            }
            else
            {
                msg = Altar.RefuseOccultPact(Stats);
            }

            _todayHighlights.Add(msg);
            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);

            if (Stats.OccultPactCount >= Relics.GetMaxOccultPactsBeforeCurse() && Stats.Karma <= -50)
            {
                TriggerEnding(EndingType.OccultGhostKeeper);
                return msg;
            }

            AdvanceToNextEveningEncounter();
            return msg;
        }

        // --- RELIC DRAFT (PICK 1 OF 3) ---
        public string PickDraftRelic(string relicId)
        {
            if (Relics.PickDraftRelic(relicId, out var picked))
            {
                Meta.RecordRelic(picked.Id);
                Stats.EquippedRelics = new List<string>(Relics.ActiveRelicIds);
                NotifyToast($"Đã kích hoạt Vía Quán: {picked.Name}!");
                OnStateChanged?.Invoke();
                return $"Đã chọn {picked.Name}.";
            }
            return "";
        }

        public void SkipRelicDraft()
        {
            Relics.SkipDraft();
            OnStateChanged?.Invoke();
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
            var res = PoliceRaid.ResolveCaughtRaid(action, Stats, Relics.GetPolicePenaltyScale());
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

        // --- NIGHT LEDGER, RELIC DRAFTING, DEBT & ALL 8 ENDINGS ---
        private void EnterNightLedger()
        {
            Clock.JumpTo(DayClock.CloseMinute);
            Phase = DayPhase.NightLedger;
            YesterdayDraws = new Dictionary<string, StationDrawResult>(TodayDraws);

            // Escalating living + family medicine expense
            long dailyCost = 80000 + (Stats.CurrentDay / 10) * 35000 + Stats.AscensionLevel * 15000;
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

            // Offer Roguelite Relic Draft (Pick 1 of 3) on milestone nights!
            bool isDraftNight = Stats.CurrentDay == 3 || Stats.CurrentDay == 6 || Stats.CurrentDay == 10 ||
                                Stats.CurrentDay == 15 || Stats.CurrentDay == 22 ||
                                (Stats.IsEndlessMode && Stats.CurrentDay % 7 == 0);
            if (isDraftNight && Relics.ActiveRelicIds.Count < RelicSynergyEngine.MaxEquippedRelics)
            {
                var offer = Relics.RollDraftOffer();
                if (offer.Count > 0) OnRelicDraftOffered?.Invoke(offer);
            }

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

            long due = Stats.GetWeeklyDebtInstallmentForDay(Stats.CurrentDay);
            if (due > 0)
            {
                if (Stats.Money >= due)
                {
                    Stats.AddMoney(-due);
                    if (!Stats.IsEndlessMode)
                        Stats.TotalDebtRemaining = Math.Max(0, Stats.TotalDebtRemaining - due);
                    NotifyToast($"Đã đóng đủ mốc tuần ({SurvivalStats.FormatVnd(due)})!");
                }
                else
                {
                    TriggerEnding(EndingType.BankruptFleeByBoat);
                    return EndingNarrative;
                }
            }

            if (Stats.Money < -500000 || (Stats.CurrentDay % 7 == 0 && Stats.LoanSharkDebt > 0 && Stats.Money < 0))
            {
                TriggerEnding(EndingType.BankruptFleeByBoat);
                return EndingNarrative;
            }

            if (Stats.OccultPactCount >= Relics.GetMaxOccultPactsBeforeCurse() && Stats.Karma <= -50)
            {
                TriggerEnding(EndingType.OccultGhostKeeper);
                return EndingNarrative;
            }

            // Endless Tier 1 Master Milestone (Day 60!)
            if (Stats.IsEndlessMode && Stats.CurrentDay == 60)
            {
                TriggerEnding(EndingType.MekongMasterTier1);
                return EndingNarrative;
            }

            // Story Campaign Day 30 Final Endings!
            if (!Stats.IsEndlessMode && Stats.CurrentDay >= SurvivalStats.MaxDays)
            {
                if (Stats.TotalDebtRemaining > 0 || Stats.LoanSharkDebt > 0)
                {
                    TriggerEnding(EndingType.BankruptFleeByBoat);
                }
                else if (Stats.Blackboard.HasFlag("spirit_appeased") && Stats.Karma >= 40)
                {
                    TriggerEnding(EndingType.SpiritAppeasedTrueGood);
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

            Stats.AddHeat(-4);
            BeginDay(Stats.CurrentDay + 1);
            return $"Bắt đầu Ngày {Stats.CurrentDay}.";
        }

        public void TriggerEnding(EndingType ending)
        {
            ActiveEnding = ending;
            Phase = DayPhase.Ending;
            Meta.RecordEnding(ending, Stats.CurrentDay);
            CanContinueIntoEndless =
                ending == EndingType.GoodRiverHonor ||
                ending == EndingType.UnderworldKingpin ||
                ending == EndingType.SpiritAppeasedTrueGood ||
                ending == EndingType.JackpotMiracle ||
                ending == EndingType.MekongMasterTier1;

            switch (ending)
            {
                case EndingType.GoodRiverHonor:
                    EndingTitle = "KẾT CỤC 1/8: NGHĨA TÌNH BẾN NƯỚC";
                    EndingNarrative = "Sau 30 ngày giữ trọn chữ tín bên bến đò miền Tây, bạn đã trả sạch nợ gia đình mà không đánh mất lương tâm. Bà con xóm sông, Cô Ba, Thằng Tí và Ông Tư cùng nhau tới mừng ngày bạn dựng đại lý khang trang.";
                    break;
                case EndingType.UnderworldKingpin:
                    EndingTitle = "KẾT CỤC 2/8: ÔNG TRÙM NGẦM MIỀN TÂY";
                    EndingNarrative = "Tiền từ sổ lô đề, đường dây dao lam và những cú tráo vé giúp bạn xây nhà lầu bên sông chỉ sau một tháng. Nhưng mỗi chiều 4h15 không còn ai dám ghé ngồi trà đá — bạn thắng được tiền, nhưng thua mất tình đời.";
                    break;
                case EndingType.ArrestedInPrison:
                    EndingTitle = "KẾT CỤC 3/8: BÓC LỊCH TRONG TRẠI";
                    EndingNarrative = "Tiếng vỏ lãi Công An vang dội cả khúc sông chiều. Cuốn sổ ghi đề và bộ dao lam bị niêm phong ngay trên mặt quầy gỗ. Báo tỉnh sáng hôm sau đăng tin triệt phá đường dây vé số giả ven bến đò...";
                    break;
                case EndingType.BankruptFleeByBoat:
                    EndingTitle = "KẾT CỤC 4/8: BỂ HỤI BỎ XỨ";
                    EndingNarrative = "Không kịp xoay tiền trả nợ tuần và bể kèo chung lô đề, đám đàn em Anh Hai Bến Phà kéo tới đập tan tủ kính. Đêm mưa rào tầm tã, bạn chỉ kịp vơ chiếc ba lô leo xuống xuồng máy bỏ xứ ra đi...";
                    break;
                case EndingType.OccultGhostKeeper:
                    EndingTitle = "KẾT CỤC 5/8 (BÍ MẬT): CHỦ QUẦY BẾN ĐÒ MA";
                    EndingNarrative = "Lập quá nhiều Giao Kèo Lộc Âm, nghiệp báo đã trói chặt vía bạn với dòng sông. Đúng 4h15 chiều hôm sau, người làng tới mua vé chỉ thấy sạp gỗ trống không, radio rè rè tự phát giữa màn sương xanh lạnh lẽo...";
                    break;
                case EndingType.JackpotMiracle:
                    EndingTitle = "KẾT CỤC 6/8 (ĐẶC BIỆT): TRỜI CHO ĐỔI ĐỜI";
                    EndingNarrative = "Tờ vé số ế bạn liều giữ lại lúc 15h45 đã TRÚNG GIẢI ĐẶC BIỆT 2 TỶ ĐỒNG! Tiếng radio 16h15 vang lên giữa tiếng hò reo vỡ òa của cả bến đò miền Tây!";
                    break;
                case EndingType.SpiritAppeasedTrueGood:
                    EndingTitle = "KẾT CỤC 7/8 (TRUE SECRET): GIẢI OAN KHÚC SÔNG";
                    EndingNarrative = "Bạn vừa trả sạch nợ đời, vừa hóa giải món nợ nghiệp 10 năm trước bằng cách trao vốn cho cháu gái ông Chín lái đò. Đêm rằm hôm ấy, ánh đèn hoa đăng phủ vàng mặt sông — Ghe Ma cúi đầu từ biệt, trả lại bình yên mãi mãi cho bến đò 4h15.";
                    break;
                case EndingType.MekongMasterTier1:
                    EndingTitle = "KẾT CỤC 8/8 (ASCENSION): TỔNG ĐẠI LÝ CẤP 1 MIỀN TÂY";
                    EndingNarrative = "Vượt qua 60 ngày đầy bão tố, truy quét, cúp điện và giang hồ bến phà, bạn đã leo từ sạp gỗ nhỏ lên vị thế Tổng Đại Lý Cấp 1 cả vùng sông nước Cửu Long! (Bạn vẫn có thể tiếp tục Endless để phá kỷ lục!)";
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
