using System;
using System.Collections.Generic;
using Game4h15.Domain.Security;

namespace Game4h15.Domain
{
    [Serializable]
    public class SurvivalStats
    {
        public const int MaxDays = 30;
        public const int DemoDayCap = 7;
        public const long TicketWholesaleCost = 8500;
        public const long TicketRetailPrice = 10000;
        public const long TicketSellerPrice = 9000;

        public int CurrentDay = 1;
        public int AscensionLevel = 0;      // 0..5 ("Tháng Cô Hồn")
        public bool IsEndlessMode = false;
        public bool IsDailyChallenge = false;
        public int RunSeed = 415;
        public AgencyTier CurrentAgencyTier = AgencyTier.Tier4_WoodenStall;
        public long Money = 1200000;
        public long TotalDebtRemaining = 25000000;
        public long LoanSharkDebt = 0;
        public int LoanSharkWeeksUnpaid = 0;
        public int PoliceHeat = 0;          // 0..100
        public int Karma = 10;              // -100..+100
        public int Reputation = 25;         // 0..100
        public int MarketShare = 50;        // 0..100 vs Rival Kiosk "Sạp Bà Sáu Mập"
        public int DailyExactChangeStreak = 0;
        public int TotalRunScore = 0;
        public int DayMistakeCount = 0;
        public int DayPerfectServiceCount = 0;
        public int OccultPactCount = 0;
        public int TimesCaughtCounterfeit = 0;
        public int TimesSwappedTickets = 0;
        public int TimesScammedSellers = 0;
        public int TimesBribedPolice = 0;

        public bool UnlockedLoDe = false;
        public bool UnlockedCounterfeit = false;
        public bool HasOfferedIncenseToday = false;
        public bool HasOfferedFruitToday = false;
        public bool HasOfferedCoffeeToday = false;
        public bool HasTornCalendarToday = false;
        public bool HasCraftedFakeToday = false;
        public bool HasRolledMorningOmenToday = false;
        public float TomorrowOmenBonusChance = 0f;

        public AltarState CurrentAltarState = AltarState.Normal;
        public OmenType TodayOmen = OmenType.Calm;
        public string NextDayOccultGuaranteedTwoDigits = ""; // From Lộc Âm pact!
        public string TodayOccultGuaranteedTwoDigits = "";
        public string FortuneTellerHintTail = "";            // From Thầy bói dạo!
        public string ClueStationCode = "";                  // Diegetic clue station for 15:45 speculation
        public string ClueDigitHint = "";                    // 2-digit clue tail for 15:45 speculation

        public int FakeBillProtectionDays = 0;               // Days remaining of border-scam immunity
        public List<string> OwnedUpgrades = new List<string>();
        public List<string> EquippedRelics = new List<string>();
        public StoryBlackboard Blackboard = new StoryBlackboard();

        // Hidden memory-obscured shadow mirrors (defeats Cheat Engine / GameGuardian RAM scans
        // while keeping public fields JsonUtility-serializable).
        [NonSerialized] private bool _mirrorsInitialized;
        [NonSerialized] private ProtectedLong _secMoney;
        [NonSerialized] private ProtectedLong _secDebt;
        [NonSerialized] private ProtectedLong _secLoanShark;
        [NonSerialized] private ProtectedInt _secHeat;
        [NonSerialized] private ProtectedInt _secKarma;
        [NonSerialized] private ProtectedInt _secMarketShare;

        public SurvivalStats()
        {
            SyncProtectedMirrors();
        }

        public void SyncProtectedMirrors()
        {
            _secMoney.Set(Money);
            _secDebt.Set(TotalDebtRemaining);
            _secLoanShark.Set(LoanSharkDebt);
            _secHeat.Set(PoliceHeat);
            _secKarma.Set(Karma);
            _secMarketShare.Set(MarketShare);
            _mirrorsInitialized = true;
        }

