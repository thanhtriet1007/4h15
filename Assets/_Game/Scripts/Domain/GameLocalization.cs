#pragma warning disable UAL0010, UAL0013 // Pure C# Domain assembly (noEngineReferences: true); dictionaries are immutable, Current is synced on boot.
using System;
using System.Collections.Generic;

namespace Game4h15.Domain
{
    public enum GameLanguage
    {
        Vietnamese = 0,
        English = 1
    }

    /// <summary>
    /// Centralized zero-dependency Bilingual Localization Layer (Vietnamese / English).
    /// Keeps all Domain logic pure C# and lets players switch live between VI and EN
    /// on the Title Screen or Pause Menu with zero scene reload.
    /// </summary>
    public static class GameLocalization
    {
        public static GameLanguage Current { get; private set; } = GameLanguage.Vietnamese;
        public static bool IsEnglish => Current == GameLanguage.English;
        public static string LanguageCode => IsEnglish ? "en" : "vi";

        public static void SetLanguage(GameLanguage lang)
        {
            Current = lang;
        }

        public static void SetLanguageCode(string code)
        {
            Current = string.Equals(code, "en", StringComparison.OrdinalIgnoreCase)
                ? GameLanguage.English
                : GameLanguage.Vietnamese;
        }

        public static void Toggle()
        {
            Current = IsEnglish ? GameLanguage.Vietnamese : GameLanguage.English;
        }

        public static string T(string vi, string en) => IsEnglish ? en : vi;

        public static string FormatVnd(long amount)
        {
            if (!IsEnglish)
            {
                string sign = amount < 0 ? "-" : "";
                long abs = Math.Abs(amount);
                if (abs >= 1000000000) return $"{sign}{abs / 1000000000.0:0.##} tỷ";
                if (abs >= 1000000) return $"{sign}{abs / 1000000.0:0.##} tr";
                return $"{sign}{abs:N0} đ";
            }
            else
            {
                string sign = amount < 0 ? "-" : "";
                long abs = Math.Abs(amount);
                if (abs >= 1000000000) return $"{sign}{abs / 1000000000.0:0.##}B VND";
                if (abs >= 1000000) return $"{sign}{abs / 1000000.0:0.##}M VND";
                return $"{sign}{abs:N0} VND";
            }
        }

        public static string ElementLabel(string viElement)
        {
            if (!IsEnglish) return viElement;
            switch (viElement)
            {
                case "Kim": return "Metal";
                case "Mộc": return "Wood";
                case "Thủy": return "Water";
                case "Hỏa": return "Fire";
                case "Thổ": return "Earth";
                default: return viElement;
            }
        }

        public static string StationName(string code, string viName)
        {
            if (!IsEnglish) return viName;
            switch (code)
            {
                case "TD": return "Tay Do";
                case "SH": return "Pink Lotus";
                case "XD": return "Coconut Isle";
                case "MD": return "Mangrove Cape";
                case "CL": return "Nine Dragons";
                case "TS": return "Seven Peaks";
                default: return viName;
            }
        }

        public static string DayOfWeek(int day)
        {
            string[] vi = { "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy", "Chủ Nhật" };
            string[] en = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            int idx = (Math.Max(1, day) - 1) % 7;
            return IsEnglish ? en[idx] : vi[idx];
        }

        public static string PrizeName(string viPrize)
        {
            if (!IsEnglish || string.IsNullOrEmpty(viPrize)) return viPrize;
            if (viPrize.Contains("Đặc Biệt")) return "Grand Jackpot";
            if (viPrize.Contains("Nhất")) return "1st Prize";
            if (viPrize.Contains("Nhì")) return "2nd Prize";
            if (viPrize.Contains("Ba")) return "3rd Prize";
            if (viPrize.Contains("Tư")) return "4th Prize";
            if (viPrize.Contains("Năm")) return "5th Prize";
            if (viPrize.Contains("Sáu")) return "6th Prize";
            if (viPrize.Contains("Bảy") && viPrize.Contains("Ông Địa")) return "7th Prize (Altar Blessing!)";
            if (viPrize.Contains("Bảy") && viPrize.Contains("Lư Hương")) return "7th Prize (Censer Curse)";
            if (viPrize.Contains("Bảy")) return "7th Prize";
            if (viPrize.Contains("Tám")) return "8th Prize";
            if (viPrize.Contains("Trật")) return "No Match";
            return viPrize;
        }

