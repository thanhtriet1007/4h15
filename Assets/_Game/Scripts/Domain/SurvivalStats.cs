using System;
using System.Collections.Generic;

namespace Game4h15.Domain
{
    [Serializable]
    public class SurvivalStats
    {
        public const int MaxDays = 30;
        public const int DemoDayCap = 7;
        public const long TicketWholesaleCost = 8500;
        public const long TicketRetailPrice = 10000;
        public const long TicketSellerPrice = 8800;

        public int CurrentDay = 1;
        public int AscensionLevel = 0;      // 0..5 ("Tháng Cô Hồn")
        public bool IsEndlessMode = false;
        public AgencyTier CurrentAgencyTier = AgencyTier.Tier4_WoodenStall;
        public long Money = 1500000;
        public long TotalDebtRemaining = 25000000;
        public long LoanSharkDebt = 0;
        public int PoliceHeat = 0;          // 0..100
        public int Karma = 10;              // -100..+100
        public int Reputation = 25;         // 0..100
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

        public AltarState CurrentAltarState = AltarState.Normal;
        public OmenType TodayOmen = OmenType.Calm;
        public string NextDayOccultGuaranteedTwoDigits = ""; // From Lộc Âm pact!
        public string TodayOccultGuaranteedTwoDigits = "";
        public string FortuneTellerHintTail = "";            // From Thầy bói dạo!

        public List<string> OwnedUpgrades = new List<string>();
        public List<string> EquippedRelics = new List<string>();
        public StoryBlackboard Blackboard = new StoryBlackboard();

        public bool HasUpgrade(string id) => OwnedUpgrades.Contains(id);

        public void AddMoney(long delta)
        {
            Money += delta;
        }

        public void AddHeat(int delta)
        {
            PoliceHeat = Clamp(PoliceHeat + delta, 0, 100);
        }

        public void AddKarma(int delta)
        {
            Karma = Clamp(Karma + delta, -100, 100);
        }

        public void AddReputation(int delta)
        {
            Reputation = Clamp(Reputation + delta, 0, 100);
        }

        public long GetWeeklyDebtInstallmentForDay(int day)
        {
            double ascMult = 1.0 + AscensionLevel * 0.15;
            if (IsEndlessMode && day > MaxDays)
            {
                if (day % 7 != 0) return 0;
                int endlessWeek = (day - MaxDays) / 7;
                return (long)(8000000 * Math.Pow(1.22, endlessWeek) * ascMult);
            }
            if (TotalDebtRemaining <= 0) return 0;
            if (day == 7) return Math.Min((long)(4000000 * ascMult), TotalDebtRemaining);
            if (day == 14) return Math.Min((long)(6000000 * ascMult), TotalDebtRemaining);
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
