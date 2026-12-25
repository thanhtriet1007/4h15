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

        // Animated NPC & Typewriter Speech Bubble
        private GameObject _npcGroup;
        private RectTransform _npcPortraitRt;
        private Image _npcPortraitImg;
        private Text _npcNameText;
        private Text _npcDialogueText;
        private Text _npcCueText;
        private string _lastEncounterId = "";
        private string _fullDialogue = "";
        private int _typedChars;
        private float _typeTimer;
        private float _npcWalkProgress = 1f;

        // Diegetic Wooden Signboard Plaques (No spreadsheet karma/heat numbers!)
        private Text _signTitleText;
        private Text _plaqueTimeText;
        private Text _plaqueCashText;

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

        public void Build(
            Transform root,
            GameSessionController session,
            AudioController audio,
            Action onAltarClicked,
            Action onCalendarClicked,
            Action onRadioClicked,
            Action onLedgerNotebookClicked,
            Action onMuteClicked)
        {
            _session = session;
            _audio = audio;
            _onAltarClicked = onAltarClicked;
            _onCalendarClicked = onCalendarClicked;
            _onRadioClicked = onRadioClicked;
            _onLedgerNotebookClicked = onLedgerNotebookClicked;
            _onMuteClicked = onMuteClicked;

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

            var bubble = UIBuilder.CreatePixelBox("SpeechBubble", _npcGroup.transform, new Vector2(0.36f, 0.16f), new Vector2(0.815f, 0.92f), PixelBoxStyle.SpeechBubble);
            bubble.gameObject.AddComponent<RectMask2D>();
            var skipBtn = bubble.gameObject.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(CompleteTypewriter);

            _npcNameText = UIBuilder.CreateText("NpcName", bubble.transform, "", 20, UIPalette.LacquerRed, TextAnchor.UpperLeft,
                useTitleFont: true, anchorMin: new Vector2(0.02f, 0.77f), anchorMax: new Vector2(0.98f, 0.98f), padding: new Vector2(10f, 3f));
            _npcDialogueText = UIBuilder.CreateText("NpcLine", bubble.transform, "", 18, UIPalette.Ink, TextAnchor.UpperLeft,
                useTitleFont: false, anchorMin: new Vector2(0.02f, 0.22f), anchorMax: new Vector2(0.98f, 0.78f), padding: new Vector2(10f, 2f));
            _npcCueText = UIBuilder.CreateText("NpcCue", bubble.transform, "", 16, UIPalette.InkSoft, TextAnchor.LowerLeft,
                useTitleFont: false, anchorMin: new Vector2(0.02f, 0.02f), anchorMax: new Vector2(0.98f, 0.23f), padding: new Vector2(10f, 3f));

            // Storm Power Outage atmospheric darkness over window
            _powerOutageOverlay = UIBuilder.CreateDimmer("PowerOutageDim", win, new Color(0.03f, 0.02f, 0.03f, 0.62f));
            _powerOutageOverlay.raycastTarget = false;
            _powerOutageOverlay.gameObject.SetActive(false);

            // --- LAYER 2: PHYSICAL WOODEN KIOSK FRAME & COUNTER PLANKS (Full 480x270 art!) ---
            var frameImg = UIBuilder.CreateSprite("KioskWoodenFrame", root, Vector2.zero, Vector2.one, "Sprites/Props/kiosk_frame", preserveAspect: false);
            frameImg.raycastTarget = false;

            // --- LAYER 3: DIEGETIC ROOF SIGNBOARD & WOODEN PLAQUES (Top 91%..100%) ---
            _signTitleText = UIBuilder.CreateText("SignboardTitle", root, "ĐẠI LÝ VÉ SỐ 4h15", 20, UIPalette.GoldBright,
                TextAnchor.MiddleCenter, useTitleFont: true, anchorMin: new Vector2(0.30f, 0.910f), anchorMax: new Vector2(0.705f, 0.994f), pixelShadow: true, padding: new Vector2(4f, 0f));

            var leftPlaque = UIBuilder.CreatePixelBox("TimePlaque", root, new Vector2(0.008f, 0.912f), new Vector2(0.294f, 0.994f), PixelBoxStyle.Wood);
            _plaqueTimeText = UIBuilder.CreateText("TimeTxt", leftPlaque.transform, "Ngày 1 · Thứ Hai · 07:00", 16, UIPalette.PaperLight,
                TextAnchor.MiddleCenter, useTitleFont: false, pixelShadow: true, padding: new Vector2(4f, 0f));

            var cashPlaque = UIBuilder.CreatePixelBox("CashPlaque", root, new Vector2(0.712f, 0.912f), new Vector2(0.870f, 0.994f), PixelBoxStyle.Wood);
            _plaqueCashText = UIBuilder.CreateText("CashTxt", cashPlaque.transform, "1.500.000 đ", 16, UIPalette.GoldBright,
                TextAnchor.MiddleCenter, useTitleFont: false, pixelShadow: true, padding: new Vector2(4f, 0f));

            UIBuilder.CreatePixelButton("LedgerBtn", root, "SỔ", PixelButtonStyle.Gold, UIPalette.Ink,
                () => { _audio?.PlaySfx("sfx_paper_slide"); _onLedgerNotebookClicked?.Invoke(); }, 18, new Vector2(0.876f, 0.912f), new Vector2(0.932f, 0.994f));

            UIBuilder.CreatePixelButton("AudioBtn", root, "ÂM", PixelButtonStyle.Wood, UIPalette.GoldBright,
                () => _onMuteClicked?.Invoke(), 18, new Vector2(0.938f, 0.912f), new Vector2(0.992f, 0.994f));

            // --- LAYER 4: PHYSICAL INTERACTIVE PROPS ON WINDOW SILL & PILLARS ---
            // 1. Ông Địa – Thần Tài Shrine (Left counter sill — visual indicator of Karma/Vía!)
            var altarRt = UIBuilder.CreateRect("AltarProp", root, new Vector2(0.04f, 0.455f), new Vector2(0.175f, 0.77f), Vector2.zero, Vector2.zero);
            _altarImg = altarRt.gameObject.AddComponent<Image>();
            _altarImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/altar_normal");
            _altarImg.preserveAspect = true;
            var altarBtn = altarRt.gameObject.AddComponent<Button>();
            altarBtn.onClick.AddListener(() => { _audio?.PlaySfx("sfx_match_incense"); _onAltarClicked?.Invoke(); });

            // Oil Lamp beside shrine during rainstorms/outages
            _oilLampProp = UIBuilder.CreateSprite("OilLampProp", root, new Vector2(0.165f, 0.455f), new Vector2(0.22f, 0.63f), "Sprites/Props/oil_lamp");
            _oilLampProp.raycastTarget = false;
            _oilLampProp.gameObject.SetActive(false);

            // 2. Red Tear-Off Calendar Bloc hanging on Right Wooden Pillar
            var calRt = UIBuilder.CreateRect("WallCalendar", root, new Vector2(0.885f, 0.69f), new Vector2(0.955f, 0.885f), Vector2.zero, Vector2.zero);
            var calImg = calRt.gameObject.AddComponent<Image>();
            calImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/calendar_bloc");
            calImg.preserveAspect = true;
            var calBtn = calRt.gameObject.AddComponent<Button>();
            calBtn.onClick.AddListener(() => { _audio?.PlaySfx("sfx_calendar_tear"); _onCalendarClicked?.Invoke(); });
            _calendarDayText = UIBuilder.CreateText("CalNum", calRt, "1", 24, UIPalette.LacquerRed, TextAnchor.MiddleCenter,
                useTitleFont: true, anchorMin: new Vector2(0.16f, 0.08f), anchorMax: new Vector2(0.84f, 0.56f), padding: Vector2.zero);
            _calendarDayText.raycastTarget = false;

            // 3. Vintage 16:15 AM Radio resting on Right Window Sill
            var radRt = UIBuilder.CreateRect("CounterRadio", root, new Vector2(0.835f, 0.455f), new Vector2(0.955f, 0.625f), Vector2.zero, Vector2.zero);
            _radioImg = radRt.gameObject.AddComponent<Image>();
            _radioImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/radio_idle");
            _radioImg.preserveAspect = true;
            var radBtn = radRt.gameObject.AddComponent<Button>();
            radBtn.onClick.AddListener(() => { _audio?.PlaySfx("sfx_ui_click"); _onRadioClicked?.Invoke(); });

            // Crisp floating paper ribbon toast just below top overhang
            var toastImg = UIBuilder.CreatePixelBox("ToastRibbon", root, new Vector2(0.20f, 0.825f), new Vector2(0.80f, 0.905f), PixelBoxStyle.DarkLedger);
            toastImg.raycastTarget = false;
            _toastBox = toastImg.gameObject;
            _toastText = UIBuilder.CreateText("ToastTxt", toastImg.transform, "", 18, UIPalette.GoldBright, TextAnchor.MiddleCenter, useTitleFont: false, pixelShadow: true);
            _toastText.raycastTarget = false;
            _toastBox.SetActive(false);
        }

        public void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg) || _toastBox == null) return;
            _toastText.text = msg;
            _toastBox.SetActive(true);
            _toastTimer = 4.2f;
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
                : "ĐẠI LÝ VÉ SỐ 4h15";
            _plaqueTimeText.text = $"Ngày {st.CurrentDay} · {dow} · {_session.Clock.FormattedTime}";
            _plaqueCashText.text = $"{st.Money:N0} đ";
            _calendarDayText.text = st.CurrentDay.ToString();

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
            // Subtle diegetic Heat warning: distant Police Patrol Boat cruises past when Heat >= 45!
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
                _npcCueText.text = enc.SubHint ?? "";

                if (_lastEncounterId != enc.EncounterId)
                {
                    _lastEncounterId = enc.EncounterId;
                    _fullDialogue = enc.OpeningDialogue ?? "";
                    _typedChars = 0;
                    _typeTimer = 0f;
                    _npcWalkProgress = 0f;
                    _npcDialogueText.text = "";
                }
            }
            else
            {
                _npcGroup.SetActive(false);
                _lastEncounterId = "";
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            // Smooth NPC arrival walk-bob & Typewriter text reveal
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
                    int add = Mathf.Max(1, (int)(_typeTimer * 58f));
                    if (add > 0)
                    {
                        _typeTimer = 0f;
                        _typedChars = Mathf.Min(_fullDialogue.Length, _typedChars + add);
                        _npcDialogueText.text = _fullDialogue.Substring(0, _typedChars);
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
    }
}
