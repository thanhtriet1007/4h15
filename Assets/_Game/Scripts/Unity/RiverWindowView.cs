using System;
using UnityEngine;
using UnityEngine.UI;
using Game4h15.Domain;

namespace Game4h15.Unity
{
    public class RiverWindowView : MonoBehaviour
    {
        private Image _riverBg;
        private RectTransform _sampanRt;
        private RectTransform _hyacinthRt;
        private RectTransform _policeBoatRt;
        private RectTransform _ghostBoatRt;
        private Image _rainOverlay;
        private Image _powerOutageOverlay;
        private Image _oilLampProp;
        private Image _altarImg;
        private Image _radioImg;
        private Text _calendarDayText;

        // Animated NPC, Rich-Text-Safe Typewriter Speech Bubble & Diegetic Patience Bar
        private GameObject _npcGroup;
        private RectTransform _npcPortraitRt;
        private Image _npcPortraitImg;
        private Text _npcNameText;
        private Text _npcDialogueText;
        private Text _npcCueText;
        private GameObject _patienceBarBg;
        private Image _patienceBarFill;
        private string _lastEncounterId = "";
        private string _fullDialogue = "";
        private int _typedChars;
        private float _typeTimer;
        private float _npcWalkProgress = 1f;
        private float _patienceElapsed;
        private bool _patienceTimedOut;
        private int _lastDisplayedMinute = -1;

        // Diegetic Wooden Signboard Plaques (No spreadsheet karma/heat numbers!)
        private Text _signTitleText;
        private Text _plaqueTimeText;
        private Text _plaqueCashText;
        private Text _ledgerBtnLabel;
        private Text _muteBtnLabel;
        private Image _muteBtnImg;

        // Subtle diegetic toast ribbon
        private GameObject _toastBox;
        private Text _toastText;
        private float _toastTimer;

        private GameSessionController _session;
        private AudioController _audio;
        private Action _onAltarClicked;
        private Action _onCalendarClicked;
        private Action _onRadioClicked;
        private Action _onLedgerNotebookClicked;
        private Action _onMuteClicked;
        private Action _onMenuClicked;

        public float CurrentEncounterElapsedSeconds => _patienceElapsed;

