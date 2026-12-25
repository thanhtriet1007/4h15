using System;
using System.Collections.Generic;
using System.Linq;

namespace Game4h15.Domain
{
    public enum RelicArchetype
    {
        Dreamer = 0,     // Thầy Giải Mộng Chính Trực
        LoDeSyndicate = 1,// Thư Ký Đề Miền Tây
        Forger = 2,      // Bậc Thầy Dao Lam
        Occult = 3,      // Quỷ Bến Sông (Lộc Âm)
        Grifter = 4      // Cò Lừa & Săn Gian Thương
    }

    [Serializable]
    public class RelicDefinition
    {
        public string Id;
        public string Name;
        public RelicArchetype Archetype;
        public string TagVietnamese;
        public string MechanicalEffect;
        public string FlavorLine;

        public RelicDefinition(string id, string name, RelicArchetype arch, string tag, string effect, string flavor)
        {
            Id = id;
            Name = name;
            Archetype = arch;
            TagVietnamese = tag;
            MechanicalEffect = effect;
            FlavorLine = flavor;
        }
    }

    /// <summary>
    /// Roguelite "Vía Quán / Bùa Nghề" Synergy System (max 5 active relics per run, drafted Pick 1 of 3 every 3 days).
    /// Every relic bends a concrete gameplay rule — zero filler stat bloat.
    /// </summary>
    public class RelicSynergyEngine
    {
        public const int MaxEquippedRelics = 5;

