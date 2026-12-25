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
            if (stats.PoliceHeat < 28) return false;
            if (stats.PoliceHeat >= 75) return true;
            double chance = (stats.PoliceHeat - 20) / 100.0 + (hasContraband ? 0.15 : 0.0);
            return _rng.NextDouble() < chance;
        }

        public PoliceRaidState StartRaid(SurvivalStats stats, UnderworldEngine underworld, bool hasEarlyWarning, float extraHideSeconds = 0f)
        {
            float baseTime = hasEarlyWarning ? 8.0f : 4.5f;
            float ascPenalty = stats.AscensionLevel * 0.35f;
            var raid = new PoliceRaidState
            {
                IsActive = true,
                InPanicHidePhase = true,
                HideTimeRemaining = Math.Max(2.5f, baseTime + extraHideSeconds - ascPenalty),
                InspectorLine = hasEarlyWarning
                    ? "Thằng Tí đạp xe hét lớn: 'CHỦ QUẦY ƠI! VỎ LÃI CÔNG AN ĐANG CẬP BẾN!!' — Giấu tang vật ngay!"
                    : "TIẾNG CÒI HÚ SÁT BẾN ĐÒ! Trung Úy Hùng bước lên cầu gỗ — CHỈ CÒN VÀI GIÂY ĐỂ GIẤU ĐỒ!"
            };

            if (stats.UnlockedLoDe || underworld.ActiveLoDeBets.Count > 0)
                raid.ContrabandLocations[ContrabandKind.LoDeNotebook] = HidingSpot.Exposed;
            if (stats.UnlockedCounterfeit)
                raid.ContrabandLocations[ContrabandKind.CounterfeitKit] = HidingSpot.Exposed;
            if (stats.TimesSwappedTickets > 0 && underworld.StolenTicketsWaitingWash.Count > 0)
                raid.ContrabandLocations[ContrabandKind.SwappedTicket] = HidingSpot.Exposed;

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

        public (bool cleanPass, string inspectionReport) RunInspection(SurvivalStats stats)
        {
            CurrentRaid.InPanicHidePhase = false;
            CurrentRaid.FoundEvidence.Clear();

            // Police ALWAYS find Exposed items!
            // HiddenDrawer has a 25% chance to be checked unless player bought secret_lock upgrade!
            bool hasSecretLock = stats.HasUpgrade("secret_lock");
            foreach (var kv in CurrentRaid.ContrabandLocations)
            {
                if (kv.Value == HidingSpot.Exposed)
                {
                    CurrentRaid.FoundEvidence.Add(kv.Key);
                }
                else if (kv.Value == HidingSpot.HiddenDrawer && !hasSecretLock && _rng.NextDouble() < 0.25)
                {
                    CurrentRaid.FoundEvidence.Add(kv.Key);
                }
                else if (kv.Value == HidingSpot.BehindAltar && stats.PoliceHeat >= 85 && _rng.NextDouble() < 0.20)
                {
                    CurrentRaid.FoundEvidence.Add(kv.Key);
                }
                // WaterBucket destroys paper LoDe evidence safely!
            }

            if (CurrentRaid.FoundEvidence.Count == 0)
            {
                CurrentRaid.Resolved = true;
                CurrentRaid.IsActive = false;
                stats.AddHeat(-18); // Cleared suspicion!
                CurrentRaid.InspectorLine = "Trung Úy Hùng đảo mắt quanh quầy rồi gật đầu: 'Tạm thời chưa thấy sai phạm. Làm ăn đàng hoàng nghe chưa!'";
                return (true, CurrentRaid.InspectorLine);
            }

            string itemsStr = string.Join(", ", CurrentRaid.FoundEvidence.Select(FormatContraband));
            CurrentRaid.InspectorLine = $"PHÁT HIỆN TANG VẬT ({itemsStr})! Trung Úy Hùng đập bàn: 'Anh giải thích sao về mấy thứ này?!'";
            return (false, CurrentRaid.InspectorLine);
        }

        public (bool arrested, string outcome) ResolveCaughtRaid(string action, SurvivalStats stats, float penaltyScale = 1.0f)
        {
            // action: "bribe", "fine", "surrender"
            int severity = CurrentRaid.FoundEvidence.Count;
            long fineAmount = (long)(1500000 * severity * penaltyScale);
            long bribeAmount = (long)(1000000 * severity * penaltyScale);

            if (action == "bribe")
            {
                if (stats.Money < bribeAmount)
                {
                    CurrentRaid.TriggeredArrestEnding = true;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (true, "Bạn không đủ tiền 'bồi dưỡng' mà còn định hối lộ cán bộ — BỊ CÒNG TAY ĐƯA THẲNG VỀ ĐỒN!");
                }

                // Bribe succeeds 65% of the time if heat < 85; fails if heat is extreme!
                bool accepted = stats.PoliceHeat < 85 && _rng.NextDouble() < 0.70;
                if (accepted)
                {
                    stats.AddMoney(-bribeAmount);
                    stats.AddHeat(-12);
                    stats.AddKarma(-12);
                    stats.TimesBribedPolice++;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (false, $"Bạn kín đáo nhét phong bì {SurvivalStats.FormatVnd(bribeAmount)} ('mời mấy anh ly cà phê'). Họ làm lơ bỏ qua lần này!");
                }
                else
                {
                    CurrentRaid.TriggeredArrestEnding = true;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (true, "ĐỤNG CÁN BỘ CỨNG! Trung Úy Hùng quát lớn: 'Anh dám hối lộ người thi hành công vụ à?! Còng tay lại!'");
                }
            }

            if (action == "fine")
            {
                if (severity >= 2 && stats.PoliceHeat >= 75)
                {
                    CurrentRaid.TriggeredArrestEnding = true;
                    CurrentRaid.Resolved = true;
                    CurrentRaid.IsActive = false;
                    return (true, "Tang vật đường dây quá nghiêm trọng, không thể chỉ phạt hành chính — BỊ KHỞI TỐ TẠM GIAM!");
                }

                stats.AddMoney(-Math.Min(stats.Money, fineAmount));
                stats.AddHeat(-15);
                CurrentRaid.Resolved = true;
                CurrentRaid.IsActive = false;
                return (false, $"Bạn cúi đầu nộp phạt hành chính {SurvivalStats.FormatVnd(fineAmount)} và bị tịch thu tang vật.");
            }

            CurrentRaid.TriggeredArrestEnding = true;
            CurrentRaid.Resolved = true;
            CurrentRaid.IsActive = false;
            return (true, "Bạn buông xuôi ký biên bản nhận tội và theo vỏ lãi Công An rời bến sông...");
        }

        public static string FormatContraband(ContrabandKind kind)
        {
            switch (kind)
            {
                case ContrabandKind.LoDeNotebook: return "Sổ Ghi Lô Đề";
                case ContrabandKind.CounterfeitKit: return "Bộ Dao Lam Chế Vé Giả";
                case ContrabandKind.SwappedTicket: return "Vé Số Tráo Của Khách";
                default: return "Tang vật";
            }
        }
    }
}