        public static (string name, string desc) GetUpgradeLocalized(ShopUpgradeInfo u)
        {
            if (!IsEnglish || u == null) return (u?.Name ?? "", u?.Description ?? "");
            switch (u.Id)
            {
                case "uv_lamp": return ("UV Flashlight", "Unlocks the UV Lamp to inspect authentic lotus watermarks, 500k bills & Ghost Money.");
                case "iced_tea_jug": return ("Free Iced Tea Jug", "Keeps ferry regulars coming back — attracts extra customers & boosts Market Share daily.");
                case "secret_lock": return ("Hidden Drawer Lock", "Conceals your underground ledger & razor kit cleanly during surprise police raids.");
                case "ceramic_altar": return ("Bien Hoa Ceramic Altar", "Boosts Lucky Curled Incense omens, improves 15:45 clues, and calms the riverbank.");
                case "sharp_razor": return ("Precision Razor & Glue Kit", "Cleaner ink scraping & tighter digit alignment when forging with Old Bay.");
                case "glass_cabinet": return ("Expanded Glass Display", "Clips more lucky dream tickets every morning and increases retail profit per ticket.");
                default: return (u.Name, u.Description);
            }
        }

        public static (string name, string tag, string effect, string flavor) GetRelicLocalized(RelicDefinition r)
        {
            if (!IsEnglish || r == null) return (r?.Name ?? "", r?.TagVietnamese ?? "", r?.MechanicalEffect ?? "", r?.FlavorLine ?? "");
            switch (r.Id)
            {
                case "ancient_dream_book": return ("Heirloom Dream Book", "Dreamer", "Auto-opens the matching Dream Book page in customer cues & greatly boosts dream tips.", "Hand-copied in violet ink by your great-grandfather on Mulberry paper.");
                case "bienhoa_altar": return ("Jade Earth-God Statue", "Dreamer", "Greatly boosts Lucky Incense omens; lucky 8th Prize held tickets upgrade to 7th Prize.", "Emerald-glazed smile that every passing floating-market boat bows to.");
                case "generous_tea_pot": return ("Kindred Iced-Tea Pot", "Dreamer", "Calms drunk troublemakers for free; your kiosk's goodwill spreads daily.", "Always chilled on the corner counter for ferrymen and fruit peddlers.");
                case "double_bottom_ledger": return ("False-Bottom Ledger", "Syndicate", "Splits half of underground betting payout risk with Big Brother (in exchange for a cut).", "Tea-tab ledger on top; peel the cardboard floor to reveal secret slips.");
                case "river_backdoor": return ("Riverbank Trapdoor", "Syndicate", "Adds extra seconds to hide contraband when police patrol boats arrive.", "A loose floorboard by your foot — one kick drops notebooks straight into the river.");
                case "five_element_charm": return ("Five-Element Talisman", "Syndicate", "Halves police administrative fines and bribe demands if caught.", "Folded yellow temple charm tucked inside a worn leather wallet.");
                case "japanese_razor": return ("Japanese Steel Razor", "Forger", "Less paper tear, wider digit alignment window, and unlocks Tier-3 forgeries.", "Thin as a dragonfly wing — glides across ticket ink without raising a fiber.");
                case "charity_front": return ("Charity Signboard", "Forger", "Paying winners honestly or helping street sellers cools down police suspicion.", "A painted 'Support Poor Ferryboats' banner that softens even stern inspectors.");
                case "alluvial_stamp": return ("Silt-Wood Agency Stamp", "Forger", "Earns a deposit rebate on unsold tickets returned at 15:45; boosts station margins.", "A hand-carved wooden seal trusted by provincial lottery couriers.");
                case "ancient_censer": return ("Ancient Stone Censer", "Occult", "The darker your deeds, the higher the eerie chance your first held ticket hits 7th Prize.", "Smoke from this stone bowl refuses to rise, drifting low over the water.");
                case "antique_oil_lamp": return ("Duck-Egg Oil Lamp", "Occult", "Keeps your stall lit during storm blackouts & instantly reveals Ghost Money and fake bills.", "Its tiny wick burns emerald whenever a cold wind blows upstream.");
                case "ghost_pact_beads": return ("River-Mists Rosary", "Occult", "Endures one extra Occult Pact before losing your soul; softens spirit backlash.", "Eighteen dark wooden beads fished out beneath the old ferry pilings.");
                case "triple_loupe": return ("Triplet Brass Loupe", "Grifter", "Instantly highlights scraped/glued ticket flaws & fake 500k bills on the desk.", "A Cholon goldsmith's vintage loupe passed down through three owners.");
                case "silver_tongue": return ("Ferry Broker's Tongue", "Grifter", "Counter buyers & haggle partners stay patient much longer (+6s counter timer & easier deals).", "Sweet as sugarcane — customers nod before they finish counting.");
                case "quick_hands": return ("Sleight of Hand", "Grifter", "Grants extra reaction time when swapping tickets or catching snatch-thieves.", "Riffles a hundred-ticket stack one-handed without dropping a single slip.");
                default: return (r.Name, r.TagVietnamese, r.MechanicalEffect, r.FlavorLine);
            }
        }