        public void Build(
            Transform root,
            Transform toastHost,
            GameSessionController session,
            AudioController audio,
            Action onAltarClicked,
            Action onCalendarClicked,
            Action onRadioClicked,
            Action onLedgerNotebookClicked,
            Action onMuteClicked,
            Action onMenuClicked)
        {
            _session = session;
            _audio = audio;
            _onAltarClicked = onAltarClicked;
            _onCalendarClicked = onCalendarClicked;
            _onRadioClicked = onRadioClicked;
            _onLedgerNotebookClicked = onLedgerNotebookClicked;
            _onMuteClicked = onMuteClicked;
            _onMenuClicked = onMenuClicked;

            // --- LAYER 0: MEKONG RIVER VIEWPORT (Behind kiosk_frame, y: 0.45..0.94) ---
            var win = UIBuilder.CreateRect("RiverViewport", root, new Vector2(0.03f, 0.45f), new Vector2(0.97f, 0.94f), Vector2.zero, Vector2.zero);
            _riverBg = UIBuilder.CreateSprite("RiverBG", win, Vector2.zero, Vector2.one, "Sprites/Backgrounds/bg_morning", preserveAspect: false);

            _sampanRt = UIBuilder.CreateSprite("Sampan", win, new Vector2(0.12f, 0.16f), new Vector2(0.30f, 0.44f), "Sprites/Backgrounds/boat_sampan").rectTransform;
            _hyacinthRt = UIBuilder.CreateSprite("Hyacinth", win, new Vector2(0.45f, 0.05f), new Vector2(0.57f, 0.20f), "Sprites/Backgrounds/hyacinth_cluster").rectTransform;

            _ghostBoatRt = UIBuilder.CreateSprite("GhostBoat", win, new Vector2(0.68f, 0.20f), new Vector2(0.87f, 0.50f), "Sprites/Backgrounds/boat_ghost").rectTransform;
            _ghostBoatRt.gameObject.SetActive(false);

            _policeBoatRt = UIBuilder.CreateSprite("PoliceBoat", win, new Vector2(0.04f, 0.18f), new Vector2(0.26f, 0.46f), "Sprites/Backgrounds/boat_police").rectTransform;
            _policeBoatRt.gameObject.SetActive(false);

            _rainOverlay = UIBuilder.CreateSprite("RainOverlay", win, Vector2.zero, Vector2.one, "Sprites/Backgrounds/rain_overlay", preserveAspect: false, tint: new Color(1f, 1f, 1f, 0.65f));
            _rainOverlay.raycastTarget = false;
            _rainOverlay.gameObject.SetActive(false);

            // --- LAYER 1: NPC AT COUNTER WINDOW & COMPACT PARCHMENT SPEECH BUBBLE ---
            _npcGroup = UIBuilder.CreateRect("NpcWindowGroup", win, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            _npcPortraitImg = UIBuilder.CreateSprite("NpcPortrait", _npcGroup.transform, new Vector2(0.18f, 0.02f), new Vector2(0.35f, 0.88f), "Sprites/NPC/npc_coba");
            _npcPortraitRt = _npcPortraitImg.rectTransform;

            var bubble = UIBuilder.CreatePixelBox("SpeechBubble", _npcGroup.transform, new Vector2(0.36f, 0.15f), new Vector2(0.815f, 0.92f), PixelBoxStyle.SpeechBubble);
            bubble.gameObject.AddComponent<RectMask2D>();
            var skipBtn = bubble.gameObject.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(CompleteTypewriter);

            _npcNameText = UIBuilder.CreateText("NpcName", bubble.transform, "", 20, UIPalette.LacquerRed, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.02f, 0.77f), anchorMax: new Vector2(0.98f, 0.98f), padding: new Vector2(10f, 3f));
            _npcDialogueText = UIBuilder.CreateText("NpcLine", bubble.transform, "", 18, UIPalette.Ink, TextAnchor.UpperLeft,
                useTitleFont: false, anchorMin: new Vector2(0.02f, 0.31f), anchorMax: new Vector2(0.98f, 0.78f), padding: new Vector2(10f, 2f));
            _npcCueText = UIBuilder.CreateText("NpcCue", bubble.transform, "", 16, UIPalette.InkSoft, TextAnchor.LowerLeft,
                useTitleFont: false, anchorMin: new Vector2(0.02f, 0.06f), anchorMax: new Vector2(0.98f, 0.30f), padding: new Vector2(10f, 2f));

            // Diegetic Customer Patience Bar along bottom rim of speech bubble (no raw numbers!)
            var patBgRt = UIBuilder.CreateRect("PatienceTrack", bubble.transform, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.065f), Vector2.zero, Vector2.zero);
            var patBgImg = patBgRt.gameObject.AddComponent<Image>();
            patBgImg.color = new Color(0.22f, 0.14f, 0.10f, 0.35f);
            _patienceBarBg = patBgRt.gameObject;

