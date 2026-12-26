using System;
using System.Collections.Generic;

namespace Game4h15.Domain
{
    public enum DayPhase
    {
        Title = 0,
        MorningPrep = 1,
        SellingAndEvents = 2,
        CutoffReturn1545 = 3,
        RadioDraw1615 = 4,
        EveningPayout = 5,
        NightLedger = 6,
        Ending = 7
    }

    public enum WeatherType
    {
        Clear = 0,
        HotSun = 1,
        TropicalRain = 2,
        OccultMist = 3
    }

    public enum AltarState
    {
        Normal = 0,
        Blessed = 1,
        Warning = 2,
        Cursed = 3
    }

    public enum OmenType
    {
        Calm = 0,
        CurledIncenseLucky = 1,
        ExtinguishedFraudAlert = 2,
        FlickeringPoliceAlert = 3,
        ColdAshCurse = 4
    }

    public enum TamperType
    {
        None = 0,
        ScrapedDigit = 1,
        GluedDigit = 2,
        WrongDate = 3,
        Expired30Days = 4,
        FakePaperNoUV = 5,
        WrongStationMismatch = 6
    }

    public enum CustomerIntent
    {
        BuyNormalTicket = 0,
        BuyFromDream = 1,
        ClaimPrizeLegit = 2,
        ClaimPrizeTampered = 3,
        ClaimBigPrizeBlind = 4,       // Ông Tư mắt mờ -> opportunity to return honestly or SWAP!
        AskLoDeBet = 5,               // Underground Lô Đề
        UndercoverCopTrap = 6,        // Công an chìm gài bẫy!
        SellerConsignment = 7,        // Cô Ba / Thằng Tí / Chú Sáu
        CounterfeitRecruiter = 8,     // Lão Bảy "Dao Lam"
        GhostBoatCustomer = 9,        // Người lái Ghe Ma (Tiền âm phủ & Lộc Âm)
        LoanSharkVisit = 10,          // Anh Hai Bến Phà
        StoryOrStreetEvent = 11       // Multi-day story arcs & gritty street events!
    }

    public enum SellerSettlementChoice
    {
        PayFairAndAcceptUnsold = 0,
        CutCommission = 1,
        ForceUnsoldOnSeller = 2,
        ScamWithholdCash = 3,
        PushFakeTicketScapegoat = 4
    }

    public enum LoDeBetType
    {
        BaoLo = 0,      // Match last 2 digits of any prize (18 lots) -> 3.5x balanced payout
        DauDuoi = 1     // Match Giải 8 or last 2 digits of Đặc Biệt -> 15x high-risk payout
    }

    public enum ContrabandKind
    {
        LoDeNotebook = 0,
        CounterfeitKit = 1,
        SwappedTicket = 2
    }

    public enum HidingSpot
    {
        Exposed = 0,
        BehindAltar = 1,
        WaterBucket = 2,
        HiddenDrawer = 3
    }

    public enum EndingType
    {
        None = 0,
        GoodRiverHonor = 1,         // Nghĩa Tình Bến Nước
        UnderworldKingpin = 2,      // Ông Trùm Ngầm Miền Tây
        ArrestedInPrison = 3,       // Bóc Lịch Trong Trại
        BankruptFleeByBoat = 4,     // Bể Hụi Bỏ Xứ
        OccultGhostKeeper = 5,      // Chủ Quầy Bến Đò Ma
        JackpotMiracle = 6,         // Trời Cho Đổi Đời
        SpiritAppeasedTrueGood = 7, // Giải Oan Khúc Sông (True Secret Good Ending!)
        MekongMasterTier1 = 8       // Tổng Đại Lý Cấp 1 Miền Tây (Endless Ascension!)
    }

    [Serializable]
    public class StationInfo
    {
        public string Code;
        public string DisplayName;
        public string RegionFlavor;
        public string TicketSpritePath;
        public int[] DrawDaysOfWeek; // 0 = Mon .. 6 = Sun

        public StationInfo(string code, string displayName, string regionFlavor, string spritePath, int[] days)
        {
            Code = code;
            DisplayName = displayName;
            RegionFlavor = regionFlavor;
            TicketSpritePath = spritePath;
            DrawDaysOfWeek = days;
        }
    }

    [Serializable]
    public class TicketData
    {
        public string TicketId;
        public string StationCode;
        public string StationName;
        public int DrawDay;
        public string Digits;           // 6 digits, e.g. "793868"
        public string SerialCode;       // e.g. "K4T12"
        public bool IsTampered;
        public TamperType TamperType;
        public int TamperedDigitIndex;  // 0..5 for scrape/glue highlight
        public bool HasValidUVWatermark;
        public bool HasHarmlessStain;   // Worn/creased legit ticket (Week 2+ decoy — don't reject blindly!)
        public bool IsFromFutureDay;    // Occult ticket!
        public bool IsPlayerOwned;      // Held unsold ticket by player

        public string LastTwoDigits => string.IsNullOrEmpty(Digits) || Digits.Length < 2
            ? "00"
            : Digits.Substring(Digits.Length - 2, 2);

        public TicketData Clone()
        {
            return (TicketData)MemberwiseClone();
        }
    }