        private static readonly Dictionary<int, (string title, string note)> EnDreams = new Dictionary<int, (string, string)>
        {
            { 1, ("Earth God smiling warmly", "Big fortune arriving; pairs best with Tay Do.") },
            { 2, ("God of Wealth knocking", "Cash flowing like the tide; strong for Head/Tail.") },
            { 3, ("Cobra slithering onto a boat", "Watch for schemers, yet small prizes strike often.") },
            { 4, ("Snakehead fish leaping aboard", "Prosperous waterside omen for the stall.") },
            { 5, ("Water hyacinths filling the river", "High tide brings luck from distant travelers.") },
            { 6, ("Monkey bridge snapping over canal", "Ominous on paper, yet reverses into bold wins.") },
            { 7, ("Monsoon rain pounding tin roofs", "Cooling blessing from above; favors Mangrove Cape.") },
            { 8, ("Sampan capsizing mid-stream", "Guard your cash; avoid holding too many unsold tickets.") },
            { 9, ("Yellow dog barking at the gate", "Protects wealth and warns of sneaky thieves.") },
            { 10, ("Tabby cat jumping onto the altar", "Restless spirits stir near the full moon.") },
            { 11, ("Ripe bunch of Siamese bananas", "Offer bananas at the altar for good fortune.") },
            { 12, ("Coconut dropping on your head", "Unmistakable sign of Coconut Isle station.") },
            { 13, ("Crocodile surfacing by the pier", "Hidden danger — watch out for undercover cops!") },
            { 14, ("Late grandmother giving advice", "Ancestral blessing; light incense with respect.") },
            { 15, ("Riverboat wedding procession", "Joyous news ahead; draws lively crowds to your stall.") },
            { 16, ("Thatched hut catching fire", "Blazing hot — beware burning out on big side-bets.") },
            { 17, ("White egrets soaring over paddies", "Peaceful luck for gentle everyday buyers.") },
            { 18, ("Frogs croaking after the rain", "Flood season brings steady small payouts.") },
            { 19, ("Water buffalo plowing through mud", "Slow and steady wins; avoid shady shortcuts.") },
            { 20, ("Night moth resting on altar lamp", "Heavy spirit energy — the Ghost Boat may dock tonight.") },
            { 21, ("Finding a gold ring in the silt", "Lucky 68 — beloved by every ferry regular.") },
            { 22, ("Shaking gourd-crab-fish dice", "Gambling fever rises; underground bettors incoming.") },
            { 23, ("Banknotes fluttering from the sky", "Easy come, easy go — check closely for Ghost Money.") },
            { 24, ("Front tooth falling out bleeding", "Financial loss omen if you cut corners.") },
            { 25, ("Coucal bird calling at high tide", "Signals a big spender docking soon.") },
            { 26, ("Incense ash curling into a ring", "Auspicious! Holding an unsold ticket may pay off.") },
            { 27, ("Golden turtle climbing the bank", "Longevity & stability; strongly tied to Nine Dragons.") },
            { 28, ("Monkey climbing a riverside mangrove", "Trickster ahead — inspect tickets closely!") },
            { 29, ("Cargo barge blasting its horn", "Major shakeup — watch for police or gang visits.") },
            { 30, ("Lotus blooming under full moon", "Purifies bad karma; signature of Pink Lotus station.") }
        };