            var patFillRt = UIBuilder.CreateRect("PatienceFill", patBgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _patienceBarFill = patFillRt.gameObject.AddComponent<Image>();
            _patienceBarFill.color = UIPalette.Gold;
            _patienceBarBg.SetActive(false);

            // Storm Power Outage atmospheric darkness over window
            _powerOutageOverlay = UIBuilder.CreateDimmer("PowerOutageDim", win, new Color(0.03f, 0.02f, 0.03f, 0.62f));
            _powerOutageOverlay.raycastTarget = false;
            _powerOutageOverlay.gameObject.SetActive(false);

            // --- LAYER 2: PHYSICAL WOODEN KIOSK FRAME & COUNTER PLANKS ---
            var frameImg = UIBuilder.CreateSprite("KioskWoodenFrame", root, Vector2.zero, Vector2.one, "Sprites/Props/kiosk_frame", preserveAspect: false);
            frameImg.raycastTarget = false;

            // --- LAYER 3: DIEGETIC ROOF SIGNBOARD & WOODEN PLAQUES (Top 91%..100%) ---
            _signTitleText = UIBuilder.CreateText("SignboardTitle", root, "ĐẠI LÝ VÉ SỐ 4h15", 20, UIPalette.GoldBright,
                TextAnchor.MiddleCenter, useTitleFont: true, anchorMin: new Vector2(0.292f, 0.910f), anchorMax: new Vector2(0.668f, 0.994f), pixelShadow: true, padding: new Vector2(4f, 0f));

            var leftPlaque = UIBuilder.CreatePixelBox("TimePlaque", root, new Vector2(0.008f, 0.912f), new Vector2(0.288f, 0.994f), PixelBoxStyle.Wood);
            _plaqueTimeText = UIBuilder.CreateText("TimeTxt", leftPlaque.transform, "Ngày 1 · Thứ Hai · 07:00", 16, UIPalette.PaperLight,
                TextAnchor.MiddleCenter, useTitleFont: false, pixelShadow: true, padding: new Vector2(4f, 0f));

            var cashPlaque = UIBuilder.CreatePixelBox("CashPlaque", root, new Vector2(0.672f, 0.912f), new Vector2(0.807f, 0.994f), PixelBoxStyle.Wood);
            _plaqueCashText = UIBuilder.CreateText("CashTxt", cashPlaque.transform, "1.200.000 đ", 16, UIPalette.GoldBright,
                TextAnchor.MiddleCenter, useTitleFont: false, pixelShadow: true, padding: new Vector2(4f, 0f));

            var ledgerBtn = UIBuilder.CreatePixelButton("LedgerBtn", root, GameLocalization.T("SỔ TAY", "NOTES"), PixelButtonStyle.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_paper_slide"); _onLedgerNotebookClicked?.Invoke(); }, 16, new Vector2(0.812f, 0.912f), new Vector2(0.876f, 0.994f));
            _ledgerBtnLabel = ledgerBtn.GetComponentInChildren<Text>();
            UIBuilder.EnsureMinTouchTarget(ledgerBtn.GetComponent<RectTransform>(), 44f);

            var audioBtn = UIBuilder.CreatePixelButton("AudioBtn", root, GameLocalization.T("LOA", "SFX"), PixelButtonStyle.Wood, UIPalette.GoldBright,
                () => _onMuteClicked?.Invoke(), 16, new Vector2(0.881f, 0.912f), new Vector2(0.928f, 0.994f));
            _muteBtnImg = audioBtn.GetComponent<Image>();
            _muteBtnLabel = audioBtn.GetComponentInChildren<Text>();
            UIBuilder.EnsureMinTouchTarget(audioBtn.GetComponent<RectTransform>(), 44f);

            var menuBtn = UIBuilder.CreatePixelButton("MenuBtn", root, "MENU", PixelButtonStyle.RedLacquer, UIPalette.GoldBright,
                () => { _audio?.PlaySfx("sfx_ui_click"); _onMenuClicked?.Invoke(); }, 16, new Vector2(0.933f, 0.912f), new Vector2(0.994f, 0.994f));
            UIBuilder.EnsureMinTouchTarget(menuBtn.GetComponent<RectTransform>(), 44f);

            // --- LAYER 4: PHYSICAL INTERACTIVE PROPS ON WINDOW SILL & PILLARS ---
            var altarRt = UIBuilder.CreateRect("AltarProp", root, new Vector2(0.04f, 0.455f), new Vector2(0.175f, 0.77f), Vector2.zero, Vector2.zero);
            _altarImg = altarRt.gameObject.AddComponent<Image>();
            _altarImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/altar_normal");
            _altarImg.preserveAspect = true;
            var altarBtn = altarRt.gameObject.AddComponent<Button>();
            altarBtn.onClick.AddListener(() => { _audio?.PlaySfx("sfx_match_incense"); _onAltarClicked?.Invoke(); });

            _oilLampProp = UIBuilder.CreateSprite("OilLampProp", root, new Vector2(0.165f, 0.455f), new Vector2(0.22f, 0.63f), "Sprites/Props/oil_lamp");
            _oilLampProp.raycastTarget = false;
            _oilLampProp.gameObject.SetActive(false);

            var calRt = UIBuilder.CreateRect("WallCalendar", root, new Vector2(0.885f, 0.69f), new Vector2(0.955f, 0.885f), Vector2.zero, Vector2.zero);
            var calImg = calRt.gameObject.AddComponent<Image>();
            calImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/calendar_bloc");
            calImg.preserveAspect = true;
            var calBtn = calRt.gameObject.AddComponent<Button>();
            calBtn.onClick.AddListener(() =>
            {
                if (_session != null && _session.Phase == DayPhase.MorningPrep && !_session.Stats.HasTornCalendarToday)
                    _audio?.PlaySfx("sfx_calendar_tear");
                _onCalendarClicked?.Invoke();
            });
            _calendarDayText = UIBuilder.CreateText("CalNum", calRt, "1", 24, UIPalette.LacquerRed, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.16f, 0.08f), anchorMax: new Vector2(0.84f, 0.56f), padding: Vector2.zero);
            _calendarDayText.raycastTarget = false;

            var radRt = UIBuilder.CreateRect("CounterRadio", root, new Vector2(0.835f, 0.455f), new Vector2(0.955f, 0.625f), Vector2.zero, Vector2.zero);
            _radioImg = radRt.gameObject.AddComponent<Image>();
            _radioImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/radio_idle");
            _radioImg.preserveAspect = true;
            var radBtn = radRt.gameObject.AddComponent<Button>();
            radBtn.onClick.AddListener(() => { _audio?.PlaySfx("sfx_ui_click"); _onRadioClicked?.Invoke(); });

            // Crisp floating paper ribbon toast hosted ABOVE ModalCanvasLayer so Altar/Shop/Title toasts are ALWAYS visible!
            var toastImg = UIBuilder.CreatePixelBox("ToastRibbon", toastHost ?? root, new Vector2(0.16f, 0.822f), new Vector2(0.84f, 0.905f), PixelBoxStyle.DarkLedger);
            toastImg.raycastTarget = false;
            _toastBox = toastImg.gameObject;
            _toastText = UIBuilder.CreateText("ToastTxt", toastImg.transform, "", 16, UIPalette.GoldBright, TextAnchor.MiddleCenter, useTitleFont: false, pixelShadow: true);
            _toastText.raycastTarget = false;
            _toastBox.SetActive(false);
        }