        public static readonly List<RelicDefinition> Catalog = new List<RelicDefinition>
        {
            new RelicDefinition("ancient_dream_book", "Sổ Mơ Đời Cố", RelicArchetype.Dreamer, "Giải Mộng",
                "Giải trúng Sổ Mơ x2.5 tiền bo; tự đánh dấu số đuôi hợp vía ngay trên tủ kính.",
                "Cuốn sổ chép tay mực tím từ thời ông cố, mép giấy thơm mùi giấy dó."),
            new RelicDefinition("bienhoa_altar", "Tượng Ông Địa Gốm Biên Hòa", RelicArchetype.Dreamer, "Giải Mộng",
                "Tăng mạnh tỷ lệ Tàn Nhang Cuốn Tròn; khi ôm vé ế lúc Đại Cát, Giải Tám tự nâng lên Giải Bảy (200k).",
                "Nụ cười hiền hậu ánh men xanh lục bảo, dân chợ nổi đi ngang ai cũng chắp tay."),
            new RelicDefinition("generous_tea_pot", "Ấm Trà Đá Nghĩa Tình", RelicArchetype.Dreamer, "Giải Mộng",
                "Khách say quậy quầy tự nguôi giận miễn phí; mỗi sáng +3 Uy Tín bến đò.",
                "Bình trà đá miễn phí đặt góc quầy, giữ chân cả đám xe ôm lẫn thương lái."),

            new RelicDefinition("double_bottom_ledger", "Sổ Đề Hai Đáy", RelicArchetype.LoDeSyndicate, "Thư Ký Đề",
                "Tự động đẩy 50% rủi ro bể hụi lô đề lên Anh Hai Bến Phà (chia lại 25% tiền thắng để khỏi cháy túi).",
                "Trên mặt là sổ ghi nợ trà đá, lật miếng bìa carton dưới đáy mới ra phơi bao lô."),
            new RelicDefinition("river_backdoor", "Cửa Hậu Ven Sông", RelicArchetype.LoDeSyndicate, "Thư Ký Đề",
                "Cộng thêm +3.5 giây giấu tang vật khi vỏ lãi Công An xã ập vô kiểm tra.",
                "Tấm ván sàn đóng hờ ngay chân bàn — đẩy một cái là sổ sách rớt thẳng xuống sông."),
            new RelicDefinition("five_element_charm", "Bùa Ngũ Hành Hộ Thân", RelicArchetype.LoDeSyndicate, "Thư Ký Đề",
                "Giảm 50% tiền phạt hành chính & tiền đút lót nếu lỡ bị lộ tang vật.",
                "Lá bùa giấy vàng gấp tam giác kẹt trong bóp da, giúp qua nhiều cơn sóng gió."),

            new RelicDefinition("japanese_razor", "Lưỡi Dao Lam Nhật", RelicArchetype.Forger, "Dao Lam",
                "Vùng xanh mini-game cạo/ghép vé giả rộng gấp đôi & mở chế vé Giải Ba (chia 2.5 tr).",
                "Thép mỏng như cánh chuồn chuồn, lướt qua mặt giấy không để lại một sợi xơ."),
            new RelicDefinition("charity_front", "Vỏ Bọc Từ Thiện", RelicArchetype.Forger, "Dao Lam",
                "Mỗi lần trả thật vé trúng nhỏ hoặc giúp người bán dạo sẽ tự tẩy sạch -6 Heat Công An.",
                "Treo tấm bảng 'Ủng hộ xuồng đò nghèo' ngay trước sạp — cán bộ nhìn vô cũng mềm lòng."),
            new RelicDefinition("alluvial_stamp", "Con Dấu Phù Sa", RelicArchetype.Forger, "Dao Lam",
                "Vé ế trả về Tổng đại lý lúc 15:45 được hoàn thêm 2.000đ/tờ phí giữ cọc; bán vé đúng đài x1.4 lời.",
                "Con dấu gỗ khắc tay uy tín lâu năm với nhà xe giao vé liên tỉnh."),

            new RelicDefinition("ancient_censer", "Lư Hương Đá Cổ", RelicArchetype.Occult, "Lộc Âm",
                "Cứ mỗi -20 Karma, tỷ lệ vé ế bạn ôm trúng Giải Sáu (400k) tăng thêm +18% (tối đa +72%).",
                "Khói nhang từ lư đá này không bay lên trời mà cứ là là sát mặt sông."),
            new RelicDefinition("antique_oil_lamp", "Đèn Dầu Hột Vịt Cổ", RelicArchetype.Occult, "Lộc Âm",
                "Miễn nhiễm tối mù khi Cúp Điện Chiều Mưa & tự phát hiện Tiền Âm Phủ không cần bật UV.",
                "Ngọn bấc nhỏ cháy xanh lè khi có gió lạnh thổi ngược từ bãi bần."),
            new RelicDefinition("ghost_pact_beads", "Chuỗi Hạt Trầm Âm", RelicArchetype.Occult, "Lộc Âm",
                "Giới hạn Giao Kèo Lộc Âm tăng từ 3 lên 4 lần trước khi mất vía; giảm nửa Karma mất khi nhận Lộc Âm.",
                "Tràng hạt 18 viên đen nhánh vớt được dưới chân cầu gỗ cũ."),

            new RelicDefinition("triple_loupe", "Kính Lúp Đồng Ba Tầng", RelicArchetype.Grifter, "Cò Bến Phà",
                "Tự báo lỗi vé giả & phát hiện ngay tờ Tiền Giả 500k mà không cần dò thủ công.",
                "Kính lúp thợ kim hoàn cũ của tiệm vàng Chợ Lớn truyền lại."),
            new RelicDefinition("silver_tongue", "Miệng Lưỡi Cò Bến Phà", RelicArchetype.Grifter, "Cò Bến Phà",
                "Thanh kiên nhẫn khi Mặc Cả (cầm nhẫn, Út Mập, Lão Bảy) tăng +35%, ép giá lời hơn hẳn.",
                "Nói ngọt như mía lùi, dụ khách gật đầu trước khi kịp đếm tiền."),
            new RelicDefinition("quick_hands", "Tay Nhanh Hơn Mắt", RelicArchetype.Grifter, "Cò Bến Phà",
                "Cộng +1.5 giây phản xạ trong mini-game Tráo Vé Ông Tư & Chụp Tay Kẻ Trộm Dàn Cảnh.",
                "Xào xấp vé trăm tờ một tay không rớt một mép giấy.")
        };