    [Serializable]
    public class PrizeMatchResult
    {
        public bool IsWinner;
        public string PrizeName;
        public long GrossPayout;
        public long TaxAmount;
        public long NetPayout => GrossPayout - TaxAmount;
    }

    [Serializable]
    public class StationDrawResult
    {
        public string StationCode;
        public string StationName;
        public int DrawDay;
        public string Prize8;           // 2 digits
        public string Prize7;           // 3 digits
        public string[] Prize6;         // 3 x 4 digits
        public string Prize5;           // 4 digits
        public string[] Prize4;         // 7 x 5 digits
        public string[] Prize3;         // 2 x 5 digits
        public string Prize2;           // 5 digits
        public string Prize1;           // 5 digits
        public string SpecialPrize;     // 6 digits

        public List<string> GetAllLastTwoDigits()
        {
            var list = new List<string>(18);
            void AddTail(string s)
            {
                if (!string.IsNullOrEmpty(s) && s.Length >= 2)
                    list.Add(s.Substring(s.Length - 2, 2));
            }
            AddTail(Prize8);
            AddTail(Prize7);
            if (Prize6 != null) foreach (var s in Prize6) AddTail(s);
            AddTail(Prize5);
            if (Prize4 != null) foreach (var s in Prize4) AddTail(s);
            if (Prize3 != null) foreach (var s in Prize3) AddTail(s);
            AddTail(Prize2);
            AddTail(Prize1);
            AddTail(SpecialPrize);
            return list;
        }
    }

    [Serializable]
    public class DreamEntry
    {
        public int Id;
        public string Title;
        public string[] Keywords;
        public string[] LuckyNumbers;
        public string Element;          // Kim, Mộc, Thủy, Hỏa, Thổ
        public string PreferredStation; // Optional station code
        public string FolkloreNote;

        public DreamEntry(int id, string title, string[] keywords, string[] luckyNumbers, string element, string preferredStation, string note)
        {
            Id = id;
            Title = title;
            Keywords = keywords;
            LuckyNumbers = luckyNumbers;
            Element = element;
            PreferredStation = preferredStation;
            FolkloreNote = note;
        }
    }

    [Serializable]
    public class SellerProfile
    {
        public string Id;
        public string Name;
        public string PortraitPath;
        public string Bio;
        public int Loyalty;             // 0..100
        public int DefaultTakeCount;
        public bool HasQuit;
        public int ConsignedToday;
        public int UnsoldToday;
        public bool SettledToday;
    }

    [Serializable]
    public class LoDeBet
    {
        public string BetId;
        public string CustomerName;
        public string StationCode;
        public string TwoDigits;
        public LoDeBetType BetType;
        public long Stake;
        public int DayPlaced;
        public bool Settled;
        public bool WasSoakedInRaid;
        public long PlayerNetDelta;     // Positive = player won stake, Negative = player paid winner
    }

    [Serializable]
    public class CustomerEncounter
    {
        public string EncounterId;
        public string CameoId;                  // Non-empty for 15 Viral Parody VIP Cameo guests!
        public string SpeakerName;
        public string PortraitPath;
        public CustomerIntent Intent;
        public string OpeningDialogue;
        public string SubHint;
        public int DreamId;                     // >0 if BuyFromDream
        public string RequestedStationCode;
        public string RequestedTwoDigits;
        public TicketData PresentedTicket;      // For prize claims / swaps / ghost
        public bool PaysWithGhostMoney;         // Occult trap!
        public long CashOffered;                // Physical bill placed by customer (20k, 50k, 100k, 200k)
        public int TicketsRequestedCount = 1;   // 1..3 tickets (10k..30k price)
        public long TotalTicketPrice => Math.Max(1, TicketsRequestedCount) * SurvivalStats.TicketRetailPrice;
        public long ExpectedChange => Math.Max(0, CashOffered - TotalTicketPrice);
        public LoDeBetType RequestedBetType;
        public long RequestedBetStake;
        public string SellerId;
        public StreetEventData StreetEvent;     // Non-null when Intent == StoryOrStreetEvent
        public float PatienceSeconds;           // >0 = timed customer patience (Rush Hour / competitive pressure!)
        public bool IsRushHour;
        public bool IsStoryScripted;
        public bool IsResolved;
    }

    [Serializable]
    public class ShopUpgradeInfo
    {
        public string Id;
        public string Name;
        public string Description;
        public long Cost;
        public string Category; // "Tool", "Altar", "Kiosk", "Underworld"

        public ShopUpgradeInfo(string id, string name, string desc, long cost, string category)
        {
            Id = id;
            Name = name;
            Description = desc;
            Cost = cost;
            Category = category;
        }
    }

    [Serializable]
    public class DaySummaryReport
    {
        public int Day;
        public long TicketSalesProfit;
        public long HeldTicketWinnings;
        public long HeldTicketLoss;
        public long LoDeNetProfit;
        public long UnderworldNetProfit;
        public long FraudLoss;
        public long ExpensesAndFines;
        public long NetChange;
        public int KarmaDelta;
        public int HeatDelta;
        public int MarketShareDelta;
        public string ShiftGrade = "B";
        public int ShiftScore;
        public string Headline;
        public List<string> Highlights = new List<string>();
    }
}