        public void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg) || _toastBox == null) return;
            UIBuilder.SetStyledText(_toastText, msg);
            _toastBox.SetActive(true);
            _toastTimer = 4.4f;
        }

        public void CompleteTypewriter()
        {
            if (_npcDialogueText != null && !string.IsNullOrEmpty(_fullDialogue))
            {
                _typedChars = _fullDialogue.Length;
                _npcDialogueText.text = _fullDialogue;
            }
        }

        public void Refresh()
        {
            if (_session == null) return;
            var st = _session.Stats;
            string dow = _session.Lottery.GetVietnameseDayOfWeek(st.CurrentDay);

            _signTitleText.text = st.IsEndlessMode
                ? MorningNewspaperEngine.GetAgencyTierName(st.CurrentAgencyTier).ToUpperInvariant()
                : (st.IsDailyChallenge
                    ? GameLocalization.T("THỬ THÁCH BẾN SÔNG 4h15", "4h15 DAILY CHALLENGE")
                    : GameLocalization.T("ĐẠI LÝ VÉ SỐ 4h15", "4h15 LOTTERY STALL"));
            _plaqueTimeText.text = GameLocalization.IsEnglish
                ? $"Day {st.CurrentDay} · {dow} · {_session.Clock.FormattedTime}"
                : $"Ngày {st.CurrentDay} · {dow} · {_session.Clock.FormattedTime}";
            _lastDisplayedMinute = _session.Clock.CurrentMinute;
            _plaqueCashText.text = GameLocalization.IsEnglish ? $"{st.Money:N0} VND" : $"{st.Money:N0} đ";
            _calendarDayText.text = st.CurrentDay.ToString();

            if (_ledgerBtnLabel != null)
                _ledgerBtnLabel.text = GameLocalization.T("SỔ TAY", "NOTES");

            // Sync mute button visual state clearly!
            if (_audio != null && _muteBtnLabel != null)
            {
                bool muted = _audio.IsMuted;
                _muteBtnLabel.text = muted ? GameLocalization.T("IM", "MUTE") : GameLocalization.T("LOA", "SFX");
                _muteBtnLabel.color = muted ? UIPalette.Paper : UIPalette.GoldBright;
                if (_muteBtnImg != null)
                    _muteBtnImg.color = muted ? new Color(0.65f, 0.58f, 0.55f, 1f) : Color.white;
            }

            string bgKey = _session.Weather == WeatherType.OccultMist && _session.Clock.CurrentMinute >= 16 * 60
                ? "Sprites/Backgrounds/bg_night_occult"
                : _session.Clock.TimeOfDaySpriteKey;
            _riverBg.sprite = AssetRegistry.LoadSprite(bgKey);

            bool isNight = _session.Clock.CurrentMinute >= 17 * 60 + 30;
            _audio?.SetAmbientForWeather(_session.Weather, isNight);

            _rainOverlay.gameObject.SetActive(_session.Weather == WeatherType.TropicalRain);
            bool darkOutage = _session.IsPowerOutageDarkNow;
            _powerOutageOverlay.gameObject.SetActive(darkOutage);
            _oilLampProp.gameObject.SetActive(darkOutage || _session.Relics.NegatesPowerOutage());

            bool showGhost = _session.Weather == WeatherType.OccultMist ||
                             (_session.ActiveEncounter != null && _session.ActiveEncounter.Intent == CustomerIntent.GhostBoatCustomer);
            _ghostBoatRt.gameObject.SetActive(showGhost);
            bool patrolCruise = st.PoliceHeat >= 45 || (_session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.IsActive);
            _policeBoatRt.gameObject.SetActive(patrolCruise);

            _altarImg.sprite = AssetRegistry.LoadSprite(FolkloreAltarEngine.GetAltarSpritePath(st.CurrentAltarState));
            _radioImg.sprite = AssetRegistry.LoadSprite(_session.Phase == DayPhase.RadioDraw1615
                ? "Sprites/Props/radio_broadcast"
                : "Sprites/Props/radio_idle");

            var enc = _session.ActiveEncounter;
            if (enc != null && (_session.Phase == DayPhase.SellingAndEvents || _session.Phase == DayPhase.EveningPayout))
            {
                _npcGroup.SetActive(true);
                _npcPortraitImg.sprite = AssetRegistry.LoadSprite(enc.PortraitPath);
                _npcNameText.text = enc.SpeakerName.ToUpperInvariant();
                UIBuilder.SetStyledText(_npcCueText, enc.SubHint ?? "");

                if (_lastEncounterId != enc.EncounterId)
                {
                    _lastEncounterId = enc.EncounterId;
                    _fullDialogue = UIBuilder.EnhanceBoldVisibility(enc.OpeningDialogue ?? "", UIPalette.Ink);
                    _typedChars = 0;
                    _typeTimer = 0f;
                    _npcWalkProgress = 0f;
                    _patienceElapsed = 0f;
                    _patienceTimedOut = false;
                    _npcDialogueText.text = "";
                }

                bool hasTimer = enc.PatienceSeconds > 0f && !enc.IsResolved;
                if (_patienceBarBg != null) _patienceBarBg.SetActive(hasTimer);
            }
            else
            {
                _npcGroup.SetActive(false);
                if (_patienceBarBg != null) _patienceBarBg.SetActive(false);
                _lastEncounterId = "";
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            // Keep top clock synced with live workday tick!
            if (_session != null && _plaqueTimeText != null && _lastDisplayedMinute != _session.Clock.CurrentMinute)
            {
                _lastDisplayedMinute = _session.Clock.CurrentMinute;
                string dow = _session.Lottery.GetVietnameseDayOfWeek(_session.Stats.CurrentDay);
                _plaqueTimeText.text = GameLocalization.IsEnglish
                    ? $"Day {_session.Stats.CurrentDay} · {dow} · {_session.Clock.FormattedTime}"
                    : $"Ngày {_session.Stats.CurrentDay} · {dow} · {_session.Clock.FormattedTime}";
            }

            // Smooth NPC arrival walk-bob, Rich-Text-Safe Typewriter & Diegetic Customer Patience Bar
            if (_npcGroup != null && _npcGroup.activeSelf)
            {
                if (_npcWalkProgress < 1f)
                {
                    _npcWalkProgress = Mathf.Min(1f, _npcWalkProgress + dt * 3.2f);
                    float slideX = Mathf.Lerp(0.11f, 0.19f, _npcWalkProgress);
                    float stepBob = Mathf.Abs(Mathf.Sin(_npcWalkProgress * 9.4f)) * 0.03f * (1f - _npcWalkProgress);
                    _npcPortraitRt.anchorMin = new Vector2(slideX, 0.0f + stepBob);
                    _npcPortraitRt.anchorMax = new Vector2(slideX + 0.17f, 0.84f + stepBob);
                }

                if (_typedChars < _fullDialogue.Length)
                {
                    _typeTimer += dt;
                    int add = Mathf.Max(1, (int)(_typeTimer * 62f));
                    if (add > 0)
                    {
                        _typeTimer = 0f;
                        int target = Mathf.Min(_fullDialogue.Length, _typedChars + add);
                        _typedChars = AdvanceSafeRichTextIndex(_fullDialogue, _typedChars, target);
                        _npcDialogueText.text = BuildSafeRichTextPrefix(_fullDialogue, _typedChars);
                    }
                }

                // Customer patience ticks only while no modal covers the screen!
                var enc = _session != null ? _session.ActiveEncounter : null;
                bool modalBlocking = DrawersAndMiniGamesUI.IsAnyModalOpen;
                if (enc != null && enc.PatienceSeconds > 0f && !enc.IsResolved && !_patienceTimedOut && !modalBlocking)
                {
                    _patienceElapsed += dt;
                    float frac = Mathf.Clamp01(1f - _patienceElapsed / enc.PatienceSeconds);
                    if (_patienceBarFill != null)
                    {
                        _patienceBarFill.rectTransform.anchorMax = new Vector2(frac, 1f);
                        _patienceBarFill.color = frac > 0.45f ? UIPalette.Gold
                            : (frac > 0.22f ? new Color(0.95f, 0.56f, 0.16f, 1f) : UIPalette.DangerRed);
                    }
                    if (_patienceElapsed >= enc.PatienceSeconds)
                    {
                        _patienceTimedOut = true;
                        _audio?.PlaySfx("sfx_lose_thud", 0.7f);
                        _session.HandleCustomerPatienceTimeout();
                    }
                }
            }

            // Parallax river boats
            if (_sampanRt != null)
            {
                float x = Mathf.Repeat(0.08f + t * 0.016f, 0.76f);
                float bob = Mathf.Sin(t * 2.0f) * 0.010f;
                _sampanRt.anchorMin = new Vector2(x, 0.16f + bob);
                _sampanRt.anchorMax = new Vector2(x + 0.18f, 0.43f + bob);
            }
            if (_hyacinthRt != null)
            {
                float hx = Mathf.Repeat(0.84f - t * 0.010f, 0.84f);
                _hyacinthRt.anchorMin = new Vector2(hx, 0.04f);
                _hyacinthRt.anchorMax = new Vector2(hx + 0.12f, 0.19f);
            }
            if (_ghostBoatRt != null && _ghostBoatRt.gameObject.activeSelf)
            {
                float gb = Mathf.Sin(t * 1.3f) * 0.016f;
                _ghostBoatRt.anchorMin = new Vector2(0.68f, 0.20f + gb);
                _ghostBoatRt.anchorMax = new Vector2(0.87f, 0.50f + gb);
            }
            if (_policeBoatRt != null && _policeBoatRt.gameObject.activeSelf)
            {
                bool activeRaid = _session != null && _session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.IsActive;
                float speed = activeRaid ? 0.28f : 0.05f;
                float px = Mathf.PingPong(t * speed, 0.55f) + 0.04f;
                _policeBoatRt.anchorMin = new Vector2(px, 0.19f);
                _policeBoatRt.anchorMax = new Vector2(px + 0.22f, 0.46f);
            }
            if (_rainOverlay != null && _rainOverlay.gameObject.activeSelf)
            {
                _rainOverlay.color = new Color(1f, 1f, 1f, 0.50f + Mathf.Sin(t * 13f) * 0.12f);
            }
            if (_powerOutageOverlay != null && _powerOutageOverlay.gameObject.activeSelf)
            {
                _powerOutageOverlay.color = new Color(0.05f, 0.03f, 0.02f, 0.54f + Mathf.Sin(t * 10.5f) * 0.07f);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && _toastBox != null)
                    _toastBox.SetActive(false);
            }
        }

        /// <summary>
        /// Advances typewriter index while jumping cleanly across &lt;...&gt; Unity rich-text tags so raw tags never flash!
        /// </summary>
        private static int AdvanceSafeRichTextIndex(string full, int start, int target)
        {
            int idx = start;
            while (idx < target && idx < full.Length)
            {
                if (full[idx] == '<')
                {
                    int close = full.IndexOf('>', idx);
                    if (close > idx)
                    {
                        target = Mathf.Min(full.Length, target + (close - idx + 1));
                        idx = close + 1;
                        continue;
                    }
                }
                idx++;
            }
            return Mathf.Min(full.Length, idx);
        }

        private static string BuildSafeRichTextPrefix(string full, int length)
        {
            if (length >= full.Length) return full;
            string sub = full.Substring(0, length);
            // Auto-close any open <i>, <b>, <color> tag while typing
            int openI = CountTag(sub, "<i>") - CountTag(sub, "</i>");
            int openB = CountTag(sub, "<b>") - CountTag(sub, "</b>");
            int openC = CountTag(sub, "<color=") - CountTag(sub, "</color>");
            for (int i = 0; i < openB; i++) sub += "</b>";
            for (int i = 0; i < openI; i++) sub += "</i>";
            for (int i = 0; i < openC; i++) sub += "</color>";
            return sub;
        }

        private static int CountTag(string s, string tag)
        {
            int count = 0, idx = 0;
            while ((idx = s.IndexOf(tag, idx, StringComparison.Ordinal)) >= 0) { count++; idx += tag.Length; }
            return count;
        }
    }
}
