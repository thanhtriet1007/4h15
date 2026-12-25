using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public class DrawersAndMiniGamesUI : MonoBehaviour
    {
        private GameSessionController _session;
        private AudioController _audio;
        private Action _onSaveRequested;
        private Action _onLoadRequested;

        private RectTransform _modalHost;
        private GameObject _panicHideBottomBtn;

        // Interactive Counterfeit Razor/Glue Mini-Game state
        private bool _counterfeitPlaying;
        private float _razorNeedlePos;
        private float _razorDir = 1f;
        private float _capturedScrape01 = -1f;
        private float _glueNeedlePos;
        private float _glueDir = 1f;
        private int _counterfeitTier = 1;
        private RectTransform _razorCursorRt;
        private RectTransform _glueCursorRt;
        private Text _counterfeitStatusText;

        // Interactive Sleight-of-Hand Ticket Swap Mini-Game state
        private bool _swapModalActive;
        private bool _swapDistracted;
        private float _swapTimer;
        private TicketData _swapTicket;
        private PrizeMatchResult _swapPrize;
        private Text _swapTimerText;
        private Button _swapGrabBtn;

        // Interactive Police Raid 7-Second Panic Hide Overlay state
        private bool _raidOverlayActive;
        private Text _raidCountdownText;
        private RectTransform _raidContentRoot;

        public void Build(Transform root, GameSessionController session, AudioController audio, Action onSave, Action onLoad)
        {
            _session = session;
            _audio = audio;
            _onSaveRequested = onSave;
            _onLoadRequested = onLoad;

            // --- BOTTOM MOBILE DRAWER BAR (0%..13%) ---
            var bar = UIBuilder.CreatePanel("BottomDrawerBar", root, new Vector2(0f, 0f), new Vector2(1f, 0.13f), UIPalette.WoodDark);
            var hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 8, 8);
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            UIBuilder.CreateButton("DreamDrawerBtn", bar.transform, "SỔ MƠ MIỀN TÂY (30)", UIPalette.WoodMid, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_paper_slide"); OpenDreamBookModal(); }, 16);

            UIBuilder.CreateButton("ResultsDrawerBtn", bar.transform, "BẢNG DÒ SỐ 16:15", UIPalette.WoodMid, UIPalette.PaperLight,
                () => { _audio?.PlaySfx("sfx_paper_slide"); OpenResultsModal(); }, 16);

            UIBuilder.CreateButton("UnderworldBtn", bar.transform, "GẦM BÀN (LÔ ĐỀ / CHẾ VÉ)", UIPalette.LacquerDark, UIPalette.DangerRed,
                () => { _audio?.PlaySfx("sfx_drawer_open"); OpenUnderworldModal(); }, 16);

            UIBuilder.CreateButton("AltarDrawerBtn", bar.transform, "BÀN THỜ ÔNG ĐỊA", UIPalette.LacquerRed, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_match_incense"); OpenAltarModal(); }, 15);

            UIBuilder.CreateButton("RelicDrawerBtn", bar.transform, "VÍA QUÁN (BÙA)", UIPalette.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_ui_click"); OpenRelicsEquippedModal(); }, 15);

            var panicBtn = UIBuilder.CreateButton("PanicHideBtn", bar.transform, "!! GIẤU ĐỒ !!", UIPalette.DangerRed, Color.white,
                () => { _audio?.PlaySfx("sfx_drawer_slam"); _session.PoliceRaid.HideAllContraband(); }, 18);
            _panicHideBottomBtn = panicBtn.gameObject;
            _panicHideBottomBtn.SetActive(false);

            // Fullscreen Modal Overlay Host
            _modalHost = UIBuilder.CreateRect("ModalHost", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public void SyncPhaseModals()
        {
            if (_session == null) return;
            bool raidOn = _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.IsActive;
            if (_panicHideBottomBtn != null) _panicHideBottomBtn.SetActive(raidOn);

            if (raidOn)
            {
                if (!_raidOverlayActive) OpenPoliceRaidModal();
                return;
            }
            if (_session.Haggle.Current != null && _session.Haggle.Current.IsActive)
            {
                OpenHaggleModal();
                return;
            }
            if (_session.Relics.HasPendingDraft)
            {
                OpenRelicDraftModal();
                return;
            }

            if (_session.Phase == DayPhase.Title)
                OpenTitleScreen();
            else if (_session.Phase == DayPhase.RadioDraw1615)
                OpenRadio1615Modal();
            else if (_session.Phase == DayPhase.NightLedger)
                OpenNightLedgerModal();
            else if (_session.Phase == DayPhase.Ending)
                OpenEndingModal();
            else if (_raidOverlayActive)
            {
                CloseModal();
            }
        }

        public void CloseModal()
        {
            _counterfeitPlaying = false;
            _swapModalActive = false;
            _raidOverlayActive = false;
            for (int i = _modalHost.childCount - 1; i >= 0; i--)
                Destroy(_modalHost.GetChild(i).gameObject);
        }

        // --- TITLE SCREEN ---
        public void OpenTitleScreen()
        {
            CloseModal();
            var bg = UIBuilder.CreatePanel("TitleScreen", _modalHost, Vector2.zero, Vector2.one, Color.white, "Sprites/Backgrounds/bg_sunset_415");
            var dim = UIBuilder.CreatePanel("Dim", bg.transform, Vector2.zero, Vector2.one, new Color(0.08f, 0.04f, 0.05f, 0.65f));

            var card = UIBuilder.CreatePanel("TitleCard", dim.transform, new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.Gold;
            outl.effectDistance = new Vector2(3f, -3f);

            var icon = UIBuilder.CreatePanel("AppIcon", card.transform, new Vector2(0.05f, 0.34f), new Vector2(0.35f, 0.88f), Color.white, "Sprites/UI/app_icon");
            icon.preserveAspect = true;

            UIBuilder.CreateText("GameTitle", card.transform,
                "<color=#FFE47A><size=54><b>4h15</b></size></color>\n<size=22>LỘC ĐỜI BẾN SÔNG</size>",
                26, UIPalette.GoldBright, TextAnchor.UpperLeft, true, new Vector2(0.38f, 0.66f), new Vector2(0.96f, 0.92f));

            UIBuilder.CreateText("Pitch", card.transform,
                "Giả lập trông quầy vé số ven bến đò miền Tây sông nước.\n• <b>30 Mục Sổ Mơ</b> · <b>5 Tuyến Truyện Dài Kỳ</b> · <b>Bản Tin Xóm Sông</b> mỗi sáng\n• <b>Cái 'Đời'</b>: Lô đề, Dao Lam, Tráo vé, Tiền giả 500k, Dàn cảnh móc vé, Bảo kê, Mặc cả cầm nhẫn!\n• <b>15 Vía Quán (Roguelite)</b> · <b>8 Kết Cục</b> · <b>Endless Leo Cấp Đại Lý</b>\n<color=#44ECB8>" + _session.Meta.GetCompletionSummary() + "</color>",
                15, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.38f, 0.34f), new Vector2(0.96f, 0.68f));

            // Ascension Difficulty Selector ("Tháng Cô Hồn 0..5")
            string ascLabel = _session.Meta.SelectedAscension == 0
                ? "Độ khó: Bình Thường (Cô Hồn 0)"
                : $"Độ khó: THÁNG CÔ HỒN CẤP {_session.Meta.SelectedAscension}";
            UIBuilder.CreateButton("AscBtn", card.transform, ascLabel + " ↻", UIPalette.WoodMid, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                int maxA = Math.Max(0, _session.Meta.MaxAscensionUnlocked);
                _session.Meta.SelectedAscension = maxA == 0 ? 0 : (_session.Meta.SelectedAscension + 1) % (maxA + 1);
                OpenTitleScreen();
            }, 14, new Vector2(0.38f, 0.27f), new Vector2(0.71f, 0.35f));

            UIBuilder.CreateButton("AlbumBtn", card.transform, "TỦ KỶ VẬT (ALBUM)", UIPalette.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                OpenMetaAlbumModal();
            }, 14, new Vector2(0.73f, 0.27f), new Vector2(0.95f, 0.35f));

            UIBuilder.CreateButton("NewGameBtn", card.transform, "MỞ SẠP MỚI (NGÀY 1)", UIPalette.LacquerRed, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_calendar_tear");
                CloseModal();
                _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
            }, 21, new Vector2(0.38f, 0.12f), new Vector2(0.70f, 0.25f));

            UIBuilder.CreateButton("LoadGameBtn", card.transform, "CHƠI TIẾP", UIPalette.SafeGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                CloseModal();
                _onLoadRequested?.Invoke();
            }, 18, new Vector2(0.71f, 0.12f), new Vector2(0.87f, 0.25f));

            UIBuilder.CreateButton("GuideBtn", card.transform, "?", UIPalette.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                OpenQuickGuideModal();
            }, 22, new Vector2(0.88f, 0.12f), new Vector2(0.95f, 0.25f));

            UIBuilder.CreateText("Disclaimer", card.transform,
                "<i>*Lưu ý: Mọi đài xổ số, địa danh và tình huống trong 4h15 đều là mô phỏng hư cấu lấy cảm hứng văn hóa Nam Bộ. Game không hỗ trợ đánh bạc bằng tiền thật.</i>",
                12, new Color(0.78f, 0.72f, 0.62f, 0.9f), TextAnchor.MiddleCenter, false, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.12f));
        }

        // --- QUICK HOW-TO-PLAY GUIDE ---
        public void OpenQuickGuideModal()
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("GuideModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("GuideCard", dim.transform, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.90f), UIPalette.Paper);
            UIBuilder.CreateText("Head", card.transform, "HƯỚNG DẪN SINH TỒN TẠI QUẦY VÉ 4h15", 22, UIPalette.LacquerDark, TextAnchor.MiddleLeft, true, new Vector2(0.03f, 0.88f), new Vector2(0.80f, 0.98f));
            UIBuilder.CreateButton("CloseBtn", card.transform, "QUAY LẠI", UIPalette.LacquerRed, UIPalette.GoldBright, () => OpenTitleScreen(), 16, new Vector2(0.82f, 0.89f), new Vector2(0.97f, 0.97f));

            string guide =
                "<b>1. MỤC TIÊU:</b> Kiếm đủ tiền trả 4 mốc nợ gia đình (Ngày 7: 4tr · Ngày 14: 6tr · Ngày 21: 7tr · Ngày 30: 8tr) trong 30 ngày!\n\n" +
                "<b>2. BUỔI SÁNG (07:00):</b> Xé lịch bloc đỏ, thắp nhang Ông Địa xin điềm báo (Tàn nhang cuốn = ôm vé dễ trúng; Nhang tắt = coi chừng vé giả/Công An!).\n\n" +
                "<b>3. BÁN VÉ & SỔ MƠ (08:00 - 15:30):</b> Khách kể giấc mơ → mở <b>Sổ Mơ (30 mục)</b> chọn đúng cặp số đuôi & đài để được thưởng lớn. Chọn tử tế hay cắt xén/quỵt tiền người bán dạo.\n\n" +
                "<b>4. CHỐT VÉ Ế 15:45 & RADIO 16:15:</b> Chọn trả vé ế an toàn hay liều <b>Ôm vé cầu may</b> trước khi Radio đọc kết quả!\n\n" +
                "<b>5. ĐỔI SỐ TRÚNG & SOI VÉ GIẢ (16:45):</b> Bật <b>Kính Lúp</b> & <b>Đèn UV</b> (kéo trên vé, tự đẩy cao trên điện thoại để không che số) bắt lỗi cạo số, dán keo, sai ngày, giấy giả!\n\n" +
                "<b>6. MẢNG TỐI & TÂM LINH:</b> Ghi Lô Đề gầm bàn (coi chừng Công An chìm!), Lén tráo vé của Ông Tư, Chế vé giả với Lão Bảy Dao Lam, chạy trốn 7 giây khi Vỏ Lãi Công An ập vô, và đối mặt Ghe Ma ngày Rằm để mở khóa <b>6 Kết Cục</b>!";

            UIBuilder.CreateText("GuideBody", card.transform, guide, 15, UIPalette.Ink, TextAnchor.UpperLeft, false, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.86f));
        }

        // --- DRAWER 1: SỔ MƠ MIỀN TÂY (30 ENTRIES + SEARCH) ---
        public void OpenDreamBookModal(string filter = "")
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("DreamModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var book = UIBuilder.CreatePanel("BookCard", dim.transform, new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.93f), UIPalette.Paper);
            var outl = book.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.LacquerRed;
            outl.effectDistance = new Vector2(3f, -3f);

            UIBuilder.CreateText("Head", book.transform, "SỔ MƠ DÂN GIAN MIỀN TÂY (30 ĐIỀM BÁO)", 22, UIPalette.LacquerDark, TextAnchor.MiddleLeft, true, new Vector2(0.02f, 0.88f), new Vector2(0.75f, 0.98f));
            UIBuilder.CreateButton("CloseBtn", book.transform, "ĐÓNG [X]", UIPalette.LacquerRed, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_paper_slide"); CloseModal(); }, 16, new Vector2(0.84f, 0.89f), new Vector2(0.98f, 0.97f));

            // Quick Element Filter buttons (Mobile-friendly — no keyboard needed!)
            var fRow = UIBuilder.CreateRect("FilterRow", book.transform, new Vector2(0.02f, 0.79f), new Vector2(0.98f, 0.87f), Vector2.zero, Vector2.zero);
            var hlg = fRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            foreach (var f in new[] { ("Tất Cả", ""), ("Kim", "Kim"), ("Mộc", "Mộc"), ("Thủy", "Thủy"), ("Hỏa", "Hỏa"), ("Thổ", "Thổ") })
            {
                string fVal = f.Item2;
                UIBuilder.CreateButton($"F_{f.Item1}", fRow, f.Item1, filter == fVal ? UIPalette.LacquerRed : UIPalette.WoodMid, UIPalette.GoldBright, () => OpenDreamBookModal(fVal), 14);
            }

            UIBuilder.CreateScrollContainer("DreamList", book.transform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.77f), out var content);
            var entries = _session.DreamBook.Search(filter);
            foreach (var e in entries)
            {
                var row = new GameObject($"Dream_{e.Id}", typeof(RectTransform));
                row.transform.SetParent(content, false);
                var le = row.AddComponent<LayoutElement>();
                le.minHeight = 52f;
                le.preferredHeight = 52f;
                var img = row.AddComponent<Image>();
                img.color = e.Id % 2 == 0 ? UIPalette.PaperLight : new Color(0.90f, 0.83f, 0.67f, 1f);
                string nums = string.Join(" - ", e.LuckyNumbers);
                UIBuilder.CreateText("RowTxt", row.transform,
                    $"<b>#{e.Id:00} {e.Title}</b>  ·  Số đẹp: <color=#B02026><b>[{nums}]</b></color>  ·  Hành: <b>{e.Element}</b> (Đài {e.PreferredStation})\n<size=13><i>{e.FolkloreNote}</i></size>",
                    15, UIPalette.Ink, TextAnchor.MiddleLeft);
            }
        }

        // --- DRAWER 2: BẢNG DÒ SỐ 16:15 ---
        public void OpenResultsModal()
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("ResultsModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("BoardCard", dim.transform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), UIPalette.PaperLight);
            UIBuilder.CreateText("Head", card.transform, $"BẢNG KẾT QUẢ XỔ SỐ MIỀN TÂY — NGÀY {_session.Stats.CurrentDay}", 22, UIPalette.LacquerDark, TextAnchor.MiddleLeft, true, new Vector2(0.02f, 0.88f), new Vector2(0.80f, 0.98f));
            UIBuilder.CreateButton("CloseBtn", card.transform, "ĐÓNG [X]", UIPalette.LacquerRed, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.84f, 0.89f), new Vector2(0.98f, 0.97f));

            var draws = _session.TodayDraws.Count > 0 ? _session.TodayDraws : _session.YesterdayDraws;
            if (draws == null || draws.Count == 0)
            {
                UIBuilder.CreateText("NoDraw", card.transform, "Chưa tới giờ xổ 16:15 hôm nay! Hãy bán vé và chốt sổ 15:45 để nghe radio.", 20, UIPalette.Ink, TextAnchor.MiddleCenter);
                return;
            }

            var cols = UIBuilder.CreateRect("StationCols", card.transform, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.86f), Vector2.zero, Vector2.zero);
            var hlg = cols.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            foreach (var kv in draws)
            {
                var d = kv.Value;
                var col = UIBuilder.CreatePanel($"Col_{d.StationCode}", cols, Vector2.zero, Vector2.one, UIPalette.Paper);
                string body =
                    $"<color=#B02026><size=18><b>{d.StationName}</b></size></color>\n" +
                    $"<size=13>Ngày mở thưởng: Ngày {d.DrawDay}</size>\n\n" +
                    $"<b>Giải 8:</b> <color=#B02026><b>{d.Prize8}</b></color>\n" +
                    $"<b>Giải 7:</b> {d.Prize7}\n" +
                    $"<b>Giải 6:</b> {string.Join(" · ", d.Prize6)}\n" +
                    $"<b>Giải 5:</b> {d.Prize5}\n" +
                    $"<b>Giải 4:</b> {string.Join(" · ", d.Prize4.Take(4))}\n          {string.Join(" · ", d.Prize4.Skip(4))}\n" +
                    $"<b>Giải 3:</b> {string.Join(" · ", d.Prize3)}\n" +
                    $"<b>Giải 2:</b> {d.Prize2}\n" +
                    $"<b>Giải 1:</b> <b>{d.Prize1}</b>\n\n" +
                    $"<color=#B02026><size=20><b>ĐẶC BIỆT: {d.SpecialPrize}</b></size></color>";
                UIBuilder.CreateText("ColBody", col.transform, body, 14, UIPalette.Ink, TextAnchor.UpperLeft);
            }
        }

        // --- DRAWER 3: GẦM BÀN BÍ MẬT (SỔ LÔ ĐỀ + BÀN CHẾ VÉ GIẢ DAO LAM) ---
        public void OpenUnderworldModal()
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("UnderworldModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("Card", dim.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.DangerRed;
            outl.effectDistance = new Vector2(2f, -2f);

            UIBuilder.CreateText("Head", card.transform, "NGĂN KÉO GẦM BÀN BÍ MẬT (TANG VẬT CẤM)", 22, UIPalette.DangerRed, TextAnchor.MiddleLeft, true, new Vector2(0.02f, 0.89f), new Vector2(0.80f, 0.98f));
            UIBuilder.CreateButton("CloseBtn", card.transform, "ĐÓNG SẬP [X]", UIPalette.LacquerRed, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_drawer_slam"); CloseModal(); }, 16, new Vector2(0.84f, 0.90f), new Vector2(0.98f, 0.98f));

            // Left Half: Sổ Lô Đề Ngầm
            var left = UIBuilder.CreatePanel("LoDeSide", card.transform, new Vector2(0.02f, 0.04f), new Vector2(0.49f, 0.87f), new Color(0.11f, 0.14f, 0.22f, 1f));
            UIBuilder.CreateText("LoDeHead", left.transform, "SỔ GHI LÔ ĐỀ NGẦM", 18, UIPalette.GoldBright, TextAnchor.UpperCenter, true, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));
            if (!_session.Stats.UnlockedLoDe)
            {
                UIBuilder.CreateText("LockedLD", left.transform, "Chưa mở khóa.\n(Từ Ngày 3, khách quen sẽ tới rủ ghi lô đề dưới gầm bàn!)", 16, UIPalette.Paper, TextAnchor.MiddleCenter);
            }
            else
            {
                UIBuilder.CreateScrollContainer("LoDeList", left.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.86f), out var lc);
                if (_session.Underworld.ActiveLoDeBets.Count == 0)
                {
                    var t = UIBuilder.CreateText("EmptyLD", lc, "Chưa có phơi ghi đề nào trong sổ.", 15, UIPalette.Paper);
                    t.gameObject.AddComponent<LayoutElement>().minHeight = 40f;
                }
                foreach (var b in _session.Underworld.ActiveLoDeBets.AsEnumerable().Reverse().Take(12))
                {
                    var row = new GameObject($"Bet_{b.BetId}", typeof(RectTransform));
                    row.transform.SetParent(lc, false);
                    row.AddComponent<LayoutElement>().minHeight = 44f;
                    row.AddComponent<Image>().color = new Color(0.18f, 0.22f, 0.34f, 1f);
                    string st = b.Settled ? (b.PlayerNetDelta >= 0 ? $"<color=#88EE99>Lời {SurvivalStats.FormatVnd(b.PlayerNetDelta)}</color>" : $"<color=#FF5555>Bể {SurvivalStats.FormatVnd(b.PlayerNetDelta)}</color>") : "<color=#FFE47A>Đang chờ 16:15</color>";
                    UIBuilder.CreateText("BT", row.transform, $"Ngày {b.DayPlaced} · <b>{b.CustomerName}</b> · {b.BetType} [{b.TwoDigits}] ({b.StationCode}) · Xác {SurvivalStats.FormatVnd(b.Stake)} · {st}", 13, UIPalette.PaperLight);
                }
            }

            // Right Half: Bàn Chế Vé Giả (Mini-Game Dao Lam + Hồ Dán!)
            var right = UIBuilder.CreatePanel("CraftSide", card.transform, new Vector2(0.51f, 0.04f), new Vector2(0.98f, 0.87f), UIPalette.LacquerDark);
            UIBuilder.CreateText("CraftHead", right.transform, "BÀN CHẾ VÉ GIẢ (LÃO BẢY 'DAO LAM')", 18, UIPalette.GoldBright, TextAnchor.UpperCenter, true, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));

            if (!_session.Stats.UnlockedCounterfeit)
            {
                UIBuilder.CreateText("LockedCF", right.transform, "Chưa mở khóa.\n(Từ Ngày 6, Lão Bảy 'Dao Lam' sẽ tới mời bạn tham gia đường dây cạo sửa vé!)", 16, UIPalette.Paper, TextAnchor.MiddleCenter);
                return;
            }

            _counterfeitPlaying = true;
            _capturedScrape01 = -1f;
            _razorNeedlePos = 0.1f;
            _glueNeedlePos = 0.1f;

            // Tier Selector (Tier 3 unlocked by Lưỡi Dao Lam Nhật!)
            var tRow = UIBuilder.CreateRect("TierRow", right.transform, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.85f), Vector2.zero, Vector2.zero);
            var thlg = tRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 5f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;
            UIBuilder.CreateButton("T0", tRow, "Giải 6 (325k)", _counterfeitTier == 0 ? UIPalette.Gold : UIPalette.WoodMid, _counterfeitTier == 0 ? UIPalette.Ink : UIPalette.PaperLight, () => { _counterfeitTier = 0; OpenUnderworldModal(); }, 12);
            UIBuilder.CreateButton("T1", tRow, "Giải 5 (600k)", _counterfeitTier == 1 ? UIPalette.Gold : UIPalette.WoodMid, _counterfeitTier == 1 ? UIPalette.Ink : UIPalette.PaperLight, () => { _counterfeitTier = 1; OpenUnderworldModal(); }, 12);
            UIBuilder.CreateButton("T2", tRow, "Giải 4 (1.1tr)", _counterfeitTier == 2 ? UIPalette.Gold : UIPalette.WoodMid, _counterfeitTier == 2 ? UIPalette.Ink : UIPalette.PaperLight, () => { _counterfeitTier = 2; OpenUnderworldModal(); }, 12);
            if (_session.Relics.Has("japanese_razor"))
                UIBuilder.CreateButton("T3", tRow, "Giải 3 (2.5tr!)", _counterfeitTier == 3 ? UIPalette.Gold : UIPalette.LacquerRed, _counterfeitTier == 3 ? UIPalette.Ink : UIPalette.GoldBright, () => { _counterfeitTier = 3; OpenUnderworldModal(); }, 12);

            float halfGreen = 0.12f * _session.Relics.GetCounterfeitGreenZoneScale();

            // Step 1: Razor Scrape Timing Bar
            UIBuilder.CreateText("L1", right.transform, "BƯỚC 1 — DAO LAM CẠO SỐ (Bấm dừng đúng vùng XANH!):", 14, UIPalette.PaperLight, TextAnchor.MiddleLeft, true, new Vector2(0.04f, 0.63f), new Vector2(0.96f, 0.72f));
            var bar1 = UIBuilder.CreatePanel("RazorBar", right.transform, new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.63f), UIPalette.WoodDark);
            UIBuilder.CreatePanel("Green1", bar1.transform, new Vector2(Mathf.Max(0.15f, 0.5f - halfGreen), 0f), new Vector2(Mathf.Min(0.85f, 0.5f + halfGreen), 1f), UIPalette.SafeGreen);
            _razorCursorRt = UIBuilder.CreatePanel("Cur1", bar1.transform, new Vector2(0.08f, 0f), new Vector2(0.12f, 1f), UIPalette.GoldBright).rectTransform;

            // Step 2: Glue Alignment Timing Bar
            UIBuilder.CreateText("L2", right.transform, "BƯỚC 2 — DÁN KEO GHÉP SỐ (Căn chuẩn tâm XANH!):", 14, UIPalette.PaperLight, TextAnchor.MiddleLeft, true, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.51f));
            var bar2 = UIBuilder.CreatePanel("GlueBar", right.transform, new Vector2(0.04f, 0.33f), new Vector2(0.96f, 0.42f), UIPalette.WoodDark);
            UIBuilder.CreatePanel("Green2", bar2.transform, new Vector2(Mathf.Max(0.18f, 0.5f - halfGreen * 0.9f), 0f), new Vector2(Mathf.Min(0.82f, 0.5f + halfGreen * 0.9f), 1f), UIPalette.SafeGreen);
            _glueCursorRt = UIBuilder.CreatePanel("Cur2", bar2.transform, new Vector2(0.08f, 0f), new Vector2(0.12f, 1f), UIPalette.GoldBright).rectTransform;

            _counterfeitStatusText = UIBuilder.CreateText("CFStatus", right.transform, "Vốn vé cũ & keo: 50.000đ. Bấm nút bên dưới để CẠO rồi DÁN!", 14, UIPalette.GoldBright, TextAnchor.MiddleCenter, false, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.31f));

            UIBuilder.CreateButton("CraftTapBtn", right.transform, "CHẠM ĐỂ CẠO DAO LAM / DÁN SỐ!", UIPalette.LacquerRed, UIPalette.GoldBright, () =>
            {
                if (_capturedScrape01 < 0f)
                {
                    _audio?.PlaySfx("sfx_razor_scrape");
                    _capturedScrape01 = Mathf.Clamp01(1f - Mathf.Abs(_razorNeedlePos - 0.5f) * 3.2f);
                    _counterfeitStatusText.text = $"Độ khéo cạo dao lam: {_capturedScrape01 * 100f:0}% — Bấm tiếp để DÁN KEO & TUỒN VÉ!";
                }
                else
                {
                    _audio?.PlaySfx("sfx_paper_slide");
                    float glue01 = Mathf.Clamp01(1f - Mathf.Abs(_glueNeedlePos - 0.5f) * 3.4f);
                    string res = _session.CraftCounterfeitTicketInDrawer(_capturedScrape01, glue01, _counterfeitTier);
                    _capturedScrape01 = -1f;
                    _counterfeitStatusText.text = res;
                }
            }, 17, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.17f));
        }

        // --- DRAWER 4: BÀN THỜ ÔNG ĐỊA ---
        public void OpenAltarModal()
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("AltarModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("Card", dim.transform, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f), UIPalette.LacquerDark);
            UIBuilder.CreateText("Head", card.transform, "BÀN THỜ ÔNG ĐỊA – THẦN TÀI", 22, UIPalette.GoldBright, TextAnchor.MiddleLeft, true, new Vector2(0.03f, 0.86f), new Vector2(0.80f, 0.97f));
            UIBuilder.CreateButton("CloseBtn", card.transform, "ĐÓNG [X]", UIPalette.WoodMid, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.82f, 0.87f), new Vector2(0.97f, 0.96f));

            var pic = UIBuilder.CreatePanel("AltarPic", card.transform, new Vector2(0.04f, 0.24f), new Vector2(0.38f, 0.82f), Color.white, FolkloreAltarEngine.GetAltarSpritePath(_session.Stats.CurrentAltarState));
            pic.preserveAspect = true;

            UIBuilder.CreateText("OmenInfo", card.transform,
                $"<b>Trạng thái bàn thờ:</b> {_session.Stats.CurrentAltarState}\n<b>Điềm báo hôm nay:</b>\n{_session.Altar.DescribeOmen(_session.Stats.TodayOmen)}\n\n<b>Giao Kèo Lộc Âm đã lập:</b> {_session.Stats.OccultPactCount}/3",
                16, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.41f, 0.44f), new Vector2(0.96f, 0.83f));

            UIBuilder.CreateButton("IncenseBtn", card.transform, "THẮP NHANG (Miễn phí · +3 Karma)", UIPalette.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.PerformAltarOffering("incense"); OpenAltarModal(); },
                15, new Vector2(0.41f, 0.30f), new Vector2(0.96f, 0.42f));

            UIBuilder.CreateButton("CoffeeBtn", card.transform, "DÂNG CÀ PHÊ SỮA ĐÁ (-15k · +4 Karma, +2 Uy tín)", UIPalette.WoodMid, UIPalette.PaperLight,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.PerformAltarOffering("coffee"); OpenAltarModal(); },
                15, new Vector2(0.41f, 0.16f), new Vector2(0.96f, 0.28f));

            UIBuilder.CreateButton("BananaBtn", card.transform, "CÚNG NẢI CHUỐI XIÊM (-35k · +6 Karma, Cầu Tàn Nhang Cuốn!)", UIPalette.LacquerRed, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_win_chime"); _session.PerformAltarOffering("banana"); OpenAltarModal(); },
                15, new Vector2(0.41f, 0.03f), new Vector2(0.96f, 0.14f));
        }

        // --- MINI-GAME: TRÁO VÉ TRÚNG THƯỞNG (SLEIGHT OF HAND) ---
        public void OpenTicketSwapMiniGame(TicketData ticket, PrizeMatchResult prize)
        {
            CloseModal();
            _swapModalActive = true;
            _swapDistracted = false;
            _swapTimer = 3.2f + _session.Relics.GetReactionBonusSeconds();
            _swapTicket = ticket;
            _swapPrize = prize;

            var dim = UIBuilder.CreatePanel("SwapModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("SwapCard", dim.transform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), UIPalette.LacquerDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.GoldBright;
            outl.effectDistance = new Vector2(3f, -3f);

            UIBuilder.CreateText("Head", card.transform, "LÉN TRÁO VÉ TRÚNG THƯỞNG CỦA ÔNG TƯ!", 22, UIPalette.GoldBright, TextAnchor.MiddleCenter, true, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f));
            _swapTimerText = UIBuilder.CreateText("TimerTxt", card.transform,
                $"Tờ vé [{ticket.Digits}] trúng <b>{prize.PrizeName} ({SurvivalStats.FormatVnd(prize.NetPayout)})</b>!\nBước 1: Đánh lạc hướng ông lão trước, rồi bấm TRÁO VÉ trong 3 giây!",
                17, UIPalette.PaperLight, TextAnchor.MiddleCenter, false, new Vector2(0.05f, 0.54f), new Vector2(0.95f, 0.80f));

            UIBuilder.CreateButton("DistractBtn", card.transform, "1. ĐÁNH LẠC HƯỚNG ('ỦA CHÚ ƠI GHE AI CHÌM NGOÀI SÔNG!')", UIPalette.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _swapDistracted = true;
                _swapTimer = 3.2f + _session.Relics.GetReactionBonusSeconds();
                if (_swapGrabBtn != null) _swapGrabBtn.interactable = true;
            }, 17, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.50f));

            _swapGrabBtn = UIBuilder.CreateButton("GrabSwapBtn", card.transform, "2. NHANH TAY TRÁO VÉ DƯỚI GẦM BÀN!!", UIPalette.LacquerRed, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_drawer_slam");
                float speed01 = Mathf.Clamp01(_swapTimer / 3.2f);
                bool distracted = _swapDistracted;
                CloseModal();
                _session.ResolvePrizeClaim("swap", distracted, speed01);
            }, 19, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.30f));
            _swapGrabBtn.interactable = false;

            UIBuilder.CreateButton("CancelSwapBtn", card.transform, "Thôi bỏ đi, lương tâm cắn rứt... (Hủy)", UIPalette.WoodMid, UIPalette.Paper, () => CloseModal(), 14, new Vector2(0.28f, 0.03f), new Vector2(0.72f, 0.12f));
        }

        // --- OVERLAY: POLICE RAID 7-SECOND PANIC HIDE! ---
        public void OpenPoliceRaidModal()
        {
            CloseModal();
            _raidOverlayActive = true;
            _audio?.PlaySfx("sfx_police_siren");

            var dim = UIBuilder.CreatePanel("RaidModal", _modalHost, Vector2.zero, Vector2.one, new Color(0.18f, 0.02f, 0.04f, 0.88f));
            var card = UIBuilder.CreatePanel("RaidCard", dim.transform, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.DangerRed;
            outl.effectDistance = new Vector2(4f, -4f);

            var badge = UIBuilder.CreatePanel("PolicePortrait", card.transform, new Vector2(0.03f, 0.52f), new Vector2(0.24f, 0.94f), Color.white, "Sprites/NPC/npc_trunguy");
            badge.preserveAspect = true;

            _raidCountdownText = UIBuilder.CreateText("RaidHeader", card.transform, "", 20, UIPalette.GoldBright, TextAnchor.UpperLeft, true, new Vector2(0.26f, 0.56f), new Vector2(0.97f, 0.95f));
            _raidContentRoot = UIBuilder.CreateRect("RaidBody", card.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.52f), Vector2.zero, Vector2.zero);
            RebuildRaidBody();
        }

        private void RebuildRaidBody()
        {
            if (_raidContentRoot == null) return;
            for (int i = _raidContentRoot.childCount - 1; i >= 0; i--)
                Destroy(_raidContentRoot.GetChild(i).gameObject);

            var raid = _session.PoliceRaid.CurrentRaid;
            if (raid == null) return;

            if (raid.InPanicHidePhase)
            {
                _raidCountdownText.text = $"<color=#FF4444><b>CÔNG AN XÃ ẬP VÔ KIỂM TRA!</b></color>\n{raid.InspectorLine}\n<size=24>CÒN: <b>{raid.HideTimeRemaining:0.0} giây</b></size>";

                var vlg = _raidContentRoot.gameObject.GetComponent<VerticalLayoutGroup>() ?? _raidContentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 8f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = true;

                foreach (var kv in raid.ContrabandLocations.ToList())
                {
                    var item = kv.Key;
                    bool exposed = kv.Value == HidingSpot.Exposed;
                    string label = exposed
                        ? $"[ĐANG LỘ!] {PoliceRaidEngine.FormatContraband(item)} → BẤM ĐỂ GIẤU NGAY!"
                        : $"✓ ĐÃ GIẤU {PoliceRaidEngine.FormatContraband(item)} ({kv.Value})";
                    UIBuilder.CreateButton($"Hide_{item}", _raidContentRoot, label, exposed ? UIPalette.DangerRed : UIPalette.SafeGreen, Color.white, () =>
                    {
                        _audio?.PlaySfx("sfx_drawer_slam");
                        _session.PoliceRaid.HideItem(item, item == ContrabandKind.LoDeNotebook ? HidingSpot.WaterBucket : HidingSpot.BehindAltar);
                        RebuildRaidBody();
                    }, 17);
                }

                UIBuilder.CreateButton("ReadyInspectBtn", _raidContentRoot, "NGỒI NGAY NGẮN ĐÓN CÁN BỘ KIỂM TRA ▶", UIPalette.Gold, UIPalette.Ink, () =>
                {
                    _session.FinishRaidHidingAndInspect();
                    if (!_session.PoliceRaid.CurrentRaid.IsActive) CloseModal();
                    else RebuildRaidBody();
                }, 18);
            }
            else if (raid.FoundEvidence.Count > 0)
            {
                _raidCountdownText.text = $"<color=#FF4444><b>LỘ TANG VẬT!</b></color>\n{raid.InspectorLine}";
                var hlg = _raidContentRoot.gameObject.GetComponent<VerticalLayoutGroup>();
                if (hlg != null) Destroy(hlg);

                long bribe = 1000000 * raid.FoundEvidence.Count;
                long fine = 1500000 * raid.FoundEvidence.Count;

                UIBuilder.CreateButton("BribeBtn", _raidContentRoot, $"NHÉT PHONG BÌ 'MỜI CÀ PHÊ' (-{SurvivalStats.FormatVnd(bribe)} · Rủi ro gặp cán bộ cứng!)",
                    UIPalette.Gold, UIPalette.Ink, () => { _audio?.PlaySfx("sfx_money_clink"); CloseModal(); _session.ResolveRaidCaughtDecision("bribe"); },
                    16, new Vector2(0f, 0.68f), new Vector2(1f, 0.96f));

                UIBuilder.CreateButton("FineBtn", _raidContentRoot, $"CÚI ĐẦU NỘP PHẠT HÀNH CHÍNH (-{SurvivalStats.FormatVnd(fine)}, Tịch thu tang vật)",
                    UIPalette.WoodMid, UIPalette.PaperLight, () => { _audio?.PlaySfx("sfx_lose_thud"); CloseModal(); _session.ResolveRaidCaughtDecision("fine"); },
                    16, new Vector2(0f, 0.34f), new Vector2(1f, 0.62f));

                UIBuilder.CreateButton("SurrenderBtn", _raidContentRoot, "BUÔNG XUÔI KÝ BIÊN BẢN (Kết cục: Bóc Lịch Trong Trại)",
                    UIPalette.LacquerRed, Color.white, () => { _audio?.PlaySfx("sfx_police_siren"); CloseModal(); _session.ResolveRaidCaughtDecision("surrender"); },
                    16, new Vector2(0f, 0.02f), new Vector2(1f, 0.30f));
            }
        }

        // --- OVERLAY: 16:15 RADIO DRAW BROADCAST ---
        public void OpenRadio1615Modal()
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("RadioModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("RadioCard", dim.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.GoldBright;
            outl.effectDistance = new Vector2(3f, -3f);

            var radIcon = UIBuilder.CreatePanel("RadImg", card.transform, new Vector2(0.03f, 0.78f), new Vector2(0.16f, 0.96f), Color.white, "Sprites/Props/radio_broadcast");
            radIcon.preserveAspect = true;

            UIBuilder.CreateText("Head", card.transform,
                $"<color=#FFE47A><b>16:15 ĐÚNG — KẾT QUẢ XỔ SỐ KIẾN THIẾT MIỀN TÂY (NGÀY {_session.Stats.CurrentDay})</b></color>",
                21, UIPalette.GoldBright, TextAnchor.MiddleLeft, true, new Vector2(0.18f, 0.80f), new Vector2(0.97f, 0.95f));

            string summary = "";
            foreach (var kv in _session.TodayDraws)
            {
                var d = kv.Value;
                summary += $"• <b>{d.StationName}</b>: Giải 8 [<color=#FFE47A><b>{d.Prize8}</b></color>] · Giải Nhất [<b>{d.Prize1}</b>] · ĐẶC BIỆT [<color=#FF5555><b>{d.SpecialPrize}</b></color>]\n";
            }

            if (_session.PlayerHeldTickets.Count > 0)
            {
                summary += "\n<color=#FFE47A><b>KẾT QUẢ VÉ Ế BẠN ĐÃ ÔM:</b></color>\n";
                foreach (var ht in _session.PlayerHeldTickets)
                {
                    _session.TodayDraws.TryGetValue(ht.StationCode, out var draw);
                    var p = _session.Lottery.EvaluateTicketAgainstDraw(ht, draw);
                    summary += p.IsWinner
                        ? $"  ★ Tờ {ht.StationName} [{ht.Digits}] → <color=#88EE99><b>TRÚNG {p.PrizeName}! (+{SurvivalStats.FormatVnd(p.NetPayout)})</b></color>\n"
                        : $"  ✗ Tờ {ht.StationName} [{ht.Digits}] → Trật rồi!\n";
                }
            }

            var todayLoDe = _session.Underworld.ActiveLoDeBets.Where(b => b.DayPlaced == _session.Stats.CurrentDay).ToList();
            if (todayLoDe.Count > 0)
            {
                summary += "\n<color=#FF8888><b>CHỐT SỔ LÔ ĐỀ NGẦM HÔM NAY:</b></color>\n";
                foreach (var b in todayLoDe)
                {
                    summary += b.PlayerNetDelta >= 0
                        ? $"  ✓ {b.CustomerName} đánh [{b.TwoDigits}] trật → Bạn ăn trọn <color=#88EE99>+{SurvivalStats.FormatVnd(b.Stake)}</color>\n"
                        : $"  ☠ {b.CustomerName} NỔ SỐ [{b.TwoDigits}] → Bể kèo <color=#FF4444>{SurvivalStats.FormatVnd(b.PlayerNetDelta)}</color>!\n";
                }
            }

            UIBuilder.CreateText("DrawBody", card.transform, summary, 16, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.77f));

            UIBuilder.CreateButton("GoEveningBtn", card.transform, "MỞ CỬA CHIỀU ĐỔI SỐ TRÚNG & SOI VÉ GIẢ (16:45) ▶",
                UIPalette.SafeGreen, Color.white, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.ProceedFrom1615ToEveningPayout();
                }, 20, new Vector2(0.18f, 0.04f), new Vector2(0.82f, 0.16f));
        }

        // --- OVERLAY: NIGHT LEDGER, DEBT, LOAN SHARK & SHOP UPGRADES ---
        public void OpenNightLedgerModal()
        {
            CloseModal();
            _onSaveRequested?.Invoke();

            var dim = UIBuilder.CreatePanel("NightModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("LedgerCard", dim.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), UIPalette.WoodDark);
            var sum = _session.LastSummary;
            var st = _session.Stats;

            string demoNote = _session.DemoMilestoneReached && st.CurrentDay == SurvivalStats.DemoDayCap
                ? "  <color=#44ECB8>[★ HOÀN THÀNH MỐC DEMO 7 NGÀY — CHƠI TIẾP TỚI NGÀY 30!]</color>"
                : "";
            UIBuilder.CreateText("Head", card.transform, $"SỔ SÁCH CUỐI NGÀY {sum.Day}/30{demoNote}", 21, UIPalette.GoldBright, TextAnchor.MiddleLeft, true, new Vector2(0.02f, 0.90f), new Vector2(0.98f, 0.98f));

            // Left: Daily Financial Breakdown & Debt Status
            var left = UIBuilder.CreatePanel("ReportLeft", card.transform, new Vector2(0.02f, 0.15f), new Vector2(0.49f, 0.88f), UIPalette.Paper);
            long dueTonight = st.GetWeeklyDebtInstallmentForDay(st.CurrentDay);
            string dueLine = dueTonight > 0
                ? $"\n<color=#B02026><b>⚠ TỐI NAY PHẢI ĐÓNG NỢ TUẦN: {SurvivalStats.FormatVnd(dueTonight)}!</b></color>"
                : $"\nMốc trả nợ tiếp theo: Ngày {st.GetNextDebtDueDay()}";

            string highlights = sum.Highlights.Count > 0 ? "\n<b>Điểm nhấn trong ngày:</b>\n• " + string.Join("\n• ", sum.Highlights.Take(4)) : "";
            string report =
                $"<i>\"{sum.Headline}\"</i>\n\n" +
                $"• Lời bán vé & hoa hồng: <b>+{SurvivalStats.FormatVnd(sum.TicketSalesProfit)}</b>\n" +
                $"• Vé ế ôm trúng / mất: +{SurvivalStats.FormatVnd(sum.HeldTicketWinnings)} / -{SurvivalStats.FormatVnd(sum.HeldTicketLoss)}\n" +
                $"• Lô đề ngầm: <b>{SurvivalStats.FormatVnd(sum.LoDeNetProfit)}</b> · Mảng tối: <b>{SurvivalStats.FormatVnd(sum.UnderworldNetProfit)}</b>\n" +
                $"• Thiệt hại vé giả / Chi phí: -{SurvivalStats.FormatVnd(sum.FraudLoss + sum.ExpensesAndFines)}\n" +
                $"<b>VỐN HIỆN TẠI: <color=#B02026>{SurvivalStats.FormatVnd(st.Money)}</color></b> · Nợ gia đình: {SurvivalStats.FormatVnd(st.TotalDebtRemaining)}" +
                dueLine + highlights;

            UIBuilder.CreateText("ReportTxt", left.transform, report, 14, UIPalette.Ink, TextAnchor.UpperLeft);

            // Right: Shop Upgrades & Anh Hai Bến Phà Loan Shark
            var right = UIBuilder.CreatePanel("ShopRight", card.transform, new Vector2(0.51f, 0.15f), new Vector2(0.98f, 0.88f), new Color(0.14f, 0.09f, 0.08f, 1f));
            UIBuilder.CreateText("ShopHead", right.transform, "NÂNG CẤP QUẦY & VAY NÓNG GIANG HỒ", 17, UIPalette.GoldBright, TextAnchor.UpperCenter, true, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));

            UIBuilder.CreateScrollContainer("UpgList", right.transform, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.86f), out var uContent);
            foreach (var upg in UpgradeDatabase.AllUpgrades)
            {
                bool owned = st.HasUpgrade(upg.Id);
                var row = new GameObject($"Upg_{upg.Id}", typeof(RectTransform));
                row.transform.SetParent(uContent, false);
                row.AddComponent<LayoutElement>().minHeight = 56f;
                row.AddComponent<Image>().color = owned ? new Color(0.18f, 0.28f, 0.18f, 1f) : UIPalette.WoodMid;

                UIBuilder.CreateText("UT", row.transform, $"<b>{upg.Name}</b> ({SurvivalStats.FormatVnd(upg.Cost)})\n<size=12>{upg.Description}</size>", 13, UIPalette.PaperLight, TextAnchor.MiddleLeft, false, new Vector2(0.02f, 0f), new Vector2(0.73f, 1f));
                string uId = upg.Id;
                var b = UIBuilder.CreateButton("BuyBtn", row.transform, owned ? "ĐÃ CÓ" : "MUA", owned ? UIPalette.WoodDark : UIPalette.Gold, owned ? UIPalette.SafeGreen : UIPalette.Ink, () =>
                {
                    _audio?.PlaySfx("sfx_money_clink");
                    _session.BuyUpgrade(uId);
                    OpenNightLedgerModal();
                }, 14, new Vector2(0.75f, 0.12f), new Vector2(0.98f, 0.88f));
                b.interactable = !owned && st.Money >= upg.Cost;
            }

            // Loan Shark Bar at bottom of right panel
            if (st.LoanSharkDebt > 0)
            {
                UIBuilder.CreateButton("PaySharkBtn", right.transform, $"TRẢ NỢ NÓNG ANH HAI BẾN PHÀ ({SurvivalStats.FormatVnd(st.LoanSharkDebt)})",
                    UIPalette.SafeGreen, Color.white, () => { _audio?.PlaySfx("sfx_money_clink"); _session.PayLoanSharkDebt(); OpenNightLedgerModal(); },
                    14, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.15f));
            }
            else
            {
                UIBuilder.CreateButton("BorrowSharkBtn", right.transform, "VAY NÓNG ANH HAI BẾN PHÀ (+3 tr ngay · Lãi 25%!)",
                    UIPalette.LacquerRed, UIPalette.GoldBright, () => { _audio?.PlaySfx("sfx_lose_thud"); _session.BorrowFromLoanShark(3000000); OpenNightLedgerModal(); },
                    14, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.15f));
            }

            // Bottom Next Day / Pay Debt Button
            string nextLbl = dueTonight > 0
                ? $"ĐÓNG NỢ TUẦN ({SurvivalStats.FormatVnd(dueTonight)}) & SANG NGÀY {st.CurrentDay + 1} ▶"
                : (st.CurrentDay >= SurvivalStats.MaxDays ? "TỔNG KẾT CHIẾN DỊCH 30 NGÀY ▶" : $"NGHỈ NGƠI → SANG NGÀY {st.CurrentDay + 1} ▶");

            UIBuilder.CreateButton("NextDayBtn", card.transform, nextLbl, UIPalette.SafeGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_calendar_tear");
                CloseModal();
                _session.PayDebtAndAdvanceToNextDay();
            }, 20, new Vector2(0.20f, 0.02f), new Vector2(0.80f, 0.12f));
        }

        // --- OVERLAY: 6 ENDINGS ---
        public void OpenEndingModal()
        {
            CloseModal();
            bool isOccult = _session.ActiveEnding == EndingType.OccultGhostKeeper;
            bool isBad = _session.ActiveEnding == EndingType.ArrestedInPrison || _session.ActiveEnding == EndingType.BankruptFleeByBoat;
            string bgKey = isOccult ? "Sprites/Backgrounds/bg_night_occult" : "Sprites/Backgrounds/bg_sunset_415";

            var bg = UIBuilder.CreatePanel("EndingScreen", _modalHost, Vector2.zero, Vector2.one, Color.white, bgKey);
            var dim = UIBuilder.CreatePanel("Dim", bg.transform, Vector2.zero, Vector2.one, isOccult ? UIPalette.OccultDark : UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("EndCard", dim.transform, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = isOccult ? UIPalette.OccultGlow : (isBad ? UIPalette.DangerRed : UIPalette.GoldBright);
            outl.effectDistance = new Vector2(4f, -4f);

            UIBuilder.CreateText("EndTitle", card.transform, _session.EndingTitle, 28,
                isOccult ? UIPalette.OccultGlow : (isBad ? UIPalette.DangerRed : UIPalette.GoldBright),
                TextAnchor.MiddleCenter, true, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.94f));

            var st = _session.Stats;
            string statsLine = $"\n\n<color=#FFE47A>Tổng kết:</color> Ngày {st.CurrentDay}/30 · Vốn cuối: {SurvivalStats.FormatVnd(st.Money)} · Nghiệp: {st.Karma:+#;-#;0} · Heat: {st.PoliceHeat} · Lộc Âm: {st.OccultPactCount} · Tráo vé: {st.TimesSwappedTickets}";
            UIBuilder.CreateText("EndBody", card.transform, _session.EndingNarrative + statsLine, 18, UIPalette.PaperLight, TextAnchor.MiddleCenter, false, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.72f));

            if (_session.CanContinueIntoEndless)
            {
                UIBuilder.CreateButton("EndlessBtn", card.transform, "LEO CẤP ĐẠI LÝ (ENDLESS MODE) ▶", UIPalette.SafeGreen, Color.white, () =>
                {
                    _audio?.PlaySfx("sfx_win_chime");
                    CloseModal();
                    _session.ContinueIntoEndlessMode();
                }, 18, new Vector2(0.08f, 0.06f), new Vector2(0.52f, 0.20f));

                UIBuilder.CreateButton("ReplayBtn", card.transform, "CHƠI LẠI TỪ NGÀY 1", UIPalette.LacquerRed, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 18, new Vector2(0.55f, 0.06f), new Vector2(0.92f, 0.20f));
            }
            else
            {
                UIBuilder.CreateButton("ReplayBtn", card.transform, "CHƠI LẠI TỪ NGÀY 1 (THỬ BUILD VÍA QUÁN KHÁC!)", UIPalette.LacquerRed, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 19, new Vector2(0.16f, 0.06f), new Vector2(0.84f, 0.20f));
            }
        }

        // --- OVERLAY: ROGUELITE RELIC DRAFT (PICK 1 OF 3 VÍA QUÁN) ---
        public void OpenRelicDraftModal()
        {
            CloseModal();
            var offer = _session.Relics.PendingDraftChoices;
            if (offer == null || offer.Count == 0) return;

            var dim = UIBuilder.CreatePanel("RelicDraftModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("DraftBoard", dim.transform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.GoldBright;
            outl.effectDistance = new Vector2(3f, -3f);

            UIBuilder.CreateText("Head", card.transform,
                $"<color=#FFE47A><b>CHỌN 1 TRONG 3 THẺ VÍA QUÁN / BÙA NGHỀ ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})</b></color>",
                22, UIPalette.GoldBright, TextAnchor.MiddleCenter, true, new Vector2(0.04f, 0.85f), new Vector2(0.96f, 0.97f));

            var row = UIBuilder.CreateRect("RelicRow", card.transform, new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.83f), Vector2.zero, Vector2.zero);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            foreach (var r in offer)
            {
                var col = UIBuilder.CreatePanel($"Card_{r.Id}", row, Vector2.zero, Vector2.one, UIPalette.LacquerDark);
                var cOut = col.gameObject.AddComponent<Outline>();
                cOut.effectColor = UIPalette.Gold;
                cOut.effectDistance = new Vector2(2f, -2f);

                var ic = UIBuilder.CreatePanel("CharmIcon", col.transform, new Vector2(0.32f, 0.68f), new Vector2(0.68f, 0.94f), Color.white, "Sprites/Props/relic_charm");
                ic.preserveAspect = true;

                UIBuilder.CreateText("Name", col.transform,
                    $"<color=#FFE47A><b>{r.Name}</b></color>\n<size=13><color=#44ECB8>[Build: {r.TagVietnamese}]</color></size>",
                    18, UIPalette.GoldBright, TextAnchor.UpperCenter, true, new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.68f));

                UIBuilder.CreateText("Effect", col.transform,
                    $"<b>{r.MechanicalEffect}</b>\n\n<size=13><i>\"{r.FlavorLine}\"</i></size>",
                    14, UIPalette.PaperLight, TextAnchor.UpperCenter, false, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.50f));

                string rid = r.Id;
                UIBuilder.CreateButton("PickBtn", col.transform, "CHỌN VÍA NÀY!", UIPalette.Gold, UIPalette.Ink, () =>
                {
                    _audio?.PlaySfx("sfx_win_chime");
                    CloseModal();
                    _session.PickDraftRelic(rid);
                }, 16, new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.16f));
            }

            UIBuilder.CreateButton("SkipDraftBtn", card.transform, "Bỏ qua lượt bốc bùa này", UIPalette.WoodMid, UIPalette.Paper, () =>
            {
                CloseModal();
                _session.SkipRelicDraft();
            }, 14, new Vector2(0.36f, 0.03f), new Vector2(0.64f, 0.11f));
        }

        // --- DRAWER: EQUIPPED RELICS VIEWER ---
        public void OpenRelicsEquippedModal()
        {
            CloseModal();
            var dim = UIBuilder.CreatePanel("RelicView", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("Card", dim.transform, new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.88f), UIPalette.WoodDark);
            UIBuilder.CreateText("Head", card.transform, $"VÍA QUÁN ĐANG KÍCH HOẠT ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})", 21, UIPalette.GoldBright, TextAnchor.MiddleLeft, true, new Vector2(0.03f, 0.86f), new Vector2(0.80f, 0.97f));
            UIBuilder.CreateButton("CloseBtn", card.transform, "ĐÓNG [X]", UIPalette.LacquerRed, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.82f, 0.87f), new Vector2(0.97f, 0.96f));

            UIBuilder.CreateScrollContainer("RelicList", card.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.84f), out var c);
            if (_session.Relics.ActiveRelicIds.Count == 0)
            {
                var empty = UIBuilder.CreateText("Empty", c, "Chưa có thẻ Vía Quán nào.\n(Tối Ngày 3, 6, 10, 15, 22 bạn sẽ được bốc 1 trong 3 thẻ Bùa Nghề để dựng Build riêng!)", 16, UIPalette.Paper, TextAnchor.MiddleCenter);
                empty.gameObject.AddComponent<LayoutElement>().minHeight = 90f;
                return;
            }
            foreach (var id in _session.Relics.ActiveRelicIds)
            {
                var r = RelicSynergyEngine.GetById(id);
                if (r == null) continue;
                var row = new GameObject($"Eq_{r.Id}", typeof(RectTransform));
                row.transform.SetParent(c, false);
                row.AddComponent<LayoutElement>().minHeight = 68f;
                row.AddComponent<Image>().color = UIPalette.LacquerDark;
                UIBuilder.CreateText("T", row.transform, $"<color=#FFE47A><b>{r.Name}</b></color> <color=#44ECB8>[{r.TagVietnamese}]</color>\n{r.MechanicalEffect}", 14, UIPalette.PaperLight);
            }
        }

        // --- MINI-GAME: DEALER'S LIFE PSYCHOLOGICAL HAGGLE ---
        public void OpenHaggleModal()
        {
            CloseModal();
            var h = _session.Haggle.Current;
            if (h == null || !h.IsActive) return;

            var dim = UIBuilder.CreatePanel("HaggleModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("HaggleCard", dim.transform, new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.88f), UIPalette.WoodDark);
            var outl = card.gameObject.AddComponent<Outline>();
            outl.effectColor = UIPalette.GoldBright;
            outl.effectDistance = new Vector2(3f, -3f);

            var npcImg = UIBuilder.CreatePanel("NpcP", card.transform, new Vector2(0.03f, 0.44f), new Vector2(0.24f, 0.92f), Color.white, h.PortraitPath);
            npcImg.preserveAspect = true;

            var itemImg = UIBuilder.CreatePanel("ItemP", card.transform, new Vector2(0.78f, 0.56f), new Vector2(0.96f, 0.92f), Color.white, "Sprites/Props/wedding_ring");
            itemImg.preserveAspect = true;

            UIBuilder.CreateText("Head", card.transform,
                $"<color=#FFE47A><b>MẶC CẢ & ĐỌC VỊ — {h.CounterpartyName}</b></color>\n{h.ItemTitle}",
                19, UIPalette.GoldBright, TextAnchor.UpperLeft, true, new Vector2(0.26f, 0.72f), new Vector2(0.76f, 0.94f));

            string pCol = h.Patience > 45 ? "#88EE99" : (h.Patience > 22 ? "#FFE47A" : "#FF4444");
            string offerLine = h.Context == HaggleContext.PawnWeddingRing
                ? $"Giá bạn bỏ ra cầm: <color=#FFE47A><b>{SurvivalStats.FormatVnd(Math.Abs(h.ComputedPlayerCashDelta))}</b></color> ({h.CurrentDealRatio * 100f:0}% giá trị — càng THẤP càng lời!)"
                : $"Phần bạn nhận được: <color=#88EE99><b>+{SurvivalStats.FormatVnd(h.ComputedPlayerCashDelta)}</b></color> ({h.CurrentDealRatio * 100f:0}%)";

            UIBuilder.CreateText("HaggleBody", card.transform,
                $"<i>\"{h.LastNpcLine}\"</i>\n\nKiên nhẫn khách: <color={pCol}><b>{h.Patience}/{h.MaxPatience}</b></color>\n{offerLine}",
                16, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.26f, 0.36f), new Vector2(0.96f, 0.72f));

            UIBuilder.CreateButton("SoftBtn", card.transform, "ÉP GIÁ NHẸ (An toàn)", UIPalette.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.Haggle.PushSoft();
                if (_session.Haggle.Current.DealFailed) { CloseModal(); _session.FinishHaggleAndContinue(false); }
                else OpenHaggleModal();
            }, 15, new Vector2(0.04f, 0.19f), new Vector2(0.35f, 0.33f));

            UIBuilder.CreateButton("HardBtn", card.transform, "CHẶT CHÉM GẮT! (Lời đậm · Rủi ro)", UIPalette.LacquerRed, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_stamp_reject");
                _session.Haggle.PushHard();
                if (_session.Haggle.Current.DealFailed) { CloseModal(); _session.FinishHaggleAndContinue(false); }
                else OpenHaggleModal();
            }, 15, new Vector2(0.37f, 0.19f), new Vector2(0.68f, 0.33f));

            UIBuilder.CreateButton("TeaBtn", card.transform, h.TeaOffered ? "ĐÃ MỜI TRÀ" : "MỜI TRÀ ĐÁ (+Kiên nhẫn)", UIPalette.WoodMid, UIPalette.OccultGlow, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.Haggle.OfferTeaAndSweetTalk();
                OpenHaggleModal();
            }, 15, new Vector2(0.70f, 0.19f), new Vector2(0.96f, 0.33f));

            UIBuilder.CreateButton("AcceptHaggleBtn", card.transform, "CHỐT KÈO NÀY NGAY! ✓", UIPalette.SafeGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_money_clink");
                CloseModal();
                _session.FinishHaggleAndContinue(true);
            }, 18, new Vector2(0.04f, 0.04f), new Vector2(0.64f, 0.16f));

            UIBuilder.CreateButton("WalkBtn", card.transform, "THÔI BỎ QUA", UIPalette.WoodMid, UIPalette.Paper, () =>
            {
                CloseModal();
                _session.FinishHaggleAndContinue(false);
            }, 16, new Vector2(0.66f, 0.04f), new Vector2(0.96f, 0.16f));
        }

        // --- PERSISTENT META-PROGRESSION ALBUM (TỦ KỶ VẬT) ---
        public void OpenMetaAlbumModal()
        {
            CloseModal();
            var m = _session.Meta;
            var dim = UIBuilder.CreatePanel("AlbumModal", _modalHost, Vector2.zero, Vector2.one, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePanel("AlbumCard", dim.transform, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f), UIPalette.WoodDark);
            UIBuilder.CreateText("Head", card.transform, "TỦ KỶ VẬT BẾN SÔNG (TIẾN TRÌNH XUYÊN LƯỢT CHƠI)", 21, UIPalette.GoldBright, TextAnchor.MiddleLeft, true, new Vector2(0.03f, 0.88f), new Vector2(0.80f, 0.98f));
            UIBuilder.CreateButton("BackBtn", card.transform, "QUAY LẠI", UIPalette.LacquerRed, UIPalette.GoldBright, () => OpenTitleScreen(), 16, new Vector2(0.82f, 0.89f), new Vector2(0.97f, 0.97f));

            string[] endingNames =
            {
                "1. Nghĩa Tình Bến Nước", "2. Ông Trùm Ngầm Miền Tây", "3. Bóc Lịch Trong Trại",
                "4. Bể Hụi Bỏ Xứ", "5. Chủ Quầy Bến Đò Ma (Bí Mật)", "6. Trời Cho Đổi Đời (Độc Đắc)",
                "7. Giải Oan Khúc Sông (True Secret)", "8. Tổng Đại Lý Cấp 1 Miền Tây (Endless 60 Ngày)"
            };
            string endList = "";
            for (int i = 0; i < endingNames.Length; i++)
            {
                bool got = m.UnlockedEndingIds.Contains(i + 1);
                endList += got ? $"<color=#88EE99>✓ {endingNames[i]}</color>\n" : $"<color=#888078>? {endingNames[i]} (Chưa mở)</color>\n";
            }

            string body =
                $"<b>Tổng số lượt mở sạp:</b> {m.TotalRunsPlayed} · <b>Kỷ lục ngày cao nhất:</b> Ngày {m.HighestDayReached} · <b>Tháng Cô Hồn đã mở:</b> Cấp {m.MaxAscensionUnlocked}/5\n" +
                $"<b>Sổ Mơ đã giải trúng:</b> {m.SolvedDreamIds.Count}/30 · <b>Thẻ Vía Quán đã sưu tầm:</b> {m.DiscoveredRelicIds.Count}/15\n\n" +
                $"<color=#FFE47A><b>BỘ SƯU TẬP 8 KẾT CỤC:</b></color>\n{endList}";
            UIBuilder.CreateText("AlbumBody", card.transform, body, 16, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.86f));
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Animate Counterfeit Razor/Glue needles
            if (_counterfeitPlaying)
            {
                if (_capturedScrape01 < 0f && _razorCursorRt != null)
                {
                    _razorNeedlePos += _razorDir * dt * (1.2f + _counterfeitTier * 0.45f);
                    if (_razorNeedlePos >= 0.95f) { _razorNeedlePos = 0.95f; _razorDir = -1f; }
                    if (_razorNeedlePos <= 0.05f) { _razorNeedlePos = 0.05f; _razorDir = 1f; }
                    _razorCursorRt.anchorMin = new Vector2(_razorNeedlePos - 0.02f, 0f);
                    _razorCursorRt.anchorMax = new Vector2(_razorNeedlePos + 0.02f, 1f);
                }
                else if (_capturedScrape01 >= 0f && _glueCursorRt != null)
                {
                    _glueNeedlePos += _glueDir * dt * (1.35f + _counterfeitTier * 0.45f);
                    if (_glueNeedlePos >= 0.95f) { _glueNeedlePos = 0.95f; _glueDir = -1f; }
                    if (_glueNeedlePos <= 0.05f) { _glueNeedlePos = 0.05f; _glueDir = 1f; }
                    _glueCursorRt.anchorMin = new Vector2(_glueNeedlePos - 0.02f, 0f);
                    _glueCursorRt.anchorMax = new Vector2(_glueNeedlePos + 0.02f, 1f);
                }
            }

            // Animate Sleight-of-Hand Swap countdown
            if (_swapModalActive && _swapDistracted)
            {
                _swapTimer -= dt;
                if (_swapTimerText != null)
                    _swapTimerText.text = $"<color=#FF4444><b>ÔNG TƯ ĐANG NHÌN RA SÔNG — CÒN {_swapTimer:0.0}s ĐỂ TRÁO VÉ!!</b></color>";
                if (_swapTimer <= 0f)
                {
                    CloseModal();
                    _session.ResolvePrizeClaim("swap", distractionUsed: false, swapSpeed01: 0f);
                }
            }

            // Animate Police Raid panic hide countdown
            if (_raidOverlayActive && _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.InPanicHidePhase)
            {
                var raid = _session.PoliceRaid.CurrentRaid;
                raid.HideTimeRemaining -= dt;
                if (_raidCountdownText != null)
                    _raidCountdownText.text = $"<color=#FF4444><b>CÔNG AN XÃ ẬP VÔ KIỂM TRA!</b></color>\n{raid.InspectorLine}\n<size=24>CÒN: <b>{Mathf.Max(0f, raid.HideTimeRemaining):0.0} giây</b></size>";

                if (raid.HideTimeRemaining <= 0f)
                {
                    _session.FinishRaidHidingAndInspect();
                    if (!raid.IsActive) CloseModal();
                    else RebuildRaidBody();
                }
            }
        }
    }
}