        public static (string title, string note) GetDreamLocalized(DreamEntry e)
        {
            if (!IsEnglish || e == null) return (e?.Title ?? "", e?.FolkloreNote ?? "");
            return EnDreams.TryGetValue(e.Id, out var pair) ? pair : (e.Title, e.FolkloreNote);
        }

        private static readonly Dictionary<string, (string name, string badge, string dialogue, string subHint, string goodReact, string badReact, string goodNews, string badNews)> EnCameos =
            new Dictionary<string, (string, string, string, string, string, string, string, string)>
        {
            { "cameo_toc_truong", ("River Tribe Chief", "Late-Night Streamer",
                "Hey stall boss! Just wrapped my late-night stream and cruised down to the Mekong. Pick me <b>2 tickets</b> ending in <b>[89]</b> — I'll shout out your kiosk live tonight!",
                "<i>Red-LED headset, jar of beef jerky — lays down 200k VND.</i>",
                "Tribe Chief laughs with a thumbs-up: 'Legit stall! Telling the whole tribe to drop by!'",
                "Tribe Chief frowns: 'Wrong numbers and sloppy change? Gonna warn chat about this!'",
                "Viral clip 'River Tribe Chief reviews 4h15 Lottery Stall' trends #1 — crowds pack your pier!",
                "Chat buzzes after River Tribe Chief mentions getting wrong change at 4h15 Stall!") },
            { "cameo_hoa_khoi_live", ("Ring-Light Queen", "Live-Sale Champion",
                "Hey fam! Filming a floating-market lucky-ticket challenge! Grab me <b>3 tickets</b> ending in <b>[02]</b> fast — nail it and I'll drop a ten-pack of iced tea!",
                "<i>Glowing LED ring light & iced matcha — places 200k VND.</i>",
                "Ring-Light Queen claps: 'Ten out of ten, zero notes! Best lottery stall on the ferry pier!'",
                "Ring-Light Queen clicks off her ring light: 'Ooh wrong tail, sorry fam, honest review time!'",
                "Video 'Locking in 3 lucky tickets at 4h15 Ferry Stall' hits 1M views — Auntie Sau turns pale!",
                "Viewers debate Ring-Light Queen's lukewarm review of 4h15 Stall's counter service!") },
            { "cameo_nu_game_thu", ("Cat-Ear Pro Gamer", "Cast-Iron Pan Ace",
                "Yo boss! Just finished ranked and took the squad to the river orchards. Hunt me down <b>2 tickets</b> ending in <b>[00]</b> for final-circle luck!",
                "<i>Pink cat-ear headset & pan charm — 100k VND.</i>",
                "Cat-Ear Pro beams: 'Absolute clutch! Bringing the whole squad by boat next weekend!'",
                "Cat-Ear Pro pouts: 'Aww you missed [00] — knocked out before the final circle!'",
                "Local gamers flock to take photos at 4h15 Stall after Cat-Ear Pro's rave post!",
                "Side note: Cat-Ear Pro jokes about getting the wrong ticket at the ferry pier.") },
            { "cameo_dua_vang", ("Uncle Golden Chopsticks", "Orchard Cue Master",
                "Evening, friend! Just played a few exhibition racks in town. Pull me <b>2 tickets</b> ending in <b>[11]</b> straight as bamboo chopsticks — if it hits, tea's on me!",
                "<i>Low cap, dark shades, twin bamboo chopsticks — 100k VND.</i>",
                "Golden Chopsticks nods sharply: 'Dead-center bank shot! Smooth hands, boss!'",
                "Golden Chopsticks shakes his head: 'Miscued that one, pal — off-line!'",
                "The town billiards club drops by 4h15 Stall after Golden Chopsticks praises your precision!",
                "Golden Chopsticks mentions a slight counter slip-up to the town billiards crew.") },
            { "cameo_ong_hoang_nhac", ("King of Sequins", "Spotlight Crooner",
                "Darling, a river breeze without a little glamour is a crime! Pick me <b>3 dazzling tickets</b> ending in <b>[99]</b> — after tonight's fair show I'll treat the whole village!",
                "<i>Silver hair streak, sequined blazer & scarf — 200k VND.</i>",
                "King of Sequins twirls his scarf: 'Bravo! Small stall, grand star quality — keep a little coffee tip!'",
                "King of Sequins adjusts his collar: 'Off-beat counting, dear — stay on rhythm!'",
                "Village fair cheers explode as King of Sequins shouts out 4h15 Stall on stage!",
                "Fairgoers whisper that King of Sequins found the pier stall a bit flustered.") },
            { "cameo_anh_ba_ca_si", ("Brother Three Folk Singer", "Beloved Crooner",
                "Greetings, dear river family! Visiting the folks and hoping for <b>2 tickets</b> ending in <b>[68]</b> for prosperity — please pick kindly, I love you all!",
                "<i>Crisp white shirt, silver vest, polite clasped hands — 100k VND.</i>",
                "Brother Three bows deeply: 'So thoughtful! May your honest stall prosper forever!'",
                "Brother Three smiles gently: 'You must be tired, friend — take care next time for the folks!'",
                "Brother Three donates charity rice right outside 4h15 Stall — street sellers beam with joy!",
                "Neighbors mention the stall owner seemed distracted during Brother Three's visit.") },
            { "cameo_mua_quat", ("Young Master Fan-Dance", "Bridge-Side Showman",
                "Whoa, this pier is vibing! Drop the beat and hand me <b>2 tickets</b> ending in <b>[93]</b> — if I hit at 4:15 I'm throwing a full fan-dance right on the dock!",
                "<i>Classic mullet, burgundy-gold jacket, waving hands — 100k VND.</i>",
                "Young Master nails a smooth fan-spin: 'Unreal speed! This stall runs the whole river!'",
                "Young Master freezes mid-spin: 'Hey, missed [93]! Killed the whole groove!'",
                "Local youths go viral doing a victory fan-dance outside 4h15 Stall!",
                "Bridge-side youths tease that 4h15 Stall fumbled Young Master's lucky [93].") },
            { "cameo_thay_dao_ly", ("Master Rose-Wisdom", "Viral Life Coach",
                "In this life, hard work pays the bills... yet at 4:15 PM you still need <b>2 tickets</b> ending in <b>[86]</b> for fortune! Pick sharp for Master!",
                "<i>Floral shirt, chunky gold chain, red rose lapel — 100k VND.</i>",
                "Master nods holding his rose: 'You work right, you earn right! Future Tier-1 agency right here!'",
                "Master frowns sternly: 'Sloppy work earns only lectures, my friend!'",
                "Master Rose-Wisdom's quote '4:15 fortune belongs to honest stalls' goes viral across the market!",
                "Master Rose-Wisdom films a riverbank sermon about unfocused cash counting.") },
            { "cameo_hai_vung_cao", ("Highland Brother Two", "Food Vlog Explorer",
                "Hello Mekong friends! Came down from the northern hills to film grilled snakehead fish — let's test North-South luck with <b>2 tickets</b> ending in <b>[24]</b>!",
                "<i>Olive utility vest & handheld phone gimbal — offers 100k VND.</i>",
                "Highland Brother pans his gimbal: 'Phenomenal! Mekong hospitality is unmatched — have some smoked jerky!'",
                "Highland Brother laughs awkwardly and lowers the camera: 'Oops wrong tail — funny travel memory!'",
                "Food vlog 'Mekong Ferry Bites & Friendly 4h15 Stall' brings waves of tourists!",
                "Travel vlog viewers note a small ticket mix-up at the ferry stall.") },
            { "cameo_thoat_bay_bien_gioi", ("Swimmer Tu Returning Home", "Border-Scam Survivor",
                "Thank heaven I'm back on home soil... Almost got trapped in a fake 'easy high-pay job' across the border and swam home. Sell me <b>1 ticket</b> ending in <b>[49]</b> to wash away bad luck!",
                "<i>Mud-speckled shirt, relieved eyes — holds a crumpled 50k bill.</i>",
                "Tu thanks you & tips off patrol — fake 500k scammers cleared for 2 days!",
                "Tu sighs softly: 'Even back home people mix up my change... I'll report the scammers and head to Mom's.'",
                "Heartwarming tale of Swimmer Tu escaping a border job scam & receiving kindness at 4h15 drives counterfeit gangs off the pier!",
                "Villagers feel sorry hearing Swimmer Tu was miscounted right after making it home.") },
            { "cameo_so_muoi_soc_xanh", ("Number Ten Sky-Stripes", "Football Legend",
                "Hello friend! Loving the river scenery — heard 4:15 here feels like a World Cup final. Grab me <b>2 tickets</b> ending in <b>[10]</b> for my jersey number — gracias!",
                "<i>Sky-blue striped #10 jersey & mate gourd cup — lays down 200k VND.</i>",
                "Number Ten smiles tapping his #10 crest: 'Muy bien! Clean as a through-ball — coffee's on me!'",
                "Number Ten shrugs kindly: 'Not [10] this time, amigo — see you in the second leg!'",
                "Photo of Number Ten sipping iced tea at 4h15 Stall sweeps the nation — fans line up for selfies!",
                "Fans groan playfully after hearing the pier stall got starstruck and missed Number Ten's [10]!") },
            { "cameo_so_bay_ao_do", ("Number Seven Water-Only", "Goal-Scoring Machine",
                "Soda aside — drink pure water! Stall boss, hand me <b>2 tickets</b> ending in <b>[07]</b> with peak discipline — if it hits at 4:15 I'm celebrating across the whole river!",
                "<i>Crimson #07 jersey & clear water bottle — places 200k VND.</i>",
                "Number Seven leaps and spins: 'SIUUU!! Pure discipline, pure focus — 4h15 Stall is #1!'",
                "Number Seven shakes his head pointing at his water bottle: 'Need sharper focus to be a champion!'",
                "Clip of Number Seven shouting 'SIUUU!!' on the wooden pier outside 4h15 goes mega-viral!",
                "Number Seven walks off shaking his head over undisciplined counter speed.") },
            { "cameo_du_khach_kinh_tron", ("Round-Glasses Traveler", "Sakura Tourist",
                "Hello! I flew in to photograph the Mekong floating market on vintage film. Heard <b>[39]</b> sounds like 'thank you' AND means Wealth God — please pick me <b>2 tickets</b>!",
                "<i>Straw hat, round gold glasses & film camera — 100k VND.</i>",
                "Traveler snaps a film photo and bows: 'San-kyuu! Thank you so much, this river is magical!'",
                "Traveler adjusts her round glasses: 'Oh... looks like we missed [39], what a pity!'",
                "Photo spread '4:15 Sunset on the Mekong' by Round-Glasses Traveler graces a travel magazine cover!",
                "Travel diary mentions a small ticket mix-up at the riverside lottery booth.") },
            { "cameo_chu_tiem_banh_mi", ("Banh Mi Shop Boss", "Pier Love Counselor",
                "No worries kid — life has misses and jackpots, what matters is living decently! Grab me <b>2 tickets</b> ending in <b>[91]</b> for my bakery crew downtown!",
                "<i>Square glasses, red-white apron & warm baguettes — 100k VND.</i>",
                "Banh Mi Boss slips you a warm loaf: 'Spot on! Run an honest shop like this and regulars never leave!'",
                "Banh Mi Boss pats your shoulder: 'Whoa, slight slip there — breathe and count steady!'",
                "Banh Mi Shop Boss praises 4h15 Stall's honesty on stream — office workers send group orders!",
                "Banh Mi Shop Boss gently mentions an off-count at the ferry stall.") },
            { "cameo_ca_si_tap_ta", ("Pink-Dumbbell Singer", "Gym Vocalist",
                "Hey boss! Just finished my riverside jog — grab me <b>2 balanced tickets</b> ending in <b>[55]</b>! Pick clean or I'm making you lift ten sets with me!",
                "<i>High ponytail, mint zip jacket & pink mini dumbbell — 100k VND.</i>",
                "Pink-Dumbbell Singer grins lifting her dumbbell: 'Fast and light! Loving the energy here!'",
                "Pink-Dumbbell Singer hands on hips: 'Hey, missed twin [55]! Careful or you lose a VIP regular!'",
                "Pink-Dumbbell Singer's post-jog selfie holding 4h15 tickets brings joggers pouring in!",
                "Pink-Dumbbell Singer jokes online about 4h15 Stall missing her lucky twin [55].") }
        };

