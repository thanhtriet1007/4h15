using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public class PoliceRaidState
    {
        public bool IsActive;
        public bool InPanicHidePhase;
        public float HideTimeRemaining;
        public Dictionary<ContrabandKind, HidingSpot> ContrabandLocations = new Dictionary<ContrabandKind, HidingSpot>();
        public List<ContrabandKind> FoundEvidence = new List<ContrabandKind>();
        public string InspectorLine;
        public bool Resolved;
        public bool TriggeredArrestEnding;
        public long LastSoakedLoss;
        public long LastCashPaid;
    }

    public class PoliceRaidEngine
    {
        private readonly Random _rng;
        public PoliceRaidState CurrentRaid { get; private set; } = new PoliceRaidState();

        public PoliceRaidEngine(int seed = 415)
        {
            _rng = new Random(seed + 29);
        }

        public bool ShouldTriggerRaidToday(SurvivalStats stats, bool hasContraband)
        {
            // Never trigger an empty raid with zero contraband unless Heat is critical!
            bool hasIllicitTrack = hasContraband || stats.UnlockedLoDe || stats.UnlockedCounterfeit;
            if (!hasIllicitTrack && stats.PoliceHeat < 55) return false;

            int threshold = stats.AscensionLevel >= 4 ? 20 : 25;
            if (stats.PoliceHeat < threshold) return false;
            if (stats.PoliceHeat >= 65) return true;
            double chance = (stats.PoliceHeat - (threshold - 8)) / 90.0 + (hasContraband ? 0.18 : 0.0);
            return _rng.NextDouble() < chance;
        }

        public PoliceRaidState StartRaid(SurvivalStats stats, UnderworldEngine underworld, bool hasEarlyWarning, float extraHideSeconds = 0f)
        {
            float baseTime = hasEarlyWarning ? 6.5f : 4.0f;
            float ascPenalty = stats.AscensionLevel * 0.35f;
            var raid = new PoliceRaidState
            {
                IsActive = true,
                InPanicHidePhase = true,
                HideTimeRemaining = Math.Max(2.2f, baseTime + extraHideSeconds - ascPenalty),
                InspectorLine = hasEarlyWarning
                    ? GameLocalization.T(
                        "Thằng Tí đạp xe hét lớn: 'CHỦ QUẦY ƠI! VỎ LÃI CÔNG AN ĐANG CẬP BẾN!!' — Giấu tang vật ngay!",
                        "Little Ti yells from his bike: 'BOSS! POLICE BOAT DOCKING AT THE PIER!!' — Hide contraband NOW!")
                    : GameLocalization.T(
                        "TIẾNG CÒI HÚ SÁT BẾN ĐÒ! Trung Úy Hùng bước lên cầu gỗ — CHỈ CÒN VÀI GIÂY ĐỂ GIẤU ĐỒ!",
                        "SIRENS AT THE FERRY PIER! Lt. Hung is stepping onto the dock — ONLY SECONDS TO HIDE CONTRABAND!")
            };

            if (stats.UnlockedLoDe || underworld.ActiveLoDeBets.Count > 0)
                raid.ContrabandLocations[ContrabandKind.LoDeNotebook] = HidingSpot.Exposed;
            if (stats.UnlockedCounterfeit)
                raid.ContrabandLocations[ContrabandKind.CounterfeitKit] = HidingSpot.Exposed;
            if (underworld.StolenTicketsWaitingWash.Count > 0)
                raid.ContrabandLocations[ContrabandKind.SwappedTicket] = HidingSpot.Exposed;

            // Ensure at least one item if forced raid triggered on pure high heat
            if (raid.ContrabandLocations.Count == 0)
                raid.ContrabandLocations[ContrabandKind.LoDeNotebook] = HidingSpot.Exposed;

            CurrentRaid = raid;
            return raid;
        }

        public void HideItem(ContrabandKind item, HidingSpot spot)
        {
            if (CurrentRaid != null && CurrentRaid.IsActive && CurrentRaid.InPanicHidePhase)
            {
                if (CurrentRaid.ContrabandLocations.ContainsKey(item))
                    CurrentRaid.ContrabandLocations[item] = spot;
            }
        }

        public void HideAllContraband(HidingSpot defaultSpot = HidingSpot.BehindAltar)
        {
            if (CurrentRaid == null || !CurrentRaid.IsActive) return;
            var keys = CurrentRaid.ContrabandLocations.Keys.ToList();
            foreach (var k in keys)
                CurrentRaid.ContrabandLocations[k] = k == ContrabandKind.LoDeNotebook ? HidingSpot.WaterBucket : defaultSpot;
        }

        public (bool cleanPass, string inspectionReport) RunInspection(SurvivalStats stats, UnderworldEngine underworld = null)
        {
            if (CurrentRaid == null || !CurrentRaid.IsActive)
                return (true, "Không có đợt kiểm tra nào.");

            CurrentRaid.InPanicHidePhase = false;
            CurrentRaid.FoundEvidence.Clear();

            // Police ALWAYS find Exposed items!
            // HiddenDrawer: 0% detection with secret_lock, otherwise 30%.
            // BehindAltar: risky when Heat is elevated (15% at Heat>=40, 40% at Heat>=70) — makes secret_lock truly worth buying!
            // WaterBucket: hides LoDeNotebook cleanly, but soaking unsettled slips costs 40% stake refund!
            bool hasSecretLock = stats.HasUpgrade("secret_lock");
            long soakedLoss = 0;
            foreach (var kv in CurrentRaid.ContrabandLocations)
            {
                if (kv.Value == HidingSpot.Exposed)
                {
                    CurrentRaid.FoundEvidence.Add(kv.Key);
                }
                else if (kv.Value == HidingSpot.HiddenDrawer && !hasSecretLock && _rng.NextDouble() < 0.30)
                {
                    CurrentRaid.FoundEvidence.Add(kv.Key);
                }
                else if (kv.Value == HidingSpot.BehindAltar)
                {
                    double altarRisk = stats.PoliceHeat >= 70 ? 0.40 : (stats.PoliceHeat >= 40 ? 0.15 : 0.0);
                    if (altarRisk > 0 && _rng.NextDouble() < altarRisk)
                        CurrentRaid.FoundEvidence.Add(kv.Key);
                }
                else if (kv.Value == HidingSpot.WaterBucket && kv.Key == ContrabandKind.LoDeNotebook && underworld != null)
                {
                    soakedLoss += underworld.DamageUnsettledLoDeFromWater(stats);
                }
            }
            CurrentRaid.LastSoakedLoss = soakedLoss;

            if (CurrentRaid.FoundEvidence.Count == 0)
            {
                CurrentRaid.Resolved = true;
                CurrentRaid.IsActive = false;
                stats.AddHeat(-14);
                string soakNote = soakedLoss > 0
                    ? GameLocalization.T($" (Ướt sổ đề: -{SurvivalStats.FormatVnd(soakedLoss)})", $" (Soaked slips: -{SurvivalStats.FormatVnd(soakedLoss)})")
                    : "";
                CurrentRaid.InspectorLine = GameLocalization.T(
                    "Trung Úy Hùng gật đầu: 'Chưa thấy sai phạm. Làm ăn đàng hoàng!'",
                    "Lt. Hung nods: 'Clean for now. Keep your stall honest!'") + soakNote;
                return (true, CurrentRaid.InspectorLine);
            }

            string itemsStr = string.Join(", ", CurrentRaid.FoundEvidence.Select(FormatContraband));
            CurrentRaid.InspectorLine = GameLocalization.T(
                $"PHÁT HIỆN TANG VẬT ({itemsStr})! Trung Úy Hùng đập bàn truy hỏi!",
                $"CONTRABAND FOUND ({itemsStr})! Lt. Hung slams the counter!");
            return (false, CurrentRaid.InspectorLine);
        }

        public (bool arrested, string outcome) ResolveCaughtRaid(string action, SurvivalStats stats, float penaltyScale = 1.0f, UnderworldEngine underworld = null)
        {
            if (CurrentRaid == null || !CurrentRaid.IsActive)
                return (false, "");

            CurrentRaid.LastCashPaid = 0;
            // action: "bribe", "fine", "surrender"
            int severity = Math.Max(1, CurrentRaid.FoundEvidence.Count);
            long fineAmount = (long)(2000000 * severity * penaltyScale);
            long bribeAmount = (long)(1200000 * severity * penaltyScale);

            if (action == "bribe")
            {
                if (!stats.CanAfford(bribeAmount))
                {
                    CurrentRaid.TriggeredArrestEnding = true;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (true, GameLocalization.T(
                        "Bạn không đủ tiền 'bồi dưỡng' mà còn định hối lộ cán bộ — BỊ CÒNG TAY ĐƯA THẲNG VỀ ĐỒN!",
                        "Not enough cash to bribe an officer — HANDCUFFED AND TAKEN TO THE STATION!"));
                }

                // Bribe succeeds 65% of the time if heat < 80; fails if heat is extreme!
                bool accepted = stats.PoliceHeat < 80 && _rng.NextDouble() < 0.65;
                if (accepted)
                {
                    stats.TrySpend(bribeAmount);
                    CurrentRaid.LastCashPaid = bribeAmount;
                    stats.AddHeat(-10);
                    stats.AddKarma(-12);
                    stats.TimesBribedPolice++;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (false, GameLocalization.T(
                        $"Bạn kín đáo nhét phong bì {SurvivalStats.FormatVnd(bribeAmount)} ('mời mấy anh ly cà phê'). Họ làm lơ bỏ qua lần này!",
                        $"You slipped an envelope of {SurvivalStats.FormatVnd(bribeAmount)} ('coffee money'). They looked the other way this time!"));
                }
                else
                {
                    CurrentRaid.TriggeredArrestEnding = true;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (true, GameLocalization.T(
                        "ĐỤNG CÁN BỘ CỨNG! Trung Úy Hùng quát lớn: 'Anh dám hối lộ người thi hành công vụ à?! Còng tay lại!'",
                        "HONEST OFFICER! Lt. Hung barks: 'Trying to bribe an officer?! Cuff them!'"));
                }
            }

            if (action == "fine")
            {
                if (stats.PoliceHeat >= 75 || (severity >= 2 && stats.PoliceHeat >= 55))
                {
                    CurrentRaid.TriggeredArrestEnding = true;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (true, GameLocalization.T(
                        "Tang vật đường dây quá nghiêm trọng, không thể chỉ phạt hành chính — BỊ KHỞI TỐ TẠM GIAM!",
                        "Too much syndicate evidence for a fine — ARRESTED AND DETAINED!"));
                }

                long emergency = stats.ApplyMandatoryDeduction(fineAmount);
                CurrentRaid.LastCashPaid = fineAmount;
                stats.AddHeat(-12);
                stats.AddMarketShare(-6);

                // Confiscate actually discovered contraband!
                if (underworld != null)
                {
                    if (CurrentRaid.FoundEvidence.Contains(ContrabandKind.SwappedTicket))
                        underworld.StolenTicketsWaitingWash.Clear();
                    if (CurrentRaid.FoundEvidence.Contains(ContrabandKind.LoDeNotebook))
                    {
                        foreach (var b in underworld.ActiveLoDeBets.Where(x => !x.Settled && x.DayPlaced == stats.CurrentDay))
                        {
                            b.Settled = true;
                            b.WasSoakedInRaid = true;
                            b.PlayerNetDelta = 0;
                        }
                    }
                }

                CurrentRaid.Resolved = true;
                CurrentRaid.IsActive = false;
                string debtNote = emergency > 0
                    ? GameLocalization.T($" (Vay nóng Anh Hai {SurvivalStats.FormatVnd(emergency)}!)", $" (Loan shark +{SurvivalStats.FormatVnd(emergency)}!)")
                    : "";
                return (false, GameLocalization.T(
                    $"Bạn nộp phạt {SurvivalStats.FormatVnd(fineAmount)} và bị tịch thu tang vật.{debtNote}",
                    $"Paid {SurvivalStats.FormatVnd(fineAmount)} fine; contraband confiscated.{debtNote}"));
            }

            CurrentRaid.TriggeredArrestEnding = true;
            CurrentRaid.Resolved = true;
            CurrentRaid.IsActive = false;
            return (true, GameLocalization.T(
                "Bạn buông xuôi ký biên bản nhận tội và theo vỏ lãi Công An rời bến sông...",
                "You signed the confession and boarded the police riverboat..."));
        }

        public static string FormatContraband(ContrabandKind kind)
        {
            switch (kind)
            {
                case ContrabandKind.LoDeNotebook: return GameLocalization.T("Sổ Ghi Lô Đề", "Underground Betting Ledger");
                case ContrabandKind.CounterfeitKit: return GameLocalization.T("Bộ Dao Lam Chế Vé Giả", "Razor Forgery Kit");
                case ContrabandKind.SwappedTicket: return GameLocalization.T("Vé Số Tráo Của Khách", "Swapped Winning Ticket");
                default: return GameLocalization.T("Tang vật", "Contraband");
            }
        }
    }
}