        private readonly Random _rng;
        public List<string> ActiveRelicIds { get; private set; } = new List<string>();
        public List<RelicDefinition> PendingDraftChoices { get; private set; } = new List<RelicDefinition>();

        public RelicSynergyEngine(int seed = 415)
        {
            _rng = new Random(seed + 71);
        }

        public static RelicDefinition GetById(string id) => Catalog.FirstOrDefault(r => r.Id == id);
        public bool Has(string id) => ActiveRelicIds.Contains(id);
        public bool HasPendingDraft => PendingDraftChoices != null && PendingDraftChoices.Count > 0;

        public void ResetForNewRun()
        {
            ActiveRelicIds.Clear();
            PendingDraftChoices.Clear();
        }

        public void RestoreActive(IEnumerable<string> ids)
        {
            ActiveRelicIds = ids != null ? new List<string>(ids.Distinct().Take(MaxEquippedRelics)) : new List<string>();
            PendingDraftChoices.Clear();
        }

        public List<RelicDefinition> RollDraftOffer()
        {
            PendingDraftChoices.Clear();
            if (ActiveRelicIds.Count >= MaxEquippedRelics) return PendingDraftChoices;

            var pool = Catalog.Where(r => !ActiveRelicIds.Contains(r.Id)).ToList();
            // Ensure variety across archetypes so every draft feels like a real strategic build choice!
            var grouped = pool.GroupBy(r => r.Archetype).OrderBy(_ => _rng.Next()).ToList();
            foreach (var grp in grouped)
            {
                var list = grp.ToList();
                PendingDraftChoices.Add(list[_rng.Next(list.Count)]);
                if (PendingDraftChoices.Count >= 3) break;
            }
            return PendingDraftChoices;
        }

        public bool PickDraftRelic(string relicId, out RelicDefinition picked)
        {
            picked = PendingDraftChoices.FirstOrDefault(r => r.Id == relicId);
            if (picked == null || ActiveRelicIds.Count >= MaxEquippedRelics) return false;
            ActiveRelicIds.Add(picked.Id);
            PendingDraftChoices.Clear();
            return true;
        }

        public void SkipDraft() => PendingDraftChoices.Clear();

        // --- COMPOSABLE GAMEPLAY RULE MODIFIERS ---
        public float GetDreamTipMultiplier() => Has("ancient_dream_book") ? 2.5f : 1.0f;
        public float GetStationProfitMultiplier() => Has("alluvial_stamp") ? 1.4f : 1.0f;
        public float GetExtraRaidHideSeconds() => Has("river_backdoor") ? 3.5f : 0f;
        public float GetPolicePenaltyScale() => Has("five_element_charm") ? 0.5f : 1.0f;
        public float GetCounterfeitGreenZoneScale() => Has("japanese_razor") ? 1.85f : 1.0f;
        public float GetReactionBonusSeconds() => Has("quick_hands") ? 1.5f : 0f;
        public int GetHagglePatienceBonus() => Has("silver_tongue") ? 35 : 0;
        public float GetLoDeHedgeRatio() => Has("double_bottom_ledger") ? 0.5f : 0f;
        public int GetMaxOccultPactsBeforeCurse() => Has("ghost_pact_beads") ? 4 : 3;
        public bool NegatesPowerOutage() => Has("antique_oil_lamp");
        public bool AutoDetectsCounterfeitAndFakeBill() => Has("triple_loupe");

        public double GetOccultHeldWinChance(int karma)
        {
            if (!Has("ancient_censer") || karma >= 0) return 0.0;
            int steps = Math.Min(4, Math.Abs(karma) / 20);
            return steps * 0.18;
        }
    }
}