        public static (string name, string badge, string dialogue, string subHint, string goodReact, string badReact, string goodNews, string badNews)
            GetCameoLocalized(ViralCameoDefinition c)
        {
            if (!IsEnglish || c == null)
                return (c?.DisplayName ?? "", c?.TitleBadge ?? "", c?.OpeningDialogue ?? "", c?.SubHint ?? "",
                        c?.GoodReactionLine ?? "", c?.BadReactionLine ?? "", c?.GoodNewsHeadline ?? "", c?.BadNewsHeadline ?? "");
            return EnCameos.TryGetValue(c.Id, out var v) ? v : (c.DisplayName, c.TitleBadge, c.OpeningDialogue, c.SubHint, c.GoodReactionLine, c.BadReactionLine, c.GoodNewsHeadline, c.BadNewsHeadline);
        }

        public static string SellerName(string id, string viName)
        {
            if (!IsEnglish) return viName;
            switch (id)
            {
                case "coba": return "Auntie Ba (Peddler)";
                case "ti": return "Little Ti (Bicycle)";
                case "chusau": return "Uncle Sau (Boat)";
                default: return viName;
            }
        }

        public static string EndingTitle(EndingType e)
        {
            if (!IsEnglish)
            {
                switch (e)
                {
                    case EndingType.GoodRiverHonor: return "KẾT CỤC 1/8: NGHĨA TÌNH BẾN NƯỚC";
                    case EndingType.UnderworldKingpin: return "KẾT CỤC 2/8: ÔNG TRÙM NGẦM MIỀN TÂY";
                    case EndingType.ArrestedInPrison: return "KẾT CỤC 3/8: BÓC LỊCH TRONG TRẠI";
                    case EndingType.BankruptFleeByBoat: return "KẾT CỤC 4/8: BỂ HỤI BỎ XỨ";
                    case EndingType.OccultGhostKeeper: return "KẾT CỤC 5/8 (BÍ MẬT): CHỦ QUẦY BẾN ĐÒ MA";
                    case EndingType.JackpotMiracle: return "KẾT CỤC 6/8 (ĐẶC BIỆT): TRỜI CHO ĐỔI ĐỜI";
                    case EndingType.SpiritAppeasedTrueGood: return "KẾT CỤC 7/8 (BÍ MẬT ĐẶC BIỆT): GIẢI OAN KHÚC SÔNG";
                    case EndingType.MekongMasterTier1: return "KẾT CỤC 8/8 (ĐỈNH CAO): TỔNG ĐẠI LÝ CẤP 1 MIỀN TÂY";
                    default: return "";
                }
            }
            switch (e)
            {
                case EndingType.GoodRiverHonor: return "ENDING 1/8: HONOR OF THE RIVER PIER";
                case EndingType.UnderworldKingpin: return "ENDING 2/8: MEKONG UNDERWORLD KINGPIN";
                case EndingType.ArrestedInPrison: return "ENDING 3/8: BEHIND BARS";
                case EndingType.BankruptFleeByBoat: return "ENDING 4/8: BANKRUPT FLIGHT BY BOAT";
                case EndingType.OccultGhostKeeper: return "ENDING 5/8 (SECRET): KEEPER OF THE GHOST PIER";
                case EndingType.JackpotMiracle: return "ENDING 6/8 (MIRACLE): 2-BILLION JACKPOT";
                case EndingType.SpiritAppeasedTrueGood: return "ENDING 7/8 (HIDDEN): RIVER SPIRIT APPEASED";
                case EndingType.MekongMasterTier1: return "ENDING 8/8 (PINNACLE): TIER-1 MEKONG MASTER AGENCY";
                default: return "";
            }
        }

