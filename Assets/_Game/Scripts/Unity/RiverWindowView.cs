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
        private Image _npcPortrait;
        private GameObject _npcBox;
        private Text _npcNameText;
        private Text _npcDialogueText;
        private Text _npcHintText;
        private Text _calendarDayText;

        private Text _hudDayTime;
        private Text _hudMoneyDebt;
        private Text _hudHeatKarma;
        private Text _toastText;
        private GameObject _toastBanner;
        private float _toastTimer;

        private GameSessionController _session;
        private AudioController _audio;
        private Action _onAltarClicked;
        private Action _onCalendarClicked;
        private Action _onRadioClicked;
        private Action _onMuteClicked;

        public void Build(
            Transform root,
            GameSessionController session,
            AudioController audio,
            Action onAltarClicked,
            Action onCalendarClicked,
            Action onRadioClicked,
            Action onMuteClicked)
        {
            _session = session;
            _audio = audio;
            _onAltarClicked = onAltarClicked;
            _onCalendarClicked = onCalendarClicked;
            _onRadioClicked = onRadioClicked;
            _onMuteClicked = onMuteClicked;

            // --- TOP HUD STRIP (92%..100%) ---
            var hud = UIBuilder.CreatePanel("TopHUD", root, new Vector2(0f, 0.91f), new Vector2(1f, 1f), UIPalette.WoodDark);
            _hudDayTime = UIBuilder.CreateText("DayTime", hud.transform, "Ngày 1 (Thứ Hai) · 07:00", 18, UIPalette.GoldBright, TextAnchor.MiddleLeft, true, new Vector2(0.01f, 0f), new Vector2(0.29f, 1f));
            _hudMoneyDebt = UIBuilder.CreateText("MoneyDebt", hud.transform, "Vốn: 1.5 tr | Nợ: 25 tr", 18, UIPalette.PaperLight, TextAnchor.MiddleCenter, true, new Vector2(0.29f, 0f), new Vector2(0.62f, 1f));
            _hudHeatKarma = UIBuilder.CreateText("HeatKarma", hud.transform, "Heat: 0 | Nghiệp: +10 | Uy tín: 25", 16, UIPalette.OccultGlow, TextAnchor.MiddleRight, true, new Vector2(0.62f, 0f), new Vector2(0.92f, 1f));
            UIBuilder.CreateButton("MuteBtn", hud.transform, "ÂM", UIPalette.WoodMid, UIPalette.GoldBright, () => _onMuteClicked?.Invoke(), 15, new Vector2(0.93f, 0.14f), new Vector2(0.99f, 0.86f));

            // --- RIVER WINDOW (50%..91%) ---
            var win = UIBuilder.CreateRect("RiverWindow", root, new Vector2(0f, 0.50f), new Vector2(1f, 0.91f), Vector2.zero, Vector2.zero);
            _riverBg = UIBuilder.CreatePanel("RiverBG", win, Vector2.zero, Vector2.one, Color.white, "Sprites/Backgrounds/bg_morning");
            _riverBg.preserveAspect = false;

            // Animated river actors
            var sampanImg = UIBuilder.CreatePanel("Sampan", win, new Vector2(0.15f, 0.18f), new Vector2(0.32f, 0.44f), Color.white, "Sprites/Backgrounds/boat_sampan");
            sampanImg.preserveAspect = true;
            _sampanRt = sampanImg.rectTransform;

            var hyImg = UIBuilder.CreatePanel("Hyacinth", win, new Vector2(0.42f, 0.06f), new Vector2(0.54f, 0.22f), Color.white, "Sprites/Backgrounds/hyacinth_cluster");
            hyImg.preserveAspect = true;
            _hyacinthRt = hyImg.rectTransform;

            var ghostImg = UIBuilder.CreatePanel("GhostBoat", win, new Vector2(0.65f, 0.22f), new Vector2(0.84f, 0.52f), Color.white, "Sprites/Backgrounds/boat_ghost");
            ghostImg.preserveAspect = true;
            _ghostBoatRt = ghostImg.rectTransform;
            _ghostBoatRt.gameObject.SetActive(false);

            var polImg = UIBuilder.CreatePanel("PoliceBoat", win, new Vector2(0.02f, 0.20f), new Vector2(0.24f, 0.48f), Color.white, "Sprites/Backgrounds/boat_police");
            polImg.preserveAspect = true;
            _policeBoatRt = polImg.rectTransform;
            _policeBoatRt.gameObject.SetActive(false);

            _rainOverlay = UIBuilder.CreatePanel("RainOverlay", win, Vector2.zero, Vector2.one, new Color(1, 1, 1, 0.65f), "Sprites/Backgrounds/rain_overlay");
            _rainOverlay.raycastTarget = false;
            _rainOverlay.gameObject.SetActive(false);

            // Power Outage Storm atmospheric dark oil-lamp overlay!
            _powerOutageOverlay = UIBuilder.CreatePanel("PowerOutageOverlay", win, Vector2.zero, Vector2.one, new Color(0.03f, 0.02f, 0.04f, 0.62f));
            _powerOutageOverlay.raycastTarget = false;
            _powerOutageOverlay.gameObject.SetActive(false);

            _oilLampProp = UIBuilder.CreatePanel("OilLamp", win, new Vector2(0.155f, 0.03f), new Vector2(0.22f, 0.34f), Color.white, "Sprites/Props/oil_lamp");
            _oilLampProp.preserveAspect = true;
            _oilLampProp.raycastTarget = false;
            _oilLampProp.gameObject.SetActive(false);

            // Left interactive Ông Địa Altar
            var altarBtn = UIBuilder.CreateRect("AltarHotspot", win, new Vector2(0.015f, 0.04f), new Vector2(0.155f, 0.72f), Vector2.zero, Vector2.zero);
            _altarImg = altarBtn.gameObject.AddComponent<Image>();
            _altarImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/altar_normal");
            _altarImg.preserveAspect = true;
            var ab = altarBtn.gameObject.AddComponent<Button>();
            ab.onClick.AddListener(() => { _audio?.PlaySfx("sfx_ui_click"); _onAltarClicked?.Invoke(); });
            UIBuilder.CreateText("AltarCap", altarBtn, "BÀN THỜ\nÔNG ĐỊA", 12, UIPalette.GoldBright, TextAnchor.LowerCenter, true);

            // Right-top interactive Wall Calendar Bloc
            var calRt = UIBuilder.CreateRect("CalendarHotspot", win, new Vector2(0.90f, 0.52f), new Vector2(0.985f, 0.96f), Vector2.zero, Vector2.zero);
            var calImg = calRt.gameObject.AddComponent<Image>();
            calImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/calendar_bloc");
            calImg.preserveAspect = true;
            var cb = calRt.gameObject.AddComponent<Button>();
            cb.onClick.AddListener(() => { _audio?.PlaySfx("sfx_calendar_tear"); _onCalendarClicked?.Invoke(); });
            _calendarDayText = UIBuilder.CreateText("CalDay", calRt, "1", 22, UIPalette.LacquerRed, TextAnchor.MiddleCenter, true, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.62f));

            // Right-bottom interactive 16:15 Radio
            var radRt = UIBuilder.CreateRect("RadioHotspot", win, new Vector2(0.84f, 0.04f), new Vector2(0.985f, 0.44f), Vector2.zero, Vector2.zero);
            _radioImg = radRt.gameObject.AddComponent<Image>();
            _radioImg.sprite = AssetRegistry.LoadSprite("Sprites/Props/radio_idle");
            _radioImg.preserveAspect = true;
            var rb = radRt.gameObject.AddComponent<Button>();
            rb.onClick.AddListener(() => { _audio?.PlaySfx("sfx_ui_click"); _onRadioClicked?.Invoke(); });

            // Center NPC Portrait & Speech Bubble
            _npcBox = UIBuilder.CreateRect("NpcArea", win, new Vector2(0.17f, 0.04f), new Vector2(0.83f, 0.94f), Vector2.zero, Vector2.zero).gameObject;
            var pRt = UIBuilder.CreateRect("Portrait", _npcBox.transform, new Vector2(0.0f, 0.0f), new Vector2(0.26f, 0.96f), Vector2.zero, Vector2.zero);
            _npcPortrait = pRt.gameObject.AddComponent<Image>();
            _npcPortrait.preserveAspect = true;

            var bubble = UIBuilder.CreatePanel("SpeechBubble", _npcBox.transform, new Vector2(0.27f, 0.06f), new Vector2(0.99f, 0.94f), new Color(0.12f, 0.08f, 0.07f, 0.90f));
            var bOut = bubble.gameObject.AddComponent<Outline>();
            bOut.effectColor = UIPalette.Gold;
            bOut.effectDistance = new Vector2(2f, -2f);

            _npcNameText = UIBuilder.CreateText("NpcName", bubble.transform, "", 20, UIPalette.GoldBright, TextAnchor.UpperLeft, true, new Vector2(0.02f, 0.72f), new Vector2(0.98f, 0.98f));
            _npcDialogueText = UIBuilder.CreateText("NpcDialog", bubble.transform, "", 17, UIPalette.PaperLight, TextAnchor.UpperLeft, false, new Vector2(0.02f, 0.24f), new Vector2(0.98f, 0.74f));
            _npcHintText = UIBuilder.CreateText("NpcHint", bubble.transform, "", 14, UIPalette.OccultGlow, TextAnchor.LowerLeft, false, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.26f));

            // Floating Toast Banner at bottom edge of river window
            var toastPanel = UIBuilder.CreatePanel("ToastBanner", win, new Vector2(0.16f, 0.84f), new Vector2(0.84f, 0.99f), new Color(0.55f, 0.10f, 0.12f, 0.94f));
            _toastBanner = toastPanel.gameObject;
            _toastText = UIBuilder.CreateText("ToastText", toastPanel.transform, "", 15, UIPalette.GoldBright, TextAnchor.MiddleCenter, true);
            _toastBanner.SetActive(false);
        }

        public void ShowToast(string msg)
        {
            if (string.IsNullOrEmpty(msg) || _toastBanner == null) return;
            _toastText.text = msg;
            _toastBanner.SetActive(true);
            _toastTimer = 5.0f;
        }

        public void Refresh()
        {
            if (_session == null) return;
            var st = _session.Stats;
            string dow = _session.Lottery.GetVietnameseDayOfWeek(st.CurrentDay);

            string tierShort = st.IsEndlessMode ? $" [{MorningNewspaperEngine.GetAgencyTierName(st.CurrentAgencyTier)}]" : "";
            string ascTag = st.AscensionLevel > 0 ? $" · Cô Hồn {st.AscensionLevel}" : "";
            _hudDayTime.text = $"Ngày {st.CurrentDay}{(st.IsEndlessMode ? "∞" : "/30")} ({dow}) · {_session.Clock.FormattedTime}{tierShort}{ascTag}";
            string loanStr = st.LoanSharkDebt > 0 ? $" | <color=#FF5555>Nợ nóng: {SurvivalStats.FormatVnd(st.LoanSharkDebt)}</color>" : "";
            _hudMoneyDebt.text = $"Vốn: <color=#FFE47A>{SurvivalStats.FormatVnd(st.Money)}</color> | Nợ nhà: {SurvivalStats.FormatVnd(st.TotalDebtRemaining)}{loanStr}";

            string heatColor = st.PoliceHeat >= 60 ? "#FF4444" : (st.PoliceHeat >= 30 ? "#FFA844" : "#88EE99");
            string karmaColor = st.Karma < -20 ? "#44ECB8" : (st.Karma >= 20 ? "#FFE47A" : "#EEDBB8");
            _hudHeatKarma.text = $"<color={heatColor}>Heat: {st.PoliceHeat}</color> | <color={karmaColor}>Nghiệp: {st.Karma:+#;-#;0}</color> | Uy tín: {st.Reputation}";

            _calendarDayText.text = st.CurrentDay.ToString();

            // River Time-of-Day backdrop
            string bgKey = _session.Weather == WeatherType.OccultMist && _session.Clock.CurrentMinute >= 16 * 60
                ? "Sprites/Backgrounds/bg_night_occult"
                : _session.Clock.TimeOfDaySpriteKey;
            _riverBg.sprite = AssetRegistry.LoadSprite(bgKey);

            // Ambient audio sync
            bool isNight = _session.Clock.CurrentMinute >= 17 * 60 + 30;
            _audio?.SetAmbientForWeather(_session.Weather, isNight);

            // Weather, power outage & special boats
            _rainOverlay.gameObject.SetActive(_session.Weather == WeatherType.TropicalRain);
            bool darkOutage = _session.IsPowerOutageDarkNow;
            if (_powerOutageOverlay != null) _powerOutageOverlay.gameObject.SetActive(darkOutage);
            if (_oilLampProp != null) _oilLampProp.gameObject.SetActive(darkOutage || _session.Relics.NegatesPowerOutage());
            bool showGhost = _session.Weather == WeatherType.OccultMist ||
                             (_session.ActiveEncounter != null && _session.ActiveEncounter.Intent == CustomerIntent.GhostBoatCustomer);
            _ghostBoatRt.gameObject.SetActive(showGhost);
            _policeBoatRt.gameObject.SetActive(_session.PoliceRaid.CurrentRaid != null && _session.PoliceRaid.CurrentRaid.IsActive);

            // Altar & Radio sprites
            _altarImg.sprite = AssetRegistry.LoadSprite(FolkloreAltarEngine.GetAltarSpritePath(st.CurrentAltarState));
            _radioImg.sprite = AssetRegistry.LoadSprite(_session.Phase == DayPhase.RadioDraw1615
                ? "Sprites/Props/radio_broadcast"
                : "Sprites/Props/radio_idle");

            // Active NPC portrait & dialogue
            var enc = _session.ActiveEncounter;
            if (enc != null && (_session.Phase == DayPhase.SellingAndEvents || _session.Phase == DayPhase.EveningPayout))
            {
                _npcBox.SetActive(true);
                _npcPortrait.sprite = AssetRegistry.LoadSprite(enc.PortraitPath);
                _npcNameText.text = enc.SpeakerName;
                _npcDialogueText.text = enc.OpeningDialogue;
                _npcHintText.text = enc.SubHint;
            }
            else
            {
                _npcBox.SetActive(false);
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            // Gentle Mekong sampan & water hyacinth drift
            if (_sampanRt != null)
            {
                float x = Mathf.Repeat(0.10f + t * 0.018f, 0.78f);
                float bob = Mathf.Sin(t * 2.1f) * 0.012f;
                _sampanRt.anchorMin = new Vector2(x, 0.16f + bob);
                _sampanRt.anchorMax = new Vector2(x + 0.17f, 0.42f + bob);
            }
            if (_hyacinthRt != null)
            {
                float hx = Mathf.Repeat(0.85f - t * 0.011f, 0.85f);
                _hyacinthRt.anchorMin = new Vector2(hx, 0.05f);
                _hyacinthRt.anchorMax = new Vector2(hx + 0.12f, 0.21f);
            }
            if (_ghostBoatRt != null && _ghostBoatRt.gameObject.activeSelf)
            {
                float gb = Mathf.Sin(t * 1.4f) * 0.018f;
                _ghostBoatRt.anchorMin = new Vector2(0.64f, 0.22f + gb);
                _ghostBoatRt.anchorMax = new Vector2(0.83f, 0.52f + gb);
            }
            if (_policeBoatRt != null && _policeBoatRt.gameObject.activeSelf)
            {
                float px = Mathf.PingPong(t * 0.25f, 0.35f) + 0.05f;
                _policeBoatRt.anchorMin = new Vector2(px, 0.20f);
                _policeBoatRt.anchorMax = new Vector2(px + 0.22f, 0.48f);
            }
            if (_rainOverlay != null && _rainOverlay.gameObject.activeSelf)
            {
                _rainOverlay.color = new Color(1f, 1f, 1f, 0.52f + Mathf.Sin(t * 14f) * 0.12f);
            }
            if (_powerOutageOverlay != null && _powerOutageOverlay.gameObject.activeSelf)
            {
                // Flickering warm oil lamp darkness during Mekong rainstorm blackout
                _powerOutageOverlay.color = new Color(0.05f, 0.03f, 0.02f, 0.54f + Mathf.Sin(t * 11.3f) * 0.07f);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastBanner != null)
                    _toastBanner.SetActive(false);
            }
        }
    }
}
