using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    /// <summary>
    /// Tactile Razor Scrub area for the Counterfeit Forgery Workshop.
    /// Dragging back-and-forth erases old ink while building paper tear stress if scrubbed too fast!
    /// </summary>
    public class RazorScrubPad : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        public Action<float> OnScrubDelta;

        public void OnDrag(PointerEventData eventData)
        {
            float mag = eventData.delta.magnitude;
            OnScrubDelta?.Invoke(Mathf.Clamp(mag * 0.0055f, 0.01f, 0.22f));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnScrubDelta?.Invoke(0.14f);
        }
    }

    public class DrawersAndMiniGamesUI : MonoBehaviour
    {
        private GameSessionController _session;
        private AudioController _audio;
        private Action _onSaveRequested;
        private Action _onLoadRequested;
        private RectTransform _modalHost;

        // Hands-On Scrub & Align Counterfeit Workshop state
        private int _counterfeitTier = 1;
        private float _inkRemaining01 = 1.0f;
        private float _paperTearStress01 = 0.0f;
        private bool _paperTorn = false;
        private int _digitOffsetPx = -6; // Target is 0 (-10..+10)
        private Text _forgedDigitOldText;
        private RectTransform _forgedDigitNewRt;
        private Text _forgeReadoutText;

        // Live Step-by-Step 16:15 Radio Broadcast state
        private bool _radioLiveActive;
        private int _radioRevealStep; // 0..9 (G8 -> G7 -> G6 -> G5 -> G4 -> G3 -> G2 -> G1 -> Special!)
        private float _radioStepTimer;
        private Text _radioBoardText;
        private Text _radioTicketCheckText;
        private GameObject _radioFinishBtnObj;

        // Sleight-of-Hand Ticket Swap Mini-Game state
        private bool _swapModalActive;
        private bool _swapDistracted;
        private float _swapTimer;
        private Text _swapTimerText;
        private Button _swapGrabBtn;

        // Police Raid 7-Second Panic Hide Overlay state
        private bool _raidOverlayActive;
        private Text _raidCountdownText;
        private RectTransform _raidContentRoot;

        public void Build(Transform root, GameSessionController session, AudioController audio, Action onSave, Action onLoad)
        {
            _session = session;
            _audio = audio;
            _onSaveRequested = onSave;
            _onLoadRequested = onLoad;

            _modalHost = UIBuilder.CreateRect("ModalOverlayHost", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public void SyncPhaseModals()
        {
            if (_session == null) return;
            bool raidOn = _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.IsActive;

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
            {
                if (!_radioLiveActive) OpenRadio1615Modal();
            }
            else if (_session.Phase == DayPhase.NightLedger)
                OpenNightLedgerModal();
            else if (_session.Phase == DayPhase.Ending)
                OpenEndingModal();
            else if (_raidOverlayActive || _radioLiveActive)
            {
                CloseModal();
            }
        }

        public void CloseModal()
        {
            _radioLiveActive = false;
            _swapModalActive = false;
            _raidOverlayActive = false;
            for (int i = _modalHost.childCount - 1; i >= 0; i--)
                Destroy(_modalHost.GetChild(i).gameObject);
        }

        // --- TITLE SCREEN (100% 9-SLICE PIXEL UI & TINY5 / VT323 TYPOGRAPHY) ---
        public void OpenTitleScreen()
        {
            CloseModal();
            var bg = UIBuilder.CreateSprite("TitleBG", _modalHost, Vector2.zero, Vector2.one, "Sprites/Backgrounds/bg_sunset_415", preserveAspect: false);
            var dim = UIBuilder.CreateDimmer("Dim", bg.transform, new Color(0.06f, 0.03f, 0.04f, 0.58f));

            var card = UIBuilder.CreatePixelBox("TitleBoard", dim.transform, new Vector2(0.11f, 0.09f), new Vector2(0.89f, 0.91f), PixelBoxStyle.Wood);
            UIBuilder.CreateSprite("Icon", card.transform, new Vector2(0.05f, 0.32f), new Vector2(0.35f, 0.88f), "Sprites/UI/app_icon");

            UIBuilder.CreateText("Logo", card.transform, "4h15", 48, UIPalette.GoldBright, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.38f, 0.72f), anchorMax: new Vector2(0.96f, 0.94f), pixelShadow: true);

            UIBuilder.CreateText("SubLogo", card.transform, "LỘC ĐỜI BẾN SÔNG", 24, UIPalette.LacquerRed, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.38f, 0.62f), anchorMax: new Vector2(0.96f, 0.74f), pixelShadow: true);

            UIBuilder.CreateText("Desc", card.transform,
                "Trông sạp vé số gỗ đầu bến đò miền Tây.\n" +
                "Lật Sổ Mơ đoán số, đếm từng tờ tiền lẻ thối khách, rọi đèn UV bắt vé cạo sửa & tờ 500 ngàn giả, hay lén mở hộc gầm bàn ghi phơi đề và cạo vé cùng Lão Bảy...\n" +
                $"<color=#44ECB8>{_session.Meta.GetCompletionSummary()}</color>",
                18, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.38f, 0.35f), anchorMax: new Vector2(0.96f, 0.62f));

            string ascText = _session.Meta.SelectedAscension == 0
                ? "CHẾ ĐỘ: BẾN ĐÒ THƯỜNG"
                : $"THÁNG CÔ HỒN · CẤP {_session.Meta.SelectedAscension}";
            UIBuilder.CreatePixelButton("AscToggle", card.transform, ascText, PixelButtonStyle.Wood, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                int maxA = Math.Max(0, _session.Meta.MaxAscensionUnlocked);
                _session.Meta.SelectedAscension = maxA == 0 ? 0 : (_session.Meta.SelectedAscension + 1) % (maxA + 1);
                OpenTitleScreen();
            }, 16, new Vector2(0.38f, 0.25f), new Vector2(0.73f, 0.34f));

            UIBuilder.CreatePixelButton("AlbumBtn", card.transform, "TỦ KỶ VẬT", PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                OpenMetaAlbumModal();
            }, 16, new Vector2(0.75f, 0.25f), new Vector2(0.95f, 0.34f));

            UIBuilder.CreatePixelButton("StartBtn", card.transform, "MỞ SẠP MỚI", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_calendar_tear");
                CloseModal();
                _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
            }, 24, new Vector2(0.38f, 0.11f), new Vector2(0.68f, 0.23f));

            UIBuilder.CreatePixelButton("ContinueBtn", card.transform, "CHƠI TIẾP", PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                CloseModal();
                _onLoadRequested?.Invoke();
            }, 16, new Vector2(0.70f, 0.11f), new Vector2(0.87f, 0.23f));

            UIBuilder.CreatePixelButton("HelpBtn", card.transform, "?", PixelButtonStyle.PaperTag, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                OpenQuickGuideModal();
            }, 24, new Vector2(0.89f, 0.11f), new Vector2(0.95f, 0.23f));

            UIBuilder.CreateText("Legal", card.transform,
                "Trò chơi mô phỏng hư cấu lấy cảm hứng văn hóa sông nước Nam Bộ · Không có đánh bạc bằng tiền thật.",
                18, UIPalette.Paper, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.04f, 0.01f), anchorMax: new Vector2(0.96f, 0.09f));
        }

        public void OpenQuickGuideModal()
        {
            CloseModal();
            var dim = UIBuilder.CreateDimmer("GuideDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("GuideSheet", dim.transform, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f), PixelBoxStyle.Paper);

            UIBuilder.CreateText("Head", card.transform, "CẨM NANG TRÔNG SẠP VÉ BẾN ĐÒ", 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.86f), anchorMax: new Vector2(0.80f, 0.97f));
            UIBuilder.CreatePixelButton("Back", card.transform, "ĐÓNG", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => OpenTitleScreen(), 16, new Vector2(0.82f, 0.87f), new Vector2(0.96f, 0.96f));

            string body =
                "• <b>Đầu ngày (07:00):</b> Đọc tờ <b>Tin Xóm Sông</b> trên mặt bàn, chạm tờ lịch trên cột gỗ để xé và chạm khám thờ Ông Địa thắp nhang coi điềm khói.\n" +
                "• <b>Bán vé & Thối tiền:</b> Bấm <b>SỔ MƠ</b> ở kệ trái để mở sách ngay nửa bàn phải (vừa coi số vừa rút vé!). Đếm đúng các tờ tiền lẻ (`10k..100k`) để thối cho khách — thối thiếu coi chừng bị khách chửi!\n" +
                "• <b>15:45 & Đài 16:15:</b> Giữ lại vé ế muốn tự cầu may trước 16:00, rồi nghe Radio đọc từng giải từ Giải Tám tới Độc Đắc!\n" +
                "• <b>Đổi thưởng & Bắt giả (16:45):</b> Mở <b>TỜ DÒ SỐ</b> cạnh tờ vé khách đưa, cầm <b>KÍNH LÚP</b> kéo rà qua từng con số tìm vết cạo/dán keo, và rọi <b>ĐÈN UV</b> kiểm tra hoa văn bảo an (cả trên tờ 500 ngàn!).\n" +
                "• <b>Hộc Gầm Bàn:</b> Nơi cất Sổ Lô Đề và Bàn Cạo Dao Lam. Hễ thấy vỏ lãi Công An tuần tra ngoài sông hay nghe tiếng còi hụ, phải giấu sạch tang vật trong vài giây!";
            UIBuilder.CreateScrollContainer("GuideScroll", card.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.84f), out var gc, transparentBg: true);
            var gt = UIBuilder.CreateText("Body", gc, body, 18, UIPalette.Ink, TextAnchor.UpperLeft, padding: new Vector2(6f, 4f));
            gt.gameObject.AddComponent<LayoutElement>().minHeight = 320f;
        }

        // --- DIEGETIC PERSONAL POCKET NOTEBOOK ([SỔ] BUTTON ON ROOF PLAQUE) ---
        public void OpenPocketLedgerModal()
        {
            CloseModal();
            var st = _session.Stats;
            var dim = UIBuilder.CreateDimmer("PocketDim", _modalHost, UIPalette.DarkOverlay);
            var note = UIBuilder.CreatePixelBox("PocketNote", dim.transform, new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.88f), PixelBoxStyle.Paper);

            UIBuilder.CreateText("Head", note.transform, "SỔ TAY CHỦ SẠP", 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.80f, 0.96f));
            UIBuilder.CreatePixelButton("Close", note.transform, "CẤT SỔ", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.81f, 0.86f), new Vector2(0.96f, 0.95f));

            string heatDesc = st.PoliceHeat >= 65 ? "Vỏ lãi Công An lượn sát cầu tàu liên tục — cực kỳ nguy hiểm!"
                : (st.PoliceHeat >= 30 ? "Dân phòng xã bắt đầu để ý ngó nghiêng quanh sạp." : "Bến sông yên ả, chưa ai nghi ngờ.");
            string karmaDesc = st.Karma <= -35 ? "Khói nhang bay ngược lạnh lẽo, đêm đến dễ gặp xuồng lạ..."
                : (st.Karma >= 30 ? "Bà con xóm sông quý mến, hương đèn Ông Địa ấm cúng." : "Bình thường như bao sạp nhỏ ven sông.");
            string sellersInfo = string.Join(" · ", _session.Sellers.Sellers.Select(s => s.HasQuit ? $"{s.Name} (Đã nghỉ)" : $"{s.Name} ({s.Loyalty}%)"));

            int dueDay = st.GetNextDebtDueDay();
            string debtLine = dueDay > 0
                ? $"Tổng nợ gia đình còn: <b>{st.TotalDebtRemaining:N0} đ</b> (Kỳ góp Ngày {dueDay}: <color=#9E1B22><b>{_session.Stats.GetWeeklyDebtInstallmentForDay(dueDay):N0} đ</b></color>)"
                : "Đã trả dứt nợ gia đình!";
            string sharkLine = st.LoanSharkDebt > 0 ? $"\nNợ nóng Anh Hai Bến Phà: <color=#9E1B22><b>{st.LoanSharkDebt:N0} đ</b></color>" : "";

            string txt =
                $"• {debtLine}{sharkLine}\n" +
                $"• <b>Tiếng tăm bến đò:</b> {st.Reputation}/100\n" +
                $"• <b>Tình hình tuần tra:</b> {heatDesc}\n" +
                $"• <b>Vía sạp & Khám thờ:</b> {karmaDesc}\n" +
                $"• <b>Mối bán dạo:</b> {sellersInfo}";
            UIBuilder.CreateScrollContainer("PocketScroll", note.transform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.83f), out var pc, transparentBg: true);
            var pTxt = UIBuilder.CreateText("Txt", pc, txt, 18, UIPalette.Ink, TextAnchor.UpperLeft, padding: new Vector2(6f, 4f));
            pTxt.gameObject.AddComponent<LayoutElement>().minHeight = 250f;
        }

        // --- HANDS-ON UNDERWORLD DRAWER: SỔ LÔ ĐỀ + DIRECT RAZOR SCRUB & ALIGN FORGERY! ---
        public void OpenUnderworldModal()
        {
            CloseModal();
            var dim = UIBuilder.CreateDimmer("UnderDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("UnderBox", dim.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform, "HỘC BÀN BÍ MẬT DƯỚI QUẦY", 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.88f), anchorMax: new Vector2(0.80f, 0.98f), pixelShadow: true);
            UIBuilder.CreatePixelButton("SlamBtn", card.transform, "ĐÓNG HỘC", PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_drawer_slam"); CloseModal(); }, 16, new Vector2(0.82f, 0.89f), new Vector2(0.97f, 0.97f));

            // Left: Lined Grid Sổ Lô Đề
            var left = UIBuilder.CreatePixelBox("LoDeBook", card.transform, new Vector2(0.02f, 0.04f), new Vector2(0.47f, 0.86f), PixelBoxStyle.Paper);
            UIBuilder.CreateText("LH", left.transform, "VỞ Ô LY GHI PHƠI ĐỀ", 16, UIPalette.LacquerRed, TextAnchor.UpperCenter,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.88f), anchorMax: new Vector2(0.97f, 0.98f));

            if (!_session.Stats.UnlockedLoDe)
            {
                UIBuilder.CreateText("NoLD", left.transform, "Cuốn vở còn trắng tinh.\n(Khách quen sẽ gạ ghi số ngầm từ Ngày 3.)", 20, UIPalette.InkSoft, TextAnchor.MiddleCenter);
            }
            else
            {
                UIBuilder.CreateScrollContainer("LDScroll", left.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.86f), out var lc, transparentBg: true);
                if (_session.Underworld.ActiveLoDeBets.Count == 0)
                {
                    var emp = UIBuilder.CreateText("Emp", lc, "Chưa ghi tờ phơi nào.", 18, UIPalette.InkSoft);
                    emp.gameObject.AddComponent<LayoutElement>().minHeight = 36f;
                }
                foreach (var b in _session.Underworld.ActiveLoDeBets.AsEnumerable().Reverse().Take(12))
                {
                    var row = new GameObject($"B_{b.BetId}", typeof(RectTransform));
                    row.transform.SetParent(lc, false);
                    row.AddComponent<LayoutElement>().minHeight = 52f;
                    row.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.06f);
                    string res = b.Settled
                        ? (b.PlayerNetDelta >= 0 ? $"<color=#236B2A>+{b.PlayerNetDelta:N0}đ</color>" : $"<color=#9E1B22>{b.PlayerNetDelta:N0}đ</color>")
                        : "Chờ 16:15";
                    UIBuilder.CreateText("T", row.transform, $"N{b.DayPlaced} · {b.StationCode} [<b>{b.TwoDigits}</b>] ({b.BetType}) · {b.Stake:N0}đ -> {res}", 16, UIPalette.Ink);
                }
            }

            // Right: Tactile Scrub-to-Scrape & Align-Digit Counterfeit Workshop!
            var right = UIBuilder.CreatePixelBox("ForgeBench", card.transform, new Vector2(0.49f, 0.04f), new Vector2(0.98f, 0.86f), PixelBoxStyle.DeskMat);
            UIBuilder.CreateText("FH", right.transform, "BÀN DAO LAM CẠO SỬA VÉ CŨ", 16, UIPalette.GoldBright, TextAnchor.UpperCenter,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.88f), anchorMax: new Vector2(0.97f, 0.98f));

            if (!_session.Stats.UnlockedCounterfeit)
            {
                UIBuilder.CreateText("NoCF", right.transform, "Chưa có đồ nghề.\n(Lão Bảy 'Dao Lam' ghé gạ hợp tác vào Ngày 6.)", 20, UIPalette.Paper, TextAnchor.MiddleCenter);
                return;
            }

            _inkRemaining01 = 1.0f;
            _paperTearStress01 = 0.0f;
            _paperTorn = false;
            _digitOffsetPx = -7;

            var tRow = UIBuilder.CreateRect("Tiers", right.transform, new Vector2(0.03f, 0.74f), new Vector2(0.97f, 0.86f), Vector2.zero, Vector2.zero);
            var thlg = tRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 4f;
            thlg.childControlWidth = true; thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true; thlg.childForceExpandHeight = true;

            foreach (var ts in new[] { (0, "G6 · 325k"), (1, "G5 · 600k"), (2, "G4 · 1.1tr") })
            {
                int tier = ts.Item1;
                UIBuilder.CreatePixelButton($"Tier_{tier}", tRow, ts.Item2,
                    _counterfeitTier == tier ? PixelButtonStyle.Gold : PixelButtonStyle.Wood,
                    _counterfeitTier == tier ? UIPalette.Ink : UIPalette.PaperLight,
                    () => { _counterfeitTier = tier; OpenUnderworldModal(); }, 16);
            }
            if (_session.Relics.Has("japanese_razor"))
            {
                UIBuilder.CreatePixelButton("Tier_3", tRow, "G3 · 2.5tr",
                    _counterfeitTier == 3 ? PixelButtonStyle.Gold : PixelButtonStyle.RedLacquer,
                    _counterfeitTier == 3 ? UIPalette.Ink : UIPalette.GoldBright,
                    () => { _counterfeitTier = 3; OpenUnderworldModal(); }, 16);
            }

            // Zoomed Ticket Digit Box — 6-column aligned layout so forged digit sits cleanly in exact slot #4!
            var zoomTicket = UIBuilder.CreatePixelBox("ZoomDigitPaper", right.transform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.71f), PixelBoxStyle.Paper);
            var digitRow = UIBuilder.CreateRect("SixDigitsRow", zoomTicket.transform, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.86f), Vector2.zero, Vector2.zero);
            var dhlg = digitRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 6f;
            dhlg.childControlWidth = true; dhlg.childControlHeight = true;
            dhlg.childForceExpandWidth = true; dhlg.childForceExpandHeight = true;

            string[] sampleDigits = { "7", "9", "3", "SLOT", "6", "8" };
            for (int i = 0; i < 6; i++)
            {
                if (sampleDigits[i] == "SLOT")
                {
                    var slotBox = UIBuilder.CreatePixelBox("ScrapeSlot", digitRow, Vector2.zero, Vector2.one, PixelBoxStyle.SpeechBubble);
                    _forgedDigitOldText = UIBuilder.CreateText("OldDigit", slotBox.transform, "1", 32, UIPalette.LacquerDark, TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                    _forgedDigitNewRt = UIBuilder.CreateRect("NewDigitCutout", slotBox.transform, Vector2.zero, Vector2.one, new Vector2(_digitOffsetPx * 2f, 0f), new Vector2(_digitOffsetPx * 2f, 0f));
                    var newTxt = UIBuilder.CreateText("NewDigitTxt", _forgedDigitNewRt, "8", 32, new Color(0.55f, 0.08f, 0.10f, 0.85f), TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                    newTxt.raycastTarget = false;
                }
                else
                {
                    var cell = new GameObject($"Dig_{i}", typeof(RectTransform));
                    cell.transform.SetParent(digitRow, false);
                    UIBuilder.CreateText("D", cell.transform, sampleDigits[i], 32, UIPalette.LacquerDark, TextAnchor.MiddleCenter, useTitleFont: true, padding: Vector2.zero);
                }
            }

            var scrubPad = zoomTicket.gameObject.AddComponent<RazorScrubPad>();
            scrubPad.OnScrubDelta = delta =>
            {
                if (_paperTorn) return;
                _audio?.PlaySfx("sfx_razor_scrape", 0.55f);
                float razorEase = _session.Relics.Has("japanese_razor") ? 0.55f : 1.0f;
                _inkRemaining01 = Mathf.Max(0f, _inkRemaining01 - delta);
                // Scrubbing hard after ink is already gone rips the paper!
                float tearAdd = (_inkRemaining01 <= 0.05f ? delta * 1.6f : delta * 0.45f) * razorEase;
                _paperTearStress01 = Mathf.Clamp01(_paperTearStress01 + tearAdd);
                if (_paperTearStress01 >= 1f) _paperTorn = true;
                RefreshForgeVisuals();
            };

            _forgeReadoutText = UIBuilder.CreateText("ForgeReadout", right.transform, "", 18, UIPalette.PaperLight, TextAnchor.MiddleCenter,
                anchorMin: new Vector2(0.03f, 0.21f), anchorMax: new Vector2(0.97f, 0.35f));

            // Alignment Nudge & Seal Controls
            UIBuilder.CreatePixelButton("NudgeL", right.transform, "<< TRÁI", PixelButtonStyle.Wood, UIPalette.PaperLight,
                () => { _digitOffsetPx = Mathf.Max(-10, _digitOffsetPx - 1); RefreshForgeVisuals(); }, 16, new Vector2(0.03f, 0.04f), new Vector2(0.25f, 0.19f));

            UIBuilder.CreatePixelButton("NudgeR", right.transform, "PHẢI >>", PixelButtonStyle.Wood, UIPalette.PaperLight,
                () => { _digitOffsetPx = Mathf.Min(10, _digitOffsetPx + 1); RefreshForgeVisuals(); }, 16, new Vector2(0.27f, 0.04f), new Vector2(0.49f, 0.19f));

            UIBuilder.CreatePixelButton("SealSendBtn", right.transform, "ÉP & TUỒN VÉ", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_paper_slide");
                float scrapeScore = _paperTorn ? 0.05f : Mathf.Clamp01(1f - _inkRemaining01 * 1.2f) * (1f - _paperTearStress01 * 0.35f);
                float alignTolerance = _session.Relics.Has("japanese_razor") ? 7f : 4.5f;
                float alignScore = Mathf.Clamp01(1f - Mathf.Abs(_digitOffsetPx) / alignTolerance);
                string res = _session.CraftCounterfeitTicketInDrawer(scrapeScore, alignScore, _counterfeitTier);
                _inkRemaining01 = 1f;
                _paperTearStress01 = 0f;
                _paperTorn = false;
                _digitOffsetPx = 6;
                RefreshForgeVisuals();
                UIBuilder.SetStyledText(_forgeReadoutText, res);
            }, 16, new Vector2(0.51f, 0.04f), new Vector2(0.97f, 0.19f));

            RefreshForgeVisuals();
        }

        private void RefreshForgeVisuals()
        {
            if (_forgedDigitOldText != null)
                _forgedDigitOldText.color = new Color(0.22f, 0.06f, 0.08f, _inkRemaining01);
            if (_forgedDigitNewRt != null)
            {
                _forgedDigitNewRt.offsetMin = new Vector2(_digitOffsetPx * 2f, 0f);
                _forgedDigitNewRt.offsetMax = new Vector2(_digitOffsetPx * 2f, 0f);
                _forgedDigitNewRt.gameObject.SetActive(_inkRemaining01 < 0.35f);
            }
            if (_forgeReadoutText != null)
            {
                if (_paperTorn)
                    UIBuilder.SetStyledText(_forgeReadoutText, "<color=#FF5555><b>RÁCH THỦNG GIẤY RỒI!</b> Tuồn tờ này đi chắc chắn bị lộ!</color>");
                else
                    UIBuilder.SetStyledText(_forgeReadoutText, $"Chà/chạm ô số để cạo mực ({(1f - _inkRemaining01) * 100f:0}%) · Mòn giấy: {_paperTearStress01 * 100f:0}% · Căn lề: {(_digitOffsetPx == 0 ? "<color=#88EE99><b>CHUẨN</b></color>" : _digitOffsetPx + "px")}");
            }
        }

        // --- LIVE STEP-BY-STEP 16:15 RADIO DRAW TICKER (THE HEARTBEAT OF 4h15!) ---
        public void OpenRadio1615Modal()
        {
            CloseModal();
            _radioLiveActive = true;
            _radioRevealStep = 1; // Starts at Giải Tám!
            _radioStepTimer = 0.85f;

            var dim = UIBuilder.CreateDimmer("RadioDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("RadioBoard", dim.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), PixelBoxStyle.Wood);

            UIBuilder.CreateSprite("RadPic", card.transform, new Vector2(0.03f, 0.80f), new Vector2(0.14f, 0.96f), "Sprites/Props/radio_broadcast");
            UIBuilder.CreateText("Head", card.transform,
                $"ĐÀI PHÁT THANH 16:15 · MỞ THƯỞNG NGÀY {_session.Stats.CurrentDay}", 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.15f, 0.82f), anchorMax: new Vector2(0.76f, 0.96f), pixelShadow: true);

            UIBuilder.CreatePixelButton("FastFwdBtn", card.transform, "TUA NHANH >>", PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _radioRevealStep = 9;
                RefreshRadioTickerBoard();
            }, 16, new Vector2(0.78f, 0.83f), new Vector2(0.97f, 0.95f));

            var paperBoard = UIBuilder.CreatePixelBox("LiveMicaBoard", card.transform, new Vector2(0.03f, 0.34f), new Vector2(0.97f, 0.79f), PixelBoxStyle.Paper);
            UIBuilder.CreateScrollContainer("BoardScroll", paperBoard.transform, new Vector2(0.01f, 0.02f), new Vector2(0.99f, 0.98f), out var boardContent, transparentBg: true);
            _radioBoardText = UIBuilder.CreateText("BoardTxt", boardContent, "", 18, UIPalette.Ink, TextAnchor.UpperLeft, padding: new Vector2(8f, 4f));
            _radioBoardText.gameObject.AddComponent<LayoutElement>().minHeight = 195f;

            var deskCheck = UIBuilder.CreatePixelBox("HeldTicketsCheck", card.transform, new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.32f), PixelBoxStyle.DeskMat);
            UIBuilder.CreateScrollContainer("CheckScroll", deskCheck.transform, new Vector2(0.01f, 0.04f), new Vector2(0.99f, 0.96f), out var checkContent, transparentBg: true);
            _radioTicketCheckText = UIBuilder.CreateText("CheckTxt", checkContent, "", 16, UIPalette.PaperLight, TextAnchor.UpperLeft, padding: new Vector2(8f, 2f));
            _radioTicketCheckText.gameObject.AddComponent<LayoutElement>().minHeight = 64f;

            var finBtn = UIBuilder.CreatePixelButton("OpenEveningBtn", card.transform, "MỞ SẠP CHIỀU ĐỔI SỐ TRÚNG (16:45) >>", PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                CloseModal();
                _session.ProceedFrom1615ToEveningPayout();
            }, 16, new Vector2(0.24f, 0.03f), new Vector2(0.76f, 0.14f));
            _radioFinishBtnObj = finBtn.gameObject;

            RefreshRadioTickerBoard();
        }

        private void RefreshRadioTickerBoard()
        {
            if (_radioBoardText == null) return;
            string[] tierLabels = { "", "Đang đọc Giải Tám...", "Đang đọc Giải Bảy...", "Đang đọc Giải Sáu...", "Đang đọc Giải Năm...", "Đang đọc Giải Tư...", "Đang đọc Giải Ba...", "Đang đọc Giải Nhì...", "Đang đọc Giải Nhất...", "ĐÃ CÔNG BỐ GIẢI ĐẶC BIỆT!" };
            string status = tierLabels[Mathf.Clamp(_radioRevealStep, 1, 9)];

            string board = $"<color=#9E1B22><b>[{status}]</b></color>\n";
            foreach (var kv in _session.TodayDraws)
            {
                var d = kv.Value;
                string g8 = _radioRevealStep >= 1 ? d.Prize8 : "..";
                string g7 = _radioRevealStep >= 2 ? d.Prize7 : "...";
                string g6 = _radioRevealStep >= 3 ? d.Prize6[0] : "....";
                string g5 = _radioRevealStep >= 4 ? d.Prize5 : "....";
                string g4 = _radioRevealStep >= 5 ? d.Prize4[0] : ".....";
                string g1 = _radioRevealStep >= 8 ? d.Prize1 : ".....";
                string db = _radioRevealStep >= 9 ? $"<color=#9E1B22><b>{d.SpecialPrize}</b></color>" : "......";
                board += $"• <b>{d.StationName}:</b>  G8 [<b>{g8}</b>]  ·  G7 [{g7}]  ·  G6 [{g6}]  ·  G5 [{g5}]\n   G4 [{g4}]  ·  G1 [<b>{g1}</b>]  ·  ĐB [{db}]\n";
            }
            UIBuilder.SetStyledText(_radioBoardText, board);

            // Live suspense check on player's held tickets & Lô Đề!
            string check = "";
            if (_session.PlayerHeldTickets.Count == 0)
            {
                check = "Chiều nay bạn trả sạch vé ế về Tổng đại lý, không giữ tờ nào tự dò.";
            }
            else
            {
                check = "<b>Vé ế giữ lại trên bàn:</b>  ";
                foreach (var ht in _session.PlayerHeldTickets)
                {
                    _session.TodayDraws.TryGetValue(ht.StationCode, out var draw);
                    var p = _session.Lottery.EvaluateTicketAgainstDraw(ht, draw);
                    if (_radioRevealStep < 9 && !p.IsWinner)
                    {
                        check += $"[{ht.StationCode} {ht.Digits}: Đang dò...]   ";
                    }
                    else if (p.IsWinner)
                    {
                        check += $"<color=#88EE99><b>[*] [{ht.Digits} TRÚNG {p.PrizeName}!]</b></color>   ";
                    }
                    else
                    {
                        // Check heart-wrenching "Trật 1 nút" on last 2 digits!
                        bool offByOne = draw != null && Mathf.Abs(int.Parse(ht.LastTwoDigits) - int.Parse(draw.Prize8)) == 1;
                        check += offByOne ? $"<color=#FFE47A>[{ht.Digits}: Trật đúng 1 nút!]</color>   " : $"[{ht.Digits}: Trật]   ";
                    }
                }
            }

            if (_radioRevealStep >= 9)
            {
                var todayBets = _session.Underworld.ActiveLoDeBets.Where(b => b.DayPlaced == _session.Stats.CurrentDay).ToList();
                if (todayBets.Count > 0)
                {
                    long net = todayBets.Sum(b => b.PlayerNetDelta);
                    check += net >= 0
                        ? $"\nPhơi đề dưới gầm bàn: <color=#88EE99>Khách trật — Lời +{net:N0} đ</color>"
                        : $"\nPhơi đề dưới gầm bàn: <color=#FF5555>NỔ SỐ! Phải chung {net:N0} đ!</color>";
                }
            }

            if (_radioTicketCheckText != null) UIBuilder.SetStyledText(_radioTicketCheckText, check);
            if (_radioFinishBtnObj != null) _radioFinishBtnObj.SetActive(_radioRevealStep >= 9);
        }

        // --- ALTAR, RELICS, HAGGLE, SWAP, POLICE RAID, NIGHT LEDGER, ALBUM & 8 ENDINGS ---
        public void OpenAltarModal()
        {
            CloseModal();
            var dim = UIBuilder.CreateDimmer("AltarDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("AltarCard", dim.transform, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform, "KHÁM THỜ ÔNG ĐỊA – THẦN TÀI", 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.80f, 0.96f), pixelShadow: true);
            UIBuilder.CreatePixelButton("Close", card.transform, "ĐÓNG", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.82f, 0.86f), new Vector2(0.96f, 0.95f));

            UIBuilder.CreateSprite("Pic", card.transform, new Vector2(0.04f, 0.22f), new Vector2(0.36f, 0.82f), FolkloreAltarEngine.GetAltarSpritePath(_session.Stats.CurrentAltarState));

            UIBuilder.CreateText("Omen", card.transform,
                $"{_session.Altar.DescribeOmen(_session.Stats.TodayOmen)}\n\n<i>Hương khói ấm thì sạp thuận buồm xuôi gió; làm chuyện khuất tất nhiều thì đèn chớp nhang tàn...</i>",
                20, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.39f, 0.46f), anchorMax: new Vector2(0.96f, 0.83f));

            UIBuilder.CreatePixelButton("B1", card.transform, "THẮP BA NÉN NHANG THƠM", PixelButtonStyle.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_match_incense"); _session.PerformAltarOffering("incense"); OpenAltarModal(); }, 16, new Vector2(0.39f, 0.31f), new Vector2(0.96f, 0.43f));

            UIBuilder.CreatePixelButton("B2", card.transform, "CÀ PHÊ SỮA ĐÁ (15k)", PixelButtonStyle.Wood, UIPalette.PaperLight,
                () => { _audio?.PlaySfx("sfx_money_clink"); _session.PerformAltarOffering("coffee"); OpenAltarModal(); }, 16, new Vector2(0.39f, 0.17f), new Vector2(0.96f, 0.29f));

            UIBuilder.CreatePixelButton("B3", card.transform, "DÂNG NẢI CHUỐI XIÊM (35k)", PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_win_chime"); _session.PerformAltarOffering("banana"); OpenAltarModal(); }, 16, new Vector2(0.39f, 0.03f), new Vector2(0.96f, 0.15f));
        }

        public void OpenTicketSwapMiniGame(TicketData ticket, PrizeMatchResult prize)
        {
            CloseModal();
            _swapModalActive = true;
            _swapDistracted = false;
            _swapTimer = 3.2f + _session.Relics.GetReactionBonusSeconds();

            var dim = UIBuilder.CreateDimmer("SwapDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("SwapCard", dim.transform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), PixelBoxStyle.Danger);

            UIBuilder.CreateText("Head", card.transform, "TRÁO TỜ VÉ TRÚNG DƯỚI GẦM BÀN", 24, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.80f), anchorMax: new Vector2(0.96f, 0.96f));

            _swapTimerText = UIBuilder.CreateText("Txt", card.transform,
                $"Tờ [{ticket.Digits}] trúng <b>{prize.PrizeName}</b>!\nChỉ tay ra bến sông đánh lạc hướng ông lão trước, rồi nhanh tay tráo tờ vé trật lên mặt bàn!",
                20, UIPalette.PaperLight, TextAnchor.MiddleCenter, anchorMin: new Vector2(0.05f, 0.52f), anchorMax: new Vector2(0.95f, 0.79f));

            UIBuilder.CreatePixelButton("DistBtn", card.transform, "1. CHỈ RA SÔNG: 'ỦA GHE AI TRÔI KÌA CHÚ!'", PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _swapDistracted = true;
                if (_swapGrabBtn != null) _swapGrabBtn.interactable = true;
            }, 16, new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.49f));

            _swapGrabBtn = UIBuilder.CreatePixelButton("SwapActBtn", card.transform, "2. RÚT TỜ VÉ CŨ TRÁO LÊN MẶT BÀN!!", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_drawer_slam");
                float speed01 = Mathf.Clamp01(_swapTimer / 3.2f);
                bool dist = _swapDistracted;
                CloseModal();
                _session.ResolvePrizeClaim("swap", dist, speed01);
            }, 16, new Vector2(0.07f, 0.15f), new Vector2(0.93f, 0.31f));
            _swapGrabBtn.interactable = false;

            UIBuilder.CreatePixelButton("AbortBtn", card.transform, "Dừng tay lại...", PixelButtonStyle.Wood, UIPalette.Paper, () => CloseModal(), 16, new Vector2(0.32f, 0.03f), new Vector2(0.68f, 0.13f));
        }

        public void OpenPoliceRaidModal()
        {
            CloseModal();
            _raidOverlayActive = true;
            _audio?.PlaySfx("sfx_police_siren");

            var dim = UIBuilder.CreateDimmer("RaidDim", _modalHost, new Color(0.16f, 0.02f, 0.03f, 0.86f));
            var card = UIBuilder.CreatePixelBox("RaidCard", dim.transform, new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), PixelBoxStyle.Danger);

            UIBuilder.CreateSprite("Officer", card.transform, new Vector2(0.03f, 0.52f), new Vector2(0.23f, 0.94f), "Sprites/NPC/npc_trunguy");
            _raidCountdownText = UIBuilder.CreateText("RaidHead", card.transform, "", 20, UIPalette.GoldBright, TextAnchor.UpperLeft,
                anchorMin: new Vector2(0.25f, 0.55f), anchorMax: new Vector2(0.97f, 0.95f));
            _raidContentRoot = UIBuilder.CreateRect("RaidBody", card.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.51f), Vector2.zero, Vector2.zero);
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
                UIBuilder.SetStyledText(_raidCountdownText, $"<b>KIỂM TRA ĐỘT XUẤT!</b>\n{raid.InspectorLine}\nCòn <b>{raid.HideTimeRemaining:0.0} giây</b> trước khi cán bộ bước vô sạp!");

                var vlg = _raidContentRoot.gameObject.GetComponent<VerticalLayoutGroup>() ?? _raidContentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.childControlWidth = true; vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = true;

                foreach (var kv in raid.ContrabandLocations.ToList())
                {
                    var item = kv.Key;
                    bool exposed = kv.Value == HidingSpot.Exposed;
                    string label = exposed
                        ? $"PHI TANG NGAY: {PoliceRaidEngine.FormatContraband(item)}!"
                        : $"[OK] Đã giấu kín {PoliceRaidEngine.FormatContraband(item)}";
                    UIBuilder.CreatePixelButton($"H_{item}", _raidContentRoot, label,
                        exposed ? PixelButtonStyle.RedLacquer : PixelButtonStyle.LeafGreen, Color.white, () =>
                        {
                            _audio?.PlaySfx("sfx_drawer_slam");
                            _session.PoliceRaid.HideItem(item, item == ContrabandKind.LoDeNotebook ? HidingSpot.WaterBucket : HidingSpot.BehindAltar);
                            RebuildRaidBody();
                        }, 16);
                }

                UIBuilder.CreatePixelButton("FaceBtn", _raidContentRoot, "NGỒI NGAY NGẮN MỞ CỬA ĐÓN KIỂM TRA >>", PixelButtonStyle.Gold, UIPalette.Ink, () =>
                {
                    _session.FinishRaidHidingAndInspect();
                    if (!_session.PoliceRaid.CurrentRaid.IsActive) CloseModal();
                    else RebuildRaidBody();
                }, 16);
            }
            else if (raid.FoundEvidence.Count > 0)
            {
                UIBuilder.SetStyledText(_raidCountdownText, $"<b>BỊ BẮT QUẢ TANG!</b>\n{raid.InspectorLine}");
                var oldVlg = _raidContentRoot.gameObject.GetComponent<VerticalLayoutGroup>();
                if (oldVlg != null) Destroy(oldVlg);

                long bribe = (long)(1000000 * raid.FoundEvidence.Count * _session.Relics.GetPolicePenaltyScale());
                long fine = (long)(1500000 * raid.FoundEvidence.Count * _session.Relics.GetPolicePenaltyScale());

                UIBuilder.CreatePixelButton("Bribe", _raidContentRoot, $"Kín đáo kẹp phong bì {SurvivalStats.FormatVnd(bribe)} xin bỏ qua",
                    PixelButtonStyle.Gold, UIPalette.Ink, () => { _audio?.PlaySfx("sfx_money_clink"); CloseModal(); _session.ResolveRaidCaughtDecision("bribe"); },
                    18, new Vector2(0f, 0.68f), new Vector2(1f, 0.96f), useBodyFont: true);

                UIBuilder.CreatePixelButton("Fine", _raidContentRoot, $"Ký biên bản đóng phạt hành chính {SurvivalStats.FormatVnd(fine)}",
                    PixelButtonStyle.Wood, UIPalette.PaperLight, () => { _audio?.PlaySfx("sfx_lose_thud"); CloseModal(); _session.ResolveRaidCaughtDecision("fine"); },
                    18, new Vector2(0f, 0.35f), new Vector2(1f, 0.63f), useBodyFont: true);

                UIBuilder.CreatePixelButton("GiveUp", _raidContentRoot, "Tra tay vô còng theo vỏ lãi về đồn...",
                    PixelButtonStyle.RedLacquer, Color.white, () => { _audio?.PlaySfx("sfx_police_siren"); CloseModal(); _session.ResolveRaidCaughtDecision("surrender"); },
                    18, new Vector2(0f, 0.02f), new Vector2(1f, 0.30f), useBodyFont: true);
            }
        }

        public void OpenNightLedgerModal()
        {
            CloseModal();
            _onSaveRequested?.Invoke();

            var dim = UIBuilder.CreateDimmer("NightDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("LedgerBoard", dim.transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), PixelBoxStyle.Wood);
            var sum = _session.LastSummary;
            var st = _session.Stats;

            UIBuilder.CreateText("Head", card.transform, $"ĐÓNG CỬA SẠP · TỔNG KẾT ĐÊM NGÀY {sum.Day}", 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.89f), anchorMax: new Vector2(0.97f, 0.98f), pixelShadow: true);

            var left = UIBuilder.CreatePixelBox("PaperLedger", card.transform, new Vector2(0.02f, 0.16f), new Vector2(0.49f, 0.87f), PixelBoxStyle.Paper);
            long dueTonight = st.GetWeeklyDebtInstallmentForDay(st.CurrentDay);
            string dueLine = dueTonight > 0
                ? $"\n<color=#9E1B22><b>[!] ĐẾN HẠN ĐÓNG GÓP NỢ TUẦN TỐI NAY: {dueTonight:N0} đ!</b></color>"
                : $"\nKỳ góp nợ kế tiếp: Ngày {st.GetNextDebtDueDay()}";
            string notes = sum.Highlights.Count > 0 ? "\n\n<b>Ghi chép trong ngày:</b>\n- " + string.Join("\n- ", sum.Highlights.Take(3)) : "";

            string report =
                $"<i>\"{sum.Headline}\"</i>\n\n" +
                $"- Bán vé & đổi thưởng: <b>+{sum.TicketSalesProfit:N0} đ</b>\n" +
                $"- Ôm vé ế (Trúng / Vốn): +{sum.HeldTicketWinnings:N0} / -{sum.HeldTicketLoss:N0} đ\n" +
                $"- Phơi đề & làm ăn ngầm: <b>{(sum.LoDeNetProfit + sum.UnderworldNetProfit):N0} đ</b>\n" +
                $"- Hao hụt & sinh hoạt gia đình: -{(sum.FraudLoss + sum.ExpensesAndFines):N0} đ\n" +
                $"<b>TIỀN MẶT TRONG KÉT: <color=#9E1B22>{st.Money:N0} đ</color></b>" + dueLine + notes;
            UIBuilder.CreateScrollContainer("RepScroll", left.transform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.97f), out var repContent, transparentBg: true);
            var repTxt = UIBuilder.CreateText("RepTxt", repContent, report, 17, UIPalette.Ink, TextAnchor.UpperLeft, padding: new Vector2(6f, 4f));
            repTxt.gameObject.AddComponent<LayoutElement>().minHeight = 310f;

            var right = UIBuilder.CreatePixelBox("ShopSide", card.transform, new Vector2(0.51f, 0.16f), new Vector2(0.98f, 0.87f), PixelBoxStyle.DeskMat);
            UIBuilder.CreateText("SH", right.transform, "SẮM ĐỒ NGHỀ SẠP & VAY NÓNG BẾN PHÀ", 16, UIPalette.GoldBright, TextAnchor.UpperCenter,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.88f), anchorMax: new Vector2(0.97f, 0.98f));

            UIBuilder.CreateScrollContainer("ShopScroll", right.transform, new Vector2(0.03f, 0.19f), new Vector2(0.97f, 0.86f), out var sc);
            foreach (var upg in UpgradeDatabase.AllUpgrades)
            {
                bool owned = st.HasUpgrade(upg.Id);
                var row = new GameObject($"U_{upg.Id}", typeof(RectTransform));
                row.transform.SetParent(sc, false);
                row.AddComponent<LayoutElement>().minHeight = 90f;
                row.AddComponent<Image>().color = owned ? new Color(0.16f, 0.28f, 0.16f, 0.8f) : new Color(0f, 0f, 0f, 0.25f);

                UIBuilder.CreateText("UT", row.transform, $"<b>{upg.Name}</b> ({SurvivalStats.FormatVnd(upg.Cost)})\n{upg.Description}", 16, UIPalette.PaperLight,
                    TextAnchor.MiddleLeft, anchorMin: new Vector2(0.02f, 0f), anchorMax: new Vector2(0.75f, 1f), padding: new Vector2(6f, 2f));
                string uid = upg.Id;
                var b = UIBuilder.CreatePixelButton("Buy", row.transform, owned ? "ĐÃ SẮM" : "SẮM",
                    owned ? PixelButtonStyle.Wood : PixelButtonStyle.Gold,
                    owned ? UIPalette.Paper : UIPalette.Ink,
                    () => { _audio?.PlaySfx("sfx_money_clink"); _session.BuyUpgrade(uid); OpenNightLedgerModal(); },
                    16, new Vector2(0.77f, 0.16f), new Vector2(0.98f, 0.84f));
                b.interactable = !owned && st.Money >= upg.Cost;
            }

            if (st.LoanSharkDebt > 0)
            {
                UIBuilder.CreatePixelButton("PayShark", right.transform, $"TRẢ DỨT NỢ ANH HAI ({st.LoanSharkDebt:N0}đ)", PixelButtonStyle.LeafGreen, Color.white,
                    () => { _audio?.PlaySfx("sfx_money_clink"); _session.PayLoanSharkDebt(); OpenNightLedgerModal(); }, 16, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.16f));
            }
            else
            {
                UIBuilder.CreatePixelButton("BorrowShark", right.transform, "VAY NÓNG ANH HAI BẾN PHÀ (+3.000.000đ · Góp 3.75tr)", PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                    () => { _audio?.PlaySfx("sfx_lose_thud"); _session.BorrowFromLoanShark(3000000); OpenNightLedgerModal(); }, 16, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.16f));
            }

            string nextLabel = dueTonight > 0
                ? $"ĐÓNG GÓP NỢ ({SurvivalStats.FormatVnd(dueTonight)}) & QUA NGÀY MỚI >>"
                : (!st.IsEndlessMode && st.CurrentDay >= SurvivalStats.MaxDays ? "KHÉP LẠI 30 NGÀY BẾN SÔNG >>" : $"TẮT ĐÈN NGỦ · SANG NGÀY {st.CurrentDay + 1} >>");

            UIBuilder.CreatePixelButton("SleepBtn", card.transform, nextLabel, PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_calendar_tear");
                CloseModal();
                _session.PayDebtAndAdvanceToNextDay();
            }, 16, new Vector2(0.22f, 0.03f), new Vector2(0.78f, 0.13f));
        }

        public void OpenRelicDraftModal()
        {
            CloseModal();
            var offer = _session.Relics.PendingDraftChoices;
            if (offer == null || offer.Count == 0) return;

            var dim = UIBuilder.CreateDimmer("DraftDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("DraftBoard", dim.transform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform,
                $"CHỌN 1 BÙA NGHỀ / VÍA QUÁN ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})", 24, UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.96f, 0.97f), pixelShadow: true);

            var row = UIBuilder.CreateRect("Cards", card.transform, new Vector2(0.03f, 0.14f), new Vector2(0.97f, 0.83f), Vector2.zero, Vector2.zero);
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true; hlg.childForceExpandHeight = true;

            foreach (var r in offer)
            {
                var col = UIBuilder.CreatePixelBox($"R_{r.Id}", row, Vector2.zero, Vector2.one, PixelBoxStyle.Paper);
                col.gameObject.AddComponent<RectMask2D>();
                UIBuilder.CreateSprite("Charm", col.transform, new Vector2(0.36f, 0.72f), new Vector2(0.64f, 0.95f), "Sprites/Props/relic_charm");

                UIBuilder.CreateText("RN", col.transform, $"{r.Name.ToUpperInvariant()}\n[{r.TagVietnamese}]", 16, UIPalette.LacquerRed, TextAnchor.UpperCenter,
                    useTitleFont: true, anchorMin: new Vector2(0.04f, 0.55f), anchorMax: new Vector2(0.96f, 0.72f), padding: new Vector2(4f, 2f));

                UIBuilder.CreateText("RE", col.transform, $"{r.MechanicalEffect}\n\n<i>\"{r.FlavorLine}\"</i>", 16, UIPalette.Ink, TextAnchor.UpperCenter,
                    anchorMin: new Vector2(0.05f, 0.17f), anchorMax: new Vector2(0.95f, 0.55f), padding: new Vector2(6f, 2f));

                string rid = r.Id;
                UIBuilder.CreatePixelButton("Pick", col.transform, "THỈNH VỀ SẠP", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_win_chime");
                    CloseModal();
                    _session.PickDraftRelic(rid);
                }, 16, new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.15f));
            }

            UIBuilder.CreatePixelButton("Skip", card.transform, "Không thỉnh thêm", PixelButtonStyle.Wood, UIPalette.Paper, () =>
            {
                CloseModal();
                _session.SkipRelicDraft();
            }, 16, new Vector2(0.38f, 0.03f), new Vector2(0.62f, 0.11f));
        }

        public void OpenRelicsEquippedModal()
        {
            CloseModal();
            var dim = UIBuilder.CreateDimmer("EqDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("EqCard", dim.transform, new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Head", card.transform, $"VÍA QUÁN TRÊN SẠP ({_session.Relics.ActiveRelicIds.Count}/{RelicSynergyEngine.MaxEquippedRelics})", 24, UIPalette.GoldBright, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.85f), anchorMax: new Vector2(0.80f, 0.96f), pixelShadow: true);
            UIBuilder.CreatePixelButton("Close", card.transform, "ĐÓNG", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => CloseModal(), 16, new Vector2(0.82f, 0.86f), new Vector2(0.96f, 0.95f));

            UIBuilder.CreateScrollContainer("EqList", card.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.83f), out var c);
            if (_session.Relics.ActiveRelicIds.Count == 0)
            {
                var emp = UIBuilder.CreateText("E", c, "Chưa thỉnh bùa nghề nào.\n(Cuối Ngày 3, 6, 10, 15, 22 sẽ có cơ duyên chọn 1 trong 3 vật phẩm Vía Quán.)", 20, UIPalette.Paper, TextAnchor.MiddleCenter);
                emp.gameObject.AddComponent<LayoutElement>().minHeight = 90f;
                return;
            }
            foreach (var id in _session.Relics.ActiveRelicIds)
            {
                var r = RelicSynergyEngine.GetById(id);
                if (r == null) continue;
                var row = UIBuilder.CreatePixelBox($"Row_{r.Id}", c, Vector2.zero, Vector2.one, PixelBoxStyle.Paper);
                row.gameObject.AddComponent<LayoutElement>().minHeight = 88f;
                UIBuilder.CreateText("T", row.transform, $"<color=#9E1B22><b>{r.Name}</b> [{r.TagVietnamese}]</color>\n{r.MechanicalEffect}", 16, UIPalette.Ink);
            }
        }

        public void OpenHaggleModal()
        {
            CloseModal();
            var h = _session.Haggle.Current;
            if (h == null || !h.IsActive) return;

            var dim = UIBuilder.CreateDimmer("HagDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("HagCard", dim.transform, new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.88f), PixelBoxStyle.Wood);

            UIBuilder.CreateSprite("Npc", card.transform, new Vector2(0.03f, 0.44f), new Vector2(0.24f, 0.92f), h.PortraitPath);
            UIBuilder.CreateSprite("Item", card.transform, new Vector2(0.79f, 0.56f), new Vector2(0.96f, 0.92f), "Sprites/Props/wedding_ring");

            UIBuilder.CreateText("Head", card.transform, $"NGÃ GIÁ · {h.CounterpartyName.ToUpperInvariant()}", 24, UIPalette.GoldBright, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.26f, 0.78f), anchorMax: new Vector2(0.77f, 0.94f), pixelShadow: true);

            string dealStr = h.Context == HaggleContext.PawnWeddingRing
                ? $"Tiền đưa ra cầm: <color=#FFE47A><b>{Math.Abs(h.ComputedPlayerCashDelta):N0} đ</b></color> ({h.CurrentDealRatio * 100f:0}% giá trị)"
                : $"Phần chia về tay: <color=#88EE99><b>+{h.ComputedPlayerCashDelta:N0} đ</b></color> ({h.CurrentDealRatio * 100f:0}%)";

            UIBuilder.CreateText("Body", card.transform,
                $"<i>\"{h.LastNpcLine}\"</i>\n\nĐộ kiên nhẫn sắc mặt: <b>{h.Patience}/{h.MaxPatience}</b>\n{dealStr}",
                18, UIPalette.PaperLight, TextAnchor.UpperLeft, anchorMin: new Vector2(0.26f, 0.36f), anchorMax: new Vector2(0.77f, 0.77f));

            UIBuilder.CreatePixelButton("Soft", card.transform, "KỲ KÈO NHẸ", PixelButtonStyle.Gold, UIPalette.Ink, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.Haggle.PushSoft();
                if (_session.Haggle.Current.DealFailed) { CloseModal(); _session.FinishHaggleAndContinue(false); }
                else OpenHaggleModal();
            }, 16, new Vector2(0.04f, 0.19f), new Vector2(0.34f, 0.33f));

            UIBuilder.CreatePixelButton("Hard", card.transform, "ÉP GIÁ SÁT VÁN!", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
            {
                _audio?.PlaySfx("sfx_stamp_reject");
                _session.Haggle.PushHard();
                if (_session.Haggle.Current.DealFailed) { CloseModal(); _session.FinishHaggleAndContinue(false); }
                else OpenHaggleModal();
            }, 16, new Vector2(0.36f, 0.19f), new Vector2(0.67f, 0.33f));

            UIBuilder.CreatePixelButton("Tea", card.transform, h.TeaOffered ? "ĐÃ MỜI TRÀ" : "RÓT TRÀ ĐÁ MỜI", PixelButtonStyle.Wood, UIPalette.PaperLight, () =>
            {
                _audio?.PlaySfx("sfx_ui_click");
                _session.Haggle.OfferTeaAndSweetTalk();
                OpenHaggleModal();
            }, 16, new Vector2(0.69f, 0.19f), new Vector2(0.96f, 0.33f));

            UIBuilder.CreatePixelButton("Deal", card.transform, "GẬT ĐẦU CHỐT KÈO!", PixelButtonStyle.LeafGreen, Color.white, () =>
            {
                _audio?.PlaySfx("sfx_money_clink");
                CloseModal();
                _session.FinishHaggleAndContinue(true);
            }, 16, new Vector2(0.04f, 0.04f), new Vector2(0.64f, 0.16f));

            UIBuilder.CreatePixelButton("Walk", card.transform, "BỎ KÈO", PixelButtonStyle.PaperTag, UIPalette.Ink, () =>
            {
                CloseModal();
                _session.FinishHaggleAndContinue(false);
            }, 16, new Vector2(0.66f, 0.04f), new Vector2(0.96f, 0.16f));
        }

        public void OpenMetaAlbumModal()
        {
            CloseModal();
            var m = _session.Meta;
            var dim = UIBuilder.CreateDimmer("AlbDim", _modalHost, UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("AlbCard", dim.transform, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f), PixelBoxStyle.Paper);

            UIBuilder.CreateText("Head", card.transform, "TỦ KỶ VẬT BẾN SÔNG", 24, UIPalette.LacquerRed, TextAnchor.MiddleLeft,
                useTitleFont: true, anchorMin: new Vector2(0.03f, 0.87f), anchorMax: new Vector2(0.80f, 0.97f));
            UIBuilder.CreatePixelButton("Back", card.transform, "ĐÓNG", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () => OpenTitleScreen(), 16, new Vector2(0.82f, 0.88f), new Vector2(0.96f, 0.96f));

            string[] endingNames =
            {
                "1. Nghĩa Tình Bến Nước", "2. Ông Trùm Ngầm Miền Tây", "3. Bóc Lịch Trong Trại",
                "4. Bể Hụi Bỏ Xứ", "5. Chủ Quầy Bến Đò Ma", "6. Trời Cho Đổi Đời",
                "7. Giải Oan Khúc Sông (Bí Mật)", "8. Tổng Đại Lý Cấp 1 Miền Tây"
            };
            string ends = "";
            for (int i = 0; i < endingNames.Length; i++)
            {
                bool got = m.UnlockedEndingIds.Contains(i + 1);
                ends += got ? $"<color=#236B2A>[OK] {endingNames[i]}</color>\n" : $"<color=#786E62>[?] {endingNames[i]}</color>\n";
            }

            UIBuilder.CreateScrollContainer("AlbScroll", card.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.85f), out var albC, transparentBg: true);
            var albTxt = UIBuilder.CreateText("Body", albC,
                $"Số lần mở sạp: <b>{m.TotalRunsPlayed}</b> · Kỷ lục trụ vững: <b>Ngày {m.HighestDayReached}</b> · Tháng Cô Hồn: <b>Cấp {m.MaxAscensionUnlocked}/5</b>\n" +
                $"Sổ Mơ giải ứng: <b>{m.SolvedDreamIds.Count}/30</b> · Vía Quán từng thỉnh: <b>{m.DiscoveredRelicIds.Count}/15</b>\n\n" +
                $"<b>TÁM ĐOẠN KẾT ĐỜI SẠP VÉ:</b>\n{ends}",
                18, UIPalette.Ink, TextAnchor.UpperLeft, padding: new Vector2(6f, 4f));
            albTxt.gameObject.AddComponent<LayoutElement>().minHeight = 320f;
        }

        public void OpenEndingModal()
        {
            CloseModal();
            bool isOccult = _session.ActiveEnding == EndingType.OccultGhostKeeper;
            string bgKey = isOccult ? "Sprites/Backgrounds/bg_night_occult" : "Sprites/Backgrounds/bg_sunset_415";

            var bg = UIBuilder.CreateSprite("EndBG", _modalHost, Vector2.zero, Vector2.one, bgKey, preserveAspect: false);
            var dim = UIBuilder.CreateDimmer("Dim", bg.transform, isOccult ? UIPalette.OccultDark : UIPalette.DarkOverlay);
            var card = UIBuilder.CreatePixelBox("EndCard", dim.transform, new Vector2(0.13f, 0.13f), new Vector2(0.87f, 0.87f), PixelBoxStyle.Wood);

            UIBuilder.CreateText("Title", card.transform, _session.EndingTitle, 24,
                isOccult ? UIPalette.OccultGlow : UIPalette.GoldBright, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.04f, 0.75f), anchorMax: new Vector2(0.96f, 0.94f), pixelShadow: true);

            UIBuilder.CreateScrollContainer("StoryScroll", card.transform, new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.74f), out var endC, transparentBg: true);
            var endTxt = UIBuilder.CreateText("Story", endC, _session.EndingNarrative, 19, UIPalette.PaperLight, TextAnchor.UpperCenter, padding: new Vector2(8f, 6f));
            endTxt.gameObject.AddComponent<LayoutElement>().minHeight = 180f;

            if (_session.CanContinueIntoEndless)
            {
                UIBuilder.CreatePixelButton("EndlessBtn", card.transform, "LEO CẤP ĐẠI LÝ (ENDLESS) >>", PixelButtonStyle.LeafGreen, Color.white, () =>
                {
                    _audio?.PlaySfx("sfx_win_chime");
                    CloseModal();
                    _session.ContinueIntoEndlessMode();
                }, 16, new Vector2(0.08f, 0.06f), new Vector2(0.52f, 0.20f));

                UIBuilder.CreatePixelButton("ReplayBtn", card.transform, "MỞ SẠP LẠI TỪ ĐẦU", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 16, new Vector2(0.55f, 0.06f), new Vector2(0.92f, 0.20f));
            }
            else
            {
                UIBuilder.CreatePixelButton("ReplayBtn", card.transform, "MỞ SẠP LẠI TỪ NGÀY 1", PixelButtonStyle.RedLacquer, UIPalette.GoldBright, () =>
                {
                    _audio?.PlaySfx("sfx_ui_click");
                    CloseModal();
                    _session.StartNewGame(Environment.TickCount & 0x7FFF, _session.Meta.SelectedAscension);
                }, 16, new Vector2(0.24f, 0.06f), new Vector2(0.76f, 0.20f));
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Step-by-step live 16:15 Radio Broadcast ticker!
            if (_radioLiveActive && _radioRevealStep < 9)
            {
                _radioStepTimer -= dt;
                if (_radioStepTimer <= 0f)
                {
                    _radioRevealStep++;
                    _radioStepTimer = _radioRevealStep == 8 ? 1.35f : 0.80f; // Extra drumroll pause right before Đặc Biệt!
                    _audio?.PlaySfx(_radioRevealStep == 9 ? "sfx_win_chime" : "sfx_ui_click", 0.7f);
                    RefreshRadioTickerBoard();
                }
            }

            if (_swapModalActive && _swapDistracted)
            {
                _swapTimer -= dt;
                if (_swapTimerText != null)
                    UIBuilder.SetStyledText(_swapTimerText, $"ÔNG TƯ ĐANG NGÓ RA BẾN SÔNG — CÒN <b>{Mathf.Max(0f, _swapTimer):0.0}s</b>!!");
                if (_swapTimer <= 0f)
                {
                    CloseModal();
                    _session.ResolvePrizeClaim("swap", distractionUsed: false, swapSpeed01: 0f);
                }
            }

            if (_raidOverlayActive && _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.InPanicHidePhase)
            {
                var raid = _session.PoliceRaid.CurrentRaid;
                raid.HideTimeRemaining -= dt;
                if (_raidCountdownText != null)
                    UIBuilder.SetStyledText(_raidCountdownText, $"<b>KIỂM TRA ĐỘT XUẤT!</b>\n{raid.InspectorLine}\nCòn <b>{Mathf.Max(0f, raid.HideTimeRemaining):0.0} giây</b> trước khi cán bộ bước vô sạp!");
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