        public static string EndingNarrative(EndingType e)
        {
            if (!IsEnglish)
            {
                switch (e)
                {
                    case EndingType.GoodRiverHonor: return "Sau 30 ngày giữ trọn chữ tín bên bến đò miền Tây, bạn đã trả sạch nợ gia đình mà không đánh mất lương tâm. Bà con xóm sông, Cô Ba, Thằng Tí và Ông Tư cùng nhau tới mừng ngày bạn dựng đại lý khang trang.";
                    case EndingType.UnderworldKingpin: return "Tiền từ sổ lô đề, đường dây dao lam và những cú tráo vé giúp bạn xây nhà lầu bên sông chỉ sau một tháng. Nhưng mỗi chiều 4h15 không còn ai dám ghé ngồi trà đá — bạn thắng được tiền, nhưng thua mất tình đời.";
                    case EndingType.ArrestedInPrison: return "Tiếng vỏ lãi Công An vang dội cả khúc sông chiều. Cuốn sổ ghi đề và bộ dao lam bị niêm phong ngay trên mặt quầy gỗ. Báo tỉnh sáng hôm sau đăng tin triệt phá đường dây vé số giả ven bến đò...";
                    case EndingType.BankruptFleeByBoat: return "Không kịp xoay tiền trả nợ tuần và bể kèo chung lô đề, đám đàn em Anh Hai Bến Phà kéo tới đập tan tủ kính. Đêm mưa rào tầm tã, bạn chỉ kịp vơ chiếc ba lô leo xuống xuồng máy bỏ xứ ra đi...";
                    case EndingType.OccultGhostKeeper: return "Lập quá nhiều Giao Kèo Lộc Âm, duyên âm đã trói chặt vía bạn với dòng sông. Đúng 4h15 chiều hôm sau, người làng tới mua vé chỉ thấy sạp gỗ trống không, radio rè rè tự phát giữa màn sương xanh lạnh lẽo...";
                    case EndingType.JackpotMiracle: return "Tờ vé số ế bạn liều giữ lại lúc 15h45 đã TRÚNG GIẢI ĐẶC BIỆT 2 TỶ ĐỒNG! Tiếng radio 16h15 vang lên giữa tiếng hò reo vỡ òa của cả bến đò miền Tây!";
                    case EndingType.SpiritAppeasedTrueGood: return "Bạn vừa trả sạch nợ đời, vừa hóa giải món nợ ân oán 10 năm trước bằng cách trao vốn cho cháu gái ông Chín lái đò. Đêm rằm hôm ấy, ánh đèn hoa đăng phủ vàng mặt sông — Ghe Ma cúi đầu từ biệt, trả lại bình yên mãi mãi cho bến đò 4h15.";
                    case EndingType.MekongMasterTier1: return "Vượt qua 60 ngày đầy bão tố, truy quét, cúp điện và giang hồ bến phà, bạn đã leo từ sạp gỗ nhỏ lên vị thế Tổng Đại Lý Cấp 1 cả vùng sông nước Cửu Long!";
                    default: return "";
                }
            }
            switch (e)
            {
                case EndingType.GoodRiverHonor: return "After 30 days keeping your word by the Mekong ferry pier, you cleared your family's debt without losing your conscience. Neighbors, Auntie Ba, Little Ti, and Old Tu gather to celebrate your thriving new agency.";
                case EndingType.UnderworldKingpin: return "Underground slips, razor-forged tickets, and slick swaps built you a riverside mansion in a single month. Yet at 4:15 PM nobody stops for iced tea anymore — you won the cash, but lost the river's heart.";
                case EndingType.ArrestedInPrison: return "Police boat sirens echo across the afternoon bend. Your secret betting book and razor kit are sealed right on the wooden counter. Next morning's paper announces a crackdown on a riverside lottery ring...";
                case EndingType.BankruptFleeByBoat: return "Unable to meet the weekly installment or cover busted bets, Big Brother's crew smashes your glass display. Under pouring monsoon rain, you grab a backpack and flee downstream by motorboat...";
                case EndingType.OccultGhostKeeper: return "Too many Dark Fortune Pacts bound your soul to the river mist. Next afternoon at 4:15, villagers find only an empty wooden stall with a crackling radio playing alone in eerie jade fog...";
                case EndingType.JackpotMiracle: return "The unsold ticket you dared to keep at 15:45 just HIT THE 2-BILLION VND GRAND JACKPOT! The 16:15 radio broadcast erupts alongside cheers across the entire Mekong ferry pier!";
                case EndingType.SpiritAppeasedTrueGood: return "You cleared your debt and settled the 10-year-old grudge by funding Old Chin's orphaned granddaughter's tuition. Under the full moon, floating lanterns bathe the river in gold — the Ghost Boat bows farewell forever.";
                case EndingType.MekongMasterTier1: return "Surviving 60 days of floods, crackdowns, blackouts, and ferry gangsters, you rose from a humble wooden stall to Tier-1 Master Lottery Agency of the entire Mekong Delta!";
                default: return "";
            }
        }
    }
}