        public bool VerifyMemoryIntegrity()
        {
            if (!_mirrorsInitialized)
            {
                SyncProtectedMirrors();
                return true;
            }
            long m = _secMoney.Get();
            long d = _secDebt.Get();
            long l = _secLoanShark.Get();
            int h = _secHeat.Get();
            int k = _secKarma.Get();
            int ms = _secMarketShare.Get();
            bool ok = m == Money && d == TotalDebtRemaining && l == LoanSharkDebt
                && h == PoliceHeat && k == Karma && ms == MarketShare;
            if (!ok)
            {
                // Restore tampered plain fields from protected shadow mirrors so RAM edits cannot stick!
                Money = m;
                TotalDebtRemaining = d;
                LoanSharkDebt = l;
                PoliceHeat = h;
                Karma = k;
                MarketShare = ms;
                SecurityTamperBus.Raise(TamperReason.MemoryValueMismatch);
            }
            return ok;
        }

        public bool HasUpgrade(string id) => OwnedUpgrades.Contains(id);

        public bool CanAfford(long cost)
        {
            VerifyMemoryIntegrity();
            return cost <= 0 || Money >= cost;
        }

        /// <summary>
        /// Safe voluntary spend: never drives Money negative.
        /// </summary>
        public bool TrySpend(long cost)
        {
            VerifyMemoryIntegrity();
            if (cost <= 0) return true;
            if (Money < cost) return false;
            Money -= cost;
            _secMoney.Set(Money);
            return true;
        }

        /// <summary>
        /// Safely deducts up to available positive cash (prevents -Math.Min sign-flip bugs!).
        /// </summary>
        public long DeductUpToAvailable(long amount)
        {
            VerifyMemoryIntegrity();
            if (amount <= 0 || Money <= 0) return 0;
            long actual = Math.Min(Money, amount);
            Money -= actual;
            _secMoney.Set(Money);
            return actual;
        }

        /// <summary>
        /// Mandatory payout / fine / daily living deduction:
        /// Money NEVER goes negative — any shortfall is immediately covered by an emergency
        /// Anh Hai Bến Phà loan-shark tab (+25% interest, rounded to 50k) so the player feels real debt pressure!
        /// Returns the emergency loan amount added (0 if fully paid from cash).
        /// </summary>
        public long ApplyMandatoryDeduction(long amount)
        {
            VerifyMemoryIntegrity();
            if (amount <= 0) return 0;
            if (Money >= amount)
            {
                Money -= amount;
                _secMoney.Set(Money);
                return 0;
            }
            long shortfall = amount - Math.Max(0L, Money);
            Money = 0;
            _secMoney.Set(0);
            long emergencyTab = ((long)Math.Ceiling(shortfall * 1.25 / 50000.0)) * 50000L;
            LoanSharkDebt += Math.Max(50000L, emergencyTab);
            _secLoanShark.Set(LoanSharkDebt);
            AddHeat(4);
            return emergencyTab;
        }

        public void AddMoney(long delta)
        {
            VerifyMemoryIntegrity();
            if (delta >= 0)
            {
                Money += delta;
                _secMoney.Set(Money);
            }
            else
            {
                ApplyMandatoryDeduction(-delta);
            }
        }

        public void SetDebtRemaining(long newDebt)
        {
            TotalDebtRemaining = Math.Max(0L, newDebt);
            _secDebt.Set(TotalDebtRemaining);
        }

        public void SetLoanSharkDebt(long newDebt)
        {
            LoanSharkDebt = Math.Max(0L, newDebt);
            _secLoanShark.Set(LoanSharkDebt);
        }

        public void AddHeat(int delta)
        {
            VerifyMemoryIntegrity();
            PoliceHeat = Clamp(PoliceHeat + delta, 0, 100);
            _secHeat.Set(PoliceHeat);
        }

        public void AddKarma(int delta)
        {
            VerifyMemoryIntegrity();
            Karma = Clamp(Karma + delta, -100, 100);
            _secKarma.Set(Karma);
        }

        public void AddReputation(int delta)
        {
            Reputation = Clamp(Reputation + delta, 0, 100);
        }

