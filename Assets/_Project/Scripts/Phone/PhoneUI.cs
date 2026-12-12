using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Core;
using NightShift.Player;
using NightShift.SaveSystem;
using NightShift.Story;
using NightShift.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightShift.Phone
{
    /// <summary>
    /// The player's smartphone. [Tab] takes it out: you can keep walking, the mouse works the screen.
    /// Apps: Nachrichten (threads + canned replies), Dienstplan, Karte (baked OSM map, live position),
    /// Schicht (checklist / shift tasks), Notizen, Wetter. Esc / right click = back, Tab = put away.
    /// Built entirely in code like the HUD; lives on the [UI] object of every gameplay scene.
    /// </summary>
    public class PhoneUI : MonoBehaviour
    {
        public static PhoneUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.open;
        /// <summary>Frame in which the phone consumed Esc (so the pause menu ignores it).</summary>
        public static int LastEscFrame = -1;
        /// <summary>Where the phone lies while it is not carried (nightstand), for the buzz sound.</summary>
        public static Transform PhoneProp;

        public string CurrentApp { get; private set; } = "home";
        public string CurrentThread { get; private set; }

        // phone geometry (canvas units, 1920x1080 reference)
        private const float PW = 410f, PH = 830f, Bezel = 13f, StatusH = 34f, NavH = 46f;
        private static readonly Color Body = new Color(0.035f, 0.036f, 0.04f);
        private static readonly Color ScreenBg = new Color(0.07f, 0.075f, 0.08f);
        private static readonly Color Card = new Color(0.13f, 0.14f, 0.15f, 0.92f);
        private static readonly Color TextMain = new Color(0.92f, 0.92f, 0.9f);
        private static readonly Color TextDim = new Color(0.58f, 0.6f, 0.6f);
        private static readonly Color Accent = new Color(0.25f, 0.62f, 0.42f);
        private static readonly Color BubbleOther = new Color(0.17f, 0.18f, 0.19f);
        private static readonly Color BubbleMe = new Color(0.16f, 0.42f, 0.3f);

        private Font font;
        private Sprite rounded, circle, triangle;
        private RectTransform phone, contentArea, toast;
        private readonly Dictionary<string, RectTransform> apps = new Dictionary<string, RectTransform>();
        private Text statusTime, statusRight, toastTitle, toastBody;
        private CanvasGroup toastGroup;
        private float slide, toastUntil, nextRefresh, lastNotOwnedMsg = -10f;
        private bool open;
        private FirstPersonController player;

        // app state
        private RectTransform homeDynamic, msgList, threadContent, schedList, notesBox, weatherBox, tasksBox;
        private ScrollRect threadScroll;
        private Text homeClock, homeDate, homeWeather, threadTitle, threadSub, tasksText, msgBadge, calIconDay;
        private int threadShownCount = -1;
        private bool threadTyping;

        // map
        private RectTransform mapArea, mapMarkers, mapPlayer, mapHome, mapStation;
        private RawImage mapImage;
        private Text mapInfo, mapTitle;
        private readonly List<(Text t, MapLabel l)> mapLabels = new List<(Text, MapLabel)>();
        private float mapMetres = 520f;
        private bool mapWrongShown;

        private void Awake()
        {
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rounded = RoundedSprite(64, 22);
            circle = RoundedSprite(64, 32);
            triangle = TriangleSprite();
            Build();
            phone.anchoredPosition = new Vector2(PhoneX, -PH - 40f);
            phone.gameObject.SetActive(false);
            PhoneInbox.Delivered += OnDelivered;
        }

        private void OnDestroy()
        {
            PhoneInbox.Delivered -= OnDelivered;
            if (Instance == this) { Instance = null; HUD.ObjectiveHidden = false; }
        }

        private void Start() => player = FindFirstObjectByType<FirstPersonController>();

        private static float PhoneX => 560f;

        // ------------------------------------------------------------------ open / close

        public void Open()
        {
            if (open) return;
            if (!Belongings.Has(Belongings.Phone))
            {
                if (Time.unscaledTime - lastNotOwnedMsg > 4f)
                {
                    lastNotOwnedMsg = Time.unscaledTime;
                    HUD.Notify(SceneManager.GetActiveScene().name == "Apartment" ? "Your phone is still on the nightstand, charging." : "You left your phone at home.");
                }
                return;
            }
            open = true;
            phone.gameObject.SetActive(true);
            HUD.ObjectiveHidden = true;
            if (player) player.SetLookLocked(true);
            SFX.Play2D(ProceduralAudio.Cloth(), 0.15f);
            if (CurrentApp == "thread" && string.IsNullOrEmpty(CurrentThread)) CurrentApp = "home";
            Show(CurrentApp == "thread" ? "thread" : "home");
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            HUD.ObjectiveHidden = false;
            if (player) player.SetLookLocked(false);
        }

        public void Toggle() { if (open) Close(); else Open(); }

        private void Update()
        {
            if (player == null) player = FindFirstObjectByType<FirstPersonController>();
            bool canUse = player != null && player.InputEnabled && !PauseMenu.IsPaused && !HUD.ReaderOpen;
            if (open && (player == null || !player.InputEnabled)) Close();
            if (Input.GetKeyDown(KeyCode.Tab) && (canUse || open)) Toggle();

            if (open)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { LastEscFrame = Time.frameCount; Back(); }
                else if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Backspace)) Back();
                if (CurrentApp == "map")
                {
                    float wheel = Input.mouseScrollDelta.y;
                    if (Mathf.Abs(wheel) > 0.01f) mapMetres = Mathf.Clamp(mapMetres * (wheel > 0 ? 0.85f : 1.18f), 140f, 1500f);
                    UpdateMap();
                }
                if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + 0.5f; RefreshLive(); }
            }

            // slide in/out
            slide = Mathf.MoveTowards(slide, open ? 1f : 0f, Time.unscaledDeltaTime * 4.5f);
            float e = slide * slide * (3f - 2f * slide);
            phone.anchoredPosition = new Vector2(PhoneX, Mathf.Lerp(-PH - 40f, 26f, e));
            phone.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(-8f, -1.5f, e));
            if (!open && slide <= 0f && phone.gameObject.activeSelf) phone.gameObject.SetActive(false);

            // status bar
            if (GameClock.Instance != null) statusTime.text = GameClock.Instance.TimeString;
            statusRight.text = $"4G  {Battery()}%";

            // toast
            float ta = Time.unscaledTime < toastUntil ? 1f : 0f;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, ta, Time.unscaledDeltaTime * 4f);
        }

        private static int Battery()
        {
            // charged on the nightstand while you sleep, drains through the night
            int dm = StoryClock.NowDayMinute;
            return Mathf.Clamp(100 - Mathf.Max(0, dm - 360) / 9, 7, 100);
        }

        public void Back()
        {
            SFX.Play2D(ProceduralAudio.PhoneTap(), 0.5f);
            switch (CurrentApp)
            {
                case "home": Close(); break;
                case "thread": Show("messages"); break;
                default: Show("home"); break;
            }
        }

        // ------------------------------------------------------------------ incoming

        private void OnDelivered(PhoneLogEntry e)
        {
            var c = StoryDatabase.Instance.GetContact(e.contact);
            bool carried = Belongings.Has(Belongings.Phone);
            var db = StoryDatabase.Instance.Get(PhoneInbox.BaseId(e.id));
            bool horror = db != null && db.horror;
            if (carried)
            {
                SFX.Play2D(ProceduralAudio.PhoneBuzz(), 0.55f);
                if (open && CurrentApp == "thread" && CurrentThread == e.contact) { PhoneInbox.MarkRead(e.contact); RefreshThread(true); return; }
                toastTitle.text = horror ? "<color=#c0c0c0>" + Glitch(c.name) + "</color>" : c.name;
                toastBody.text = e.text.Length > 90 ? e.text.Substring(0, 88) + "…" : e.text;
                if (!open) toastBody.text += "   <color=#8a8f86>[Tab]</color>";
                toastUntil = Time.unscaledTime + 5.5f;
                if (horror) HUD.Flash(0.15f, 0.25f);
            }
            else if (PhoneProp != null && PhoneProp.gameObject.activeInHierarchy)
            {
                SFX.Play(ProceduralAudio.PhoneBuzz(), PhoneProp.position, 0.9f, 0f);
                if (Time.unscaledTime - lastNotOwnedMsg > 20f) { lastNotOwnedMsg = Time.unscaledTime; HUD.Notify("Your phone buzzes on the nightstand."); }
            }
            if (open) RefreshLive();
        }

        private static string Glitch(string s)
        {
            var chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++) if (Random.value < 0.25f) chars[i] = "#%&?*"[Random.Range(0, 5)];
            return new string(chars);
        }

        // ------------------------------------------------------------------ navigation

        public void Show(string app)
        {
            if (!apps.ContainsKey(app)) app = "home";
            CurrentApp = app;
            foreach (var kv in apps) kv.Value.gameObject.SetActive(kv.Key == app);
            switch (app)
            {
                case "home": RefreshHome(); break;
                case "messages": RefreshMessages(); break;
                case "thread": RefreshThread(false); break;
                case "schedule": RefreshSchedule(); break;
                case "map": RefreshMapTexture(); UpdateMap(); break;
                case "tasks": RefreshTasks(); break;
                case "notes": RefreshNotes(); break;
                case "weather": RefreshWeather(); break;
            }
        }

        public void OpenThread(string contact)
        {
            CurrentThread = contact;
            threadShownCount = -1;
            Show("thread");
        }

        private void RefreshLive()
        {
            switch (CurrentApp)
            {
                case "home": RefreshHome(); break;
                case "messages": RefreshMessages(); break;
                case "thread": RefreshThread(true); break;
                case "tasks": RefreshTasks(); break;
            }
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            var canvas = UIKit.Canvas(transform, "Phone Canvas", 30);
            var root = canvas.transform;

            // notification toast (top centre, also visible with the phone away)
            toast = Rt(root, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(560, 84), new Vector2(0.5f, 1f));
            Img(toast, Card, rounded);
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0; toastGroup.blocksRaycasts = false;
            var ic = Rt(toast, "Icon", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(46, 46), new Vector2(0, 0.5f));
            Img(ic, Accent, rounded);
            Txt(ic, "N", 22, TextMain, TextAnchor.MiddleCenter);
            toastTitle = Txt(Rt(toast, "Title", new Vector2(0, 1), new Vector2(1, 1), new Vector2(78, -10), new Vector2(-96, 26), new Vector2(0, 1)), "", 18, TextMain, TextAnchor.UpperLeft);
            toastTitle.fontStyle = FontStyle.Bold;
            toastBody = Txt(Rt(toast, "Body", new Vector2(0, 1), new Vector2(1, 1), new Vector2(78, -34), new Vector2(-96, 44), new Vector2(0, 1)), "", 16, TextDim, TextAnchor.UpperLeft);

            // the phone
            phone = Rt(root, "Phone", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(PW, PH), new Vector2(0.5f, 0f));
            Img(phone, Body, rounded).pixelsPerUnitMultiplier = 0.55f;
            Rt(phone, "SideButton", new Vector2(1, 1), new Vector2(1, 1), new Vector2(3, -190), new Vector2(5, 80), new Vector2(0, 1)).gameObject.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.09f);
            var screen = Rt(phone, "Screen", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            screen.offsetMin = new Vector2(Bezel, Bezel); screen.offsetMax = new Vector2(-Bezel, -Bezel);
            Img(screen, ScreenBg, rounded).pixelsPerUnitMultiplier = 0.7f;
            screen.gameObject.AddComponent<RectMask2D>().padding = new Vector4(0, 6, 0, 6);

            // status bar
            var status = Rt(screen, "Status", new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, StatusH), new Vector2(0.5f, 1));
            statusTime = Txt(Rt(status, "Time", Vector2.zero, new Vector2(0.5f, 1), new Vector2(26, 0), Vector2.zero, new Vector2(0, 0.5f)), "21:00", 16, TextMain, TextAnchor.MiddleLeft);
            statusTime.fontStyle = FontStyle.Bold;
            statusRight = Txt(Rt(status, "Right", new Vector2(0.5f, 0), Vector2.one, new Vector2(0, 0), new Vector2(-26, 0), new Vector2(1, 0.5f)), "", 14, TextMain, TextAnchor.MiddleRight);
            var notch = Rt(status, "Camera", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14), new Vector2(0.5f, 0.5f));
            Img(notch, new Color(0.01f, 0.01f, 0.012f), circle);

            // nav bar
            var nav = Rt(screen, "Nav", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, NavH), new Vector2(0.5f, 0));
            var navBack = Rt(nav, "Back", new Vector2(0.25f, 0.5f), new Vector2(0.25f, 0.5f), Vector2.zero, new Vector2(70, 36), new Vector2(0.5f, 0.5f));
            Img(navBack, new Color(1, 1, 1, 0.001f), null);
            Txt(navBack, "<", 24, TextDim, TextAnchor.MiddleCenter);
            Clickable(navBack, Back);
            var navHome = Rt(nav, "Home", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 36), new Vector2(0.5f, 0.5f));
            Img(navHome, new Color(1, 1, 1, 0.001f), null);
            var pill = Rt(navHome, "Pill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 5), new Vector2(0.5f, 0.5f));
            Img(pill, new Color(0.8f, 0.8f, 0.8f, 0.8f), circle);
            Clickable(navHome, () => Show("home"));

            contentArea = Rt(screen, "Content", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            contentArea.offsetMin = new Vector2(0, NavH); contentArea.offsetMax = new Vector2(0, -StatusH);

            BuildHome();
            BuildMessages();
            BuildThread();
            BuildSchedule();
            BuildMap();
            BuildTasks();
            BuildNotes();
            BuildWeather();
        }

        private RectTransform App(string id)
        {
            var rt = Rt(contentArea, "App_" + id, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            apps[id] = rt;
            rt.gameObject.SetActive(false);
            return rt;
        }

        private RectTransform Header(RectTransform app, string title, string sub, out Text titleText, out Text subText)
        {
            var h = Rt(app, "Header", new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 64), new Vector2(0.5f, 1));
            titleText = Txt(Rt(h, "Title", new Vector2(0, 0.4f), new Vector2(1, 1), new Vector2(22, 0), new Vector2(-22, 0), new Vector2(0, 0.5f)), title, 26, TextMain, TextAnchor.LowerLeft);
            titleText.fontStyle = FontStyle.Bold;
            subText = Txt(Rt(h, "Sub", new Vector2(0, 0), new Vector2(1, 0.4f), new Vector2(22, 0), new Vector2(-22, 0), new Vector2(0, 0.5f)), sub, 14, TextDim, TextAnchor.UpperLeft);
            var line = Rt(h, "Line", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, -2), new Vector2(0, 1), new Vector2(0.5f, 0));
            Img(line, new Color(1, 1, 1, 0.06f), null);
            return h;
        }

        // ---- home screen

        private void BuildHome()
        {
            var app = App("home");
            var wall = Rt(app, "Wallpaper", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            wall.gameObject.AddComponent<RawImage>().texture = WallpaperTexture();
            homeClock = Txt(Rt(app, "Clock", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -26), new Vector2(0, 96), new Vector2(0.5f, 1)), "21:00", 82, TextMain, TextAnchor.MiddleCenter);
            homeDate = Txt(Rt(app, "Date", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -118), new Vector2(0, 28), new Vector2(0.5f, 1)), "", 19, TextMain, TextAnchor.MiddleCenter);
            homeWeather = Txt(Rt(app, "Weather", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -144), new Vector2(0, 24), new Vector2(0.5f, 1)), "", 15, new Color(0.8f, 0.82f, 0.85f), TextAnchor.MiddleCenter);
            homeDynamic = Rt(app, "Notifications", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -182), new Vector2(-28, 300), new Vector2(0.5f, 1));

            // app grid
            var grid = Rt(app, "Apps", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 18), new Vector2(-24, 220), new Vector2(0.5f, 0));
            string[] ids = { "messages", "schedule", "map", "tasks", "notes", "weather" };
            string[] names = { "Messages", "Schedule", "Map", "Shift", "Notes", "Weather" };
            for (int i = 0; i < ids.Length; i++)
            {
                int col = i % 4, row = i / 4;
                var cell = Rt(grid, "App_" + ids[i], new Vector2(0, 1), new Vector2(0, 1), new Vector2(14 + col * 89f, -8 - row * 106f), new Vector2(80, 100), new Vector2(0, 1));
                var icon = Rt(cell, "Icon", new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(64, 64), new Vector2(0.5f, 1));
                DrawIcon(icon, ids[i]);
                Txt(Rt(cell, "Name", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 6), new Vector2(10, 22), new Vector2(0.5f, 0)), names[i], 13, TextMain, TextAnchor.MiddleCenter);
                string id = ids[i];
                Clickable(cell, () => Show(id));
            }
            // dock shade
            var dock = Rt(app, "Dock", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(-16, 236), new Vector2(0.5f, 0));
            Img(dock, new Color(0.05f, 0.06f, 0.08f, 0.45f), rounded).pixelsPerUnitMultiplier = 0.6f;
            dock.SetSiblingIndex(grid.GetSiblingIndex());
        }

        private void DrawIcon(RectTransform icon, string id)
        {
            switch (id)
            {
                case "messages":
                    Img(icon, new Color(0.2f, 0.62f, 0.36f), rounded);
                    Img(Rt(icon, "Bubble", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 3), new Vector2(40, 28), new Vector2(0.5f, 0.5f)), Color.white, circle).type = Image.Type.Sliced;
                    var tail = Rt(icon, "Tail", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(12, 12), new Vector2(0.5f, 0.5f));
                    Img(tail, Color.white, triangle); tail.localEulerAngles = new Vector3(0, 0, 200);
                    var badge = Rt(icon, "Badge", new Vector2(1, 1), new Vector2(1, 1), new Vector2(6, 6), new Vector2(24, 24), new Vector2(1, 1));
                    Img(badge, new Color(0.85f, 0.2f, 0.18f), circle);
                    msgBadge = Txt(badge, "", 13, Color.white, TextAnchor.MiddleCenter);
                    break;
                case "schedule":
                    Img(icon, new Color(0.95f, 0.95f, 0.93f), rounded);
                    var band = Rt(icon, "Band", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), new Vector2(-8, 16), new Vector2(0.5f, 1));
                    Img(band, new Color(0.82f, 0.22f, 0.2f), null);
                    Txt(band, "DEZ", 10, Color.white, TextAnchor.MiddleCenter);
                    calIconDay = Txt(Rt(icon, "Day", Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -18), new Vector2(0.5f, 0.5f)), "7", 30, new Color(0.15f, 0.15f, 0.15f), TextAnchor.MiddleCenter);
                    break;
                case "map":
                    Img(icon, new Color(0.62f, 0.75f, 0.6f), rounded);
                    var lake = Rt(icon, "Lake", new Vector2(0, 0), new Vector2(1, 0.38f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0));
                    Img(lake, new Color(0.45f, 0.62f, 0.8f), null);
                    var road = Rt(icon, "Road", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 8), new Vector2(0.5f, 0.5f));
                    Img(road, new Color(0.98f, 0.85f, 0.45f), null); road.localEulerAngles = new Vector3(0, 0, 18);
                    var pin = Rt(icon, "Pin", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(8, 10), new Vector2(16, 16), new Vector2(0.5f, 0.5f));
                    Img(pin, new Color(0.85f, 0.2f, 0.18f), circle);
                    icon.gameObject.AddComponent<RectMask2D>();
                    break;
                case "tasks":
                    Img(icon, new Color(0.08f, 0.35f, 0.22f), rounded);
                    for (int i = 0; i < 3; i++)
                    {
                        Img(Rt(icon, "Tick", new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -16 - i * 13), new Vector2(7, 7), new Vector2(0, 1)), new Color(0.75f, 0.9f, 0.8f), null);
                        Img(Rt(icon, "Line", new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -17 - i * 13), new Vector2(26, 4), new Vector2(0, 1)), Color.white, null);
                    }
                    break;
                case "notes":
                    Img(icon, new Color(0.98f, 0.86f, 0.35f), rounded);
                    for (int i = 0; i < 4; i++)
                        Img(Rt(icon, "Line", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -18 - i * 10), new Vector2(-24, 2), new Vector2(0.5f, 1)), new Color(0.55f, 0.45f, 0.2f, 0.7f), null);
                    break;
                case "weather":
                    Img(icon, new Color(0.25f, 0.42f, 0.68f), rounded);
                    Img(Rt(icon, "Cloud", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(38, 20), new Vector2(0.5f, 0.5f)), new Color(0.9f, 0.92f, 0.95f), circle);
                    for (int i = 0; i < 3; i++)
                        Img(Rt(icon, "Drop", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10 + i * 10, -14), new Vector2(3, 9), new Vector2(0.5f, 0.5f)), new Color(0.7f, 0.85f, 1f), null);
                    break;
            }
        }

        private void RefreshHome()
        {
            homeClock.text = GameClock.Instance != null ? GameClock.Instance.TimeString : "--:--";
            homeDate.text = StoryClock.LongDate(StoryClock.Today);
            homeWeather.text = WeatherLine(StoryClock.Day, true);
            int unread = PhoneInbox.Unread();
            msgBadge.text = unread > 0 ? unread.ToString() : "";
            msgBadge.transform.parent.gameObject.SetActive(unread > 0);
            calIconDay.text = StoryClock.Today.Day.ToString();

            Clear(homeDynamic);
            var list = new List<PhoneLogEntry>();
            var log = PhoneInbox.Log;
            for (int i = log.Count - 1; i >= 0 && list.Count < 3; i--) if (!log[i].read && !log[i].fromMe) list.Add(log[i]);
            float y = 0;
            foreach (var e in list)
            {
                var c = StoryDatabase.Instance.GetContact(e.contact);
                var card = Rt(homeDynamic, "Notif", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(0, 72), new Vector2(0.5f, 1));
                Img(card, new Color(0.12f, 0.13f, 0.15f, 0.82f), rounded);
                var t = Txt(Rt(card, "T", new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -8), new Vector2(-28, 22), new Vector2(0, 1)), $"<b>{c.name}</b>", 15, TextMain, TextAnchor.UpperLeft);
                Txt(Rt(card, "S", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -8), new Vector2(80, 22), new Vector2(1, 1)), PhoneInbox.Stamp(e), 12, TextDim, TextAnchor.UpperRight);
                Txt(Rt(card, "B", new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -30), new Vector2(-28, 38), new Vector2(0, 1)), Snip(e.text, 70), 14, new Color(0.8f, 0.8f, 0.8f), TextAnchor.UpperLeft);
                string contact = e.contact;
                Clickable(card, () => OpenThread(contact));
                y -= 80;
            }
            if (list.Count == 0)
            {
                var hint = Txt(Rt(homeDynamic, "Hint", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), new Vector2(0, 24), new Vector2(0.5f, 1)), "Keine neuen Mitteilungen", 14, new Color(0.75f, 0.78f, 0.8f, 0.7f), TextAnchor.MiddleCenter);
                hint.raycastTarget = false;
            }
        }

        private static string Snip(string s, int n) => s.Length > n ? s.Substring(0, n - 1) + "…" : s;

        // ---- messages

        private void BuildMessages()
        {
            var app = App("messages");
            Header(app, "Messages", "", out _, out _);
            msgList = ScrollList(app, "List", 64, out _);
        }

        private void RefreshMessages()
        {
            Clear(msgList);
            float y = 0;
            foreach (var contact in PhoneInbox.Threads())
            {
                var c = StoryDatabase.Instance.GetContact(contact);
                var thread = PhoneInbox.Thread(contact);
                var last = thread[thread.Count - 1];
                int unread = PhoneInbox.Unread(contact);
                var row = Rt(msgList, "Row", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(0, 74), new Vector2(0.5f, 1));
                Img(row, new Color(1, 1, 1, 0.001f), null);
                Avatar(row, c, new Vector2(16, -13), 48);
                Txt(Rt(row, "Name", new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -12), new Vector2(-150, 24), new Vector2(0, 1)), unread > 0 ? $"<b>{c.name}</b>" : c.name, 17, TextMain, TextAnchor.UpperLeft);
                Txt(Rt(row, "Stamp", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -14), new Vector2(80, 20), new Vector2(1, 1)), PhoneInbox.Stamp(last), 12, unread > 0 ? Accent : TextDim, TextAnchor.UpperRight);
                Txt(Rt(row, "Snip", new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -38), new Vector2(-120, 34), new Vector2(0, 1)), (last.fromMe ? "Du: " : "") + Snip(last.text, 48), 14, unread > 0 ? new Color(0.85f, 0.85f, 0.85f) : TextDim, TextAnchor.UpperLeft);
                if (unread > 0)
                {
                    var dot = Rt(row, "Unread", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -42), new Vector2(20, 20), new Vector2(1, 1));
                    Img(dot, Accent, circle);
                    Txt(dot, unread.ToString(), 11, Color.white, TextAnchor.MiddleCenter);
                }
                Img(Rt(row, "Sep", new Vector2(0, 0), new Vector2(1, 0), new Vector2(38, 0), new Vector2(-92, 1), new Vector2(0.5f, 0)), new Color(1, 1, 1, 0.05f), null);
                string id = contact;
                Clickable(row, () => OpenThread(id));
                y -= 74;
            }
            msgList.sizeDelta = new Vector2(msgList.sizeDelta.x, -y + 10);
        }

        private void Avatar(RectTransform parent, Contact c, Vector2 pos, float size)
        {
            var av = Rt(parent, "Avatar", new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(size, size), new Vector2(0, 1));
            Img(av, c.color, circle);
            string initial = string.IsNullOrEmpty(c.name) ? "?" : c.name.Substring(0, 1);
            if (c.id == "unknown") initial = "?";
            Txt(av, initial, (int)(size * 0.45f), Color.white, TextAnchor.MiddleCenter);
        }

        // ---- thread

        private void BuildThread()
        {
            var app = App("thread");
            Header(app, "", "", out threadTitle, out threadSub);
            threadContent = ScrollList(app, "Bubbles", 64, out threadScroll);
        }

        private void RefreshThread(bool onlyIfChanged)
        {
            if (string.IsNullOrEmpty(CurrentThread)) return;
            var thread = PhoneInbox.Thread(CurrentThread);
            bool typing = MessageDirector.IsTyping(CurrentThread);
            if (onlyIfChanged && thread.Count == threadShownCount && typing == threadTyping) return;
            threadShownCount = thread.Count; threadTyping = typing;
            PhoneInbox.MarkRead(CurrentThread);

            var c = StoryDatabase.Instance.GetContact(CurrentThread);
            threadTitle.text = c.name;
            threadSub.text = typing ? "schreibt …" : c.subtitle;

            Clear(threadContent);
            float width = PW - 2 * Bezel;
            float maxBubble = width * 0.72f;
            float y = -10;
            int lastDay = -99;
            foreach (var e in thread)
            {
                if (e.day != lastDay)
                {
                    lastDay = e.day;
                    string sep = e.day == 0 ? "Earlier" : StoryClock.LongDate(StoryClock.NightDate(e.day));
                    Txt(Rt(threadContent, "Day", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(0, 22), new Vector2(0.5f, 1)), sep, 12, TextDim, TextAnchor.MiddleCenter);
                    y -= 28;
                }
                var bubble = Rt(threadContent, "Bubble", new Vector2(e.fromMe ? 1 : 0, 1), new Vector2(e.fromMe ? 1 : 0, 1), new Vector2(e.fromMe ? -14 : 14, y), new Vector2(100, 40), new Vector2(e.fromMe ? 1 : 0, 1));
                Img(bubble, e.fromMe ? BubbleMe : BubbleOther, rounded).pixelsPerUnitMultiplier = 1.4f;
                var text = Txt(Rt(bubble, "Text", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f)), e.text, 16, TextMain, TextAnchor.UpperLeft);
                bool horror = StoryDatabase.Instance.Get(PhoneInbox.BaseId(e.id))?.horror ?? false;
                if (horror) text.color = new Color(0.82f, 0.8f, 0.78f);
                float tw = Mathf.Min(maxBubble - 26, PreferredWidth(text, e.text) + 2);
                float th = PreferredHeight(text, e.text, tw);
                bubble.sizeDelta = new Vector2(tw + 26, th + 18);
                var trt = text.rectTransform; trt.offsetMin = new Vector2(13, 9); trt.offsetMax = new Vector2(-13, -9);
                y -= th + 18 + 3;
                var st = Txt(Rt(threadContent, "Stamp", new Vector2(e.fromMe ? 1 : 0, 1), new Vector2(e.fromMe ? 1 : 0, 1), new Vector2(e.fromMe ? -18 : 18, y), new Vector2(160, 16), new Vector2(e.fromMe ? 1 : 0, 1)),
                    PhoneInbox.Stamp(e), 11, TextDim, e.fromMe ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
                st.raycastTarget = false;
                y -= 20;
            }

            if (typing)
            {
                var dots = Rt(threadContent, "Typing", new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, y), new Vector2(62, 34), new Vector2(0, 1));
                Img(dots, BubbleOther, rounded);
                Txt(dots, "• • •", 14, TextDim, TextAnchor.MiddleCenter);
                y -= 44;
            }

            // canned replies to the last message
            var lastE = thread.Count > 0 ? thread[thread.Count - 1] : null;
            var replies = typing ? null : PhoneInbox.RepliesFor(lastE);
            if (replies != null)
            {
                y -= 6;
                Txt(Rt(threadContent, "ReplyHint", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(0, 18), new Vector2(0.5f, 1)), "Reply", 12, TextDim, TextAnchor.MiddleCenter);
                y -= 24;
                for (int i = 0; i < replies.Length; i++)
                {
                    var b = Rt(threadContent, "Reply", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, y), new Vector2(maxBubble, 38), new Vector2(1, 1));
                    Img(b, new Color(0.16f, 0.42f, 0.3f, 0.35f), rounded);
                    Txt(Rt(b, "T", Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0), new Vector2(0.5f, 0.5f)), replies[i], 15, TextMain, TextAnchor.MiddleLeft);
                    int idx = i; var entry = lastE;
                    Clickable(b, () => { PhoneInbox.Reply(entry, idx); SFX.Play2D(ProceduralAudio.PhoneTap(), 0.6f); threadShownCount = -1; RefreshThread(false); });
                    y -= 44;
                }
            }

            threadContent.sizeDelta = new Vector2(threadContent.sizeDelta.x, -y + 12);
            Canvas.ForceUpdateCanvases();
            threadScroll.verticalNormalizedPosition = 0f;
        }

        private static float PreferredWidth(Text t, string s)
        {
            var settings = t.GetGenerationSettings(Vector2.zero);
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(s, settings) / t.pixelsPerUnit;
        }

        private static float PreferredHeight(Text t, string s, float width)
        {
            var settings = t.GetGenerationSettings(new Vector2(width, 0));
            return t.cachedTextGeneratorForLayout.GetPreferredHeight(s, settings) / t.pixelsPerUnit;
        }

        // ---- schedule

        private void BuildSchedule()
        {
            var app = App("schedule");
            Header(app, "Schedule", "Rigiblick Tankstelle & Shop  ·  Week 50", out _, out _);
            schedList = ScrollList(app, "Days", 64, out _);
        }

        private void RefreshSchedule()
        {
            Clear(schedList);
            var db = StoryDatabase.Instance;
            int today = StoryClock.Day;
            float y = -6;
            int first = Mathf.Max(1, today - 1);
            for (int d = first; d < first + 8; d++)
            {
                var s = db.ScheduleFor(d);
                var date = StoryClock.NightDate(d);
                bool isToday = d == today, past = d < today;
                var row = Rt(schedList, "Day", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(-24, string.IsNullOrEmpty(s.note) ? 66 : 88), new Vector2(0.5f, 1));
                Img(row, isToday ? new Color(0.16f, 0.36f, 0.26f, 0.55f) : new Color(1, 1, 1, 0.03f), rounded);
                var dc = past ? TextDim : TextMain;
                Txt(Rt(row, "Wd", new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -8), new Vector2(50, 22), new Vector2(0, 1)), StoryClock.ShortDay(date), 15, isToday ? Accent : dc, TextAnchor.UpperLeft).fontStyle = FontStyle.Bold;
                Txt(Rt(row, "Dt", new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -30), new Vector2(60, 22), new Vector2(0, 1)), $"{date.Day}.{date.Month}.", 13, TextDim, TextAnchor.UpperLeft);
                Txt(Rt(row, "Mine", new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -8), new Vector2(-88, 24), new Vector2(0, 1)), (isToday ? "<b>Today · </b>" : "") + s.mine, 16, dc, TextAnchor.UpperLeft);
                Txt(Rt(row, "Others", new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -32), new Vector2(-88, 22), new Vector2(0, 1)), s.others, 13, TextDim, TextAnchor.UpperLeft);
                if (!string.IsNullOrEmpty(s.note))
                    Txt(Rt(row, "Note", new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -54), new Vector2(-88, 30), new Vector2(0, 1)), s.note, 12, new Color(0.85f, 0.7f, 0.45f), TextAnchor.UpperLeft);
                y -= row.sizeDelta.y + 8;
            }
            var foot = Txt(Rt(schedList, "Foot", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 4), new Vector2(-30, 60), new Vector2(0.5f, 1)),
                "Changes only through Marco. Call in sick before 16:00.", 12, TextDim, TextAnchor.UpperCenter);
            foot.raycastTarget = false;
            schedList.sizeDelta = new Vector2(schedList.sizeDelta.x, -y + 70);
        }

        // ---- map

        private void BuildMap()
        {
            var app = App("map");
            mapArea = Rt(app, "MapArea", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            mapArea.offsetMin = new Vector2(0, 96);
            mapArea.gameObject.AddComponent<RectMask2D>();
            Img(mapArea, new Color(0.11f, 0.12f, 0.13f), null);
            var imgRt = Rt(mapArea, "Map", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            mapImage = imgRt.gameObject.AddComponent<RawImage>();
            mapImage.raycastTarget = false;
            mapMarkers = Rt(mapArea, "Markers", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0, 0));

            var info = PhoneMapInfo.Instance;
            if (info != null)
                foreach (var l in info.labels)
                {
                    var t = Txt(Rt(mapMarkers, "Label", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(220, 20), new Vector2(0.5f, 0.5f)), l.text, l.size, l.street ? new Color(0.3f, 0.3f, 0.32f) : new Color(0.25f, 0.25f, 0.28f), TextAnchor.MiddleCenter);
                    t.fontStyle = l.street ? FontStyle.Italic : FontStyle.Bold;
                    var sh = t.GetComponent<Shadow>(); if (sh) sh.effectColor = new Color(1, 1, 1, 0.5f);
                    mapLabels.Add((t, l));
                }
            mapHome = Pin("Zuhause", new Color(0.25f, 0.45f, 0.85f));
            mapStation = Pin("Rigiblick", new Color(0.1f, 0.5f, 0.3f));
            mapPlayer = Rt(mapMarkers, "Player", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(30, 30), new Vector2(0.5f, 0.5f));
            Img(Rt(mapPlayer, "Halo", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30), new Vector2(0.5f, 0.5f)), new Color(0.25f, 0.55f, 1f, 0.25f), circle);
            Img(Rt(mapPlayer, "Dot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14), new Vector2(0.5f, 0.5f)), new Color(0.2f, 0.5f, 1f), circle);
            Img(Rt(mapPlayer, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 13), new Vector2(12, 10), new Vector2(0.5f, 0.5f)), new Color(0.2f, 0.5f, 1f), triangle);

            // top search bar look + bottom destination card
            var bar = Rt(app, "Search", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -10), new Vector2(-24, 40), new Vector2(0.5f, 1));
            Img(bar, new Color(0.95f, 0.95f, 0.94f, 0.95f), circle).pixelsPerUnitMultiplier = 2f;
            mapTitle = Txt(Rt(bar, "T", Vector2.zero, Vector2.one, new Vector2(18, 0), new Vector2(-18, 0), new Vector2(0.5f, 0.5f)), "Merlischachen", 15, new Color(0.25f, 0.25f, 0.27f), TextAnchor.MiddleLeft);
            var card = Rt(app, "Card", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(-16, 82), new Vector2(0.5f, 0));
            Img(card, Card, rounded);
            mapInfo = Txt(Rt(card, "Info", Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-100, 0), new Vector2(0.5f, 0.5f)), "", 15, TextMain, TextAnchor.MiddleLeft);
            var plus = Rt(card, "Plus", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(36, 36), new Vector2(0.5f, 0.5f));
            Img(plus, new Color(1, 1, 1, 0.08f), circle); Txt(plus, "+", 22, TextMain, TextAnchor.MiddleCenter);
            Clickable(plus, () => mapMetres = Mathf.Clamp(mapMetres * 0.75f, 140f, 1500f));
            var minus = Rt(card, "Minus", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(36, 36), new Vector2(1f, 0.5f));
            Img(minus, new Color(1, 1, 1, 0.08f), circle); Txt(minus, "–", 22, TextMain, TextAnchor.MiddleCenter);
            Clickable(minus, () => mapMetres = Mathf.Clamp(mapMetres * 1.33f, 140f, 1500f));
        }

        private RectTransform Pin(string label, Color c)
        {
            var p = Rt(mapMarkers, "Pin_" + label, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(26, 26), new Vector2(0.5f, 0f));
            Img(Rt(p, "Head", new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(22, 22), new Vector2(0.5f, 1)), c, circle);
            var tip = Rt(p, "Tip", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(12, 9), new Vector2(0.5f, 0));
            Img(tip, c, triangle); tip.localEulerAngles = new Vector3(0, 0, 180);
            Img(Rt(p, "Dot", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(8, 8), new Vector2(0.5f, 1)), Color.white, circle);
            var t = Txt(Rt(p, "Label", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 18), new Vector2(160, 20), new Vector2(0.5f, 0)), label, 13, new Color(0.15f, 0.15f, 0.18f), TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            t.GetComponent<Shadow>().effectColor = new Color(1, 1, 1, 0.7f);
            return p;
        }

        private void RefreshMapTexture()
        {
            var info = PhoneMapInfo.Instance;
            if (info == null) { mapInfo.text = "Map not available."; return; }
            mapWrongShown = info.mapWrong != null && DailyChanges.IsActive("map_fake_street");
            mapImage.texture = mapWrongShown ? info.mapWrong : info.map;
            foreach (var (t, l) in mapLabels) t.gameObject.SetActive(!l.fake || mapWrongShown);
            if (mapWrongShown) SaveManager.SetFlag($"saw_fake_street_d{StoryClock.Day}");
        }

        private void UpdateMap()
        {
            var info = PhoneMapInfo.Instance;
            if (info == null || mapImage.texture == null) return;
            bool atHome = SceneManager.GetActiveScene().name != "Village";
            Vector2 me = info.home; float yaw = 0f;
            var cam = Camera.main;
            if (!atHome && cam != null) { me = new Vector2(cam.transform.position.x, cam.transform.position.z); yaw = cam.transform.eulerAngles.y; }
            else if (cam != null) yaw = cam.transform.eulerAngles.y;

            var size = mapArea.rect.size;
            if (size.x < 1f) return;
            float uvW = mapMetres / info.world.width;
            float uvH = uvW * (size.y / size.x) * (info.world.width / info.world.height);
            var c = info.ToUV(me);
            var uv = new Rect(c.x - uvW / 2f, c.y - uvH / 2f, uvW, uvH);
            mapImage.uvRect = uv;

            Vector2 ToScreen(Vector2 xz) { var u = info.ToUV(xz); return new Vector2((u.x - uv.x) / uv.width * size.x, (u.y - uv.y) / uv.height * size.y); }
            bool Inside(Vector2 p, float m = 10f) => p.x > -m && p.y > -m && p.x < size.x + m && p.y < size.y + m;

            mapPlayer.anchoredPosition = ToScreen(me);
            mapPlayer.localEulerAngles = new Vector3(0, 0, -yaw);
            var hp = ToScreen(info.home); mapHome.anchoredPosition = hp; mapHome.gameObject.SetActive(Inside(hp, 30f));
            var sp = ToScreen(info.station); mapStation.anchoredPosition = sp; mapStation.gameObject.SetActive(Inside(sp, 30f));
            float labelScale = Mathf.Clamp(520f / mapMetres, 0.7f, 1.3f);
            foreach (var (t, l) in mapLabels)
            {
                if (l.fake && !mapWrongShown) continue;
                var p = ToScreen(l.pos);
                bool show = Inside(p, -4f) && (!l.street || mapMetres < 900f);
                t.gameObject.SetActive(show);
                if (!show) continue;
                t.rectTransform.anchoredPosition = p;
                t.rectTransform.localEulerAngles = new Vector3(0, 0, l.angle);
                t.rectTransform.localScale = Vector3.one * labelScale;
            }

            // destination card
            bool goingHome = Routine.ClockedOut;
            var dest = goingHome ? info.home : info.station;
            string destName = goingHome ? "Kleinmatt 17 (Zuhause)" : "Rigiblick Tankstelle & Shop";
            if (atHome && !goingHome)
                mapInfo.text = $"<b>{destName}</b>\n<color=#9a9c96>{Routine.Metres(info.homeToStationMetres)} · {Mathf.CeilToInt(info.homeToStationMetres / 1.3f / 60f)} Min. zu Fuss · Luzernerstrasse</color>";
            else if (atHome)
                mapInfo.text = "<b>Du bist zuhause.</b>\n<color=#9a9c96>Kleinmatt 17, Merlischachen</color>";
            else
            {
                float d = Vector2.Distance(me, dest);
                mapInfo.text = d < 30f ? $"<b>{destName}</b>\n<color=#9a9c96>Du bist da.</color>"
                    : $"<b>{destName}</b>\n<color=#9a9c96>{Routine.Metres(d)} · {Mathf.Max(1, Mathf.CeilToInt(d / 1.3f / 60f))} Min. zu Fuss</color>";
            }
            mapTitle.text = mapWrongShown ? "Merlischachen  ·  <color=#a05040>Imhofweg</color>" : "Merlischachen";
        }

        // ---- tasks (checklist / shift)

        private void BuildTasks()
        {
            var app = App("tasks");
            Header(app, "Shift", "Rigiblick Tankstelle & Shop", out _, out _);
            var box = Rt(app, "Box", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1));
            box.offsetMin = new Vector2(22, 10); box.offsetMax = new Vector2(-22, -76);
            tasksText = Txt(box, "", 16, TextMain, TextAnchor.UpperLeft);
            tasksText.lineSpacing = 1.35f;
        }

        private void RefreshTasks() => tasksText.text = Routine.ChecklistText();

        // ---- notes

        private void BuildNotes()
        {
            var app = App("notes");
            Img(app, new Color(0.13f, 0.12f, 0.1f), null);
            Header(app, "Notes", "", out _, out _);
            notesBox = Rt(app, "Box", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1));
            notesBox.offsetMin = new Vector2(22, 10); notesBox.offsetMax = new Vector2(-22, -76);
            var t = Txt(notesBox, "", 16, new Color(0.9f, 0.86f, 0.72f), TextAnchor.UpperLeft);
            t.lineSpacing = 1.3f;
        }

        private void RefreshNotes()
        {
            var t = notesBox.GetComponentInChildren<Text>();
            int d = StoryClock.Day;
            var s = "<b>Shopping</b>\nMilk, noodles, coffee\nKehricht bags (35 l)!\nToothpaste\n\n" +
                    "<b>Don't forget</b>\nRent Nov + Dec → by 10.12.\nCall Mami back\nDentist moved (again)\nApplication Odermatt AG??\n\n" +
                    "<b>Before leaving</b>\nKeys · wallet · phone\nLights off. Lock twice.";
            if (d >= 2) s += "\n\n<color=#a09a88>Frau Imhof (2nd floor) says the knocking is back. It's not me.</color>";
            if (d >= 3) s += "\n\n<color=#b08070>she is still standing outside the door</color>";
            if (d >= 4) s += "\n<color=#b08070>she is still standing outside the door</color>\n<color=#b08070>she is still standing</color>";
            t.text = s;
            if (d >= 3) SaveManager.SetFlag("read_phone_notes_strange");
        }

        // ---- weather

        private void BuildWeather()
        {
            var app = App("weather");
            Img(app, new Color(0.12f, 0.17f, 0.25f), null);
            Header(app, "Merlischachen", "Weather", out _, out _);
            weatherBox = Rt(app, "Box", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1));
            weatherBox.offsetMin = new Vector2(22, 10); weatherBox.offsetMax = new Vector2(-22, -76);
            var t = Txt(weatherBox, "", 17, TextMain, TextAnchor.UpperLeft);
            t.lineSpacing = 1.35f;
        }

        private static readonly string[] Wx = { "4°  Rain", "3°  Rain", "2°  Sleet", "1°  Fog, drizzle", "3°  Rain", "0°  Fog", "2°  Rain" };
        private static string WeatherLine(int day, bool withPlace) => Wx[(day - 1) % Wx.Length] + (withPlace ? "  ·  Merlischachen" : "");

        private void RefreshWeather()
        {
            var t = weatherBox.GetComponentInChildren<Text>();
            int d = StoryClock.Day;
            var sb = new System.Text.StringBuilder();
            sb.Append("<size=54>").Append(Wx[(d - 1) % Wx.Length].Split(' ')[0]).Append("</size>\n");
            sb.Append(Wx[(d - 1) % Wx.Length].Substring(4)).Append("\n<color=#9fb0c4>Gefühlt -1°  ·  Wind SW 14 km/h  ·  Sonnenaufgang 07:58</color>\n\n");
            sb.Append("<b>Tonight</b>\n");
            int[] temps = { 3, 3, 2, 2, 1, 1, 2 };
            string[] hours = { "22", "00", "02", "04", "06", "08" };
            for (int i = 0; i < hours.Length; i++) sb.Append(hours[i]).Append("   ").Append(temps[(i + d) % temps.Length]).Append("°   ").Append(i % 3 == 2 ? "Fog" : "Rain").Append('\n');
            sb.Append("\n<color=#9fb0c4>Warning: icy side roads from 03:00.</color>");
            t.text = sb.ToString();
        }

        // ------------------------------------------------------------------ helpers

        private RectTransform ScrollList(RectTransform app, string name, float top, out ScrollRect scroll)
        {
            var view = Rt(app, name + "View", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            view.offsetMax = new Vector2(0, -top);
            view.gameObject.AddComponent<RectMask2D>();
            Img(view, new Color(0, 0, 0, 0.001f), null).raycastTarget = true;
            var content = Rt(view, name, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 100), new Vector2(0.5f, 1));
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28f; scroll.inertia = false;
            scroll.viewport = view;
            return content;
        }

        private static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        private static RectTransform Rt(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static Image Img(RectTransform rt, Color c, Sprite s)
        {
            var img = rt.GetComponent<Image>();
            if (img == null) img = rt.gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; }
            return img;
        }

        private Text Txt(RectTransform rt, string s, int size, Color c, TextAnchor a)
        {
            var go = rt.GetComponent<Image>() != null || rt.GetComponent<RawImage>() != null ? Rt(rt, "Text", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f)).gameObject : rt.gameObject;
            var t = go.AddComponent<Text>();
            go.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.35f);
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static void Clickable(RectTransform rt, UnityEngine.Events.UnityAction onClick)
        {
            var img = rt.GetComponent<Image>();
            if (img == null) { img = rt.gameObject.AddComponent<Image>(); img.color = new Color(1, 1, 1, 0.001f); }
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); cb.selectedColor = Color.white; cb.fadeDuration = 0.05f;
            b.colors = cb;
            b.onClick.AddListener(() => SFX.Play2D(ProceduralAudio.PhoneTap(), 0.5f));
            b.onClick.AddListener(onClick);
        }

        private static Sprite RoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - d + 0.5f));
            }
            tex.SetPixels(px); tex.Apply();
            int b = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite TriangleSprite()
        {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float half = (1f - (y + 0.5f) / S) * S * 0.5f; // pointing up
                float dx = Mathf.Abs(x + 0.5f - S * 0.5f);
                px[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(half - dx + 0.5f));
            }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Night photo of the lake with the Rigi behind it (generated).</summary>
        private static Texture2D WallpaperTexture()
        {
            const int W = 192, H = 384;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            var rnd = new System.Random(6402);
            float horizon = H * 0.36f;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float v = (float)y / H;
                Color c = Color.Lerp(new Color(0.12f, 0.14f, 0.22f), new Color(0.02f, 0.025f, 0.05f), Mathf.Pow(v, 0.7f));
                float u = (float)x / W;
                float ridge = horizon + H * (0.08f + 0.12f * Mathf.Exp(-Mathf.Pow((u - 0.68f) / 0.22f, 2)) + 0.02f * Mathf.PerlinNoise(u * 9f, 1.3f));
                if (y < ridge && y > horizon) c = new Color(0.03f, 0.035f, 0.05f);
                if (y <= horizon)
                {
                    float wv = 1f - y / horizon;
                    c = Color.Lerp(new Color(0.05f, 0.06f, 0.09f), new Color(0.015f, 0.02f, 0.03f), wv);
                    c += new Color(0.02f, 0.02f, 0.03f) * Mathf.PerlinNoise(x * 0.4f, y * 0.08f);
                }
                px[y * W + x] = c;
            }
            for (int i = 0; i < 40; i++)
            {
                int x = rnd.Next(W), y = (int)horizon + rnd.Next(3, 14);
                var lc = new Color(1f, 0.75f, 0.45f);
                px[y * W + x] = lc;
                for (int r = 1; r < 10; r++) { int ry = (int)horizon - r * 2; if (ry > 0) px[ry * W + x] = Color.Lerp(px[ry * W + x], lc, 0.35f / r); }
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}
