using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OpenCodeCheats
{
    public static class CheatUI
    {
        // Geometry: compact plain panel - navigation, workspace and info column.
        public const float WinW = 1020f;
        public const float WinH = 600f;
        public const float HeaderH = 46f;
        public const float FooterH = 24f;
        public const float SidebarW = 166f;
        public const float InfoW = 212f;
        public const float Pad = 10f;
        public const float TabsH = 0f;

        // Frosted dark palette: translucent layered surfaces over the dimmed game.
        public static readonly Color Surface = new Color(0.070f, 0.080f, 0.100f, 0.82f);
        public static readonly Color Raised = new Color(0.100f, 0.110f, 0.130f, 0.80f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.16f);
        public static readonly Color LineSoft = new Color(1f, 1f, 1f, 0.09f);
        public static readonly Color Ink = new Color(0.900f, 0.925f, 0.955f, 1f);
        public static readonly Color Muted = new Color(0.640f, 0.690f, 0.750f, 1f);
        public static readonly Color Hover = new Color(1f, 1f, 1f, 0.10f);
        public static readonly Color Danger = new Color(0.980f, 0.390f, 0.430f, 1f);
        public static readonly Color Success = new Color(0.370f, 0.830f, 0.650f, 1f);
        public static readonly Color Warning = new Color(0.960f, 0.730f, 0.330f, 1f);

        // Aliases kept for other plugins that may reference the old names
        public static readonly Color Bg = Surface;
        public static readonly Color Panel = Raised;
        public static readonly Color Panel2 = Raised;
        public static readonly Color PanelHover = Hover;
        public static readonly Color Border = Line;
        public static readonly Color Text = Ink;
        public static readonly Color Track = Line;

        public static readonly string[] TabNames = new string[]
        {
            "Игрок", "Предметы", "NPC", "Мир", "Игра", "События", "Этажи", "Настройки"
        };

        private static readonly string[] TabDescriptions = new string[]
        {
            "Скорость, здоровье, прыжок и телепорт",
            "Инвентарь, выбор и создание предметов",
            "Управление персонажами и их спавн",
            "Освещение, карта, двери и ориентиры",
            "Жизни, таймер, тетради и статус уровня",
            "Случайные события и управление ими",
            "Переходы между этажами F1-F5 через лифт",
            "Язык, оформление, обновления и пресеты"
        };

        // One inline icon set: 8x8 monochrome glyphs, drawn with primitives.
        private const int IcMark = 0;
        private const int IcPlayer = 1;
        private const int IcMove = 2;
        private const int IcTeleport = 3;
        private const int IcCoin = 4;
        private const int IcItems = 5;
        private const int IcSelected = 6;
        private const int IcList = 7;
        private const int IcNpc = 8;
        private const int IcMass = 9;
        private const int IcBaldi = 10;
        private const int IcActive = 11;
        private const int IcSpawn = 12;
        private const int IcWorld = 13;
        private const int IcMap = 14;
        private const int IcDoor = 15;
        private const int IcGame = 16;
        private const int IcLives = 17;
        private const int IcTime = 18;
        private const int IcLevel = 19;
        private const int IcStatus = 20;
        private const int IcEvents = 21;
        private const int IcStyle = 22;
        private const int IcPresets = 23;
        private const int IcPlugin = 24;
        private const int IcAi = 25;
        private const int IcGear = 26;

        private static readonly string[][] Glyphs = new string[][]
        {
            new string[] { "11110000", "10010000", "11110000", "10010000", "11110000", "10000000", "00000000", "00000000" },
            new string[] { "00111100", "01111110", "01111110", "00111100", "01111110", "11111111", "11111111", "00000000" },
            new string[] { "00011000", "00111100", "01111110", "00011000", "00011000", "00011000", "00011000", "00000000" },
            new string[] { "00111100", "01000010", "01011010", "01011010", "01000010", "00111100", "00000000", "00000000" },
            new string[] { "00111100", "01111110", "01100110", "01100110", "01111110", "00111100", "00000000", "00000000" },
            new string[] { "00000000", "01111110", "01000010", "01000010", "01000010", "01111110", "00000000", "00000000" },
            new string[] { "10000000", "11000000", "11100000", "11110000", "11111000", "11111100", "11111110", "00000000" },
            new string[] { "00000000", "11111110", "00000000", "11111110", "00000000", "11111110", "00000000", "00000000" },
            new string[] { "01001001", "11111111", "01001001", "00000000", "01001001", "11111111", "01001001", "00000000" },
            new string[] { "11011000", "11011000", "00000000", "11011000", "11011000", "00000000", "00000000", "00000000" },
            new string[] { "11111111", "10010010", "10010010", "10010010", "10010010", "11111111", "00000000", "00000000" },
            new string[] { "00000000", "00111100", "01000010", "01011010", "01000010", "00111100", "00000000", "00000000" },
            new string[] { "00011000", "00011000", "11111111", "11111111", "00011000", "00011000", "00000000", "00000000" },
            new string[] { "00111100", "01111110", "11111111", "11111111", "01111110", "00111100", "00000000", "00000000" },
            new string[] { "01111110", "01000001", "01111101", "01000001", "01111111", "00000000", "00000000", "00000000" },
            new string[] { "11111110", "10000010", "10000010", "10111110", "10000010", "11111111", "00000000", "00000000" },
            new string[] { "01111110", "10011001", "11111111", "10100101", "11111111", "01111110", "00000000", "00000000" },
            new string[] { "11000011", "11100111", "01111110", "00111100", "01111110", "11100111", "11000011", "00000000" },
            new string[] { "00111100", "01000010", "01011110", "01010100", "01000010", "00111100", "00000000", "00000000" },
            new string[] { "10000000", "10111110", "10000000", "10000000", "10000000", "10000000", "00000000", "00000000" },
            new string[] { "00000001", "00000011", "00000111", "00001111", "00011111", "00111111", "00111111", "00000000" },
            new string[] { "00011100", "00111000", "01110000", "11111110", "00111000", "00111000", "00000000", "00000000" },
            new string[] { "11111110", "01000000", "11111110", "00100000", "11111110", "00010000", "00000000", "00000000" },
            new string[] { "00111100", "01000010", "01111110", "01111110", "01011010", "01000010", "00111100", "00000000" },
            new string[] { "00111100", "01000010", "01000010", "01111110", "01000010", "01000010", "00111100", "00000000" },
            new string[] { "00111100", "01000010", "10100101", "10000001", "10111101", "10000001", "01000010", "00111100" },
            new string[] { "00100100", "01111110", "01111110", "11100111", "11100111", "01111110", "01111110", "00100100" }
        };

        public static int Tab;
        public static Rect WindowRect;
        public static bool WindowReady;
        public static bool Dragging;
        public static Vector2 DragOffset;
        public static float MenuAnim;
        public static string ItemSearch = "";
        public static ItemObject SelectedSpawnItem;
        public static Vector2[] Scrolls = new Vector2[TabNames.Length];


        public static string HoverTip = "";
        public static Action PendingAction;
        public static string PendingText;

        public class Toast
        {
            public string Text;
            public float Time;
            public float MaxTime;
            public Color Color;
        }

        public static readonly List<Toast> Toasts = new List<Toast>();

        private static float cw;
        private static float wideA;
        private static float wideB;
        private static float thirdA;
        private static float thirdB;
        private static float thirdC;

        private static Font textFont;
        private static Font semiboldFont;
        private static Texture2D whiteTex;
        private static Texture2D scrollTrackTex;
        private static Texture2D scrollThumbTex;
        private static bool stylesReady;
        private static int activeSliderId;

        private static GUIStyle titleStyle;
        private static GUIStyle brandStyle;
        private static GUIStyle brandSubStyle;
        private static GUIStyle captionStyle;
        private static GUIStyle tabStyle;
        private static GUIStyle tabActiveStyle;
        private static GUIStyle navStyle;
        private static GUIStyle navActiveStyle;
        private static GUIStyle sectionStyle;
        private static GUIStyle bodyStyle;
        private static GUIStyle bodyWrapStyle;
        private static GUIStyle smallStyle;
        private static GUIStyle smallWrapStyle;
        private static GUIStyle toggleHoverStyle;
        private static GUIStyle smallRightStyle;
        private static GUIStyle smallCenterStyle;
        private static GUIStyle valueStyle;
        private static GUIStyle buttonStyle;
        private static GUIStyle buttonAccentStyle;
        private static GUIStyle buttonDangerStyle;
        private static GUIStyle statusStyle;
        private static GUIStyle searchStyle;
        private static GUIStyle scrollbarStyle;
        private static GUIStyle scrollThumbStyle;
        private static GUIStyle infoStyle;
        private static GUIStyle logStyle;

        public static readonly List<string> LogLines = new List<string>();

        public static Font TextFont
        {
            get { return textFont; }
        }

        public static void Init()
        {
            textFont = CreatePanelFont(13);
            semiboldFont = CreatePanelFont(14);
            if (textFont == null)
            {
                textFont = Font.CreateDynamicFontFromOSFont("Arial", 13);
            }
            if (semiboldFont == null)
            {
                semiboldFont = textFont;
            }

            whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTex.hideFlags = HideFlags.HideAndDontSave;
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
            whiteTex.filterMode = FilterMode.Point;


            scrollTrackTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            scrollTrackTex.hideFlags = HideFlags.HideAndDontSave;
            scrollTrackTex.SetPixel(0, 0, new Color(1f, 1f, 1f, 0.10f));
            scrollTrackTex.Apply();
            scrollThumbTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            scrollThumbTex.hideFlags = HideFlags.HideAndDontSave;
            scrollThumbTex.SetPixel(0, 0, new Color(1f, 1f, 1f, 0.38f));
            scrollThumbTex.Apply();

            LogLines.Add(CheatLoc.T("> FunCheat готов к работе"));
        }

        public static void RebuildFonts()
        {
            // Init() creates the first font pair; later language changes may need
            // a CJK-capable family instead of Segoe UI.
            if (whiteTex == null)
            {
                return;
            }
            if (textFont != null)
            {
                UnityEngine.Object.Destroy(textFont);
            }
            if (semiboldFont != null && semiboldFont != textFont)
            {
                UnityEngine.Object.Destroy(semiboldFont);
            }
            textFont = CreatePanelFont(13);
            semiboldFont = CreatePanelFont(14);
            if (textFont == null)
            {
                textFont = Font.CreateDynamicFontFromOSFont("Arial", 13);
            }
            if (semiboldFont == null)
            {
                semiboldFont = textFont;
            }
            stylesReady = false;
            // OnGUI calls EnsureStyles later. Never touch GUI.skin outside OnGUI.
        }

        private static Font CreatePanelFont(int size)
        {
            string[] names;
            if (CheatLoc.NeedsCjkFont)
            {
                string code = CheatLoc.Current.Code;
                if (code == "ja")
                {
                    names = new string[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic",
                        "Arial Unicode MS", "Segoe UI", "Arial" };
                }
                else if (code == "ko")
                {
                    names = new string[] { "Malgun Gothic", "Gulim",
                        "Arial Unicode MS", "Segoe UI", "Arial" };
                }
                else
                {
                    names = new string[] { "Microsoft YaHei UI", "Microsoft YaHei",
                        "SimHei", "Arial Unicode MS", "Segoe UI", "Arial" };
                }
            }
            else
            {
                names = new string[] { "Segoe UI", "Arial", "Tahoma", "Arial Unicode MS" };
            }
            for (int i = 0; i < names.Length; i++)
            {
                Font font = Font.CreateDynamicFontFromOSFont(names[i], size);
                if (font != null) return font;
            }
            return null;
        }

        public static void ClearInput()
        {
            Dragging = false;
            activeSliderId = 0;
            GUIUtility.hotControl = 0;
            GUIUtility.keyboardControl = 0;
        }

        public static void ClearFocus()
        {
            GUIUtility.keyboardControl = 0;

        }

        public static void ResetAnim()
        {
            MenuAnim = 0f;
            ClearInput();
        }

        // ---------------------------------------------------------------- styles

        public static void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;

            if (textFont == null) textFont = GUI.skin.font;
            if (semiboldFont == null) semiboldFont = textFont;

            titleStyle = MakeLabel(16, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            brandStyle = MakeLabel(20, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            brandSubStyle = MakeLabel(12, FontStyle.Bold, CheatState.Accent, TextAnchor.MiddleLeft, textFont);
            captionStyle = MakeLabel(11, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            tabStyle = MakeLabel(13, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            tabActiveStyle = MakeLabel(13, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            navStyle = MakeLabel(13, FontStyle.Bold, Muted, TextAnchor.MiddleLeft, textFont);
            navActiveStyle = MakeLabel(13, FontStyle.Bold, Surface, TextAnchor.MiddleLeft, semiboldFont);
            sectionStyle = MakeLabel(13, FontStyle.Bold, Ink, TextAnchor.MiddleLeft, semiboldFont);
            bodyStyle = MakeLabel(14, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            bodyWrapStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.UpperLeft, textFont);
            bodyWrapStyle.wordWrap = true;
            smallStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, textFont);
            smallWrapStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.UpperLeft, textFont);
            smallWrapStyle.wordWrap = true;
            toggleHoverStyle = MakeLabel(12, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            smallRightStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleRight, textFont);
            smallCenterStyle = MakeLabel(12, FontStyle.Normal, Muted, TextAnchor.MiddleCenter, textFont);
            valueStyle = MakeLabel(13, FontStyle.Bold, Ink, TextAnchor.MiddleRight, semiboldFont);
            buttonStyle = MakeLabel(13, FontStyle.Bold, Ink, TextAnchor.MiddleCenter, semiboldFont);
            buttonAccentStyle = MakeLabel(13, FontStyle.Bold, CheatState.Accent, TextAnchor.MiddleCenter, semiboldFont);
            buttonDangerStyle = MakeLabel(13, FontStyle.Bold, Danger, TextAnchor.MiddleCenter, semiboldFont);
            statusStyle = MakeLabel(11, FontStyle.Bold, Muted, TextAnchor.MiddleRight, semiboldFont);
            infoStyle = MakeLabel(13, FontStyle.Normal, Ink, TextAnchor.MiddleLeft, textFont);
            logStyle = MakeLabel(11, FontStyle.Normal, Muted, TextAnchor.UpperLeft, textFont);
            logStyle.wordWrap = true;

            scrollbarStyle = GUI.skin.verticalScrollbar != null
                ? new GUIStyle(GUI.skin.verticalScrollbar) : new GUIStyle();
            scrollbarStyle.fixedWidth = 8f;
            scrollbarStyle.normal.background = scrollTrackTex;
            scrollbarStyle.hover.background = scrollTrackTex;
            scrollbarStyle.active.background = scrollTrackTex;
            scrollThumbStyle = GUI.skin.verticalScrollbarThumb != null
                ? new GUIStyle(GUI.skin.verticalScrollbarThumb) : new GUIStyle();
            scrollThumbStyle.fixedWidth = 8f;
            scrollThumbStyle.normal.background = scrollThumbTex;
            scrollThumbStyle.hover.background = scrollThumbTex;
            scrollThumbStyle.active.background = scrollThumbTex;

            searchStyle = new GUIStyle();
            searchStyle.font = textFont;
            searchStyle.fontSize = 13;
            searchStyle.normal.textColor = Ink;
            searchStyle.alignment = TextAnchor.MiddleLeft;
            searchStyle.clipping = TextClipping.Clip;
            searchStyle.padding = new RectOffset(0, 0, 0, 0);
            searchStyle.margin = new RectOffset(0, 0, 0, 0);
            searchStyle.border = new RectOffset(0, 0, 0, 0);
            searchStyle.normal.background = null;
        }

        private static GUIStyle MakeLabel(int size, FontStyle fs, Color color, TextAnchor anchor, Font font)
        {
            GUIStyle s = new GUIStyle();
            s.font = font;
            s.fontSize = size;
            s.fontStyle = fs;
            s.normal.textColor = color;
            s.alignment = anchor;
            s.wordWrap = false;
            s.clipping = TextClipping.Clip;
            s.padding = new RectOffset(0, 0, 0, 0);
            s.margin = new RectOffset(0, 0, 0, 0);
            return s;
        }

        // ---------------------------------------------------------------- frame

        public static void Draw()
        {
            EnsureStyles();
            if (Tab < 0 || Tab >= TabNames.Length) Tab = 0;
            buttonAccentStyle.normal.textColor = CheatState.Accent;
            valueStyle.normal.textColor = Ink;

            MenuAnim = Mathf.MoveTowards(MenuAnim, 1f, Time.unscaledDeltaTime * 16f);
            GUI.color = new Color(0f, 0f, 0f, 0.80f * MenuAnim);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTex);
            GUI.color = Color.white;
            HoverTip = "";

            float maxW = Mathf.Max(240f, Screen.width - 16f);
            float maxH = Mathf.Max(220f, Screen.height - 16f);
            float minW = Mathf.Min(560f, maxW);
            float minH = Mathf.Min(340f, maxH);
            if (!WindowReady)
            {
                float w = Mathf.Min(WinW, maxW);
                float h = Mathf.Min(WinH, maxH);
                float x = CheatState.HasWindowPosition
                    ? CheatState.WindowX : (Screen.width - w) / 2f;
                float y = CheatState.HasWindowPosition
                    ? CheatState.WindowY : (Screen.height - h) / 2f;
                WindowRect = new Rect(x, y, w, h);
                WindowReady = true;
            }

            Rect win = WindowRect;
            win.width = Mathf.Clamp(win.width, minW, Mathf.Min(WinW, maxW));
            win.height = Mathf.Clamp(win.height, minH, Mathf.Min(WinH, maxH));
            win.x = Mathf.Clamp(win.x, 8f, Mathf.Max(8f, Screen.width - win.width - 8f));
            win.y = Mathf.Clamp(win.y, 8f, Mathf.Max(8f, Screen.height - win.height - 8f));
            WindowRect = win;

            Fill(new Rect(win.x + 5f, win.y + 7f, win.width, win.height), new Color(0f, 0f, 0f, 0.35f));
            Rect inner = new Rect(win.x + 1f, win.y + 1f, win.width - 2f, win.height - 2f);
            Fill(inner, Surface);
            Fill(new Rect(inner.x, inner.y, inner.width, 1f), new Color(1f, 1f, 1f, 0.18f));
            Frame(win, new Color(1f, 1f, 1f, 0.22f), 1f);

            if (PendingAction != null)
            {
                DrawModal();
                GUI.color = Color.white;
                return;
            }

            Rect header = new Rect(inner.x, inner.y, inner.width, HeaderH);
            Fill(header, Raised);
            Fill(new Rect(header.x, header.y, header.width, 2f), CheatState.Accent);
            Fill(new Rect(header.x, header.yMax - 1f, header.width, 1f), Line);
            DrawHeader(header);

            float bodyTop = header.yMax;
            float bodyH = inner.yMax - FooterH - bodyTop;
            Rect sidebar = new Rect(inner.x, bodyTop, SidebarW, bodyH);
            Rect footer = new Rect(inner.x, inner.yMax - FooterH, inner.width, FooterH);
            bool showInfo = win.width >= 980f;
            Rect info = showInfo
                ? new Rect(inner.xMax - InfoW - Pad, bodyTop + Pad, InfoW, bodyH - Pad * 2f)
                : new Rect(inner.xMax, bodyTop, 0f, 0f);
            float contentX = sidebar.xMax + Pad;
            float contentRight = showInfo ? info.x - Pad : inner.xMax - Pad;
            Rect content = new Rect(contentX, bodyTop + Pad,
                Mathf.Max(300f, contentRight - contentX), bodyH - Pad * 2f);

            DrawSidebar(sidebar);
            DrawContent(content);
            if (showInfo) DrawInfoPanel(info);
            DrawFooter(footer);
            DrawTooltip();

            GUI.color = Color.white;
        }

        private static void DrawHeader(Rect header)
        {
            Icon(new Rect(header.x + Pad, header.y + 12f, 22f, 22f), IcMark, CheatState.Accent);
            Rect brand = new Rect(header.x + Pad + 32f, header.y + 4f, 520f, 22f);
            GUI.Label(brand, "FUNCHEAT", brandStyle);
            GUI.Label(new Rect(header.x + Pad + 34f, header.y + 27f, 520f, 14f),
                CheatLoc.T("ЧИТЫ И НАСТРОЙКИ ДЛЯ BALDI'S BASICS PLUS") + "  •  v" + CheatState.Version, brandSubStyle);

            string status = CheatLoc.T("МОДУЛЬ АКТИВЕН");
            smallRightStyle.normal.textColor = Success;
            GUI.Label(new Rect(header.xMax - 244f, header.y + 6f, 190f, 16f), status, smallRightStyle);
            smallRightStyle.normal.textColor = Muted;
            float blink = Mathf.PingPong(Time.unscaledTime * 2f, 1f) > 0.35f ? 1f : 0.25f;
            Fill(new Rect(header.xMax - 46f, header.y + 8f, 10f, 10f),
                new Color(CheatState.Accent.r, CheatState.Accent.g, CheatState.Accent.b, blink));

            int active = CheatState.ActiveCheatCount();
            bool timeChanged = Mathf.Abs(CheatState.TimeScale - 1f) > 0.001f;
            string mode = timeChanged
                ? CheatLoc.T("ВРЕМЯ x") + CheatState.TimeScale.ToString("0.00", CultureInfo.InvariantCulture)
                : CheatLoc.T("ВРЕМЯ 1.00");
            smallRightStyle.normal.textColor = timeChanged ? CheatState.Accent : Muted;
            GUI.Label(new Rect(header.xMax - 244f, header.y + 25f, 82f, 16f), mode, smallRightStyle);
            smallRightStyle.normal.textColor = Muted;
            GUI.Label(new Rect(header.xMax - 156f, header.y + 25f, 102f, 16f),
                CheatLoc.T("АКТИВНО ") + active.ToString("00"), smallRightStyle);

            Rect close = new Rect(header.xMax - 28f, header.y + 14f, 18f, 18f);
            bool overClose = close.Contains(Event.current.mousePosition);
            GUI.Label(close, "×", overClose ? buttonDangerStyle : buttonStyle);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && overClose)
            {
                ClearFocus();
                e.Use();
                CheatState.CloseRequested = true;
                return;
            }
            if (e.type == EventType.MouseDown && e.button == 0 && header.Contains(e.mousePosition) && !close.Contains(e.mousePosition))
            {
                ClearFocus();
                Dragging = true;
                DragOffset = e.mousePosition - WindowRect.position;
                e.Use();
            }
            if (Dragging && e.type == EventType.MouseDrag)
            {
                WindowRect.position = e.mousePosition - DragOffset;
                e.Use();
            }
            if (Dragging && e.type == EventType.MouseUp)
            {
                Dragging = false;
                CheatActions.SaveWindowPosition();
            }
        }

        private static void DrawSidebar(Rect sidebar)
        {
            Fill(sidebar, new Color(0.090f, 0.100f, 0.120f, 0.55f));
            Fill(new Rect(sidebar.xMax - 1f, sidebar.y, 1f, sidebar.height), Line);

            float y = sidebar.y + 10f;
            for (int i = 0; i < TabNames.Length; i++)
            {
                Rect r = new Rect(sidebar.x + 8f, y, sidebar.width - 16f, 28f);
                bool selected = Tab == i;
                bool hover = r.Contains(Event.current.mousePosition);
                if (selected)
                {
                    Fill(r, CheatState.Accent);
                    Fill(new Rect(r.x, r.y, 3f, r.height), Ink);
                }
                else if (hover)
                {
                    Fill(r, Hover);
                    Frame(r, LineSoft, 1f);
                }

                Icon(new Rect(r.x + 10f, r.y + 6f, 16f, 16f), TabIcon(i),
                    selected ? Surface : (hover ? Ink : Muted));
                GUI.Label(new Rect(r.x + 34f, r.y, r.width - 62f, r.height), CheatLoc.T(TabNames[i]),
                    selected ? navActiveStyle : navStyle);
                smallRightStyle.normal.textColor = selected ? Surface : Muted;
                float numX = selected ? r.xMax - 32f : r.xMax - 26f;
                GUI.Label(new Rect(numX, r.y, 18f, r.height), (i + 1).ToString(), smallRightStyle);
                smallRightStyle.normal.textColor = Muted;
                if (selected)
                {
                    GUI.Label(new Rect(r.xMax - 12f, r.y, 10f, r.height), "›", navActiveStyle);
                }

                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
                {
                    ClearInput();
                    Tab = i;
                    Event.current.Use();
                }
                y += 32f;
            }

            string[] missing = Compat.GetUnavailable();
            float statusY = sidebar.yMax - 46f;
            Fill(new Rect(sidebar.x + 10f, statusY, sidebar.width - 20f, 1f), LineSoft);
            smallStyle.normal.textColor = missing.Length == 0 ? Success : Danger;
            GUI.Label(new Rect(sidebar.x + 12f, statusY + 8f, sidebar.width - 24f, 16f),
                missing.Length == 0 ? CheatLoc.T("ПАТЧИ: OK") : CheatLoc.T("ПАТЧИ: ") + missing.Length + " " + CheatLoc.T("НЕТ"), smallStyle);
            smallStyle.normal.textColor = Muted;
            GUI.Label(new Rect(sidebar.x + 12f, statusY + 25f, sidebar.width - 24f, 16f),
                CheatLoc.T("F3 — МЕНЮ"), smallStyle);
        }

        private static void DrawInfoPanel(Rect info)
        {
            Fill(info, Raised);
            Frame(info, Line, 1f);
            Icon(new Rect(info.x + 10f, info.y + 9f, 16f, 16f), IcStatus, CheatState.Accent);
            GUI.Label(new Rect(info.x + 32f, info.y + 7f, info.width - 40f, 20f), CheatLoc.T("О ПРОГРАММЕ"), sectionStyle);
            Fill(new Rect(info.x + 10f, info.y + 30f, info.width - 20f, 1f), LineSoft);

            float y = info.y + 38f;
            InfoLine(info, ref y, "Игра", "Baldi's Basics Plus");
            InfoLine(info, ref y, "Версия игры", Compat.GameVersion);
            InfoLine(info, ref y, "Меню", CheatState.Version);
            InfoLine(info, ref y, "FPS", CheatState.Fps.ToString("0"));
            InfoLine(info, ref y, "Активных читов", CheatState.ActiveCheatCount().ToString("00"));
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 17f), CheatLoc.T("Язык интерфейса"), smallStyle);
            smallRightStyle.normal.textColor = Ink;
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 17f), CheatLoc.Current.Native, smallRightStyle);
            smallRightStyle.normal.textColor = Muted;
            y += 18f;
            if (info.height < 380f) return;

            y += 6f;
            Fill(new Rect(info.x + 10f, y, info.width - 20f, 1f), LineSoft);
            y += 8f;
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 16f), CheatLoc.T("ОПИСАНИЕ"), brandSubStyle);
            y += 20f;
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 150f),
                CheatLoc.T("FunCheat - читы и настройки для Baldi's Basics Plus. Восемь вкладок: Игрок, Предметы, NPC, Мир, Игра, События, Этажи и Настройки. Меню открывается клавишей F3, вкладки переключаются клавишами 1-8, изменения применяются сразу. Вкладка «Этажи» ведёт между F1 и F5 через лифт. При полном отключении света в школе начинается пожарная тревога. Язык меняет только интерфейс чита: тексты игры, постеры и озвучка остаются штатными. Полный гайд по каждой функции: вкладка «Настройки», раздел «Справка и функции»."),
                bodyWrapStyle);

            if (info.height < 460f) return;
            y += 156f;
            Fill(new Rect(info.x + 10f, y, info.width - 20f, 1f), LineSoft);
            y += 8f;
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 16f), CheatLoc.T("ЖУРНАЛ"), brandSubStyle);
            y += 20f;
            string log = "";
            int start = Mathf.Max(0, LogLines.Count - 5);
            for (int i = start; i < LogLines.Count; i++)
            {
                log += (log.Length == 0 ? "" : "\n") + CheatLoc.T(LogLines[i]);
            }
            if (log.Length == 0) log = CheatLoc.T("> ожидание команд");
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, info.yMax - y - 8f), log, logStyle);
        }

        private static void InfoLine(Rect info, ref float y, string label, string value)
        {
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 17f), CheatLoc.T(label), smallStyle);
            smallRightStyle.normal.textColor = Ink;
            GUI.Label(new Rect(info.x + 12f, y, info.width - 24f, 17f), CheatLoc.T(value), smallRightStyle);
            smallRightStyle.normal.textColor = Muted;
            y += 18f;
        }

        private static void DrawFooter(Rect footer)
        {
            Fill(footer, Raised);
            Fill(new Rect(footer.x, footer.y, footer.width, 1f), Line);
            GUI.Label(new Rect(footer.x + 12f, footer.y, 220f, footer.height),
                "FUNCHEAT v" + CheatState.Version, smallStyle);
            GUI.Label(new Rect(footer.x + 232f, footer.y, Mathf.Max(60f, footer.width - 434f), footer.height),
                CheatLoc.T("F3 — МЕНЮ   •   1–8 — ВКЛАДКИ"), smallCenterStyle);
            GUI.Label(new Rect(footer.xMax - 202f, footer.y, 190f, footer.height),
                CheatLoc.T("ПАНЕЛЬ УПРАВЛЕНИЯ // BBP") + " • " + CheatLoc.Current.Code.ToUpperInvariant(), smallRightStyle);
        }

        private static void DrawTooltip()
        {
            if (string.IsNullOrEmpty(HoverTip) || !CheatState.ShowTooltips) return;
            string tip = CheatLoc.T(HoverTip);
            Vector2 size = smallStyle.CalcSize(new GUIContent(tip));
            float w = size.x + 14f;
            float h = size.y + 10f;
            Vector2 mouse = Event.current.mousePosition;
            Rect r = new Rect(
                Mathf.Clamp(mouse.x + 14f, 4f, Mathf.Max(4f, Screen.width - w - 4f)),
                Mathf.Clamp(mouse.y + 18f, 4f, Mathf.Max(4f, Screen.height - h - 4f)),
                w, h);
            Fill(r, Surface);
            Frame(r, Line, 1f);
            GUI.Label(new Rect(r.x + 7f, r.y + 5f, r.width - 14f, r.height - 10f), tip, smallStyle);
        }

        private static void DrawContent(Rect content)
        {
            // Scrollbar width is reserved so row controls never slip beneath it.
            Rect pageHeader = new Rect(content.x, content.y, content.width, 38f);
            Fill(pageHeader, Raised);
            Frame(pageHeader, LineSoft, 1f);
            Icon(new Rect(pageHeader.x + 10f, pageHeader.y + 9f, 20f, 20f), TabIcon(Tab), CheatState.Accent);
            GUI.Label(new Rect(pageHeader.x + 40f, pageHeader.y + 2f, pageHeader.width - 50f, 20f),
                CheatLoc.T(TabNames[Tab]), sectionStyle);
            GUI.Label(new Rect(pageHeader.x + 40f, pageHeader.y + 20f, pageHeader.width - 50f, 16f),
                CheatLoc.T(TabDescriptions[Tab]), smallStyle);

            Rect workspace = new Rect(content.x, content.y + 42f, content.width, Mathf.Max(40f, content.height - 42f));
            float scrollW = scrollbarStyle != null ? scrollbarStyle.fixedWidth : 16f;
            cw = Mathf.Max(120f, workspace.width - scrollW - 2f);
            float total2 = cw - 8f;
            wideA = total2 * 0.62f;
            wideB = total2 - wideA;
            float total3 = cw - 16f;
            thirdA = total3 * 0.42f;
            thirdB = total3 * 0.30f;
            thirdC = total3 - thirdA - thirdB;

            GUILayout.BeginArea(workspace);
            GUIStyle oldThumb = GUI.skin.verticalScrollbarThumb;
            GUI.skin.verticalScrollbarThumb = scrollThumbStyle;
            Scrolls[Tab] = GUILayout.BeginScrollView(Scrolls[Tab], false, true,
                GUIStyle.none, scrollbarStyle);
            GUILayout.BeginVertical(GUILayout.Width(cw));

            switch (Tab)
            {
                case 0: DrawPlayerTab(); break;
                case 1: DrawItemsTab(); break;
                case 2: DrawNpcTab(); break;
                case 3: DrawWorldTab(); break;
                case 4: DrawGameTab(); break;
                case 5: DrawEventsTab(); break;
                case 6: DrawFloorsTab(); break;
                case 7: DrawSettingsTab(); break;
                default: DrawPlayerTab(); break;
            }

            GUILayout.Space(12f);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUI.skin.verticalScrollbarThumb = oldThumb;
            GUILayout.EndArea();
        }

        // ---------------------------------------------------------------- tabs

        private static void DrawPlayerTab()
        {
            Toggle("Бессмертие (Балди)", ref CheatState.GodMode);
            Toggle("Выносливость ∞", ref CheatState.InfiniteStamina);
            Slider("Лимит выносливости", ref CheatState.StaminaMax, 50f, 1000f, "0");
            Slider("Ходьба", ref CheatState.WalkSpeed, 2f, 30f, "0.0");
            Slider("Бег", ref CheatState.RunSpeed, 4f, 40f, "0.0");
            Row2("Восстановить", "Сброс", false, false, delegate { CheatActions.RefillStamina(); }, delegate { CheatActions.ResetSpeeds(); });

            Section("ДВИЖЕНИЕ");
            Toggle("Noclip", ref CheatState.Noclip);
            Toggle("Скрытый полёт", ref CheatState.NoclipInvisible);
            Slider("Скорость полёта", ref CheatState.NoclipSpeed, 10f, 120f, "0");
            Toggle("Прыжок везде", ref CheatState.JumpAnywhere);
            Slider("Высота прыжка", ref CheatState.JumpHeight, 1f, 10f, "0.0");
            Slider("Рост", ref CheatState.PlayerHeight, 3f, 15f, "0.0");
            Slider("Дальность", ref CheatState.Reach, 1f, 60f, "0");
            Toggle("Обзор мышью", ref CheatState.FreeLook);
            Toggle("Заморозка", ref CheatState.FreezePlayer);

            Section("ТЕЛЕПОРТ");
            Row2("К курсору", "Вперёд 12 м", false, true,
                delegate { CheatActions.TeleportToCrosshair(); }, delegate { CheatActions.TeleportForward(); });

            GUILayout.Space(8f);
            for (int slot = 0; slot < CheatState.QuickPositions.Length; slot++)
            {
                int s = slot;
                Vector3 p = CheatState.QuickPositions[s];
                string label = CheatState.HasQuickPosition[s]
                    ? "Точка " + (s + 1) + "   " + p.x.ToString("0") + ", " + p.y.ToString("0") + ", " + p.z.ToString("0")
                    : "Точка " + (s + 1) + "   -";
                GUILayout.BeginHorizontal();
                GUILayout.Label(CheatLoc.T(label), bodyStyle, GUILayout.Width(cw - 208f), GUILayout.Height(28f));
                if (Btn("Сохранить", 96f, 28f, false, false)) CheatActions.SaveQuickPosition(s);
                GUILayout.Space(8f);
                if (Btn("Вернуться", 96f, 28f, false, CheatState.HasQuickPosition[s])) CheatActions.LoadQuickPosition(s);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            LabelField("X", 0x5101, ref CheatState.CoordX);
            LabelField("Y", 0x5102, ref CheatState.CoordY);
            LabelField("Z", 0x5103, ref CheatState.CoordZ);
            if (Btn("Перейти", 100f, 28f, false, true))
            {
                CheatActions.TeleportToCoordinates(CheatState.CoordX, CheatState.CoordY, CheatState.CoordZ);
            }
            GUILayout.EndHorizontal();

            Row2("К Baldi", "К лифту", false, false,
                delegate { CheatActions.TeleportToBaldi(); }, delegate { CheatActions.TeleportToElevator(); });
            Row2("Копировать", "Вставить", false, false,
                delegate { CheatActions.CopyPosition(); }, delegate { CheatActions.PastePosition(); });

            Section("YTP");
            PlayerManager pm = CheatState.Player;
            int points = CheatState.Core == null || pm == null ? 0 : CheatState.Core.GetPoints(pm.playerNumber);
            Stat("Баланс", points.ToString());
            Toggle("Бесконечные", ref CheatState.InfiniteYtp);
            Row3("+1K", "+10K", "MAX", false, false, true,
                delegate { CheatActions.AddYtp(1000); },
                delegate { CheatActions.AddYtp(10000); },
                delegate { CheatActions.MaxYtp(); });
        }

        private static void DrawItemsTab()
        {
            Search("Поиск", ItemSearch, 0x5EAF21, delegate(string v) { ItemSearch = v; });
            Toggle("Бесконечные", ref CheatState.InfiniteItems);
            Slider("Инвентарь", ref CheatState.InventorySize, 1f, 9f, "0");
            Slider("Спавн ×", ref CheatState.SpawnCount, 1f, 12f, "0");
            Toggle("По типу", ref CheatState.SortItemsByType);
            ItemManager itm = CheatState.Items;
            Stat("Инвентарь", (itm == null ? 0 : itm.TotalItemsInInventory) + " / " + (itm == null ? CheatState.InventorySize : itm.maxItem + 1));
            Row2("Очистить", "Все", true, false,
                delegate { CheatUI.Confirm("Очистить?", CheatActions.ClearInventory); },
                delegate { CheatUI.Confirm("Выдать всё?", CheatActions.GiveAllItems); });
            Row3("Случайный", "Спавн", "К предмету", false, false, false,
                delegate { CheatActions.GiveRandomItem(); },
                delegate { CheatActions.SpawnRandomItem(); },
                delegate { CheatActions.TeleportToNearestItem(); });

            Section("ВЫБРАННЫЙ");
            Stat("Предмет", SelectedSpawnItem == null ? "-" : CheatActions.ItemName(SelectedSpawnItem));
            Row2("В инвентарь", "В мир", false, true,
                delegate { CheatActions.SpawnItemCount(SelectedSpawnItem, CheatState.SpawnCount); },
                delegate { CheatActions.SpawnItemAtCrosshair(SelectedSpawnItem); });

            Section("СПИСОК");
            List<ItemObject> all = CheatActions.GetItems();
            string query = ItemSearch == null ? "" : ItemSearch.Trim().ToLowerInvariant();
            List<ItemObject> filtered = new List<ItemObject>();
            for (int i = 0; i < all.Count; i++)
            {
                ItemObject item = all[i];
                if (item == null) continue;
                if (query.Length == 0 ||
                    CheatActions.ItemName(item).ToLowerInvariant().Contains(query) ||
                    item.itemType.ToString().ToLowerInvariant().Contains(query))
                {
                    filtered.Add(item);
                }
            }

            if (CheatState.SortItemsByType)
            {
                filtered.Sort(delegate(ItemObject a, ItemObject b)
                {
                    int byType = string.Compare(a.itemType.ToString(), b.itemType.ToString(), StringComparison.OrdinalIgnoreCase);
                    if (byType != 0) return byType;
                    return string.Compare(CheatActions.ItemName(a), CheatActions.ItemName(b), StringComparison.CurrentCultureIgnoreCase);
                });
            }

            if (filtered.Count == 0)
            {
                Small("Нет предметов");
                return;
            }

            int cols = 4;
            float gap = 8f;
            float cardW = (cw - gap * (cols - 1)) / cols;
            for (int i = 0; i < filtered.Count; i++)
            {
                if (i % cols == 0) GUILayout.BeginHorizontal();
                Rect r = GUILayoutUtility.GetRect(cardW, 46f, GUILayout.Width(cardW), GUILayout.Height(46f));
                ItemCard(r, filtered[i]);
                if (i % cols != cols - 1 && i != filtered.Count - 1) GUILayout.Space(gap);
                if (i % cols == cols - 1 || i == filtered.Count - 1) GUILayout.EndHorizontal();
            }
        }

        private static void DrawNpcTab()
        {
            Section("ЗАХВАТ NPC");
            Toggle("Брать ЛКМ", ref CheatState.NpcDragEnabled, null, delegate(bool on)
            {
                if (!on) CheatNpcDrag.Cancel();
            });
            Small("Закройте меню (F3), наведите чёрную точку по центру на NPC и удерживайте ЛКМ. Отпустите кнопку — NPC останется на месте.");
            if (CheatState.NpcDragEnabled) Small("Курсор скрыт: цель — точка по центру, управление игроком мышью отключено.");

            Section("NPC");
            Toggle("Заморозка", ref CheatState.FreezeNpcs);
            Toggle("Бессмертие (Балди)", ref CheatState.GodMode);
            Search("Поиск", CheatState.NpcSearch, 0x5EAF22, delegate(string v) { CheatState.NpcSearch = v; });
            Row2("Все выкл", "Все вкл", true, false,
                delegate { CheatActions.DisableAllNpcs(); }, delegate { CheatActions.EnableAllNpcs(); });
            Row2("Все к игроку", "Собрать", false, false,
                delegate { CheatActions.TeleportNpcsToPlayer(); }, delegate { CheatActions.GatherNpcsAtPlayer(); });

            Section("МАССОВО");
            Row3("Заморозить", "Разморозить", "Ослепить", false, false, false,
                delegate { CheatActions.SetAllNpcsFrozen(true); },
                delegate { CheatActions.SetAllNpcsFrozen(false); },
                delegate { CheatActions.SetAllNpcsBlind(true); });
            Row3("Прозреть", "Показать", "Удалить моих", false, false, true,
                delegate { CheatActions.SetAllNpcsBlind(false); },
                delegate { CheatActions.SetAllNpcsVisible(true); },
                delegate { CheatActions.RemoveSpawnedNpcs(); });

            Section("BALDI");
            Slider("Злость", ref CheatState.BaldiAnger, 0.1f, 10f, "0.0");
            Row2("Применить", "Успокоить", false, false,
                delegate { CheatActions.ApplyBaldiAnger(); }, delegate { CheatActions.CalmBaldi(); });
            Row2("Сломать", "Яблоко", false, false,
                delegate { CheatActions.BreakRuler(); }, delegate { CheatActions.GiveApple(); });
            Row2("Шум", "+Злость", false, false,
                delegate { CheatActions.MakeNoise(); }, delegate { CheatActions.AddBaldiAnger(); });
            Row2("Очистить шум", "Линейка", false, false,
                delegate { CheatActions.ClearBaldiSounds(); }, delegate { CheatActions.RestoreRuler(); });

            Section("АКТИВНЫЕ");
            CheatActions.RefreshNpcCache();
            string query = CheatState.NpcSearch == null ? "" : CheatState.NpcSearch.Trim().ToLowerInvariant();
            int shown = 0;
            for (int i = 0; i < CheatState.NpcCache.Count; i++)
            {
                NPC npc = CheatState.NpcCache[i];
                if (npc == null) continue;
                if (query.Length > 0 && CheatActions.NpcName(npc).ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) < 0) continue;
                NpcRow(npc);
                shown++;
            }
            if (shown == 0) Small("-");

            Section("СПАВН");
            List<NPC> prefabs = CheatActions.GetNpcPrefabs();
            for (int i = 0; i < prefabs.Count; i++)
            {
                NPC prefab = prefabs[i];
                if (prefab == null) continue;
                if (query.Length > 0 && CheatActions.NpcName(prefab).ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) < 0) continue;
                if (WideBtn("+  " + CheatActions.NpcName(prefab), false, false))
                {
                    CheatActions.SpawnNpc(prefab);
                }
            }
        }

        private static void DrawWorldTab()
        {
            Toggle("Яркость", ref CheatState.LightEverywhere);
            if (CheatState.LightEverywhere) Slider("Свет", ref CheatState.LightIntensity, 0.2f, 8f, "0.0");
            Toggle("Без тумана", ref CheatState.NoFog);
            Slider("FOV", ref CheatState.Fov, 60f, 120f, "0");
            Toggle("Обзор мышью", ref CheatState.FreeLook);
            Toggle("Метки в мире", ref CheatState.MarkersEnabled);
            Toggle("Метки NPC", ref CheatState.NpcMarkers);
            Toggle("Метки предметов", ref CheatState.ItemMarkers);
            Toggle("Метки тетрадей", ref CheatState.NotebookMarkers);
            if (CheatState.MarkersEnabled &&
                (CheatState.NpcMarkers || CheatState.ItemMarkers || CheatState.NotebookMarkers))
            {
                Slider("Дальность меток", ref CheatState.MarkerRange, 10f, 150f, "0");
            }

            Section("КАРТА");
            Toggle("NPC на карте", ref CheatState.NpcMapMarkers);
            Row2("Вся карта", "Сброс камеры", false, true,
                delegate { CheatActions.RevealMap(); }, delegate { CheatActions.ResetCamera(); });
            Row2("Открыть", "Закрыть", false, false,
                delegate { CheatActions.OpenMap(); }, delegate { CheatActions.CloseMap(); });

            Section("ДВЕРИ");
            Row2("Открыть", "Закрыть", false, false,
                delegate { CheatActions.OpenAllDoors(); }, delegate { CheatActions.CloseAllDoors(); });
            Row2("Запереть", "Отпереть", true, false,
                delegate { CheatActions.LockAllDoors(); }, delegate { CheatActions.UnlockAllDoors(); });

            Section("ТЕЛЕПОРТ");
            Row3("Случайная", "Лифт", "Baldi", false, false, false,
                delegate { CheatActions.TeleportRandomRoom(); },
                delegate { CheatActions.TeleportToElevator(); },
                delegate { CheatActions.TeleportToBaldi(); });
        }

        private static void DrawGameTab()
        {
            Toggle("Жизни ∞", ref CheatState.InfiniteLives);
            Toggle("Таймер ∞", ref CheatState.NoTimeLimit);
            Toggle("YTP ∞", ref CheatState.InfiniteYtp);
            Slider("Масштаб времени", ref CheatState.TimeScale, 0.1f, 4f, "0.00");
            GUILayout.BeginHorizontal();
            if (Btn("0.5×", (cw - 24f) / 4f, 28f, false, CheatState.TimeScale < 0.75f)) CheatActions.SetTimeScale(0.5f);
            GUILayout.Space(8f);
            if (Btn("1×", (cw - 24f) / 4f, 28f, false, Mathf.Abs(CheatState.TimeScale - 1f) < 0.01f)) CheatActions.ResetTimeScale();
            GUILayout.Space(8f);
            if (Btn("2×", (cw - 24f) / 4f, 28f, false, CheatState.TimeScale > 1.5f && CheatState.TimeScale < 2.5f)) CheatActions.SetTimeScale(2f);
            GUILayout.Space(8f);
            if (Btn("4×", (cw - 24f) / 4f, 28f, false, CheatState.TimeScale >= 2.5f)) CheatActions.SetTimeScale(4f);
            GUILayout.EndHorizontal();

            Section("ЖИЗНИ");
            Row3("+1", "+5", "99", false, false, true,
                delegate { CheatActions.AddLives(1); },
                delegate { CheatActions.AddLives(5); },
                delegate { CheatActions.SetLives(99); });

            Section("ВРЕМЯ");
            Row2("+1 мин", "+5 мин", false, false,
                delegate { CheatActions.AddTime(60); }, delegate { CheatActions.AddTime(300); });

            Section("ТЕТРАДИ");
            int collected = CheatActions.NotebookCount(true);
            int remaining = CheatActions.NotebookCount(false);
            Stat("Собрано", collected + " / " + (collected + remaining));
            if (WideBtn("Собрать все", false, false))
            {
                CheatUI.Confirm("Собрать все тетради?", CheatActions.CollectAllNotebooks);
            }

            Section("УРОВЕНЬ");
            Row2("Завершить", "Перезапустить", true, false,
                delegate { CheatUI.Confirm("Завершить?", CheatActions.FinishLevel); },
                delegate { CheatUI.Confirm("Заново?", CheatActions.RestartLevel); });

            Section("СТАТУС");
            PlayerManager pm = CheatState.Player;
            if (pm != null && CheatState.Core != null)
            {
                Vector3 p = pm.transform.position;
                Stat("XYZ", p.x.ToString("0") + ", " + p.y.ToString("0") + ", " + p.z.ToString("0"));
                Stat("Жизни", CheatState.Core.Lives + " / " + CheatState.Core.Attempts);
                if (CheatState.Ec != null) Stat("Таймер", CheatState.Ec.RemainingTime + " с");
                if (CheatState.Core.sceneObject != null) Stat("Уровень", CheatState.Core.sceneObject.levelTitle);
            }
            else
            {
                Small("Нет уровня");
            }
        }

        private static void DrawEventsTab()
        {
            Stat("Активно", CheatEvents.ActiveCount().ToString());
            Toggle("Блокировка", ref CheatState.BlockRandomEvents, null, delegate(bool v) { CheatEvents.SetBlockRandomEvents(v); });
            Toggle("Доступные", ref CheatState.EventsOnlyAvailable);
            Row3("Случайное", "Следующее", "Стоп все", false, false, true,
                delegate { CheatEvents.StartRandomEvent(); },
                delegate { CheatEvents.StartNextEvent(); },
                delegate { CheatEvents.StopAllEvents(); });

            Section("СПИСОК");
            List<CheatEvents.EventInfo> list = CheatEvents.GetEvents();
            for (int i = 0; i < list.Count; i++)
            {
                CheatEvents.EventInfo info = list[i];
                if (CheatState.EventsOnlyAvailable && !info.Available) continue;
                EventRow(info);
            }
        }

        private static void DrawFloorsTab()
        {
            int current = CheatFloors.CurrentFloor();
            string currentText = current <= 0 ? "-" : "F" + current;
            Stat("Текущий", currentText);
            Small("Переход работает через лифт: игрок окажется в кабине нужного этажа.");
            for (int floor = 1; floor <= CheatFloors.FloorCount; floor++)
            {
                int f = floor;
                bool here = floor == current;
                GUILayout.BeginHorizontal();
                GUILayout.Label("F" + floor,
                    bodyStyle, GUILayout.Width(cw - 132f), GUILayout.Height(28f));
                if (Btn(here ? "Вы здесь" : "Перейти", 120f, 28f, false, here))
                {
                    if (!here)
                    {
                        CheatFloors.GoToFloor(f);
                    }
                }
                GUILayout.EndHorizontal();
            }


        }

        private static void DrawSettingsTab()
        {
            Section("ЯЗЫК");
            int pickedLanguage = -1;
            string autoLabel = CheatLoc.T("Авто (системный)");
            string autoText = (CheatState.Language == CheatLoc.AutoIndex ? "• " : "") +
                autoLabel + ": " + CheatLoc.PickerName(CheatLoc.SystemLanguageIndex);
            if (BtnRaw(autoText, cw, 28f, false, CheatState.Language == CheatLoc.AutoIndex))
            {
                pickedLanguage = CheatLoc.AutoIndex;
            }
            Small("Авто определяется по языку системы и меняется вместе с ним.");
            Small("Язык меняется только в интерфейсе FunCheat. Тексты игры, постеры и озвучка не затрагиваются.");

            GUILayout.Space(6f);
            float langW = (cw - 8f) / 2f;
            int column = 0;
            for (int i = 1; i < CheatLoc.Languages.Length; i++)
            {
                int index = i;
                if (column == 0)
                {
                    GUILayout.BeginHorizontal();
                }
                string label = (CheatState.Language == index ? "• " : "") +
                    CheatLoc.PickerName(index);
                if (BtnRaw(label, langW, 28f, false, CheatState.Language == index))
                {
                    pickedLanguage = index;
                }
                column++;
                if (column == 2 || index == CheatLoc.Languages.Length - 1)
                {
                    if (column == 1)
                    {
                        GUILayout.Space(langW + 8f);
                    }
                    GUILayout.EndHorizontal();
                    column = 0;
                }
                else
                {
                    GUILayout.Space(8f);
                }
            }
            if (pickedLanguage >= 0)
            {
                CheatActions.SetLanguage(pickedLanguage);
            }
            Stat("Текущий язык", CheatLoc.Current.Native);

            Section("ОФОРМЛЕНИЕ");
            Rect swatches = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(swatches.x, swatches.y + 5f, 88f, 18f), CheatLoc.T("Акцент"), bodyStyle);
            for (int i = 0; i < CheatState.Accents.Length; i++)
            {
                Rect sw = new Rect(swatches.x + 96f + i * 34f, swatches.y + 5f, 24f, 18f);
                Fill(sw, CheatState.Accents[i]);
                if (CheatState.AccentIndex == i)
                {
                    Frame(new Rect(sw.x - 2f, sw.y - 2f, sw.width + 4f, sw.height + 4f), Ink, 1f);
                }
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && sw.Contains(Event.current.mousePosition))
                {
                    ClearFocus();
                    CheatState.AccentIndex = i;
                    CheatState.SettingsTouched = true;
                    Event.current.Use();
                }
            }
            Toggle("Индикатор", ref CheatState.ShowWatermark);

            Section("ВРЕМЯ");
            Stat("Масштаб", CheatState.TimeScale.ToString("0.00", CultureInfo.InvariantCulture) + "×");
            if (WideBtn("Скорость ×1", false, false))
            {
                CheatActions.ResetTimeScale();
            }
            Small("Масштаб времени меняется во вкладке «Игра».");

            Section("ОБНОВЛЕНИЕ");
            Stat("Текущая", CheatState.Version);
            Stat("Доступна", string.IsNullOrEmpty(CheatState.LatestVersion) ? "-" : CheatState.LatestVersion);
            Stat("Статус", CheatState.UpdateStatus);
            if (!string.IsNullOrEmpty(CheatState.UpdateNotes)) Small(CheatState.UpdateNotes);
            if (CheatState.UpdateScheduled)
            {
                Row2("Страница", "Ожидает перезапуска", false, false,
                    delegate { CheatUpdate.OpenPage(); }, null);
            }
            else if (CheatState.UpdateAvailable)
            {
                Row2("Страница", "Скачать и обновить", false, true,
                    delegate { CheatUpdate.OpenPage(); },
                    delegate { CheatUpdate.Install(); });
            }
            else
            {
                Row2("Проверить", "Страница", false, false,
                    delegate { CheatUpdate.Check(); },
                    delegate { CheatUpdate.OpenPage(); });
            }
            Small("Обновление применяется после перезапуска игры.");

            Section("ПРЕСЕТЫ");
            for (int slot = 1; slot <= 3; slot++)
            {
                int s = slot;
                GUILayout.BeginHorizontal();
                GUILayout.Label(CheatLoc.T("Слот ") + s, bodyStyle, GUILayout.Width(58f), GUILayout.Height(28f));
                float bw = (cw - 66f) / 2f;
                if (Btn("Сохранить", bw, 28f, false, false)) CheatActions.SavePreset(s);
                GUILayout.Space(8f);
                if (Btn("Загрузить", bw, 28f, false, false)) CheatActions.LoadPreset(s);
                GUILayout.EndHorizontal();
            }
            Row2("Копировать", "Вставить", false, false,
                delegate { CheatActions.CopySettings(); },
                delegate { CheatActions.PasteSettings(); });

            Section("ПЛАГИН");
            Stat("Версия", CheatState.Version);
            Stat("Игра", "BBP " + Compat.GameVersion);
            Stat("FPS", CheatState.Fps.ToString("0"));
            Row2("Центр окна", "Выключить всё", false, true,
                delegate { CheatActions.ResetWindowPosition(); },
                delegate { CheatActions.DisableAllCheats(); });

            Section("СПРАВКА И ФУНКЦИИ");
            Small("Управление: F3 открывает и закрывает меню, клавиши 1-8 переключают вкладки, окно перетаскивается за шапку.");
            Small("Игрок: бессмертие от Балди, бесконечная выносливость и её лимит, скорость ходьбы и бега, восстановление выносливости и сброс скоростей.");
            Small("Движение: noclip и скрытый полёт с настройкой скорости, прыжок в любом месте, высота прыжка, рост игрока, дальность взаимодействия, обзор мышью, заморозка игрока.");
            Small("Телепорт: к курсору, вперёд на 12 метров, к Baldi, к лифту, в случайную комнату, по координатам X, Y и Z, быстрые точки с сохранением и возвратом, копирование и вставка позиции.");
            Small("YTP: бесконечные очки, кнопки +1K, +10K и MAX.");
            Small("Предметы: поиск, бесконечные предметы, размер инвентаря, спавн нескольких предметов сразу, сортировка по типу, очистка инвентаря, выдача всех предметов, случайный предмет в инвентарь и в мир, телепорт к ближайшему предмету. Клик по карточке выдаёт предмет в инвентарь, правая кнопка выбирает его и спавнит. Выбранный предмет кнопками ниже можно выдать в инвентарь или поставить у курсора.");
            Small("NPC: захват персонажа мышью (закрыть меню, навести центральную точку на NPC и держать ЛКМ, отпустить - NPC останется на месте), заморозка и бессмертие Балди, выключить и включить всех, телепорт всех к игроку и сбор у игрока, массовая заморозка, ослепление и прозрение, показать скрытых, удалить своих заспавненных, поиск по активным персонажам и спавн новых из списка.");
            Small("Baldi: ползунок злости с применением и успокоением, сломать и восстановить линейку, дать яблоко, создать шум, добавить злость, очистить шумы Балди.");
            Small("Мир: яркость и сила света, без тумана, FOV, обзор мышью, метки NPC, предметов и тетрадей в мире с настройкой дальности, NPC на карте, открыть всю карту, сброс камеры, открыть и закрыть карту, все двери открыть, закрыть, запереть и отпереть.");
            Small("Игра: бесконечные жизни, таймер и YTP, масштаб времени ползунком и кнопками 0.5x, 1x, 2x и 4x, жизни +1, +5 и 99, время +1 и +5 минут, собрать все тетради, завершить или перезапустить уровень, статус уровня с позицией, жизнями и таймером.");
            Small("События: список всех событий с запуском любого по кнопке в строке, случайное событие, следующее событие, остановить все, блокировка случайных событий, фильтр «только доступные».");
            Small("Этажи: кнопки F1-F5. Переход идёт через лифт, игрок окажется в кабине нужного этажа.");
            Small("Пожарная тревога: если во всей школе выключен свет, начнётся тревога и пожар. Включите свет обратно, чтобы остановить её.");
            Small("Титры: после прохождения всех пяти этажей с хотя бы одним включённым читом идут свои титры с музыкой и возвратом в главное меню.");
            Small("Настройки: язык интерфейса (авто по системе или вручную), акцент оформления, индикатор, проверка обновлений и страница релизов, пресеты в трёх слотах, копирование и вставка настроек, центр окна, выключить всё, диагностика патчей, полный сброс настроек.");
            Small("Требования: Baldi's Basics Plus 0.14 и новее, BepInEx 5.4.23.6 и новее. Установка: распаковать архив в папку игры, чтобы появился файл BepInEx/plugins/FunCheat/FunCheat.dll, затем запустить игру и нажать F3.");
            Small("Автор: rioximo. Код и релизы: github.com/rioximo/FunCheat.");
            Section("ДИАГНОСТИКА");
            string[] missing = Compat.GetUnavailable();
            Stat("Патчи", missing.Length == 0 ? "все доступны" :
                string.Join(", ", missing));
            Stat("Версия Unity", Application.unityVersion);
            Stat("Поддержка", Compat.VersionSupported ? "да" : "нет");

            if (WideBtn("Сбросить", true, false))
            {
                CheatUI.Confirm("Сбросить?", CheatActions.ResetSettings);
            }
        }

        // ---------------------------------------------------------------- controls

        private static void Section(string title)
        {
            int icon = SectionIcon(title);
            title = CheatLoc.T(title);
            GUILayout.Space(6f);
            Rect r = GUILayoutUtility.GetRect(1f, 22f, GUILayout.ExpandWidth(true));
            Fill(new Rect(r.x, r.y + 2f, 3f, 18f), CheatState.Accent);
            Icon(new Rect(r.x + 11f, r.y + 3f, 14f, 14f), icon, CheatState.Accent);
            GUI.Label(new Rect(r.x + 32f, r.y + 2f, r.width - 34f, 18f), title, sectionStyle);
            Fill(new Rect(r.x, r.yMax - 2f, r.width, 1f), LineSoft);
            GUILayout.Space(1f);
        }

        private static bool Toggle(string label, ref bool value)
        {
            return Toggle(label, ref value, null, null);
        }

        private static bool Toggle(string label, ref bool value, string unused, Action<bool> changed)
        {
            label = CheatLoc.T(label);
            if (!string.IsNullOrEmpty(unused)) unused = CheatLoc.T(unused);
            Rect r = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) Fill(r, Hover);
            Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), LineSoft);
            GUI.Label(new Rect(r.x + 4f, r.y, r.width - 56f, r.height), label, hover ? toggleHoverStyle : smallStyle);

            if (hover && !string.IsNullOrEmpty(unused))
            {
                HoverTip = unused;
            }
            Rect sw = new Rect(r.xMax - 44f, r.y + 8f, 26f, 13f);
            Fill(sw, Surface);
            Frame(sw, value || hover ? CheatState.Accent : Line, 1f);
            Fill(new Rect(value ? sw.xMax - 11f : sw.x + 3f, sw.y + 3f, 8f, 7f), value ? CheatState.Accent : Muted);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                ClearFocus();
                value = !value;
                CheatState.SettingsTouched = true;
                Event.current.Use();
                if (changed != null) changed(value);
                return true;
            }
            return false;
        }

        private static void Slider(string label, ref float value, float min, float max, string format)
        {
            label = CheatLoc.T(label);
            Rect r = GUILayoutUtility.GetRect(1f, 40f, GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(r.x + 4f, r.y, r.width - 100f, 20f), label, smallStyle);
            string shown = CheatLoc.IsEnglish
                ? value.ToString(format, CultureInfo.InvariantCulture)
                : value.ToString(format);
            GUI.Label(new Rect(r.xMax - 92f, r.y, 88f, 20f), shown, valueStyle);
            Fill(new Rect(r.x + 4f, r.yMax - 1f, r.width - 8f, 1f), LineSoft);

            Rect track = new Rect(r.x + 4f, r.y + 27f, r.width - 8f, 2f);
            Fill(track, Line);
            float t = Mathf.Clamp01((value - min) / (max - min));
            if (t > 0f) Fill(new Rect(track.x, track.y, track.width * t, track.height), CheatState.Accent);
            float thumbX = Mathf.Clamp(track.x + track.width * t - 5f, track.x, track.xMax - 10f);
            Rect thumb = new Rect(thumbX, track.y - 4f, 10f, 10f);
            Fill(thumb, new Color(1f, 1f, 1f, 0.92f));
            Frame(thumb, CheatState.Accent, 1f);

            Rect hit = new Rect(r.x, r.y + 17f, r.width, 23f);
            int id = GUIUtility.GetControlID(label.GetHashCode(), FocusType.Passive);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            {
                ClearFocus();
                activeSliderId = id;
                GUIUtility.hotControl = id;
                SetSlider(hit, track, ref value, min, max);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id && activeSliderId == id)
            {
                SetSlider(hit, track, ref value, min, max);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id && activeSliderId == id)
            {
                GUIUtility.hotControl = 0;
                activeSliderId = 0;
                e.Use();
            }
        }

        private static void Slider(string label, ref int value, float min, float max, string format)
        {
            float f = value;
            Slider(label, ref f, min, max, format);
            value = Mathf.RoundToInt(f);
        }

        private static void SetSlider(Rect hit, Rect track, ref float value, float min, float max)
        {
            float x = Mathf.Clamp(Event.current.mousePosition.x, track.x, track.xMax);
            value = Mathf.Lerp(min, max, track.width <= 0f ? 0f : (x - track.x) / track.width);
            CheatState.SettingsTouched = true;
        }

        private static bool WideBtn(string label, bool danger, bool primary)
        {
            return Btn(label, cw, 28f, danger, primary);
        }

        private static bool Btn(string label, float width, float height, bool danger, bool primary)
        {
            Rect r = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            return ButtonRect(r, label, danger, primary);
        }

        private static bool BtnRaw(string label, float width, float height, bool danger, bool primary)
        {
            Rect r = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            return ButtonRectRaw(r, label, danger, primary);
        }

        private static bool Row2(string a, string b, bool dangerA, bool primaryB, Action actA, Action actB)
        {
            GUILayout.BeginHorizontal();
            bool hitA = Btn(a, wideA, 28f, dangerA, false);
            GUILayout.Space(8f);
            bool hitB = Btn(b, wideB, 28f, false, primaryB);
            GUILayout.EndHorizontal();
            if (hitA && actA != null) actA();
            if (hitB && actB != null) actB();
            return hitA || hitB;
        }

        private static bool Row3(string a, string b, string c, bool dangerA, bool dangerB, bool dangerC, Action actA, Action actB, Action actC)
        {
            GUILayout.BeginHorizontal();
            bool hA = Btn(a, thirdA, 28f, dangerA, false);
            GUILayout.Space(8f);
            bool hB = Btn(b, thirdB, 28f, dangerB, false);
            GUILayout.Space(8f);
            bool hC = Btn(c, thirdC, 28f, dangerC, false);
            GUILayout.EndHorizontal();
            if (hA && actA != null) actA();
            if (hB && actB != null) actB();
            if (hC && actC != null) actC();
            return hA || hB || hC;
        }

        private static bool ButtonRect(Rect r, string label, bool danger, bool primary)
        {
            return ButtonRectRaw(r, CheatLoc.T(label), danger, primary);
        }

        private static bool ButtonRectRaw(Rect r, string label, bool danger, bool primary)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Color fill = new Color(1f, 1f, 1f, hover ? 0.12f : 0.05f);
            Color edge = new Color(1f, 1f, 1f, hover ? 0.30f : 0.16f);
            if (primary)
            {
                fill = new Color(CheatState.Accent.r, CheatState.Accent.g, CheatState.Accent.b, 0.50f);
                edge = CheatState.Accent;
            }
            if (danger)
            {
                fill = new Color(Danger.r, Danger.g, Danger.b, 0.45f);
                edge = Danger;
            }
            Fill(r, fill);
            Frame(r, edge, 1f);
            GUI.Label(r, label, danger ? buttonDangerStyle : (primary ? buttonAccentStyle : buttonStyle));

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
            {
                ClearFocus();
                Event.current.Use();
                return true;
            }
            return false;
        }

        private static void LabelField(string label, int hint, ref string value)
        {
            GUILayout.Label(CheatLoc.T(label), smallStyle, GUILayout.Width(14f), GUILayout.Height(28f));
            Rect r = GUILayoutUtility.GetRect(64f, 28f, GUILayout.Width(64f), GUILayout.Height(28f));
            int id = GUIUtility.GetControlID(hint, FocusType.Keyboard);
            bool focused = GUIUtility.keyboardControl == id;
            Rect box = new Rect(r.x, r.y + 1f, r.width, r.height - 3f);
            Fill(box, new Color(1f, 1f, 1f, 0.06f));
            Frame(box, focused ? CheatState.Accent : new Color(1f, 1f, 1f, 0.18f), 1f);
            value = GUI.TextField(new Rect(box.x + 6f, box.y + 1f, box.width - 12f, box.height - 2f),
                value ?? "", id, searchStyle);
            GUILayout.Space(6f);
        }

        private static string WideField(string value, int hint)
        {
            Rect r = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            int id = GUIUtility.GetControlID(hint, FocusType.Keyboard);
            bool focused = GUIUtility.keyboardControl == id;
            Rect box = new Rect(r.x, r.y + 1f, r.width, r.height - 3f);
            Fill(box, new Color(1f, 1f, 1f, 0.06f));
            Frame(box, focused ? CheatState.Accent : new Color(1f, 1f, 1f, 0.18f), 1f);
            string next = GUI.TextField(new Rect(box.x + 8f, box.y + 1f, box.width - 16f, box.height - 2f),
                value ?? "", id, searchStyle);
            GUILayout.Space(2f);
            return next;
        }

        private static void Search(string placeholder, string value, int hint, Action<string> changed)
        {
            Rect r = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            int id = GUIUtility.GetControlID(hint, FocusType.Keyboard);
            bool focused = GUIUtility.keyboardControl == id;
            Rect box = new Rect(r.x, r.y + 1f, r.width, r.height - 3f);
            Fill(box, new Color(1f, 1f, 1f, 0.06f));
            Frame(box, focused ? CheatState.Accent : new Color(1f, 1f, 1f, 0.18f), 1f);
            if (string.IsNullOrEmpty(value))
            {
                GUI.Label(new Rect(box.x + 9f, box.y, box.width - 18f, box.height),
                    "> " + CheatLoc.T(placeholder), smallStyle);
            }
            string next = GUI.TextField(new Rect(box.x + 8f, box.y + 1f, box.width - 16f, box.height - 2f),
                value ?? "", id, searchStyle);
            if (next != value && changed != null) changed(next);
            GUILayout.Space(2f);
        }

        private static void Stat(string label, string value)
        {
            label = CheatLoc.T(label);
            value = CheatLoc.T(value);
            Rect r = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), LineSoft);
            GUI.Label(new Rect(r.x + 4f, r.y, r.width * 0.42f, r.height), label, smallStyle);
            GUI.Label(new Rect(r.x + r.width * 0.42f, r.y, r.width * 0.58f - 4f, r.height), value, valueStyle);
        }

        private static void Small(string text)
        {
            GUILayout.Label(CheatLoc.T(text), smallWrapStyle);
        }

        // ---------------------------------------------------------------- rows

        private static void ItemCard(Rect r, ItemObject item)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (hover) Fill(r, Hover);
            Frame(r, item == SelectedSpawnItem ? CheatState.Accent : LineSoft, 1f);

            Rect icon = new Rect(r.x + 6f, r.y + 9f, 28f, 28f);
            Fill(icon, Surface);
            Frame(icon, LineSoft, 1f);
            Sprite sprite = item == null ? null : item.itemSpriteSmall;
            if (sprite != null && sprite.texture != null)
            {
                Rect tr = sprite.textureRect;
                Texture tex = sprite.texture;
                GUI.DrawTextureWithTexCoords(
                    new Rect(icon.x + 3f, icon.y + 3f, icon.width - 6f, icon.height - 6f),
                    tex,
                    new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height),
                    true);
            }
            else
            {
                GUI.Label(icon, "?", buttonStyle);
            }

            string name = CheatActions.ItemName(item);
            GUI.Label(new Rect(r.x + 46f, r.y, r.width - 52f, r.height), Fit(name, smallStyle, r.width - 52f), smallStyle);

            Event e = Event.current;
            if (e.type == EventType.MouseDown && hover)
            {
                ClearFocus();
                if (e.button == 0)
                {
                    CheatActions.GiveItem(item);
                    e.Use();
                }
                else if (e.button == 1)
                {
                    SelectedSpawnItem = item;
                    CheatActions.SpawnItemCount(item, CheatState.SpawnCount);
                    e.Use();
                }
            }
        }

        private static string Fit(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (style.CalcSize(new GUIContent(text)).x <= width) return text;
            string s = text;
            while (s.Length > 1 && style.CalcSize(new GUIContent(s + "…")).x > width) s = s.Substring(0, s.Length - 1);
            return s + "…";
        }

        private static void NpcRow(NPC npc)
        {
            Rect r = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), LineSoft);
            PlayerManager pm = CheatState.Player;
            float nameW = Mathf.Max(40f, r.width - 256f);
            float dist = pm == null ? 0f : Vector3.Distance(pm.transform.position, npc.transform.position);
            GUI.Label(new Rect(r.x + 4f, r.y, nameW, r.height), Fit(CheatActions.NpcName(npc), bodyStyle, nameW), bodyStyle);
            if (r.width >= 400f)
            {
                GUI.Label(new Rect(r.xMax - 252f, r.y, 40f, r.height), dist.ToString("0") + CheatLoc.T(" м"), smallRightStyle);
            }

            float x = r.xMax - 208f;
            if (Mini(r, ref x, "TP", 34f) && pm != null) pm.Teleport(npc.transform.position + npc.transform.forward * 2f);
            if (Mini(r, ref x, "К", 30f)) CheatActions.TeleportNpcToPlayer(npc);
            if (Mini(r, ref x, "З", 30f)) CheatActions.ToggleNpcFreeze(npc);
            if (Mini(r, ref x, "С", 30f)) CheatActions.ToggleNpcBlind(npc);
            if (Mini(r, ref x, "В", 30f)) CheatActions.ToggleNpcVisible(npc);
            if (Mini(r, ref x, "×", 26f, true))
            {
                npc.gameObject.SetActive(false);
                if (!CheatState.DisabledNpcs.Contains(npc)) CheatState.DisabledNpcs.Add(npc);
            }
        }

        private static bool Mini(Rect row, ref float x, string label, float width, bool danger)
        {
            Rect r = new Rect(x, row.y + 3f, width, 22f);
            x += width + 4f;
            return ButtonRect(r, label, danger, false);
        }

        private static bool Mini(Rect row, ref float x, string label, float width)
        {
            return Mini(row, ref x, label, width, false);
        }

        private static void EventRow(CheatEvents.EventInfo info)
        {
            Rect r = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
            Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), LineSoft);
            float nameW = Mathf.Max(40f, r.width - 210f);
            string displayName = info.IsNullStyle ? info.CustomName : CheatLoc.T(CheatEvents.EventName(info.Type));
            GUI.Label(new Rect(r.x + 4f, r.y, nameW, r.height), Fit(displayName, bodyStyle, nameW), bodyStyle);

            string status;
            if (info.Active) { status = "АКТИВНО"; statusStyle.normal.textColor = Success; }
            else if (info.Scheduled >= 0f) { status = "ЧЕРЕЗ " + info.Scheduled.ToString("0"); statusStyle.normal.textColor = Warning; }
            else if (!info.Available) { status = "НЕТ"; statusStyle.normal.textColor = Muted; }
            else { status = "ГОТОВО"; statusStyle.normal.textColor = CheatState.Accent; }
            status = CheatLoc.T(status);
            GUI.Label(new Rect(r.xMax - 204f, r.y, 100f, r.height), status, statusStyle);

            if (ButtonRect(new Rect(r.xMax - 96f, r.y + 3f, 56f, 22f), info.Active ? "Стоп" : "Старт", false, !info.Active))
            {
                if (info.IsNullStyle)
                {
                    if (info.Active) CheatNullStyle.Stop();
                    else CheatNullStyle.Start();
                }
                else if (info.Active) CheatEvents.StopEvent(info.Type);
                else CheatEvents.StartEvent(info.Type);
            }
            if (ButtonRect(new Rect(r.xMax - 34f, r.y + 3f, 30f, 22f), "×", true, false))
            {
                if (info.IsNullStyle) CheatNullStyle.Stop();
                else CheatEvents.StopEvent(info.Type);
            }
        }

        // ---------------------------------------------------------------- modal / notifications

        private static void DrawModal()
        {
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTex);
            GUI.color = Color.white;

            float boxW = Mathf.Clamp(Screen.width - 32f, 260f, 380f);
            float boxH = 132f;
            Rect box = new Rect((Screen.width - boxW) / 2f, (Screen.height - boxH) / 2f, boxW, boxH);
            Fill(box, Line);
            Fill(new Rect(box.x + 1f, box.y + 1f, box.width - 2f, box.height - 2f), Surface);
            GUI.Label(new Rect(box.x + 24f, box.y + 22f, box.width - 48f, 44f), CheatLoc.T(PendingText ?? ""), bodyWrapStyle);

            float bw = (boxW - 72f) / 2f;
            if (ButtonRect(new Rect(box.x + 24f, box.yMax - 46f, bw, 28f), "Да", true, false))
            {
                Action action = PendingAction;
                PendingAction = null;
                PendingText = null;
                if (action != null) action();
            }
            if (ButtonRect(new Rect(box.xMax - 24f - bw, box.yMax - 46f, bw, 28f), "Отмена", false, false))
            {
                PendingAction = null;
                PendingText = null;
            }
        }

        public static void Confirm(string text, Action action)
        {
            ClearInput();
            PendingText = text;
            PendingAction = action;
        }

        public static void Notify(string text, Color color)
        {
            CheatCredits.MarkCheatUsed();
            text = CheatLoc.T(text);
            Toast t = new Toast();
            t.Text = text;
            t.Time = 2.6f;
            t.MaxTime = 2.6f;
            t.Color = color;
            Toasts.Add(t);
            if (Toasts.Count > 4) Toasts.RemoveAt(0);
            LogLines.Add("> " + text);
            if (LogLines.Count > 32) LogLines.RemoveAt(0);
        }

        public static void UpdateToasts()
        {
            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                Toasts[i].Time -= Time.unscaledDeltaTime;
                if (Toasts[i].Time <= 0f) Toasts.RemoveAt(i);
            }
        }

        public static void DrawToasts()
        {
            if (Toasts.Count == 0) return;
            EnsureStyles();
            float y = Screen.height - 18f;
            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                Toast t = Toasts[i];
                float alpha = Mathf.Clamp01(Mathf.Min(t.Time * 2f, (t.MaxTime - t.Time) * 6f, 1f));
                string text = Fit(t.Text, bodyStyle, 360f);
                float w = Mathf.Min(bodyStyle.CalcSize(new GUIContent(text)).x + 36f, 400f);
                y -= 34f;
                Rect r = new Rect(Screen.width - w - 18f, y, w, 28f);

                GUI.color = new Color(1f, 1f, 1f, alpha);
                Fill(r, Surface);
                Frame(r, Line, 1f);
                Fill(new Rect(r.x, r.y, 2f, r.height), t.Color);
                GUI.Label(new Rect(r.x + 12f, r.y, r.width - 16f, r.height), text, bodyStyle);
                GUI.color = Color.white;
                y -= 6f;
            }
        }

        public static void DrawWatermark()
        {
            if (CheatState.MenuOpen || !CheatState.ShowWatermark || !CheatState.AnyCheatActive()) return;
            EnsureStyles();
            string count = CheatState.ActiveCheatCount().ToString();
            float w = Mathf.Max(52f, 36f + count.Length * 8f);
            Rect r = new Rect(14f, 14f, w, 22f);
            Fill(r, Surface);
            Frame(r, Line, 1f);
            Fill(new Rect(r.x + 6f, r.y + 9f, 5f, 5f), CheatState.Accent);
            GUI.Label(new Rect(r.x + 17f, r.y, r.width - 21f, r.height), count, smallStyle);
        }

        public static void DrawMarkers()
        {
            // Мир рисуем один раз за кадр: Layout/Mouse-события не должны
            // пересчитывать подписи и создавать лишнюю нагрузку.
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (CheatState.MenuOpen) return;
            if (!CheatState.MarkersEnabled) return;
            if (!CheatState.NpcMarkers && !CheatState.ItemMarkers && !CheatState.NotebookMarkers) return;
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            CoreGameManager core = CheatState.Core;
            if (ec == null || pm == null || core == null) return;
            GameCamera gameCamera = core.GetCamera(pm.playerNumber);
            Camera cam = gameCamera == null ? null : gameCamera.camCom;
            if (cam == null) return;

            EnsureStyles();
            float range = CheatState.MarkerRange;
            Vector3 origin = pm.transform.position;

            if (CheatState.NpcMarkers)
            {
                CheatActions.RefreshNpcCache();
                for (int i = 0; i < CheatState.NpcCache.Count; i++)
                {
                    NPC npc = CheatState.NpcCache[i];
                    if (npc == null) continue;
                    float distance = Vector3.Distance(origin, npc.transform.position);
                    if (distance > range) continue;
                    Marker(cam, npc.transform.position + Vector3.up * 2f,
                        CheatActions.NpcName(npc) + " · " + distance.ToString("0") + CheatLoc.T(" м"), Ink);
                }
            }

            if (CheatState.ItemMarkers && ec.items != null)
            {
                for (int i = 0; i < ec.items.Count; i++)
                {
                    Pickup pickup = ec.items[i];
                    if (pickup == null || pickup.item == null ||
                        pickup.item.itemType == Items.None ||
                        pickup.item.itemType == Items.placeholder1 ||
                        !pickup.gameObject.activeInHierarchy) continue;
                    float distance = Vector3.Distance(origin, pickup.transform.position);
                    if (distance > range) continue;
                    Marker(cam, pickup.transform.position + Vector3.up * 0.8f,
                        CheatActions.ItemName(pickup.item) + " · " + distance.ToString("0") + CheatLoc.T(" м"), Warning);
                }
            }

            if (CheatState.NotebookMarkers && ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook notebook = ec.notebooks[i];
                    // Скрытые тетради (например, во время Null Style) не метим:
                    // иначе маркер указывает в пустоту.
                    if (notebook == null || notebook.collected || notebook.hidden) continue;
                    float distance = Vector3.Distance(origin, notebook.transform.position);
                    if (distance > range) continue;
                    Marker(cam, notebook.transform.position + Vector3.up * 1.2f,
                        CheatLoc.T("Тетрадь · ") + distance.ToString("0") + CheatLoc.T(" м"), CheatState.Accent);
                }
            }

            // Тетради Null Style не входят в ec.notebooks, метим их отдельно.
            List<GameObject> extraNotebooks = CheatNullStyle.ExtraNotebookObjects;
            for (int i = 0; i < extraNotebooks.Count; i++)
            {
                GameObject go = extraNotebooks[i];
                if (go == null || !go.activeInHierarchy) continue;
                float distance = Vector3.Distance(origin, go.transform.position);
                if (distance > range) continue;
                Marker(cam, go.transform.position + Vector3.up * 1.2f,
                    CheatLoc.T("Тетрадь · ") + distance.ToString("0") + CheatLoc.T(" м"), CheatState.Accent);
            }
        }

        private static void Marker(Camera cam, Vector3 world, string text, Color accent)
        {
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) return;
            float x = screen.x;
            float y = Screen.height - screen.y;
            if (x < 50f || x > Screen.width - 50f || y < 24f || y > Screen.height - 24f) return;

            text = Fit(text, smallStyle, 190f);
            float w = smallStyle.CalcSize(new GUIContent(text)).x + 12f;
            Rect r = new Rect(x - w * 0.5f, y - 9f, w, 18f);
            Fill(r, new Color(Surface.r, Surface.g, Surface.b, 0.86f));
            Frame(r, Line, 1f);
            Fill(new Rect(r.x, r.y, 2f, r.height), accent);
            GUI.Label(new Rect(r.x + 6f, r.y, r.width - 8f, r.height), text, smallStyle);
        }

        // ---------------------------------------------------------------- icons

        private static void Icon(Rect r, int id, Color color)
        {
            if (id < 0 || id >= Glyphs.Length) return;
            string[] glyph = Glyphs[id];
            float cell = Mathf.Min(r.width / 8f, r.height / 8f);
            float ox = r.x + (r.width - cell * 8f) * 0.5f;
            float oy = r.y + (r.height - cell * 8f) * 0.5f;
            for (int y = 0; y < 8; y++)
            {
                string row = glyph[y];
                for (int x = 0; x < 8; x++)
                {
                    if (x < row.Length && row[x] == '1')
                    {
                        Fill(new Rect(ox + x * cell, oy + y * cell, cell, cell), color);
                    }
                }
            }
        }

        private static int TabIcon(int index)
        {
            switch (index)
            {
                case 0: return IcPlayer;
                case 1: return IcItems;
                case 2: return IcNpc;
                case 3: return IcWorld;
                case 4: return IcGame;
                case 5: return IcEvents;
                case 6: return IcLevel;
                case 7: return IcGear;
                default: return IcStyle;
            }
        }

        private static int SectionIcon(string title)
        {
            switch (title)
            {
                case "ИГРОК": return IcPlayer;
                case "ДВИЖЕНИЕ": return IcMove;
                case "ТЕЛЕПОРТ": return IcTeleport;
                case "YTP": return IcCoin;
                case "ПРЕДМЕТЫ": return IcItems;
                case "ВЫБРАННЫЙ": return IcSelected;
                case "СПИСОК": return IcList;
                case "NPC": return IcNpc;
                case "МАССОВО": return IcMass;
                case "BALDI": return IcBaldi;
                case "АКТИВНЫЕ": return IcActive;
                case "СПАВН": return IcSpawn;
                case "МИР": return IcWorld;
                case "КАРТА": return IcMap;
                case "ДВЕРИ": return IcDoor;
                case "ИГРА": return IcGame;
                case "ЖИЗНИ": return IcLives;
                case "ВРЕМЯ": return IcTime;
                case "ТЕТРАДИ": return IcMap;
                case "УРОВЕНЬ": return IcLevel;
                case "ЭТАЖИ": return IcLevel;
                case "СТАТУС": return IcStatus;
                case "СОБЫТИЯ": return IcEvents;
                case "ОФОРМЛЕНИЕ": return IcStyle;
                case "ПРЕСЕТЫ": return IcPresets;
                case "ПЛАГИН": return IcPlugin;
                case "BALDI AI": return IcAi;
                case "ЧАТ": return IcActive;
                case "ПРАВА": return IcStatus;
                case "ТЕКСТУРЫ": return IcStyle;
                case "МОДЕЛЬ": return IcPlugin;
                default: return IcList;
            }
        }

        // ---------------------------------------------------------------- primitives

        private static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
            GUI.DrawTexture(r, whiteTex);
            GUI.color = old;
        }

        private static void Frame(Rect r, Color color, float thickness)
        {
            Fill(new Rect(r.x, r.y, r.width, thickness), color);
            Fill(new Rect(r.x, r.yMax - thickness, r.width, thickness), color);
            Fill(new Rect(r.x, r.y, thickness, r.height), color);
            Fill(new Rect(r.xMax - thickness, r.y, thickness, r.height), color);
        }

    }
}