        public void AddMarketShare(int delta)
        {
            VerifyMemoryIntegrity();
            MarketShare = Clamp(MarketShare + delta, 0, 100);
            _secMarketShare.Set(MarketShare);
        }

        public long GetWeeklyDebtInstallmentForDay(int day)
        {
            double ascMult = 1.0 + AscensionLevel * 0.12;
            if (IsEndlessMode && day > MaxDays)
            {
                if (day % 7 != 0) return 0;
                int endlessWeek = (day - MaxDays) / 7;
                return (long)(8500000 * Math.Pow(1.22, endlessWeek) * ascMult);
            }
            if (TotalDebtRemaining <= 0) return 0;
            if (day == 7) return Math.Min((long)(4000000 * ascMult), TotalDebtRemaining);
            if (day == 14) return Math.Min((long)(5500000 * ascMult), TotalDebtRemaining);
            if (day == 21) return Math.Min((long)(7000000 * ascMult), TotalDebtRemaining);
            if (day == 30) return TotalDebtRemaining;
            return 0;
        }

        public int GetNextDebtDueDay()
        {
            if (IsEndlessMode && CurrentDay > MaxDays)
                return ((CurrentDay - 1) / 7 + 1) * 7;
            if (TotalDebtRemaining <= 0) return -1;
            if (CurrentDay <= 7) return 7;
            if (CurrentDay <= 14) return 14;
            if (CurrentDay <= 21) return 21;
            return 30;
        }

        public void UpdateAgencyTierForDay()
        {
            if (CurrentDay >= 60) CurrentAgencyTier = AgencyTier.Tier1_MekongMaster;
            else if (CurrentDay >= 45) CurrentAgencyTier = AgencyTier.Tier2_TownAgency;
            else if (CurrentDay >= 31) CurrentAgencyTier = AgencyTier.Tier3_FloatingMarket;
            else CurrentAgencyTier = AgencyTier.Tier4_WoodenStall;
        }

        public bool IsFullMoonDay()
        {
            return CurrentDay == 7 || CurrentDay == 15 || CurrentDay == 22 || CurrentDay == 29;
        }

        public static string FormatVnd(long amount)
        {
            string sign = amount < 0 ? "-" : "";
            long abs = Math.Abs(amount);
            if (abs >= 1000000000)
                return $"{sign}{abs / 1000000000.0:0.##} tỷ";
            if (abs >= 1000000)
                return $"{sign}{abs / 1000000.0:0.##} tr";
            return $"{sign}{abs:N0} đ";
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
    }

    public class DayClock
    {
        // Minutes from midnight: 07:00 = 420, 15:45 = 945, 16:15 = 975, 19:00 = 1140
        public const int StartMinute = 7 * 60;
        public const int CutoffMinute = 15 * 60 + 45;
        public const int DrawMinute = 16 * 60 + 15;
        public const int CloseMinute = 19 * 60;

        public int CurrentMinute { get; private set; } = StartMinute;

        public void ResetToMorning() => CurrentMinute = StartMinute;

        public void AdvanceMinutes(int minutes)
        {
            CurrentMinute = Math.Min(CloseMinute, CurrentMinute + Math.Max(0, minutes));
        }

        public void JumpTo(int minute)
        {
            CurrentMinute = Math.Max(StartMinute, Math.Min(CloseMinute, minute));
        }

        public string FormattedTime
        {
            get
            {
                int h = CurrentMinute / 60;
                int m = CurrentMinute % 60;
                return $"{h:00}:{m:00}";
            }
        }

        public string TimeOfDaySpriteKey
        {
            get
            {
                if (CurrentMinute < 10 * 60 + 30) return "Sprites/Backgrounds/bg_morning";
                if (CurrentMinute < 15 * 60) return "Sprites/Backgrounds/bg_noon";
                if (CurrentMinute < 17 * 60 + 30) return "Sprites/Backgrounds/bg_sunset_415";
                return "Sprites/Backgrounds/bg_night_occult";
            }
        }
    }
}
