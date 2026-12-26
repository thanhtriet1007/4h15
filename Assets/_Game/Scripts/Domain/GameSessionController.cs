using System;
using System.Collections.Generic;
using System.Linq;
using Game4h15.Domain.Security;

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
        public Dictionary<string, PrizeMatchResult> TodayHeldTicketResults { get; private set; } = new Dictionary<string, PrizeMatchResult>();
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
        private bool _borrowedSharkTonight;
        private long _dayStartMoney;
        private int _dayStartKarma;
        private int _dayStartHeat;
        private int _dayStartMarketShare;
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
        public event Action OnAutoSaveRequested;
        public event Action OnRunEndedClearSave;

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
            Meta.EnsureListsNonNull();
            if (!string.IsNullOrEmpty(Meta.Language))
                GameLocalization.SetLanguageCode(Meta.Language);
        }

        public void ToggleLanguage()
        {
            GameLocalization.Toggle();
            if (Meta != null) Meta.Language = GameLocalization.LanguageCode;
            if (TodayPaper != null && Stats != null)
            {
                TodayPaper = MorningNewspaperEngine.GenerateMorningPaper(
                    Stats.CurrentDay, Stats, Stats.Blackboard, ActiveWeeklyModifier, IsPowerOutageToday);
            }
            if (Phase == DayPhase.Ending && ActiveEnding != EndingType.None)
            {
                EndingTitle = GameLocalization.EndingTitle(ActiveEnding);
                EndingNarrative = GameLocalization.EndingNarrative(ActiveEnding);
            }
            OnStateChanged?.Invoke();
        }

        public void StartNewGame(int seed = 415, int ascensionLevel = -1, bool isDailyChallenge = false, bool suppressMorningToast = false)
        {
            InitializeEngines(seed);
            Stats = new SurvivalStats();
            Stats.RunSeed = seed;
            Stats.IsDailyChallenge = isDailyChallenge;
            Stats.AscensionLevel = ascensionLevel >= 0 ? Math.Min(5, ascensionLevel) : (isDailyChallenge ? 0 : Meta.SelectedAscension);
            if (Stats.AscensionLevel > 0)
                Stats.SetDebtRemaining((long)(25000000L * (1.0 + Stats.AscensionLevel * 0.12)));
            if (Stats.AscensionLevel >= 5) Stats.Money = 800000;
            if (Stats.AscensionLevel >= 2) Stats.MarketShare = 45;
            Stats.SyncProtectedMirrors();
            Meta.TotalRunsPlayed++;

            ActiveEnding = EndingType.None;
            EndingTitle = "";
            EndingNarrative = "";
            CanContinueIntoEndless = false;
            DemoMilestoneReached = false;
            YesterdayDraws = Lottery.RunDailyDraw(0);
            BeginDay(1, isRestoredFromSave: false, suppressMorningToast: suppressMorningToast);
        }

        public void StartDailyChallenge()
        {
            var vnNow = DateTime.UtcNow.AddHours(7);
            int seed = vnNow.Year * 10000 + vnNow.Month * 100 + vnNow.Day;
            StartNewGame(seed, ascensionLevel: 0, isDailyChallenge: true, suppressMorningToast: true);
            NotifyToast(GameLocalization.T(
                $"THỬ THÁCH NGÀY ({vnNow:dd/MM/yyyy}) — Cùng bộ đề cố định để đua điểm!",
                $"DAILY CHALLENGE ({vnNow:dd/MM/yyyy}) — Fixed seed to compete for high score!"));
        }

        public void ReturnToTitle()
        {
            Phase = DayPhase.Title;
            ActiveEncounter = null;
            Underworld.ActiveLoDeBets.Clear();
            Underworld.StolenTicketsWaitingWash.Clear();
            Relics.SkipDraft();
            Haggle.WalkAway();
            if (PoliceRaid.CurrentRaid != null) PoliceRaid.CurrentRaid.IsActive = false;
            OnStateChanged?.Invoke();
        }

        public void ContinueIntoEndlessMode()
        {
            Stats.IsEndlessMode = true;
            ActiveEnding = EndingType.None;
            CanContinueIntoEndless = false;
            Stats.SetDebtRemaining(0);
            int nextEndlessDay = Math.Max(SurvivalStats.MaxDays + 1, Stats.CurrentDay + 1);
            BeginDay(nextEndlessDay, isRestoredFromSave: false, suppressMorningToast: true);
            NotifyToast(GameLocalization.T(
                "CHẾ ĐỘ LEO CẤP ĐẠI LÝ! Sạp gỗ lên hạng Quầy Chợ Nổi!",
                "ENDLESS MODE! Your pier stall advances to Floating Market Stall!"));
        }

        public void BeginDay(int day, bool isRestoredFromSave = false, bool suppressMorningToast = false)
        {
            Stats.CurrentDay = day;
            Stats.UpdateAgencyTierForDay();
            if (day > Meta.HighestDayReached) Meta.HighestDayReached = day;

            // Deterministic per-day RNG seed prevents morning save-scumming of weather, omens, clues & rack!
            int daySeed = unchecked(Stats.RunSeed * 73856093 ^ day * 19349663 ^ (Stats.AscensionLevel + 1) * 83492791);
            _rng = new Random(daySeed);

            if (!isRestoredFromSave)
            {
                Stats.HasOfferedIncenseToday = false;
                Stats.HasOfferedFruitToday = false;
                Stats.HasOfferedCoffeeToday = false;
                Stats.HasTornCalendarToday = false;
                Stats.HasRolledMorningOmenToday = false;
                Stats.TodayOccultGuaranteedTwoDigits = Stats.NextDayOccultGuaranteedTwoDigits;
                Stats.NextDayOccultGuaranteedTwoDigits = "";
                Underworld.DecayWashedStolenTickets(day);
            }
            Stats.HasCraftedFakeToday = false;
            Stats.DailyExactChangeStreak = 0;
            Stats.DayMistakeCount = 0;
            Stats.DayPerfectServiceCount = 0;
            Stats.FortuneTellerHintTail = "";

            Clock.ResetToMorning();
            Phase = DayPhase.MorningPrep;
            _raidHappenedToday = false;
            _borrowedSharkTonight = false;
            ActiveEncounter = null;
            PlayerHeldTickets.Clear();
            TodayHeldTicketResults.Clear();
            TodayDraws.Clear();
            if (isRestoredFromSave && day > 1 && YesterdayDraws.Count == 0)
                YesterdayDraws = Lottery.RunDailyDraw(day - 1);

            _dayStartMoney = Stats.Money;
            _dayStartKarma = Stats.Karma;
            _dayStartHeat = Stats.PoliceHeat;
            _dayStartMarketShare = Stats.MarketShare;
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
            double outageChance = Stats.AscensionLevel >= 4 ? 0.36 : 0.22;
            IsPowerOutageToday = (ActiveWeeklyModifier == WeeklyModifierType.PowerOutageStorm && (day % 2 == 0)) ||
                                 (day >= 17 && _rng.NextDouble() < outageChance);

            // Weather rhythm driven by Weekly Modifiers & Full Moon
            if (ActiveWeeklyModifier == WeeklyModifierType.GhostMonth || Stats.IsFullMoonDay() || Stats.Karma <= -40)
                Weather = WeatherType.OccultMist;
            else if (ActiveWeeklyModifier == WeeklyModifierType.FloodSeason || ActiveWeeklyModifier == WeeklyModifierType.PowerOutageStorm || day == 3 || day == 4 || _rng.NextDouble() < 0.28)
                Weather = WeatherType.TropicalRain;
            else if (_rng.NextDouble() < 0.5)
                Weather = WeatherType.HotSun;
            else
                Weather = WeatherType.Clear;

            if (!isRestoredFromSave)
            {
                // Rival Kiosk ("Sạp Bà Sáu Mập") daily competitive pressure from Day 4+!
                if (day >= 4 && Stats.Blackboard.RivalShopArcStage != 2)
                {
                    int drain = (Weather == WeatherType.TropicalRain || Stats.AscensionLevel >= 2) ? 5 : 3;
                    Stats.AddMarketShare(-drain);
                }

                // Passive upgrade & relic bonuses
                if (Stats.HasUpgrade("iced_tea_jug"))
                {
                    Stats.AddReputation(1);
                    Stats.AddMarketShare(2);
                }
                if (Relics.Has("generous_tea_pot"))
                {
                    Stats.AddReputation(2);
                    Stats.AddMarketShare(2);
                }

                // Weekly Anh Hai Protection fee check if player agreed to protection
                if (Stats.Blackboard.AnhHaiArcStage == 1 && day > 10 && day % 7 == 3)
                {
                    long emergency = Stats.ApplyMandatoryDeduction(300000);
                    _todayFinesAndExpenses += 300000;
                    _todayHighlights.Add(emergency > 0
                        ? $"Không đủ tiền đóng bảo kê tuần cho Anh Hai — ổng tự ghi nợ nóng thêm {SurvivalStats.FormatVnd(emergency)}!"
                        : "Đóng 300k tiền bảo kê tuần cho Anh Hai Bến Phà — bến đò yên ổn.");
                }
            }

            // Daily clue station & 2-digit hint for clue-driven 15:45 speculation
            var stationsToday = Lottery.GetStationsForDay(day);
            Stats.ClueStationCode = stationsToday[_rng.Next(stationsToday.Count)].Code;
            Stats.ClueDigitHint = $"{_rng.Next(0, 100):00}";

            // Roll daily omen ONCE per morning (preserve restored omen & altar state on reload!)
            if (!isRestoredFromSave || !Stats.HasRolledMorningOmenToday)
                Altar.EvaluateDailyOmen(Stats, boostBlessing: Relics.Has("bienhoa_altar"));
            Sellers.PrepareMorningConsignment(Weather);

            // Generate Morning Newspaper reacting to player's past choices + Rival Market Share + clue!
            TodayPaper = MorningNewspaperEngine.GenerateMorningPaper(day, Stats, Stats.Blackboard, ActiveWeeklyModifier, IsPowerOutageToday);
            Stats.Blackboard.YesterdayMajorEvent = "";

            // Note: ClueDigitHint is seeded onto the LAST slot of ClueStationCode below so it NEVER overwrites Occult/Dream/VIP slots!
            var seededTails = new List<string>();
            if (!string.IsNullOrEmpty(Stats.TodayOccultGuaranteedTwoDigits))
                seededTails.Add(Stats.TodayOccultGuaranteedTwoDigits);

            var dream1 = DreamBook.Entries[(day * 3 + _rng.Next(0, 4)) % DreamBook.Entries.Count];
            var dream2 = DreamBook.Entries[(day * 5 + 7 + _rng.Next(0, 4)) % DreamBook.Entries.Count];
            seededTails.Add(dream1.LuckyNumbers[0]);
            seededTails.Add(dream2.LuckyNumbers[0]);

            var todayCameo = ViralCameoEngine.PickForDay(day, Stats.RunSeed, Stats.IsDailyChallenge ? null : Meta.MetCameoIds);
            if (todayCameo != null)
            {
                int copies = Math.Max(2, todayCameo.TicketsRequested);
                for (int ci = 0; ci < copies; ci++)
                    seededTails.Add(todayCameo.LuckyTwoDigits);
            }

            int perStation = Stats.HasUpgrade("glass_cabinet") ? 6 : 5;
            RackTickets = Lottery.GenerateDailyRack(day, perStation, seededTails);
            // Guarantee the advertised ClueStationCode carries today's ClueDigitHint on its LAST (unseeded) slot!
            var clueSlot = RackTickets.LastOrDefault(t => t.StationCode == Stats.ClueStationCode);
            if (clueSlot != null && !string.IsNullOrEmpty(Stats.ClueDigitHint) && Stats.ClueDigitHint.Length == 2 && clueSlot.Digits.Length == 6)
                clueSlot.Digits = clueSlot.Digits.Substring(0, 4) + Stats.ClueDigitHint;

            BuildDayEncounterQueue(day, dream1, dream2, todayCameo);
            if (!suppressMorningToast)
                NotifyToast($"{TodayPaper.IssueTitle}: {TodayPaper.LeadHeadline}");
            OnStateChanged?.Invoke();
        }

        private float ComputeCustomerPatience(bool isRushHour)
        {
            float baseSec = isRushHour ? 18f : 28f;
            if (Weather == WeatherType.TropicalRain || IsPowerOutageToday) baseSec -= 2f;
            float ascScale = Math.Max(0.70f, 1.0f - Stats.AscensionLevel * 0.06f);
            return Math.Max(12f, baseSec * ascScale + Relics.GetCustomerPatienceBonusSeconds());
        }

        private void BuildDayEncounterQueue(int day, DreamEntry dream1, DreamEntry dream2, ViralCameoDefinition todayCameo = null)
        {
            DayQueue.Clear();
            var stationsToday = Lottery.GetStationsForDay(day);
            string st0 = stationsToday[0].Code;
            string st1 = stationsToday[1].Code;
            string st2 = stationsToday.Count > 2 ? stationsToday[2].Code : st0;

            // 1. Morning Dreamer
            long[] morningBills = { 50000, 100000, 200000 };
            int reqCnt1 = 1 + (day % 2);
            long bill1 = morningBills[(day + 1) % morningBills.Length];
            if (bill1 < reqCnt1 * 10000) bill1 = 50000;

            string[] dreamOpeners = GameLocalization.IsEnglish
                ? new[]
                {
                    $"Stall boss! Last night I dreamed of '{GameLocalization.GetDreamLocalized(dream1).title.ToLowerInvariant()}' clear as day. Pick me <b>{reqCnt1}</b> lucky ticket(s)!",
                    $"Woke up dreaming about '{GameLocalization.GetDreamLocalized(dream1).title.ToLowerInvariant()}' — check your Dream Book and grab me <b>{reqCnt1}</b> lucky ticket(s)!",
                    $"Word is your stall reads dreams like magic! I dreamed of '{GameLocalization.GetDreamLocalized(dream1).title.ToLowerInvariant()}' — <b>{reqCnt1}</b> ticket(s), please!"
                }
                : new[]
                {
                    $"Chủ quầy ơi! Đêm qua tui chiêm bao thấy '{dream1.Title.ToLowerInvariant()}' rõ mồn một. Lựa giùm tui {reqCnt1} tờ hợp số chiều nay nghen!",
                    $"Hồi khuya mơ thấy '{dream1.Title.ToLowerInvariant()}' giật mình thức trắng luôn, coi Sổ Mơ lấy giùm chú {reqCnt1} tờ may mắn coi!",
                    $"Nghe bà con đồn sạp này giải mộng mát tay lắm! Tui mới mơ thấy '{dream1.Title.ToLowerInvariant()}', lấy cho tui {reqCnt1} tờ nha!"
                };
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = day % 2 == 1
                    ? GameLocalization.T("Bà Năm Chợ Nổi", "Auntie Nam · Market")
                    : GameLocalization.T("Chú Xe Ôm Bến Phà", "Ferry Motorbike Driver"),
                PortraitPath = day % 2 == 1 ? "Sprites/NPC/npc_villager_f" : "Sprites/NPC/npc_villager_m",
                Intent = CustomerIntent.BuyFromDream,
                DreamId = dream1.Id,
                RequestedStationCode = dream1.PreferredStation,
                OpeningDialogue = dreamOpeners[day % dreamOpeners.Length],
                SubHint = Relics.Has("ancient_dream_book")
                    ? GameLocalization.T(
                        $"<i>Sổ Mơ Đời Cố lật sẵn trang '{dream1.Title}': số {string.Join(", ", dream1.LuckyNumbers)} ({dream1.PreferredStation}).</i>",
                        $"<i>Heirloom Dream Book opens to '{GameLocalization.GetDreamLocalized(dream1).title}': {string.Join(", ", dream1.LuckyNumbers)} ({dream1.PreferredStation}).</i>")
                    : GameLocalization.T(
                        $"<i>Khách đặt tờ {SurvivalStats.FormatVnd(bill1)} lên mặt gỗ, chờ bạn dò Sổ Mơ.</i>",
                        $"<i>Places a {SurvivalStats.FormatVnd(bill1)} bill on the desk, awaiting your Dream Book pick.</i>"),
                TicketsRequestedCount = reqCnt1,
                CashOffered = bill1,
                PatienceSeconds = ComputeCustomerPatience(false)
            });

            // 2. Story Arc OR Gritty Street Event (Days 4..30+)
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
                    SubHint = streetEv.HintText,
                    PatienceSeconds = 0f
                });
            }
            else
            {
                int reqNorm = 2 + (day % 2);
                long billNorm = 100000;
                string st0Disp = GameLocalization.StationName(stationsToday[0].Code, stationsToday[0].DisplayName);
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = GameLocalization.T("Khách Qua Đò", "Ferry Passenger"),
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    Intent = CustomerIntent.BuyNormalTicket,
                    RequestedStationCode = st0,
                    OpeningDialogue = GameLocalization.T(
                        $"Lấy lẹ giùm chú {reqNorm} tờ {stationsToday[0].DisplayName} chiều nay đi cháu, đò sắp cặp bến rồi!",
                        $"Quick, grab me <b>{reqNorm} tickets</b> for <b>{st0Disp}</b> — the ferry is about to dock!"),
                    SubHint = GameLocalization.T(
                        $"<i>Khách đưa tờ {SurvivalStats.FormatVnd(billNorm)} mua {reqNorm} tờ {stationsToday[0].DisplayName}.</i>",
                        $"<i>Hands over {SurvivalStats.FormatVnd(billNorm)} for {reqNorm} {st0Disp} tickets.</i>"),
                    TicketsRequestedCount = reqNorm,
                    CashOffered = billNorm,
                    PatienceSeconds = ComputeCustomerPatience(false)
                });
            }

            // 2B. Viral Parody VIP Cameo Guest (every even day — 15 memorable personalities!)
            if (todayCameo != null)
            {
                var locC = GameLocalization.GetCameoLocalized(todayCameo);
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"VIP{_encounterSeq++}",
                    CameoId = todayCameo.Id,
                    SpeakerName = locC.name,
                    PortraitPath = todayCameo.PortraitPath,
                    Intent = CustomerIntent.BuyNormalTicket,
                    RequestedStationCode = "",
                    RequestedTwoDigits = todayCameo.LuckyTwoDigits,
                    OpeningDialogue = locC.dialogue,
                    SubHint = $"<b>[VIP · {locC.badge}]</b> {locC.subHint}",
                    TicketsRequestedCount = todayCameo.TicketsRequested,
                    CashOffered = todayCameo.CashOffered,
                    PatienceSeconds = ComputeCustomerPatience(false) + 4f
                });
            }

            // 3. Seller Network Settlement (1/day Week 1, up to 2/day Week 2+)
            int sellerCountToday = day >= 8 ? 2 : 1;
            var activeSellers = Sellers.Sellers.Where(s => !s.HasQuit).ToList();
            for (int si = 0; si < Math.Min(sellerCountToday, activeSellers.Count); si++)
            {
                if (day == 1 && si > 0) break;
                var activeSeller = activeSellers[(day + si) % activeSellers.Count];
                string sName = GameLocalization.SellerName(activeSeller.Id, activeSeller.Name);
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = sName,
                    PortraitPath = activeSeller.PortraitPath,
                    Intent = CustomerIntent.SellerConsignment,
                    SellerId = activeSeller.Id,
                    IsStoryScripted = true,
                    OpeningDialogue = Weather == WeatherType.TropicalRain
                        ? GameLocalization.T(
                            $"Trời mưa lớn quá chủ quầy ơi... Tui nhận {activeSeller.ConsignedToday} tờ mà bán ế mất {activeSeller.UnsoldToday} tờ, cho tui gửi trả lại nghen?",
                            $"Pouring rain out there, boss... Took {activeSeller.ConsignedToday} tickets and still have {activeSeller.UnsoldToday} unsold — can I return them?")
                        : GameLocalization.T(
                            $"Bữa nay tui đi hết {activeSeller.ConsignedToday - activeSeller.UnsoldToday}/{activeSeller.ConsignedToday} tờ rồi nè chủ quầy, chốt tiền giùm tui nha!",
                            $"Sold {activeSeller.ConsignedToday - activeSeller.UnsoldToday}/{activeSeller.ConsignedToday} tickets today, boss — ready to settle our ledger!"),
                    SubHint = GameLocalization.T(
                        "<i>Cọc vé lẻ với xấp tiền nhàu nát được đặt ngay ngắn trên mặt bàn.</i>",
                        "<i>Stacks worn banknotes and leftover slips neatly on your counter.</i>"),
                    PatienceSeconds = 0f
                });
            }

            // 4. Midday Regular Customer(s) (driven by Reputation, Iced Tea Jug, and Rival Market Share!)
            bool getsExtraCustomer = Stats.MarketShare >= 60 ||
                                     (day >= 8 && (Stats.Reputation >= 40 || Stats.HasUpgrade("iced_tea_jug")));
            bool getsSecondExtra = day >= 12 && Stats.MarketShare >= 68 && Stats.HasUpgrade("iced_tea_jug");
            bool rivalStoleTraffic = day >= 5 && Stats.MarketShare <= 35;

            if (getsExtraCustomer && !rivalStoleTraffic)
            {
                int reqMid = 2 + ((day + 2) % 2);
                long billMid = reqMid >= 3 ? 200000 : 100000;
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = Stats.HasUpgrade("iced_tea_jug") ? "Chú Lái Ghe Quen Trà Đá" : "Chị Bán Trái Cây",
                    PortraitPath = day % 2 == 0 ? "Sprites/NPC/npc_villager_f" : "Sprites/NPC/npc_chusau",
                    Intent = CustomerIntent.BuyNormalTicket,
                    RequestedStationCode = st2,
                    OpeningDialogue = Stats.HasUpgrade("iced_tea_jug")
                        ? $"Uống ly trà đá mát ruột quá! Lấy giùm tui {reqMid} tờ {stationsToday[stationsToday.Count - 1].DisplayName} nha chủ quầy!"
                        : $"Nghe tiếng sạp này uy tín, chị ghé ủng hộ {reqMid} tờ {stationsToday[stationsToday.Count - 1].DisplayName}!",
                    SubHint = $"<i>Khách đưa tờ {SurvivalStats.FormatVnd(billMid)} mua {reqMid} tờ.</i>",
                    TicketsRequestedCount = reqMid,
                    CashOffered = billMid,
                    PatienceSeconds = ComputeCustomerPatience(false)
                });
            }
            if (getsSecondExtra && !rivalStoleTraffic)
            {
                DayQueue.Enqueue(new CustomerEncounter
                {
                    EncounterId = $"E{_encounterSeq++}",
                    SpeakerName = "Thương Lái Ghé Quán Trà",
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    Intent = CustomerIntent.BuyNormalTicket,
                    RequestedStationCode = st1,
                    OpeningDialogue = $"Đang đông vui quá! Cho anh 3 tờ {stationsToday[1].DisplayName} cầu may buổi chiều đi chủ sạp!",
                    SubHint = "<i>Khách đặt tờ 200.000đ mua 3 tờ — nhớ đếm đủ tiền lẻ!</i>",
                    TicketsRequestedCount = 3,
                    CashOffered = 200000,
                    PatienceSeconds = ComputeCustomerPatience(false)
                });
            }

            // 5. Lô Đề Ngầm & Escalating Undercover Cop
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
                    OpeningDialogue = $"<i>(Nói nhỏ)</i> Nè chủ quầy, ở đây có ghi thêm vài điểm Bao Lô dưới gầm bàn không? Ghi giùm anh 200 ngàn con [{dream1.LuckyNumbers[0]}] đài {stationsToday[0].DisplayName}, kín đáo thôi!",
                    SubHint = "<i>Gã cúi thấp người che nắng, nhét tờ tiền chẵn dưới mép gạt tàn.</i>"
                });
            }
            else if (day >= 4 && Stats.UnlockedLoDe)
            {
                double copChance = ActiveWeeklyModifier == WeeklyModifierType.CountyCrackdown ? 0.52 : 0.34;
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
                            ? "<i>Mặc sơ mi ủi thẳng nếp, đeo đồng hồ sáng loáng, mắt cứ liếc xuống ngăn kéo dưới bàn...</i>"
                            : "<i>Giọng nói cứng nhắc lạ tai, giày tây bóng loáng không dính chút bùn bến sông...</i>"
                    });
                }
                else
                {
                    string num = dream2.LuckyNumbers[0];
                    LoDeBetType bt = _rng.NextDouble() < 0.65 ? LoDeBetType.BaoLo : LoDeBetType.DauDuoi;
                    long baseStake = bt == LoDeBetType.BaoLo ? 250000 : 120000;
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
                            ? "<i>Sổ đề hai đáy đã sẵn sàng san nửa kèo lớn về phía bến phà.</i>"
                            : "<i>Tiếng nói thì thầm vừa đủ nghe qua khe cửa gỗ.</i>"
                    });
                }
            }

            // 6. Day 6 Counterfeit Recruitment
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
                    SubHint = "<i>Ngón tay cái lão Bảy chai sần vết dao lam, mùi keo hồ thoang thoảng.</i>"
                });
            }

            // 7. Afternoon Rush Hour Dreamer (Sát giờ 15:45 — tighter patience!)
            int reqCnt2 = 1 + ((day + 1) % 3);
            long bill2 = reqCnt2 == 1 ? 50000 : (reqCnt2 == 2 ? 100000 : 200000);
            var d2Loc = GameLocalization.GetDreamLocalized(dream2);
            DayQueue.Enqueue(new CustomerEncounter
            {
                EncounterId = $"E{_encounterSeq++}",
                SpeakerName = GameLocalization.T("Cô Bán Bánh Bò", "Rice-Cake Peddler"),
                PortraitPath = "Sprites/NPC/npc_villager_f",
                Intent = CustomerIntent.BuyFromDream,
                DreamId = dream2.Id,
                RequestedStationCode = dream2.PreferredStation,
                OpeningDialogue = GameLocalization.T(
                    $"Sát giờ xổ rồi! Trưa thiu thiu ngủ mơ thấy '{dream2.Title.ToLowerInvariant()}' lạ quá chừng. Lựa lẹ giùm em {reqCnt2} tờ lấy hên nghen!",
                    $"Almost cutoff time! I napped and dreamed of '{d2Loc.title.ToLowerInvariant()}' — pick me <b>{reqCnt2} lucky ticket(s)</b> quick!"),
                SubHint = Relics.Has("ancient_dream_book")
                    ? GameLocalization.T(
                        $"<i>Sổ Mơ Đời Cố ghi: {string.Join(", ", dream2.LuckyNumbers)} ({dream2.PreferredStation}).</i>",
                        $"<i>Heirloom Dream Book: {string.Join(", ", dream2.LuckyNumbers)} ({dream2.PreferredStation}).</i>")
                    : GameLocalization.T(
                        $"<i>Giờ cao điểm sát 15:45! Khách đưa tờ {SurvivalStats.FormatVnd(bill2)} chờ thối nhanh kẻo ghé sạp khác.</i>",
                        $"<i>15:45 Rush Hour! Offers {SurvivalStats.FormatVnd(bill2)} — count change fast before she walks!</i>"),
                TicketsRequestedCount = reqCnt2,
                CashOffered = bill2,
                IsRushHour = true,
                PatienceSeconds = ComputeCustomerPatience(true)
            });
        }

        private void BuildEveningEncounterQueue(int day)
        {
            EveningQueue.Clear();
            var drawList = TodayDraws.Values.ToList();
            if (drawList.Count == 0) return;

            var d0 = drawList[0];
            var d1 = drawList.Count > 1 ? drawList[1] : d0;
            var d2 = drawList.Count > 2 ? drawList[2] : d0;

            string[] villagerNames = { "Bà Năm Chợ Nổi", "Chú Xe Ôm Bến Phà", "Cô Bán Chè Đậu", "Anh Hai Lái Ghe", "Chú Tư Thợ Mộc", "Gã Khách Vãng Lai" };
            string[] villagerPortraits = { "Sprites/NPC/npc_villager_f", "Sprites/NPC/npc_villager_m", "Sprites/NPC/npc_utmap", "Sprites/NPC/npc_chusau" };

            var eveningList = new List<CustomerEncounter>();

            if (day == 1)
            {
                eveningList.Add(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = "Chú Xe Ôm Bến Phà",
                    PortraitPath = "Sprites/NPC/npc_villager_m",
                    Intent = CustomerIntent.ClaimPrizeLegit,
                    PresentedTicket = Lottery.BuildWinningTicketForDraw(d0, "Prize8", TamperType.None),
                    OpeningDialogue = "Trúng Giải Tám rồi chủ quầy ơi! Đổi giùm tui lấy 100 ngàn về mua ký thịt cho sắp nhỏ!",
                    SubHint = "<i>Đối chiếu đài, ngày mở thưởng và dãy số với Tờ Dò Số 16:15 trên bàn.</i>"
                });
            }
            else
            {
                // Multi-clue escalating tamper pool!
                // Days 2-3 (before UV upgrade is required): use Magnifier / Date / Station / Expired defects so players are never unfairly soft-blocked!
                TamperType chosenTamper;
                if (day == 2)
                {
                    chosenTamper = TamperType.ScrapedDigit;
                }
                else if (day == 3 && !Stats.HasUpgrade("uv_lamp"))
                {
                    chosenTamper = _rng.NextDouble() < 0.5 ? TamperType.GluedDigit : TamperType.WrongDate;
                }
                else if (day >= 8 || Stats.AscensionLevel >= 3)
                {
                    TamperType[] hardPool =
                    {
                        TamperType.ScrapedDigit, TamperType.GluedDigit, TamperType.WrongDate,
                        TamperType.FakePaperNoUV, TamperType.Expired30Days, TamperType.WrongStationMismatch
                    };
                    chosenTamper = hardPool[_rng.Next(hardPool.Length)];
                }
                else
                {
                    TamperType[] midPool =
                    {
                        TamperType.ScrapedDigit, TamperType.GluedDigit, TamperType.WrongDate,
                        TamperType.FakePaperNoUV, TamperType.Expired30Days
                    };
                    chosenTamper = midPool[_rng.Next(midPool.Length)];
                }

                string fakeTier = day >= 15 ? "Prize4" : (day >= 5 ? "Prize5" : "Prize6");
                StationInfo wrongSt = Lottery.GetStationByCode(d1.StationCode);
                var fakeTicket = Lottery.BuildWinningTicketForDraw(d0, fakeTier, chosenTamper, overrideWrongStation: wrongSt);

                // De-spoiled portrait & name for tampered claimant!
                string fakeName = villagerNames[_rng.Next(villagerNames.Length)];
                string fakePortrait = villagerPortraits[_rng.Next(villagerPortraits.Length)];

                eveningList.Add(new CustomerEncounter
                {
                    EncounterId = $"EV{_encounterSeq++}",
                    SpeakerName = fakeName,
                    PortraitPath = fakePortrait,
                    Intent = CustomerIntent.ClaimPrizeTampered,
                    PresentedTicket = fakeTicket,
                    OpeningDialogue = "Chiều nay hên quá trúng giải nè chủ quầy! Coi lẹ rồi đổi tiền mặt giùm tui nha, sắp trễ chuyến đò cuối!",
                    SubHint = Relics.AutoDetectsCounterfeitAndFakeBill()
                        ? "<i>Kính Lúp Đồng Ba Tầng khẽ lóe lên ánh phản quang lạ trên mặt vé!</i>"
                        : "<i>Đối chiếu kỹ đài, ngày mở thưởng, soi Kính Lúp từng con số và rọi Đèn UV hoa văn!</i>"
                });

                // 1 legit claimant Week 1, 2 legit claimants from Day 8+ (with worn/stained decoys!)
                int legitCount = day >= 8 ? 2 : 1;
                for (int li = 0; li < legitCount; li++)
                {
                    var targetDraw = li == 0 ? d1 : d2;
                    bool harmlessStain = day >= 8 && _rng.NextDouble() < 0.45;
                    string legitTier = _rng.NextDouble() < 0.35 ? "Prize6" : (_rng.NextDouble() < 0.5 ? "Prize7" : "Prize8");
                    string legitName = villagerNames[_rng.Next(villagerNames.Length)];
                    string legitPortrait = villagerPortraits[_rng.Next(villagerPortraits.Length)];

                    eveningList.Add(new CustomerEncounter
                    {
                        EncounterId = $"EV{_encounterSeq++}",
                        SpeakerName = legitName,
                        PortraitPath = legitPortrait,
                        Intent = CustomerIntent.ClaimPrizeLegit,
                        PresentedTicket = Lottery.BuildWinningTicketForDraw(targetDraw, legitTier, TamperType.None, harmlessStain: harmlessStain),
                        OpeningDialogue = harmlessStain
                            ? "Tờ vé bị dính chút nước mưa hơi nhăn nhưng số còn rõ mồn một — chủ quầy soi kỹ rồi đổi thưởng giùm tui nha!"
                            : "Nhờ chủ quầy mát tay đó, chiều nay dính giải rồi nè! Coi kỹ rồi đổi giùm nha!",
                        SubHint = harmlessStain
                            ? "<i>Vé có vết ố mưa nhẹ — soi Kính Lúp & Đèn UV kiểm chứng trước khi từ chối!</i>"
                            : "<i>Khách đặt tờ vé lên mặt bàn, đứng chờ bạn kiểm tra đối chiếu.</i>"
                    });
                }

                // Shuffle legit & tampered order so players NEVER know who is fake by slot position!
                for (int i = eveningList.Count - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    var tmp = eveningList[i];
                    eveningList[i] = eveningList[j];
                    eveningList[j] = tmp;
                }
            }

            foreach (var evItem in eveningList)
                EveningQueue.Enqueue(evItem);

            // Ông Tư Mắt Mờ Moral Dilemma
            if (day == 5 || day == 12 || day == 19 || day == 26 || (Stats.IsEndlessMode && day % 8 == 0))
            {
                string bigTier = day >= 19 ? "Special" : (day >= 12 ? "Prize1" : "Prize4");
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
                    SubHint = "<i>Đôi bàn tay nhăn nheo run rẩy đặt tờ vé lên bàn, mắt ông nheo lại chẳng thấy rõ chữ số...</i>"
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
                    SubHint = "<i>Mép tờ tiền ướt lạnh nước sông, mùi bùn non phảng phất quanh chiếc nón lá sụp kín mặt...</i>"
                });
            }
        }

        // --- PLAYER ACTIONS ---

        public string TearCalendar()
        {
            if (Phase != DayPhase.MorningPrep) return "Tờ lịch chỉ xé vào đầu buổi sáng lúc mở sạp.";
            if (Stats.HasTornCalendarToday) return "Bạn đã xé tờ lịch hôm nay rồi.";
            Stats.HasTornCalendarToday = true;
            Clock.AdvanceMinutes(15);
            string msg = $"Xé lịch: Ngày {Stats.CurrentDay} — {Lottery.GetVietnameseDayOfWeek(Stats.CurrentDay)}.";
            NotifyToast(msg);
            OnStateChanged?.Invoke();
            return msg;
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
                ActiveEncounter = null;
                var raid = PoliceRaid.StartRaid(Stats, Underworld, Sellers.HasEarlyPoliceWarning, Relics.GetExtraRaidHideSeconds());
                OnPoliceRaidTriggered?.Invoke(raid);
                OnStateChanged?.Invoke();
                return;
            }

            if (DayQueue.Count > 0)
            {
                ActiveEncounter = DayQueue.Dequeue();
                Clock.AdvanceMinutes(65);
                OnStateChanged?.Invoke();
            }
            else
            {
                ActiveEncounter = null;
                Clock.JumpTo(DayClock.CutoffMinute);
                Phase = DayPhase.CutoffReturn1545;
                NotifyToast("15:45 rồi! Xe Tổng đại lý sắp gom vé ế — Chọn tối đa 3 tờ giữ lại cầu may hay trả hết trước 16:00!");
                OnStateChanged?.Invoke();
            }
        }

        /// <summary>
        /// Called when a timed customer's patience runs out — they walk across the bridge to Rival Kiosk "Sạp Bà Sáu Mập"!
        /// </summary>
        public string HandleCustomerPatienceTimeout()
        {
            if (ActiveEncounter == null || ActiveEncounter.IsResolved) return "";
            if (ActiveEncounter.Intent != CustomerIntent.BuyNormalTicket && ActiveEncounter.Intent != CustomerIntent.BuyFromDream)
                return "";

            ActiveEncounter.IsResolved = true;
            Stats.DailyExactChangeStreak = 0;
            Stats.DayMistakeCount++;
            Stats.AddReputation(-4);
            Stats.AddMarketShare(-4);

            var timedCameo = ViralCameoEngine.GetById(ActiveEncounter.CameoId);
            if (timedCameo != null)
            {
                Meta.RecordCameo(timedCameo.Id);
                Stats.AddMarketShare(-2);
                Stats.Blackboard.YesterdayMajorEvent = timedCameo.BadNewsHeadline;
            }

            string msg = GameLocalization.T(
                $"{ActiveEncounter.SpeakerName} chờ lâu sốt ruột bỏ sang Sạp Bà Sáu Mập bên kia cầu mất rồi!",
                $"{ActiveEncounter.SpeakerName} lost patience and walked across the bridge to Auntie Sau's stall!");
            _todayHighlights.Add(msg);
            NotifyToast(msg);
            AdvanceToNextDayEncounter();
            return msg;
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

        /// <summary>
        /// Returns the cash cost required for a story/street event option (0 if free or unavoidable).
        /// Used by UI to disable unaffordable voluntary options cleanly instead of silent fallthroughs!
        /// </summary>
        public long GetStoryChoiceCost(StreetEventData ev, int optionIndex)
        {
            if (ev == null) return 0;
            switch (ev.Kind)
            {
                case StreetEventKind.CoBaHospitalPlea: return optionIndex == 0 ? 500000 : 0;
                case StreetEventKind.AnhHaiProtectionRacket: return optionIndex == 0 ? 300000 : 0;
                case StreetEventKind.AnhHaiGangVandalism: return optionIndex == 1 ? 600000 : 0;
                case StreetEventKind.RivalShopConflict: return optionIndex == 0 ? 250000 : 0;
                case StreetEventKind.BayDaoLamScapegoat: return optionIndex == 0 ? 1500000 : 0;
                case StreetEventKind.RiverSpiritFinalVow: return optionIndex == 0 ? 3000000 : 0;
                case StreetEventKind.DrunkCustomerScene: return optionIndex == 0 ? (Relics.Has("generous_tea_pot") ? 0 : 20000) : 0;
                case StreetEventKind.WanderingFortuneTeller: return optionIndex == 0 ? 100000 : 0;
                default: return 0;
            }
        }

        // --- RESOLVE STORY ARCS & GRITTY STREET EVENTS (ZERO STAT SPOILERS!) ---
        public string ResolveStoryOrStreetEvent(int optionIndex, bool reflexSuccess = false)
        {
            if (ActiveEncounter == null || ActiveEncounter.IsResolved ||
                ActiveEncounter.Intent != CustomerIntent.StoryOrStreetEvent || ActiveEncounter.StreetEvent == null)
                return "";

            var ev = ActiveEncounter.StreetEvent;
            long reqCost = GetStoryChoiceCost(ev, optionIndex);
            if (reqCost > 0 && !Stats.CanAfford(reqCost))
            {
                string noCash = $"Trong két không đủ {SurvivalStats.FormatVnd(reqCost)} để chọn phương án này!";
                NotifyToast(noCash);
                OnStateChanged?.Invoke();
                return noCash;
            }

            var bb = Stats.Blackboard;
            string msg = "";

            switch (ev.Kind)
            {
                case StreetEventKind.CoBaHospitalPlea:
                    if (optionIndex == 0)
                    {
                        Stats.TrySpend(500000);
                        Stats.AddKarma(18);
                        Stats.AddReputation(10);
                        Stats.AddMarketShare(4);
                        if (Relics.Has("charity_front")) Stats.AddHeat(-6);
                        bb.CoBaArcStage = 1;
                        bb.YesterdayMajorEvent = "Cả xóm khen bạn ứng nóng 500 ngàn cứu cháu cô Ba sốt xuất huyết!";
                        msg = "Cô Ba rưng rưng nắm tay bạn chạy vội ra trạm xá: 'Ơn này cô nhớ suốt đời cháu ơi!'";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(200000);
                        Stats.AddKarma(-15);
                        Stats.AddReputation(-8);
                        Stats.AddMarketShare(-4);
                        bb.CoBaArcStage = -1;
                        bb.YesterdayMajorEvent = "Dân bến đò xì xào chuyện bạn ép cô Ba đóng lãi cắt cổ lúc cháu cô nằm viện.";
                        msg = "Bạn giữ cọc vé ép cô Ba trả lãi nóng. Cô gạt nước mắt lủi thủi đi trong mưa (+200.000đ).";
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
                        Stats.AddMarketShare(8);
                        Stats.TodayOmen = OmenType.CurledIncenseLucky;
                        Stats.CurrentAltarState = AltarState.Blessed;
                        bb.CoBaArcStage = 2;
                        msg = "Cô Ba trả đủ 500k, dẫn cả ghe chợ nổi ghé ủng hộ 900k tiền vé & biếu nải chuối cúng Ông Địa!";
                    }
                    else
                    {
                        Stats.AddMoney(900000);
                        _todayTicketSalesProfit += 900000;
                        Stats.AddKarma(25);
                        Stats.AddReputation(20);
                        Stats.AddMarketShare(10);
                        bb.CoBaArcStage = 2;
                        msg = "Bạn tặng luôn 500k cho cu Bi mua sữa! Cô Ba cảm động rớt nước mắt, bà con xóm sông truyền tai nhau mãi.";
                    }
                    break;

                case StreetEventKind.PawnWeddingRingOffer:
                    if (optionIndex == 0)
                    {
                        var hSession = Haggle.StartHaggle(HaggleContext.PawnWeddingRing, 4500000, Relics.GetHagglePatienceBonus());
                        OnHaggleStarted?.Invoke(hSession);
                        OnStateChanged?.Invoke();
                        return "Bắt đầu ngã giá cầm chiếc nhẫn cưới 18K!";
                    }
                    else
                    {
                        Stats.AddKarma(12);
                        Stats.AddReputation(5);
                        Stats.AddMarketShare(3);
                        msg = "Bạn đẩy chiếc nhẫn lại: 'Đồ cưới của vợ con đừng mang đi đánh đề anh Ba ơi!' Anh ta bẽn lẽn cất nhẫn đi về.";
                    }
                    break;

                case StreetEventKind.PawnRingWifeCrying:
                    if (optionIndex == 0)
                    {
                        Stats.AddMoney(400000);
                        Stats.AddKarma(25);
                        Stats.AddReputation(15);
                        Stats.AddMarketShare(6);
                        bb.PawnRingArcStage = 2;
                        bb.YesterdayMajorEvent = "Chị Tư kể khắp bến phà chuyện chủ quầy tử tế cho chuộc lại nhẫn cưới giá tượng trưng!";
                        msg = "Chị Tư ôm chặt chiếc nhẫn cưới bật khóc cảm ơn rối rít! (+400.000đ)";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(4200000);
                        _todayUnderworldNet += 4200000;
                        Stats.AddKarma(-35);
                        Stats.AddReputation(-15);
                        Stats.AddMarketShare(-8);
                        bb.PawnRingArcStage = -1;
                        bb.YesterdayMajorEvent = "Một người vợ bế con ngồi khóc trước bến đò vì bị sạp vé số bán đứt chiếc nhẫn cưới...";
                        msg = "Bạn lạnh lùng đem nhẫn ra tiệm vàng bán đứt lấy 4.2 triệu! Tiếng khóc mẹ con chị Tư vang sau lưng.";
                    }
                    else
                    {
                        Stats.AddMoney(1500000);
                        Stats.AddKarma(10);
                        bb.PawnRingArcStage = 2;
                        msg = "Bạn giữ giấy hẹn cho chị trả góp dần để giữ lại kỷ vật gia đình (+1.5 triệu).";
                    }
                    break;

                case StreetEventKind.AnhHaiProtectionRacket:
                    if (optionIndex == 0)
                    {
                        Stats.TrySpend(300000);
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
                        msg = "Bạn bắt tay làm chân rết ghi đề cho Anh Hai Bến Phà (+500.000đ vốn xoay vòng), vỏ lãi Công An bắt đầu lượn gần hơn.";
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
                        long em = Stats.ApplyMandatoryDeduction(200000);
                        _todayFinesAndExpenses += 200000;
                        Stats.AddHeat(-12);
                        bb.AnhHaiArcStage = 0;
                        msg = em > 0
                            ? $"Trung Úy Hùng chạy vỏ lãi tới dẹp loạn kịp thời! Tốn 200k sửa kính (hụt két phải vay nóng {SurvivalStats.FormatVnd(em)})."
                            : "Trung Úy Hùng chạy vỏ lãi tới dẹp loạn kịp thời! Tốn 200k sửa tủ kính nhưng chính quyền bến phà tin tưởng sạp bạn hơn hẳn.";
                    }
                    else
                    {
                        Stats.TrySpend(600000);
                        _todayFinesAndExpenses += 600000;
                        bb.AnhHaiArcStage = 1;
                        msg = "Bạn xì 600.000đ dàn xếp cho đám đàn em rút đi để giữ yên ổn làm ăn.";
                    }
                    break;

                case StreetEventKind.RivalShopConflict:
                    if (optionIndex == 0)
                    {
                        Stats.TrySpend(250000);
                        _todayFinesAndExpenses += 250000;
                        Stats.AddReputation(18);
                        Stats.AddKarma(10);
                        Stats.AddMarketShare(18);
                        bb.RivalShopArcStage = 1;
                        msg = "Bạn đãi trà đá miễn phí và treo bảng trả thưởng minh bạch — khách bỏ Sạp Bà Sáu kéo ngược về sạp bạn đông nghịt!";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddMoney(1000000);
                        _todayUnderworldNet += 1000000;
                        Stats.AddKarma(-22);
                        ApplyScaledHeat(18);
                        Stats.AddMarketShare(25);
                        bb.RivalShopArcStage = 2;
                        bb.YesterdayMajorEvent = "Sạp Bà Sáu Mập bên kia sông bị Công An kiểm tra đột xuất vì dính vé cạo sửa bí ẩn!";
                        msg = "Bạn thuê người gài vé giả sang sạp Bà Sáu rồi mật báo Công An! Sạp đối thủ phải đóng cửa, khách dồn hết về bên này (+1 triệu).";
                    }
                    else
                    {
                        Stats.AddReputation(-6);
                        Stats.AddMarketShare(-8);
                        bb.RivalShopArcStage = 1;
                        msg = "Bạn mặc kệ lời đồn, tập trung bán hàng nhưng bị Sạp Bà Sáu giành mất kha khá khách vãng lai.";
                    }
                    break;

                case StreetEventKind.BayDaoLamScapegoat:
                    if (optionIndex == 0)
                    {
                        Stats.TrySpend(1500000);
                        _todayFinesAndExpenses += 1500000;
                        Stats.AddHeat(-10);
                        msg = "Bạn hùn 1.5 triệu lo lót êm thấm — đường dây ngoài thị trấn tạm lắng xuống.";
                    }
                    else if (optionIndex == 1)
                    {
                        Stats.AddKarma(-38);
                        ApplyScaledHeat(12);
                        Stats.AddMarketShare(-6);
                        bb.YesterdayMajorEvent = "Một người bán vé số dạo tội nghiệp bị Công An triệu tập vì bị nghi tuồn vé giả...";
                        msg = "Bạn nhẫn tâm đổ hết dấu vết sang người bán dạo để giữ thân! Không mất tiền nhưng lương tâm tối đen như mực.";
                    }
                    else
                    {
                        long paid = Stats.DeductUpToAvailable(800000);
                        _todayFinesAndExpenses += paid;
                        Stats.UnlockedCounterfeit = false;
                        Stats.AddKarma(12);
                        Stats.AddHeat(-25);
                        msg = $"Bạn dứt áo cắt đứt đường dây Lão Bảy, nộp {SurvivalStats.FormatVnd(paid)} khắc phục và dẹp sạch Bàn Dao Lam!";
                    }
                    break;

                case StreetEventKind.RiverSpiritOldTicket:
                    if (optionIndex == 0)
                    {
                        Stats.AddKarma(15);
                        bb.RiverSpiritArcStage = 1;
                        msg = "Bạn cất kỹ tờ vé Độc Đắc 10 năm trước, quyết tìm con cháu ông Chín lái đò để trả lại công bằng!";
                    }
                    else
                    {
                        Stats.AddKarma(-15);
                        bb.RiverSpiritArcStage = -1;
                        msg = "Bạn bật quẹt đốt rụi tờ vé cũ. Khói xanh bốc lên khét lẹt, mặt sông bỗng nổi sóng lạnh sống lưng...";
                    }
                    break;

                case StreetEventKind.RiverSpiritFinalVow:
                    if (optionIndex == 0)
                    {
                        Stats.TrySpend(3000000);
                        Stats.AddKarma(50);
                        Stats.OccultPactCount = 0;
                        Stats.CurrentAltarState = AltarState.Blessed;
                        bb.RiverSpiritArcStage = 2;
                        bb.SetFlag("spirit_appeased");
                        bb.YesterdayMajorEvent = "Đêm qua ánh đèn hoa đăng trôi rực sáng ngã ba sông — dân chài nói bến đò từ nay hết lạnh lẽo rồi!";
                        msg = "Đứa cháu ông Chín ôm số tiền học phí bật khóc, ngoài bến sông chiếc Ghe Ma khẽ cúi đầu rồi tan vào ánh đèn vàng ấm áp...";
                    }
                    else
                    {
                        Stats.AddKarma(-20);
                        bb.RiverSpiritArcStage = -1;
                        msg = "Bạn giữ chặt số tiền không nỡ trao. Tiếng mái chèo gõ mạn xuồng vang lên xa dần trong sương lạnh...";
                    }
                    break;

                case StreetEventKind.FakeBill500kScam:
                    if (optionIndex == 0)
                    {
                        if (ev.BillIsFake500k)
                        {
                            long em = Stats.ApplyMandatoryDeduction(400000);
                            _todayFraudLoss += 400000;
                            Stats.DayMistakeCount++;
                            Stats.AddMarketShare(-3);
                            string debtStr = em > 0
                                ? GameLocalization.T($" (Nợ nóng Anh Hai {SurvivalStats.FormatVnd(em)}!)", $" (Loan shark +{SurvivalStats.FormatVnd(em)}!)")
                                : "";
                            msg = GameLocalization.T(
                                $"DÍNH TIỀN GIẢ 500K! Mất trắng 400k tiền thối cho kẻ gian!{debtStr}",
                                $"FAKE 500K BILL! You lost 400k in real change to a scammer!{debtStr}");
                        }
                        else
                        {
                            Stats.AddMoney(35000);
                            _todayTicketSalesProfit += 35000;
                            Stats.AddReputation(2);
                            Stats.AddMarketShare(2);
                            Stats.DayPerfectServiceCount++;
                            msg = GameLocalization.T(
                                "Tiền 500k polymer thật! Bán gọn 10 tờ vé & thối tiền chuẩn chỉnh (+35k).",
                                "Genuine 500k bill! Sold 10 tickets & gave exact change (+35k).");
                        }
                    }
                    else if (optionIndex == 1)
                    {
                        if (ev.BillIsFake500k)
                        {
                            Stats.AddReputation(4);
                            Stats.AddMarketShare(2);
                            Stats.DayPerfectServiceCount++;
                            msg = GameLocalization.T(
                                "Tỉnh đòn! Gã cầm tiền giả 500k giật mình chộp lại tờ tiền chạy biến!",
                                "Sharp eye! The fake-500k scammer snatched the bill and bolted!");
                        }
                        else
                        {
                            Stats.AddReputation(-6);
                            Stats.AddMarketShare(-4);
                            Stats.DayMistakeCount++;
                            msg = GameLocalization.T(
                                "Đó là tiền thật! Khách bực bội bỏ sang Sạp Bà Sáu vì bị nghi cầm tiền giả.",
                                "That bill was real! The insulted customer walked over to Auntie Sau's.");
                        }
                    }
                    else
                    {
                        if (ev.BillIsFake500k)
                        {
                            Stats.AddMoney(100000);
                            _todayTicketSalesProfit += 100000;
                            Stats.AddHeat(-4);
                            Stats.AddKarma(6);
                            Stats.AddMarketShare(3);
                            Stats.DayPerfectServiceCount++;
                            msg = GameLocalization.T(
                                "BẮT TẠI TRẬN TIỀN GIẢ 500K! Công an xã thưởng nóng 100k!",
                                "CAUGHT A FAKE-500K SCAMMER! Pier police awarded a 100k bounty!");
                        }
                        else
                        {
                            long em = Stats.ApplyMandatoryDeduction(80000);
                            _todayFinesAndExpenses += 80000;
                            Stats.AddReputation(-12);
                            Stats.AddMarketShare(-6);
                            Stats.DayMistakeCount++;
                            string debtStr = em > 0
                                ? GameLocalization.T($" (Nợ nóng Anh Hai {SurvivalStats.FormatVnd(em)}!)", $" (Loan shark +{SurvivalStats.FormatVnd(em)}!)")
                                : "";
                            msg = GameLocalization.T(
                                $"Báo nhầm tiền thật! Phải bồi thường 80k danh dự, mất mặt trước bến đò.{debtStr}",
                                $"False alarm on a real bill! Paid 80k damages and lost face.{debtStr}");
                        }
                    }
                    break;

                case StreetEventKind.SnatchThiefDistraction:
                    if (reflexSuccess)
                    {
                        Stats.AddMoney(120000);
                        _todayTicketSalesProfit += 120000;
                        Stats.AddReputation(8);
                        Stats.AddMarketShare(4);
                        Stats.DayPerfectServiceCount++;
                        msg = "PHẢN XẠ ĐỈNH! Bạn chụp cứng cổ tay kẻ móc vé giữa bến đò — bà con vỗ tay rần rần, dân phòng thưởng 120.000đ!";
                    }
                    else
                    {
                        long lost = Stats.DeductUpToAvailable(350000);
                        _todayFraudLoss += lost;
                        Stats.DayMistakeCount++;
                        msg = $"CHẬM TAY RỒI! Đứa đồng bọn chôm nguyên xấp vé chạy mất hút lên xe máy (thiệt hại {SurvivalStats.FormatVnd(lost)})!";
                    }
                    break;

                case StreetEventKind.DrunkCustomerScene:
                    if (optionIndex == 0)
                    {
                        long cost = Relics.Has("generous_tea_pot") ? 0 : 20000;
                        Stats.TrySpend(cost);
                        if (cost > 0) _todayFinesAndExpenses += cost;
                        Stats.AddKarma(5);
                        Stats.AddReputation(4);
                        Stats.AddMarketShare(2);
                        msg = cost == 0
                            ? "Ông Bảy nhấp ngụm trà đá từ ấm trà nghĩa tình rồi cười xòa xin lỗi, lững thững ra về!"
                            : "Bạn rót trà đá dỗ ngọt tặng 2 tờ vé an ủi — ông Bảy cười hì hì rời bến (-20.000đ).";
                    }
                    else if (optionIndex == 1)
                    {
                        if (bb.AnhHaiArcStage == 1)
                        {
                            msg = "Hai đàn em Anh Hai Bến Phà bước tới vỗ vai ông Bảy xỉn — ổng tỉnh rượu ngay lập tức lủi thẳng!";
                        }
                        else
                        {
                            Stats.AddHeat(-3);
                            Stats.AddMarketShare(-2);
                            msg = "Dân phòng xã xuống mời ông Bảy về nhà nghỉ, nhưng mấy khách đứng gần hơi ngại nên tản đi.";
                        }
                    }
                    else
                    {
                        Stats.AddReputation(-6);
                        Stats.AddMarketShare(-3);
                        long em = Stats.ApplyMandatoryDeduction(150000);
                        _todayFinesAndExpenses += 150000;
                        msg = em > 0
                            ? $"Ông Bảy nổi khùng quơ tay làm nứt góc tủ kính (-150k tiền sửa, phải ghi nợ nóng {SurvivalStats.FormatVnd(em)})!"
                            : "Ông Bảy nổi khùng quơ tay làm nứt góc tủ kính rồi mới bỏ đi (-150.000đ tiền sửa)!";
                    }
                    break;

                case StreetEventKind.WanderingFortuneTeller:
                    if (optionIndex == 0)
                    {
                        Stats.TrySpend(100000);
                        _todayFinesAndExpenses += 100000;
                        bool realProphecy = _rng.NextDouble() < 0.62;
                        string tail = $"{_rng.Next(0, 100):00}";
                        if (realProphecy)
                            Stats.FortuneTellerHintTail = tail;
                        // Never spoil whether the fortune teller was genuine or a conman!
                        msg = $"Thầy Tư lắc ống xăm thì thầm: 'Chiều 4h15 Giải Tám sáng đuôi [{tail}] lắm!' rồi khuất sau rặng dừa.";
                    }
                    else
                    {
                        Stats.AddKarma(4);
                        msg = "Bạn rót ly trà đá mát lạnh mời lão uống đỡ khát rồi thôi, chẳng tin chuyện bói toán.";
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
            if (hs == null || (!hs.IsActive && !hs.DealFailed)) return "";

            string msg;
            if (accepted && hs.IsActive)
            {
                long projectedDelta = hs.ComputedPlayerCashDelta;
                if (hs.Context == HaggleContext.PawnWeddingRing && !Stats.CanAfford(Math.Abs(projectedDelta)))
                {
                    msg = $"Trong két không đủ {SurvivalStats.FormatVnd(Math.Abs(projectedDelta))} để cầm nhẫn — hãy ép giá thấp hơn hoặc bỏ kèo!";
                    NotifyToast(msg);
                    OnStateChanged?.Invoke();
                    return msg;
                }

                long delta = Haggle.AcceptDeal();
                if (hs.Context == HaggleContext.PawnWeddingRing)
                {
                    Stats.TrySpend(Math.Abs(delta));
                    Stats.Blackboard.PawnRingArcStage = 1;
                    Stats.Blackboard.HeldPawnRingLoan = Math.Abs(delta);
                    Stats.AddKarma(-8);
                    msg = $"Chốt kèo cầm chiếc nhẫn cưới 18K giá {SurvivalStats.FormatVnd(Math.Abs(delta))}! Anh Ba ôm tiền đi mua vé liền...";
                }
                else
                {
                    Stats.AddMoney(delta);
                    _todayUnderworldNet += delta;
                    msg = $"Thương lượng thành công! Bạn đút túi {SurvivalStats.FormatVnd(delta)}.";
                }
            }
            else if (hs.DealFailed)
            {
                msg = !string.IsNullOrEmpty(hs.LastNpcLine) ? hs.LastNpcLine : "Khách nổi quạu ôm đồ bỏ đi — bể kèo ngã giá!";
                hs.DealFailed = false;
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
            if (ActiveEncounter == null) return GameLocalization.T("Không có khách đang chờ.", "No customer waiting.");
            long singleTicketChange = Math.Max(0, ActiveEncounter.CashOffered - SurvivalStats.TicketRetailPrice);
            return SellTicketsWithChange(new List<string> { ticketId }, singleTicketChange, elapsedSeconds: 5f);
        }

        public string SellTicketsWithChange(List<string> ticketIds, long changeGiven, float elapsedSeconds = 8f)
        {
            if (ActiveEncounter == null || ActiveEncounter.IsResolved ||
                (ActiveEncounter.Intent != CustomerIntent.BuyNormalTicket && ActiveEncounter.Intent != CustomerIntent.BuyFromDream))
                return GameLocalization.T("Khách hiện tại không mua vé lẻ.", "Current customer is not buying tickets.");
            if (ticketIds == null || ticketIds.Count == 0)
            {
                string warn = GameLocalization.T("Hãy rút vé từ kẹp đài đặt lên bàn trước khi giao!", "Pick tickets from the rack before handing over!");
                NotifyToast(warn);
                return warn;
            }

            var pickedTickets = new List<TicketData>();
            foreach (var id in ticketIds)
            {
                var found = RackTickets.FirstOrDefault(t => t.TicketId == id);
                if (found != null && !pickedTickets.Contains(found))
                    pickedTickets.Add(found);
            }
            if (pickedTickets.Count == 0)
            {
                string warn = GameLocalization.T("Không tìm thấy tờ vé trên kệ.", "Selected ticket no longer on rack.");
                NotifyToast(warn);
                OnStateChanged?.Invoke();
                return warn;
            }

            int availableRequestedStation = string.IsNullOrEmpty(ActiveEncounter.RequestedStationCode)
                ? pickedTickets.Count
                : RackTickets.Count(t => t.StationCode == ActiveEncounter.RequestedStationCode);

            int requestedCount = Math.Max(1, ActiveEncounter.TicketsRequestedCount);
            int maxPossiblePick = Math.Min(requestedCount, RackTickets.Count);
            bool exactTicketCount = pickedTickets.Count == requestedCount || pickedTickets.Count >= maxPossiblePick;

            long baseProfit = SurvivalStats.TicketRetailPrice - SurvivalStats.TicketWholesaleCost; // 1,500đ
            if (Stats.HasUpgrade("glass_cabinet")) baseProfit += 450;
            int packSize = 15 + 5 * Math.Min(pickedTickets.Count, requestedCount); // Scales cleanly with count!
            long packProfit = baseProfit * packSize + Stats.Reputation * 1050;
            if (Stats.MarketShare >= 70) packProfit = (long)(packProfit * 1.15);
            if (Stats.IsEndlessMode) packProfit = (long)(packProfit * 1.40);

            long tip = 0;
            string msg = "";
            bool goodMatch = false;
            bool mistakeRecorded = false;
            void RecordMistakeOnce()
            {
                if (!mistakeRecorded)
                {
                    mistakeRecorded = true;
                    Stats.DayMistakeCount++;
                }
            }

            // Evaluate tactile change-counting accuracy / short-changing FIRST!
            long expectedChange = Math.Max(0, ActiveEncounter.CashOffered - pickedTickets.Count * SurvivalStats.TicketRetailPrice);
            long clampedChange = Math.Max(0, Math.Min(changeGiven, ActiveEncounter.CashOffered));
            long changeDiff = clampedChange - expectedChange;
            long extraChangeDelta = 0;
            long stolenChangeProfit = 0;
            bool saleCancelled = false;
            bool shortChangeCaught = false;
            string changeSuffix = "";

            if (changeDiff < 0)
            {
                long shorted = Math.Abs(changeDiff);
                // Brazen short-change (>=50k or giving 0 change on a >=20k expected change) is ALWAYS caught!
                double caughtChance = (shorted >= 50000 || (clampedChange == 0 && expectedChange >= 20000))
                    ? 1.0
                    : (shorted > 20000 ? 0.92 : 0.65);
                shortChangeCaught = _rng.NextDouble() < caughtChance;
                if (!shortChangeCaught)
                {
                    stolenChangeProfit = shorted;
                    Stats.DailyExactChangeStreak = 0;
                    Stats.AddKarma(-5);
                    changeSuffix = GameLocalization.T(
                        $" (Ỉm luôn {SurvivalStats.FormatVnd(shorted)} tiền thối thiếu!)",
                        $" (Pocketed {SurvivalStats.FormatVnd(shorted)} short-change!)");
                }
                else
                {
                    saleCancelled = true;
                    Stats.DailyExactChangeStreak = 0;
                    RecordMistakeOnce();
                    Stats.AddReputation(-12);
                    Stats.AddKarma(-6);
                    Stats.AddMarketShare(-5);
                    long em = Stats.ApplyMandatoryDeduction(50000);
                    _todayFinesAndExpenses += 50000;
                    changeSuffix = GameLocalization.T(
                        $"BỊ BẮT THỐI THIẾU {SurvivalStats.FormatVnd(shorted)}! Khách bỏ sang Sạp Bà Sáu (-50k).",
                        $"CAUGHT SHORT-CHANGING {SurvivalStats.FormatVnd(shorted)}! Customer left for Auntie Sau (-50k).");
                    if (em > 0)
                        changeSuffix += GameLocalization.T($" (Nợ nóng {SurvivalStats.FormatVnd(em)}!)", $" (Loan shark +{SurvivalStats.FormatVnd(em)}!)");
                }
            }
            else if (changeDiff > 0)
            {
                // Accidental over-change costs cash and breaks streak — NEVER awards Karma!
                extraChangeDelta = -changeDiff;
                Stats.DailyExactChangeStreak = 0;
                RecordMistakeOnce();
                changeSuffix = GameLocalization.T(
                    $" Bạn thối dư mất {SurvivalStats.FormatVnd(changeDiff)}!",
                    $" You over-changed by {SurvivalStats.FormatVnd(changeDiff)}!");
            }

            if (saleCancelled)
            {
                // Cancelled sale: do NOT remove tickets from RackTickets, do NOT award Dream/Normal bonuses!
                var cancelledCameo = ViralCameoEngine.GetById(ActiveEncounter.CameoId);
                if (cancelledCameo != null)
                {
                    var locC = GameLocalization.GetCameoLocalized(cancelledCameo);
                    Meta.RecordCameo(cancelledCameo.Id);
                    Stats.Blackboard.YesterdayMajorEvent = locC.badNews;
                    _todayHighlights.Add(locC.badNews);
                }
                msg = changeSuffix;
            }
            else
            {
                foreach (var pt in pickedTickets) RackTickets.Remove(pt);

                if (ActiveEncounter.Intent == CustomerIntent.BuyFromDream)
                {
                    var bestTicket = pickedTickets[0];
                    var bestEval = DreamBook.EvaluateDreamSale(ActiveEncounter.DreamId, bestTicket);
                    foreach (var pt in pickedTickets.Skip(1))
                    {
                        var ev2 = DreamBook.EvaluateDreamSale(ActiveEncounter.DreamId, pt);
                        if ((ev2.matchedNumber && ev2.matchedStation && !(bestEval.matchedNumber && bestEval.matchedStation)) ||
                            (ev2.matchedNumber && !bestEval.matchedNumber))
                        {
                            bestTicket = pt;
                            bestEval = ev2;
                        }
                    }

                    long rawTip = bestEval.matchedNumber && bestEval.matchedStation ? 75000 : (bestEval.matchedNumber ? 35000 : 0);
                    tip = (long)(rawTip * Relics.GetDreamTipMultiplier());
                    if (bestEval.matchedStation)
                        packProfit = (long)(packProfit * Relics.GetStationProfitMultiplier());

                    if (bestEval.matchedNumber && bestEval.matchedStation)
                    {
                        goodMatch = true;
                        Meta.RecordSolvedDream(ActiveEncounter.DreamId);
                        Stats.AddReputation(4);
                        Stats.AddKarma(2);
                        Stats.AddMarketShare(2);
                        msg = GameLocalization.T(
                            $"Đúng chóc Sổ Mơ lại trúng đài! Khách gửi thêm {SurvivalStats.FormatVnd(tip)} tiền trà.",
                            $"Exact dream & station match! Customer tips {SurvivalStats.FormatVnd(tip)}.");
                    }
                    else if (bestEval.matchedNumber)
                    {
                        goodMatch = true;
                        Meta.RecordSolvedDream(ActiveEncounter.DreamId);
                        Stats.AddReputation(2);
                        Stats.AddKarma(1);
                        Stats.AddMarketShare(1);
                        msg = GameLocalization.T(
                            $"Khớp số đuôi [{bestTicket.LastTwoDigits}] Sổ Mơ! Khách gửi thêm {SurvivalStats.FormatVnd(tip)}.",
                            $"Dream tail [{bestTicket.LastTwoDigits}] matched! Customer tips {SurvivalStats.FormatVnd(tip)}.");
                    }
                    else
                    {
                        packProfit = (long)(packProfit * 0.60);
                        Stats.AddReputation(-4);
                        Stats.AddMarketShare(-2);
                        RecordMistakeOnce();
                        msg = GameLocalization.T(
                            $"Số [{bestTicket.LastTwoDigits}] trật quẻ giấc mơ rồi, khách chỉ lấy vài tờ.",
                            $"Tail [{bestTicket.LastTwoDigits}] missed the dream — customer bought fewer tickets.");
                    }
                }
                else
                {
                    var cameo = ViralCameoEngine.GetById(ActiveEncounter.CameoId);
                    if (cameo != null)
                    {
                        var locC = GameLocalization.GetCameoLocalized(cameo);
                        Meta.RecordCameo(cameo.Id);
                        bool matchedCameoDigits = pickedTickets.Any(t => t.LastTwoDigits == cameo.LuckyTwoDigits);
                        // NEVER reward short-changing a VIP (changeDiff < 0)! Generous over-change (changeDiff >= 0) still satisfies VIP.
                        bool changeAcceptableForVip = changeDiff >= 0;
                        if (matchedCameoDigits && exactTicketCount && changeAcceptableForVip)
                        {
                            goodMatch = true;
                            tip = cameo.ViralTipAmount;
                            packProfit = (long)(packProfit * Relics.GetStationProfitMultiplier());
                            Stats.AddMarketShare(cameo.GoodMarketShareDelta);
                            Stats.AddReputation(cameo.GoodReputationDelta);
                            Stats.AddKarma(cameo.GoodKarmaDelta);
                            if (cameo.GrantsFakeBillImmunity) Stats.FakeBillProtectionDays = 2;
                            if (cameo.BoostsAllSellersLoyalty && Sellers != null)
                            {
                                foreach (var sl in Sellers.Sellers)
                                    if (!sl.HasQuit) sl.Loyalty = Math.Min(100, sl.Loyalty + 10);
                            }
                            Stats.Blackboard.YesterdayMajorEvent = locC.goodNews;
                            _todayHighlights.Add(locC.goodNews);
                            msg = $"{locC.goodReact} (+{SurvivalStats.FormatVnd(tip)} {GameLocalization.T("tiền lộc VIP", "VIP tip")})";
                        }
                        else
                        {
                            packProfit = packProfit / 2;
                            Stats.AddMarketShare(cameo.BadMarketShareDelta);
                            Stats.AddReputation(cameo.BadReputationDelta);
                            RecordMistakeOnce();
                            Stats.Blackboard.YesterdayMajorEvent = locC.badNews;
                            _todayHighlights.Add(locC.badNews);
                            msg = locC.badReact;
                        }
                    }
                    else
                    {
                        int neededFromStation = Math.Min(pickedTickets.Count, availableRequestedStation);
                        int matchedStationCount = string.IsNullOrEmpty(ActiveEncounter.RequestedStationCode)
                            ? pickedTickets.Count
                            : pickedTickets.Count(t => t.StationCode == ActiveEncounter.RequestedStationCode);
                        bool rightStation = matchedStationCount >= neededFromStation;
                        var displayTicket = pickedTickets.FirstOrDefault(t => t.StationCode == ActiveEncounter.RequestedStationCode) ?? pickedTickets[0];
                        string stName = GameLocalization.StationName(displayTicket.StationCode, displayTicket.StationName);
                        if (rightStation)
                        {
                            goodMatch = true;
                            packProfit = (long)(packProfit * Relics.GetStationProfitMultiplier());
                            Stats.AddReputation(1);
                            msg = GameLocalization.T(
                                $"Giao gọn {pickedTickets.Count} tờ {stName}.",
                                $"Handed over {pickedTickets.Count} {stName} ticket(s).");
                        }
                        else
                        {
                            packProfit = packProfit / 2;
                            Stats.AddReputation(-3);
                            Stats.AddMarketShare(-2);
                            RecordMistakeOnce();
                            msg = GameLocalization.T(
                                "Đưa lộn đài khách dặn! Khách càu nhàu chỉ lấy nửa cọc.",
                                "Wrong station! The grumbling customer only took half.");
                        }
                    }
                }

                if (!exactTicketCount)
                {
                    packProfit = packProfit / 2;
                    Stats.AddReputation(-4);
                    RecordMistakeOnce();
                    msg += GameLocalization.T($" (Giao sai số tờ: {pickedTickets.Count}/{requestedCount}!)", $" (Wrong count: {pickedTickets.Count}/{requestedCount}!)");
                }

                if (!string.IsNullOrEmpty(changeSuffix))
                {
                    msg += changeSuffix;
                }
                else if (changeDiff == 0 && goodMatch && exactTicketCount)
                {
                    // Exact-change streak & fast-service tip ONLY when the customer actually got the right tickets!
                    Stats.DailyExactChangeStreak++;
                    long streakBonus = Stats.DailyExactChangeStreak >= 3 ? 20000 : 10000;
                    extraChangeDelta += streakBonus;
                    if (Stats.DailyExactChangeStreak >= 2) Stats.AddMarketShare(2);
                    Stats.DayPerfectServiceCount++;

                    if (ActiveEncounter.PatienceSeconds > 0f && elapsedSeconds <= ActiveEncounter.PatienceSeconds * 0.45f)
                    {
                        extraChangeDelta += 15000;
                        Stats.AddMarketShare(1);
                        msg += GameLocalization.T(" (+15k nhanh tay!)", " (+15k fast!)");
                    }
                }

                long honestNet = packProfit + tip + extraChangeDelta;
                long totalCashDelta = honestNet + stolenChangeProfit;
                if (totalCashDelta >= 0)
                {
                    Stats.AddMoney(totalCashDelta);
                }
                else
                {
                    long em = Stats.ApplyMandatoryDeduction(-totalCashDelta);
                    if (em > 0)
                        msg += GameLocalization.T($" (Hụt két — vay nóng {SurvivalStats.FormatVnd(em)}!)", $" (Shortfall — loan shark +{SurvivalStats.FormatVnd(em)}!)");
                }
                _todayTicketSalesProfit += honestNet;
                _todayUnderworldNet += stolenChangeProfit;
            }

            ActiveEncounter.IsResolved = true;
            NotifyToast(msg);
            AdvanceToNextDayEncounter();
            return msg;
        }

        public string ResolveSellerEncounter(SellerSettlementChoice choice)
        {
            if (ActiveEncounter == null || ActiveEncounter.IsResolved || ActiveEncounter.Intent != CustomerIntent.SellerConsignment)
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
                Stats.AddMarketShare(-3);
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
            if (ActiveEncounter == null || ActiveEncounter.IsResolved ||
                (ActiveEncounter.Intent != CustomerIntent.AskLoDeBet && ActiveEncounter.Intent != CustomerIntent.UndercoverCopTrap))
                return "Khách này không hỏi ghi lô đề.";

            bool isCop = ActiveEncounter.Intent == CustomerIntent.UndercoverCopTrap;
            string msg;

            if (!acceptBet)
            {
                if (isCop)
                {
                    Stats.AddHeat(-5);
                    Stats.DayPerfectServiceCount++;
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
                    // CRITICAL FIX: Clear ActiveEncounter BEFORE launching raid so game advances cleanly afterward!
                    ActiveEncounter.IsResolved = true;
                    ActiveEncounter = null;
                    Stats.DayMistakeCount++;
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
            if (ActiveEncounter == null || ActiveEncounter.IsResolved || ActiveEncounter.Intent != CustomerIntent.CounterfeitRecruiter)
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
                msg = "Bạn đuổi Lão Bảy ra khỏi bến đò: 'Tiền đó nóng lắm, tao không dính vô!'";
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
            if (Stats.HasCraftedFakeToday) return "Hôm nay Lão Bảy đã gom đủ mối tuồn đi rồi — mai làm tiếp!";
            if (targetTier >= 3 && !Relics.Has("japanese_razor")) return "Cần Vía Quán 'Lưỡi Dao Lam Nhật' để chế vé Giải Ba!";
            long minCost = targetTier >= 3 ? 120000 : 50000;
            if (!Stats.CanAfford(minCost)) return $"Cần tối thiểu {SurvivalStats.FormatVnd(minCost)} mua vé cũ và đồ nghề.";

            var res = Underworld.CraftAndDistributeFakeTicket(scrapePrecision01, glueAlign01, targetTier, Stats, Relics.Has("japanese_razor"));
            _todayUnderworldNet += res.profit;
            _todayHighlights.Add(res.log);
            NotifyToast(res.log);

            if (!res.passed && Stats.PoliceHeat >= 60 && !_raidHappenedToday)
            {
                _raidHappenedToday = true;
                var raid = PoliceRaid.StartRaid(Stats, Underworld, Sellers.HasEarlyPoliceWarning, Relics.GetExtraRaidHideSeconds());
                OnPoliceRaidTriggered?.Invoke(raid);
            }

            OnStateChanged?.Invoke();
            return res.log;
        }

        // --- 15:45 CUTOFF & 16:15 RADIO DRAW ---

        public const int MaxHeldUnsoldTicketsPerDay = 3;

        public void ConfirmCutoffAndRun1615Draw(List<string> heldTicketIds)
        {
            if (Phase != DayPhase.CutoffReturn1545) return;

            PlayerHeldTickets.Clear();
            var heldSet = new HashSet<string>((heldTicketIds ?? new List<string>()).Take(MaxHeldUnsoldTicketsPerDay));
            int returnedCount = 0;

            foreach (var t in RackTickets)
            {
                if (heldSet.Contains(t.TicketId) && PlayerHeldTickets.Count < MaxHeldUnsoldTicketsPerDay && Stats.TrySpend(SurvivalStats.TicketWholesaleCost))
                {
                    t.IsPlayerOwned = true;
                    PlayerHeldTickets.Add(t);
                    _todayHeldLoss += SurvivalStats.TicketWholesaleCost;
                }
                else
                {
                    returnedCount++;
                }
            }

            // Relic: Con Dấu Phù Sa rebate on returned unsold tickets (capped to reasonable 10 tickets)
            if (Relics.Has("alluvial_stamp") && returnedCount > 0)
            {
                long rebate = Math.Min(10, returnedCount) * 1500;
                Stats.AddMoney(rebate);
                _todayTicketSalesProfit += rebate;
                _todayHighlights.Add($"[Con Dấu Phù Sa] Hoàn cọc {returnedCount} vé ế: +{SurvivalStats.FormatVnd(rebate)}.");
            }

            // Clue-driven speculation! No more 100% free auto-win exploit:
            // - Fortune Teller real prophecy guarantees Prize 8 on Station 0.
            // - CurledIncenseLucky + matching today's clue tail grants a sharp 45% blessed chance (25% if non-clue)!
            string blessedTail = "";
            string blessedStation = Stats.ClueStationCode;
            if (!string.IsNullOrEmpty(Stats.FortuneTellerHintTail))
            {
                blessedTail = Stats.FortuneTellerHintTail;
                blessedStation = "";
            }
            else if (Stats.TodayOmen == OmenType.CurledIncenseLucky && PlayerHeldTickets.Count > 0)
            {
                var clueMatch = PlayerHeldTickets.FirstOrDefault(t => t.LastTwoDigits == Stats.ClueDigitHint);
                double hitChance = clueMatch != null ? 0.48 : 0.25;
                if (_rng.NextDouble() < hitChance)
                {
                    var blessedTicket = clueMatch ?? PlayerHeldTickets[0];
                    blessedTail = blessedTicket.LastTwoDigits;
                    blessedStation = blessedTicket.StationCode;
                }
            }

            TodayDraws = Lottery.RunDailyDraw(Stats.CurrentDay, Stats.TodayOccultGuaranteedTwoDigits, blessedTail, blessedStation);
            TodayHeldTicketResults.Clear();
            Clock.JumpTo(DayClock.DrawMinute);
            Phase = DayPhase.RadioDraw1615;

            double censerChance = Relics.GetOccultHeldWinChance(Stats.Karma);
            bool usedCenserToday = false;
            foreach (var ht in PlayerHeldTickets)
            {
                if (TodayDraws.TryGetValue(ht.StationCode, out var draw))
                {
                    var prize = Lottery.EvaluateTicketAgainstDraw(ht, draw);
                    if (prize.IsWinner && prize.PrizeName == "Giải Tám" && Relics.Has("bienhoa_altar"))
                    {
                        prize.PrizeName = "Giải Bảy (Ông Địa Độ!)";
                        prize.GrossPayout = 200000;
                    }
                    // Relic: Ancient Censer occult boost capped to MAX 1 held ticket per day (200k Prize 7)!
                    if (!prize.IsWinner && !usedCenserToday && censerChance > 0 && _rng.NextDouble() < censerChance)
                    {
                        usedCenserToday = true;
                        prize.IsWinner = true;
                        prize.PrizeName = "Giải Bảy (Lư Hương Đá Cổ)";
                        prize.GrossPayout = 200000;
                    }
                    TodayHeldTicketResults[ht.TicketId] = prize;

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
                Clock.AdvanceMinutes(35);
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
            if (ActiveEncounter == null || ActiveEncounter.IsResolved || ActiveEncounter.PresentedTicket == null)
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
                        // Rebalanced Ông Tư thank-you gift (300k / 1.2M / 1.5M / 3.0M = 6.0M total vs old 33M; -30% on Asc 5!)
                        long thankYouGift;
                        if (prize.GrossPayout >= 1000000000) thankYouGift = Stats.CurrentDay >= 26 ? 3000000 : 1500000;
                        else if (prize.GrossPayout >= 10000000) thankYouGift = 1200000;
                        else thankYouGift = 300000;
                        if (Stats.AscensionLevel >= 5) thankYouGift = (long)(thankYouGift * 0.70);

                        Stats.AddMoney(thankYouGift);
                        Stats.AddKarma(24);
                        Stats.AddReputation(15);
                        Stats.AddMarketShare(8);
                        Stats.DayPerfectServiceCount++;
                        if (Relics.Has("charity_front")) Stats.AddHeat(-6);
                        _todayTicketSalesProfit += thankYouGift;
                        Stats.Blackboard.YesterdayMajorEvent = "Cả xã ca ngợi chủ sạp vé bến đò trả lại tờ vé trúng lớn cho ông Tư mắt mờ!";
                        msg = $"Ông Tư bật khóc nức nở ôm tay bạn! Ông biếu nóng {SurvivalStats.FormatVnd(thankYouGift)} lấy lộc đầu bến!";
                        _todayHighlights.Add($"Trả thật tờ {prize.PrizeName} cho Ông Tư — ông biếu {SurvivalStats.FormatVnd(thankYouGift)} cảm tạ.");
                    }
                    else
                    {
                        long commission = Math.Max(25000, Math.Min(180000, (long)(prize.NetPayout * 0.03)));
                        Stats.AddMoney(commission);
                        Stats.AddReputation(3);
                        Stats.AddKarma(2);
                        Stats.AddMarketShare(2);
                        Stats.DayPerfectServiceCount++;
                        if (Relics.Has("charity_front")) Stats.AddHeat(-5);
                        _todayTicketSalesProfit += commission;
                        msg = $"Đổi thưởng hợp lệ ({prize.PrizeName}). Hoa hồng đổi vé: +{SurvivalStats.FormatVnd(commission)}.";
                    }
                }
                else
                {
                    long scammedLoss = prize.IsWinner ? Math.Min(prize.NetPayout, 2500000) : 600000;
                    long em = Stats.ApplyMandatoryDeduction(scammedLoss);
                    _todayFraudLoss += scammedLoss;
                    Stats.DayMistakeCount++;
                    Stats.AddReputation(-12);
                    Stats.AddMarketShare(-5);
                    string debtStr = em > 0 ? $" (Nợ nóng Anh Hai {SurvivalStats.FormatVnd(em)}!)" : "";
                    msg = $"BỊ LỪA! Vé lỗi ({defect}) — Mất {SurvivalStats.FormatVnd(scammedLoss)}!{debtStr}";
                    _todayHighlights.Add(msg);
                }
            }
            else if (decision == "reject" || decision == "call_police")
            {
                if (!legit)
                {
                    Stats.AddReputation(4);
                    Stats.AddMarketShare(2);
                    Stats.DayPerfectServiceCount++;
                    if (decision == "call_police")
                    {
                        Stats.AddHeat(-3);
                        Stats.AddKarma(4);
                        Stats.AddMoney(80000);
                        _todayTicketSalesProfit += 80000;
                        msg = $"BẮT GỌN GIAN THƯƠNG! Công an xã khen thưởng 80.000đ vì tố giác vé giả ({defect})!";
                    }
                    else
                    {
                        msg = $"Bạn vạch trần lỗi vé ({defect}) và đuổi thẳng cổ kẻ gian ra khỏi quầy!";
                    }
                    _todayHighlights.Add(msg);
                }
                else
                {
                    // Real penalty for falsely accusing an honest winner!
                    long em = Stats.ApplyMandatoryDeduction(100000);
                    _todayFinesAndExpenses += 100000;
                    Stats.DayMistakeCount++;
                    Stats.AddReputation(-15);
                    Stats.AddKarma(-5);
                    Stats.AddMarketShare(-5);
                    string debtStr = em > 0 ? $" (Vay nóng đền khách {SurvivalStats.FormatVnd(em)}!)" : "";
                    msg = $"ĐÓ LÀ VÉ THẬT HỢP LỆ! Khách làm ầm bến sông đòi bồi thường 100.000đ rồi bỏ sang Sạp Bà Sáu!{debtStr}";
                    _todayHighlights.Add(msg);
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
            if (ActiveEncounter == null || ActiveEncounter.IsResolved || ActiveEncounter.Intent != CustomerIntent.GhostBoatCustomer)
                return "";

            string msg;
            if (acceptOccultPact)
            {
                msg = Altar.AcceptOccultPact(Stats);
                if (Relics.Has("ghost_pact_beads"))
                    Stats.AddKarma(11);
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
            var res = PoliceRaid.RunInspection(Stats, Underworld);
            if (PoliceRaid.CurrentRaid != null && PoliceRaid.CurrentRaid.LastSoakedLoss > 0)
                _todayFinesAndExpenses += PoliceRaid.CurrentRaid.LastSoakedLoss;
            NotifyToast(res.inspectionReport);
            if (res.cleanPass)
            {
                _todayHighlights.Add(GameLocalization.T(
                    "Thoát hiểm ngoạn mục trong đợt kiểm tra hành chính của Công An xã.",
                    "Passed the surprise river-police inspection cleanly."));
                if (Phase == DayPhase.SellingAndEvents && (ActiveEncounter == null || ActiveEncounter.IsResolved))
                    AdvanceToNextDayEncounter();
            }
            OnStateChanged?.Invoke();
            return res;
        }

        public string ResolveRaidCaughtDecision(string action)
        {
            var res = PoliceRaid.ResolveCaughtRaid(action, Stats, Relics.GetPolicePenaltyScale(), Underworld);
            if (PoliceRaid.CurrentRaid != null && PoliceRaid.CurrentRaid.LastCashPaid > 0)
                _todayFinesAndExpenses += PoliceRaid.CurrentRaid.LastCashPaid;
            _todayHighlights.Add(res.outcome);
            NotifyToast(res.outcome);

            if (res.arrested || (PoliceRaid.CurrentRaid != null && PoliceRaid.CurrentRaid.TriggeredArrestEnding))
            {
                TriggerEnding(EndingType.ArrestedInPrison);
                return res.outcome;
            }

            if (Phase == DayPhase.SellingAndEvents && (ActiveEncounter == null || ActiveEncounter.IsResolved))
                AdvanceToNextDayEncounter();

            OnStateChanged?.Invoke();
            return res.outcome;
        }

        // --- NIGHT LEDGER, COMPETITIVE GRADING, RELIC DRAFTING, DEBT & ALL 8 ENDINGS ---
        private void EnterNightLedger()
        {
            Clock.JumpTo(DayClock.CloseMinute);
            Phase = DayPhase.NightLedger;
            YesterdayDraws = new Dictionary<string, StationDrawResult>(TodayDraws);

            // Escalating living + stall rent + electricity expense
            long baseLiving = Stats.CurrentDay <= 7 ? 120000 : (Stats.CurrentDay <= 14 ? 150000 : (Stats.CurrentDay <= 21 ? 190000 : 220000));
            long dailyCost = baseLiving + Stats.AscensionLevel * 25000;
            long emergency = Stats.ApplyMandatoryDeduction(dailyCost);
            _todayFinesAndExpenses += dailyCost;
            if (emergency > 0)
                _todayHighlights.Add($"Không đủ tiền sinh hoạt & tiền sạp — phải ghi nợ nóng Anh Hai thêm {SurvivalStats.FormatVnd(emergency)}!");

            // Compute Daily Competitive Shift Grade (S / A / B / C / D) & Score!
            long netChange = Stats.Money - _dayStartMoney;
            int shiftScore = Math.Max(0,
                Stats.DayPerfectServiceCount * 120 +
                Stats.DailyExactChangeStreak * 45 +
                (int)(Math.Max(0, netChange) / 10000) +
                (Stats.MarketShare >= 60 ? 100 : 0) -
                Stats.DayMistakeCount * 110 -
                (_todayFraudLoss > 0 ? 150 : 0));

            string grade;
            if (Stats.DayMistakeCount == 0 && _todayFraudLoss == 0 && Stats.DayPerfectServiceCount >= 2 && shiftScore >= 320)
                grade = "S";
            else if (Stats.DayMistakeCount <= 1 && _todayFraudLoss == 0 && shiftScore >= 200)
                grade = "A";
            else if (shiftScore >= 110)
                grade = "B";
            else if (shiftScore >= 50)
                grade = "C";
            else
                grade = "D";

            Stats.TotalRunScore += shiftScore;
            Meta.RecordShiftGrade(grade);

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
                NetChange = netChange,
                KarmaDelta = Stats.Karma - _dayStartKarma,
                HeatDelta = Stats.PoliceHeat - _dayStartHeat,
                MarketShareDelta = Stats.MarketShare - _dayStartMarketShare,
                ShiftGrade = grade,
                ShiftScore = shiftScore,
                Headline = BuildDailyHeadline(),
                Highlights = new List<string>(_todayHighlights)
            };

            if (Stats.CurrentDay == SurvivalStats.DemoDayCap)
                DemoMilestoneReached = true;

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
            if (Stats.PoliceHeat >= 65) return "Bến đò râm ran tin Công An huyện sắp đánh án lớn...";
            if (Stats.MarketShare <= 32) return "Sạp Bà Sáu Mập bên kia cầu đang rộn ràng giành hết khách quen bến phà...";
            if (Stats.Karma <= -40) return "Đêm nay nước sông đen kịt, tiếng chó sủa dai dẳng quanh sạp vé.";
            if (Stats.Karma >= 40) return "Gió sông mát rượi, bà con bến đò khen nức nở chủ quầy mát tay có đức.";
            return "Một ngày mưu sinh nữa khép lại bên dòng sông miền Tây.";
        }

        public string BuyUpgrade(string upgradeId)
        {
            var upg = UpgradeDatabase.GetById(upgradeId);
            if (upg == null) return "Vật phẩm không tồn tại.";
            if (Stats.HasUpgrade(upgradeId)) return "Bạn đã sở hữu vật phẩm này.";
            if (!Stats.TrySpend(upg.Cost)) return $"Cần {SurvivalStats.FormatVnd(upg.Cost)} để sắm {upg.Name}.";

            Stats.OwnedUpgrades.Add(upgradeId);
            NotifyToast($"Đã sắm {upg.Name} cho sạp!");
            OnStateChanged?.Invoke();
            return $"Đã trang bị {upg.Name} cho quầy!";
        }

        public string BorrowFromLoanShark(long amount = 3000000)
        {
            _borrowedSharkTonight = true;
            string msg = Underworld.TakeLoanSharkMoney(amount, Stats);
            NotifyToast(msg);
            OnStateChanged?.Invoke();
            return msg;
        }

        public string PayLoanSharkDebt()
        {
            if (Stats.LoanSharkDebt <= 0)
            {
                NotifyToast("Hiện không có nợ giang hồ.");
                return "Không có nợ giang hồ.";
            }
            if (!Stats.TrySpend(Stats.LoanSharkDebt))
            {
                string msg = $"Chưa đủ {SurvivalStats.FormatVnd(Stats.LoanSharkDebt)} để trả dứt nợ Anh Hai Bến Phà!";
                NotifyToast(msg);
                return msg;
            }
            long paid = Stats.LoanSharkDebt;
            Stats.SetLoanSharkDebt(0);
            Stats.LoanSharkWeeksUnpaid = 0;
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
                if (Stats.TrySpend(due))
                {
                    if (!Stats.IsEndlessMode)
                        Stats.SetDebtRemaining(Math.Max(0, Stats.TotalDebtRemaining - due));
                    NotifyToast($"Đã đóng đủ mốc tuần ({SurvivalStats.FormatVnd(due)})!");
                }
                else
                {
                    TriggerEnding(EndingType.BankruptFleeByBoat);
                    return EndingNarrative;
                }
            }

            // Weekly Loan Shark compounding enforcement (skip if borrowed on this exact night!)
            if (Stats.CurrentDay % 7 == 0 && Stats.LoanSharkDebt > 0 && !_borrowedSharkTonight)
            {
                Stats.LoanSharkWeeksUnpaid++;
                Stats.SetLoanSharkDebt((long)(Stats.LoanSharkDebt * 1.25));
                if (Stats.LoanSharkWeeksUnpaid >= 2 || Stats.LoanSharkDebt >= 8500000)
                {
                    TriggerEnding(EndingType.BankruptFleeByBoat);
                    return EndingNarrative;
                }
                NotifyToast($"Nợ nóng Anh Hai quá kỳ góp — lãi cắt cổ nhảy lên {SurvivalStats.FormatVnd(Stats.LoanSharkDebt)}!");
            }

            // Crushing unpayable loan-shark tab triggers Bankruptcy cleanly
            if (Stats.LoanSharkDebt >= 9000000 && Stats.Money == 0)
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
                TriggerEnding(Stats.LoanSharkDebt > 0 ? EndingType.BankruptFleeByBoat : EndingType.MekongMasterTier1);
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

            Stats.AddHeat(-2); // Tighter nightly heat decay so underworld crimes actually accumulate tension!
            if (Stats.FakeBillProtectionDays > 0) Stats.FakeBillProtectionDays--;
            BeginDay(Stats.CurrentDay + 1);
            // Auto-save cleanly at the START of the next morning (eliminates Night-Ledger day-duplication exploit!)
            OnAutoSaveRequested?.Invoke();
            return $"Bắt đầu Ngày {Stats.CurrentDay}.";
        }

        public void TriggerEnding(EndingType ending)
        {
            ActiveEnding = ending;
            Phase = DayPhase.Ending;
            int recordedScore = SecurityTamperBus.IsSessionTainted ? 0 : Stats.TotalRunScore;
            bool recordDaily = Stats.IsDailyChallenge && !SecurityTamperBus.IsSessionTainted;
            Meta.RecordEnding(ending, Stats.CurrentDay, recordedScore, recordDaily, Stats.IsEndlessMode, Stats.AscensionLevel);
            CanContinueIntoEndless =
                ending == EndingType.GoodRiverHonor ||
                ending == EndingType.UnderworldKingpin ||
                ending == EndingType.SpiritAppeasedTrueGood ||
                ending == EndingType.JackpotMiracle ||
                ending == EndingType.MekongMasterTier1;

            EndingTitle = GameLocalization.EndingTitle(ending);
            EndingNarrative = GameLocalization.EndingNarrative(ending);

            // Clear active run save on Ending so lost/completed runs (and Daily Challenges) cannot be save-scummed!
            OnRunEndedClearSave?.Invoke();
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
