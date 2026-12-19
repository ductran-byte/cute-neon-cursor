using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NeonCyberpunkStudio
{
    static class Win32
    {
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int WM_NCHITTEST = 0x0084;
        public const int HTTRANSPARENT = -1;
        public const int ULW_ALPHA = 0x00000002;
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;

        public const int VK_LBUTTON = 0x01;
        public const int VK_RBUTTON = 0x02;
        public const int VK_MBUTTON = 0x04;

        public const uint SPI_SETCURSORS = 0x0057;
        public const uint SPIF_UPDATEINIFILE = 0x01;
        public const uint SPIF_SENDCHANGE = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; public POINT(int x, int y) { X = x; Y = y; } }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx; public int cy; public SIZE(int w, int h) { cx = w; cy = h; } }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, uint crKey,
            ref BLENDFUNCTION pblend, uint dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

        [DllImport("gdi32.dll")]
        public static extern bool GdiFlush();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool DestroyIcon(IntPtr handle);

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uPeriod);
    }

    // =========================================================================
    // CURSOR SCHEME INSTALLER & RESTORER
    // =========================================================================
    static class CursorInstaller
    {
        public const string SchemeName = "Neon Cyberpunk";

        static readonly string[,] RoleMap = new string[,]
        {
            { "Arrow",       "normal.ani",      @"%SystemRoot%\cursors\aero_arrow.cur" },
            { "Help",        "help.ani",        @"%SystemRoot%\cursors\aero_helpsel.cur" },
            { "AppStarting", "working.ani",     @"%SystemRoot%\cursors\aero_working.ani" },
            { "Wait",        "busy.ani",        @"%SystemRoot%\cursors\aero_busy.ani" },
            { "Crosshair",   "precision.ani",   "" },
            { "IBeam",       "text.ani",        "" },
            { "NWPen",       "handwriting.ani", @"%SystemRoot%\cursors\aero_pen.cur" },
            { "No",          "unavailable.ani", @"%SystemRoot%\cursors\aero_unavail.cur" },
            { "SizeNS",      "vert.ani",        @"%SystemRoot%\cursors\aero_ns.cur" },
            { "SizeWE",      "horz.ani",        @"%SystemRoot%\cursors\aero_ew.cur" },
            { "SizeNWSE",    "dgn1.ani",        @"%SystemRoot%\cursors\aero_nwse.cur" },
            { "SizeNESW",    "dgn2.ani",        @"%SystemRoot%\cursors\aero_nesw.cur" },
            { "SizeAll",     "move.ani",        @"%SystemRoot%\cursors\aero_move.cur" },
            { "UpArrow",     "alternate.ani",   @"%SystemRoot%\cursors\aero_up.cur" },
            { "Hand",        "link.ani",        @"%SystemRoot%\cursors\aero_link.cur" },
            { "Pin",         "pin.ani",         @"%SystemRoot%\cursors\aero_pin.cur" },
            { "Person",      "person.ani",      @"%SystemRoot%\cursors\aero_person.cur" }
        };

        public static string GetSourceCursorsDir()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string candidate = Path.Combine(exeDir, "Cursors");
            if (Directory.Exists(candidate)) return candidate;
            string parent = Path.Combine(Directory.GetParent(exeDir).FullName, "Cursors");
            if (Directory.Exists(parent)) return parent;
            return candidate;
        }

        public static string GetInstalledCursorsDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cursors", "NeonCyberpunk");
        }

        public static bool IsNeonActive()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (key == null) return false;
                    string def = Convert.ToString(key.GetValue("", ""));
                    string arrow = Convert.ToString(key.GetValue("Arrow", ""));
                    return def.Equals(SchemeName, StringComparison.OrdinalIgnoreCase) ||
                           arrow.IndexOf("NeonCyberpunk", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public static string InstallNeonScheme()
        {
            string srcDir = GetSourceCursorsDir();
            if (!Directory.Exists(srcDir))
                throw new DirectoryNotFoundException("Không tìm thấy thư mục Cursors tại: " + srcDir);

            string dstDir = GetInstalledCursorsDir();
            Directory.CreateDirectory(dstDir);

            foreach (string file in Directory.GetFiles(srcDir))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".ani" || ext == ".cur" || ext == ".inf")
                {
                    File.Copy(file, Path.Combine(dstDir, Path.GetFileName(file)), true);
                }
            }

            List<string> schemePaths = new List<string>(17);
            using (RegistryKey curKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
            {
                if (!IsNeonActive())
                {
                    using (RegistryKey bkp = Registry.CurrentUser.CreateSubKey(@"Software\NeonCyberpunkStudio\CursorBackup"))
                    {
                        bkp.SetValue("_DefaultName", Convert.ToString(curKey.GetValue("", "")), RegistryValueKind.String);
                        bkp.SetValue("_SchemeSource", curKey.GetValue("Scheme Source", 2), RegistryValueKind.DWord);
                        int count = RoleMap.GetLength(0);
                        for (int i = 0; i < count; i++)
                        {
                            string rName = RoleMap[i, 0];
                            object val = curKey.GetValue(rName, null);
                            if (val != null)
                                bkp.SetValue(rName, Convert.ToString(val), RegistryValueKind.String);
                        }
                    }
                }

                curKey.SetValue("", SchemeName, RegistryValueKind.String);
                curKey.SetValue("Scheme Source", 1, RegistryValueKind.DWord);

                int n = RoleMap.GetLength(0);
                for (int i = 0; i < n; i++)
                {
                    string regName = RoleMap[i, 0];
                    string aniFile = RoleMap[i, 1];
                    string fullPath = Path.Combine(dstDir, aniFile);
                    curKey.SetValue(regName, fullPath, RegistryValueKind.ExpandString);
                    schemePaths.Add(fullPath);
                }
            }

            using (RegistryKey schemesKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors\Schemes"))
            {
                schemesKey.SetValue(SchemeName, string.Join(",", schemePaths.ToArray()), RegistryValueKind.ExpandString);
            }

            Win32.SystemParametersInfo(Win32.SPI_SETCURSORS, 0, IntPtr.Zero, Win32.SPIF_UPDATEINIFILE | Win32.SPIF_SENDCHANGE);
            return dstDir;
        }

        public static void RestoreDefaultScheme()
        {
            using (RegistryKey curKey = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors"))
            using (RegistryKey bkp = Registry.CurrentUser.OpenSubKey(@"Software\NeonCyberpunkStudio\CursorBackup", false))
            {
                if (bkp != null)
                {
                    curKey.SetValue("", Convert.ToString(bkp.GetValue("_DefaultName", "Windows Default")), RegistryValueKind.String);
                    curKey.SetValue("Scheme Source", Convert.ToInt32(bkp.GetValue("_SchemeSource", 2)), RegistryValueKind.DWord);
                    int n = RoleMap.GetLength(0);
                    for (int i = 0; i < n; i++)
                    {
                        string regName = RoleMap[i, 0];
                        object saved = bkp.GetValue(regName, null);
                        string val = saved != null ? Convert.ToString(saved) : RoleMap[i, 2];
                        curKey.SetValue(regName, val, RegistryValueKind.ExpandString);
                    }
                }
                else
                {
                    curKey.SetValue("", "Windows Default", RegistryValueKind.String);
                    curKey.SetValue("Scheme Source", 2, RegistryValueKind.DWord);
                    int n = RoleMap.GetLength(0);
                    for (int i = 0; i < n; i++)
                    {
                        curKey.SetValue(RoleMap[i, 0], RoleMap[i, 2], RegistryValueKind.ExpandString);
                    }
                }
            }

            Win32.SystemParametersInfo(Win32.SPI_SETCURSORS, 0, IntPtr.Zero, Win32.SPIF_UPDATEINIFILE | Win32.SPIF_SENDCHANGE);
        }
    }

    // =========================================================================
    // CUTE CANDY-NEON THEMES & 120 FPS EFFECT SETTINGS
    // =========================================================================
    class NeonTheme
    {
        public string Name;
        public Color Primary;
        public Color Secondary;
        public Color Accent;

        public NeonTheme(string name, Color p, Color s, Color a)
        {
            Name = name; Primary = p; Secondary = s; Accent = a;
        }

        public override string ToString() { return Name; }
    }

    class EffectSettings
    {
        public bool MasterEnabled = true;
        public bool ClickRippleEnabled = true;
        public bool TrailEnabled = true;
        public bool HaloEnabled = false;
        public int TargetFps = 120; // Default TRUE 120 FPS!
        public float Scale = 1.0f;
        public NeonTheme Theme;

        public static readonly NeonTheme[] Themes = new NeonTheme[]
        {
            new NeonTheme("Candy Cyber (Aqua & Bubble Pink)", Color.FromArgb(45, 245, 255), Color.FromArgb(255, 75, 185), Color.FromArgb(182, 102, 255)),
            new NeonTheme("Peach & Lavender (Pastel Cute)", Color.FromArgb(255, 145, 205), Color.FromArgb(175, 120, 255), Color.FromArgb(255, 218, 125)),
            new NeonTheme("Mint Jelly (Mint & Sky Blue)", Color.FromArgb(90, 255, 195), Color.FromArgb(65, 215, 255), Color.FromArgb(180, 255, 130)),
            new NeonTheme("Sunset Berry (Gold & Candy Rose)", Color.FromArgb(255, 205, 70), Color.FromArgb(255, 65, 150), Color.FromArgb(255, 125, 75)),
            new NeonTheme("Cloud Dream (Ice Blue & Cotton)", Color.FromArgb(100, 220, 255), Color.FromArgb(230, 190, 255), Color.FromArgb(255, 255, 255))
        };

        public EffectSettings()
        {
            Theme = Themes[0];
        }
    }

    // =========================================================================
    // PRECISION 120/144/240 FPS PER-PIXEL ALPHA OVERLAY (CUTE BUBBLES & STARS)
    // =========================================================================
    class TrailNode
    {
        public float X, Y;
        public float Age;
        public float MaxAge;
    }

    class ClickWave
    {
        public float X, Y;
        public float Age;
        public float MaxAge;
        public int ButtonType; // 0 = Left, 1 = Right, 2 = Middle
        public float BaseAngle;
    }

    class BubbleSpark
    {
        public float X, Y;
        public float VX, VY;
        public float Age, MaxAge;
        public Color Col;
        public float Size;
        public bool IsStar;
    }

    class NeonOverlayForm : Form
    {
        readonly EffectSettings settings;
        readonly Timer frameTimer;
        readonly Stopwatch clock = new Stopwatch();
        long lastRenderTicks;

        readonly List<TrailNode> trail = new List<TrailNode>(128);
        readonly List<ClickWave> waves = new List<ClickWave>(16);
        readonly List<BubbleSpark> sparks = new List<BubbleSpark>(160);
        readonly Random rng = new Random();

        Rectangle screenBounds;
        IntPtr memDc = IntPtr.Zero;
        IntPtr dibHandle = IntPtr.Zero;
        IntPtr oldBmp = IntPtr.Zero;
        IntPtr dibBits = IntPtr.Zero;
        Bitmap surfaceBmp = null;
        Graphics surfaceG = null;

        Rectangle prevDirty = Rectangle.Empty;
        bool surfaceIsClean = true;
        bool highResTimerActive = false;
        float idleTimerSec = 0f;

        bool prevLeftDown, prevRightDown, prevMidDown;
        PointF lastCursorPos;
        bool hasLastCursor = false;
        float haloPhase = 0f;

        public NeonOverlayForm(EffectSettings cfg)
        {
            settings = cfg;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;

            RebuildDibSurface();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            clock.Start();
            lastRenderTicks = clock.ElapsedTicks;

            frameTimer = new Timer();
            frameTimer.Interval = 3; // High-frequency poll gated by Stopwatch for exact 120/144/240 FPS!
            frameTimer.Tick += OnFrameTick;
            frameTimer.Start();
        }

        void SetHighResTimer(bool enable)
        {
            if (enable && !highResTimerActive)
            {
                Win32.timeBeginPeriod(1);
                highResTimerActive = true;
            }
            else if (!enable && highResTimerActive)
            {
                Win32.timeEndPeriod(1);
                highResTimerActive = false;
            }
            int desired = enable ? 2 : 15;
            if (frameTimer != null && frameTimer.Interval != desired)
                frameTimer.Interval = desired;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT |
                              Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32.WM_NCHITTEST)
            {
                m.Result = (IntPtr)Win32.HTTRANSPARENT;
                return;
            }
            base.WndProc(ref m);
        }

        void OnDisplaySettingsChanged(object sender, EventArgs e) { RebuildDibSurface(); }

        void RebuildDibSurface()
        {
            FreeDibSurface();
            screenBounds = SystemInformation.VirtualScreen;
            if (screenBounds.Width <= 0 || screenBounds.Height <= 0)
                screenBounds = Screen.PrimaryScreen.Bounds;

            Bounds = screenBounds;

            IntPtr screenDc = Win32.GetDC(IntPtr.Zero);
            try
            {
                memDc = Win32.CreateCompatibleDC(screenDc);
                Win32.BITMAPINFO bmi = new Win32.BITMAPINFO();
                bmi.bmiHeader.biSize = 40;
                bmi.bmiHeader.biWidth = screenBounds.Width;
                bmi.bmiHeader.biHeight = -screenBounds.Height;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;

                dibHandle = Win32.CreateDIBSection(screenDc, ref bmi, 0, out dibBits, IntPtr.Zero, 0);
                oldBmp = Win32.SelectObject(memDc, dibHandle);

                surfaceBmp = new Bitmap(screenBounds.Width, screenBounds.Height, screenBounds.Width * 4, PixelFormat.Format32bppPArgb, dibBits);
                surfaceG = Graphics.FromImage(surfaceBmp);
                surfaceG.SmoothingMode = SmoothingMode.AntiAlias;
                surfaceG.CompositingQuality = CompositingQuality.HighSpeed;
                surfaceG.Clear(Color.Transparent);
                prevDirty = new Rectangle(0, 0, screenBounds.Width, screenBounds.Height);
                PushLayeredUpdate();
                prevDirty = Rectangle.Empty;
                surfaceIsClean = true;
            }
            finally
            {
                Win32.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        void FreeDibSurface()
        {
            if (surfaceG != null) { surfaceG.Dispose(); surfaceG = null; }
            if (surfaceBmp != null) { surfaceBmp.Dispose(); surfaceBmp = null; }
            if (memDc != IntPtr.Zero)
            {
                if (oldBmp != IntPtr.Zero) { Win32.SelectObject(memDc, oldBmp); oldBmp = IntPtr.Zero; }
                if (dibHandle != IntPtr.Zero) { Win32.DeleteObject(dibHandle); dibHandle = IntPtr.Zero; }
                Win32.DeleteDC(memDc);
                memDc = IntPtr.Zero;
            }
        }

        void OnFrameTick(object sender, EventArgs e)
        {
            long nowTicks = clock.ElapsedTicks;
            double rawDt = (double)(nowTicks - lastRenderTicks) / Stopwatch.Frequency;
            double targetFrameSec = 1.0 / Math.Max(30, settings.TargetFps);

            // Sub-millisecond frame pacing gate for butter-smooth 120 / 144 / 240 FPS
            if (highResTimerActive && rawDt < targetFrameSec * 0.90)
                return;

            lastRenderTicks = nowTicks;
            float dt = (float)rawDt;
            if (dt <= 0f || dt > 0.1f) dt = (float)targetFrameSec;

            if (!settings.MasterEnabled)
            {
                trail.Clear(); waves.Clear(); sparks.Clear();
                if (!surfaceIsClean)
                {
                    ClearDirtyAndPush(prevDirty);
                    prevDirty = Rectangle.Empty;
                    surfaceIsClean = true;
                }
                SetHighResTimer(false);
                return;
            }

            Win32.POINT rawPt;
            if (!Win32.GetCursorPos(out rawPt)) return;
            float cx = rawPt.X - screenBounds.X;
            float cy = rawPt.Y - screenBounds.Y;

            bool leftDown = (Win32.GetAsyncKeyState(Win32.VK_LBUTTON) & 0x8000) != 0;
            bool rightDown = (Win32.GetAsyncKeyState(Win32.VK_RBUTTON) & 0x8000) != 0;
            bool midDown = (Win32.GetAsyncKeyState(Win32.VK_MBUTTON) & 0x8000) != 0;

            if (settings.ClickRippleEnabled)
            {
                if (leftDown && !prevLeftDown) SpawnClickEffect(cx, cy, 0);
                if (rightDown && !prevRightDown) SpawnClickEffect(cx, cy, 1);
                if (midDown && !prevMidDown) SpawnClickEffect(cx, cy, 2);
            }
            prevLeftDown = leftDown; prevRightDown = rightDown; prevMidDown = midDown;

            // Dense 120+ FPS sub-interpolated silky ribbon trail!
            if (settings.TrailEnabled)
            {
                if (!hasLastCursor)
                {
                    lastCursorPos = new PointF(cx, cy);
                    hasLastCursor = true;
                }
                else
                {
                    float dx = cx - lastCursorPos.X;
                    float dy = cy - lastCursorPos.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1.5f)
                    {
                        // Sub-step large jumps so fast mouse flicks stay round and smooth!
                        int steps = Math.Min(6, Math.Max(1, (int)(dist / 10f)));
                        for (int s = 1; s <= steps; s++)
                        {
                            float f = (float)s / steps;
                            trail.Add(new TrailNode
                            {
                                X = lastCursorPos.X + dx * f,
                                Y = lastCursorPos.Y + dy * f,
                                Age = (1f - f) * dt,
                                MaxAge = 0.25f
                            });
                        }

                        if (dist > 14f && sparks.Count < 140 && rng.NextDouble() < 0.48)
                        {
                            double ang = rng.NextDouble() * Math.PI * 2.0;
                            float spd = (float)(20 + rng.NextDouble() * 52) * settings.Scale;
                            sparks.Add(new BubbleSpark
                            {
                                X = cx, Y = cy,
                                VX = (float)Math.Cos(ang) * spd - dx * 0.28f,
                                VY = (float)Math.Sin(ang) * spd - dy * 0.28f - 18f, // gently floats upward like cute bubbles!
                                Age = 0f,
                                MaxAge = 0.34f + (float)rng.NextDouble() * 0.16f,
                                Col = rng.Next(2) == 0 ? settings.Theme.Primary : settings.Theme.Secondary,
                                Size = (2.8f + (float)rng.NextDouble() * 2.4f) * settings.Scale,
                                IsStar = rng.Next(4) == 0
                            });
                        }
                        lastCursorPos = new PointF(cx, cy);
                    }
                }
            }
            else
            {
                trail.Clear();
                hasLastCursor = false;
            }

            for (int i = trail.Count - 1; i >= 0; i--)
            {
                trail[i].Age += dt;
                if (trail[i].Age >= trail[i].MaxAge) trail.RemoveAt(i);
            }
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                waves[i].Age += dt;
                if (waves[i].Age >= waves[i].MaxAge) waves.RemoveAt(i);
            }
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                BubbleSpark sp = sparks[i];
                sp.Age += dt;
                if (sp.Age >= sp.MaxAge) { sparks.RemoveAt(i); continue; }
                sp.X += sp.VX * dt;
                sp.Y += sp.VY * dt;
                float damp = Math.Max(0.2f, 1f - 4.2f * dt);
                sp.VX *= damp;
                sp.VY *= damp;
            }

            haloPhase += dt * 1.35f;
            if (haloPhase > 100f) haloPhase -= 100f;

            bool hasActiveVisuals = settings.HaloEnabled || trail.Count > 1 || waves.Count > 0 || sparks.Count > 0;
            if (!hasActiveVisuals)
            {
                if (!surfaceIsClean)
                {
                    ClearDirtyAndPush(prevDirty);
                    prevDirty = Rectangle.Empty;
                    surfaceIsClean = true;
                }
                idleTimerSec += dt;
                if (idleTimerSec > 0.5f)
                    SetHighResTimer(false);
                return;
            }

            idleTimerSec = 0f;
            SetHighResTimer(true);

            Rectangle curDirty = ComputeActiveBounds(cx, cy);
            Rectangle clearRect = prevDirty.IsEmpty ? curDirty : Rectangle.Union(prevDirty, curDirty);
            clearRect.Intersect(new Rectangle(0, 0, screenBounds.Width, screenBounds.Height));

            if (clearRect.Width <= 0 || clearRect.Height <= 0)
                return;

            surfaceG.SetClip(clearRect);
            surfaceG.Clear(Color.Transparent);

            if (settings.TrailEnabled && trail.Count >= 2)
                RenderCuteBubbleTrail(surfaceG);

            if (settings.HaloEnabled)
                RenderCuteBubbleHalo(surfaceG, cx, cy);

            if (waves.Count > 0)
                RenderCuteClickWaves(surfaceG);

            if (sparks.Count > 0)
                RenderBubbleSparks(surfaceG);

            surfaceG.ResetClip();
            PushLayeredUpdate();

            prevDirty = curDirty;
            surfaceIsClean = false;
        }

        void ClearDirtyAndPush(Rectangle dirty)
        {
            if (surfaceG == null) return;
            Rectangle r = dirty;
            r.Intersect(new Rectangle(0, 0, screenBounds.Width, screenBounds.Height));
            if (r.Width > 0 && r.Height > 0)
            {
                surfaceG.SetClip(r);
                surfaceG.Clear(Color.Transparent);
                surfaceG.ResetClip();
                PushLayeredUpdate();
            }
        }

        void SpawnClickEffect(float cx, float cy, int buttonType)
        {
            waves.Add(new ClickWave
            {
                X = cx, Y = cy,
                Age = 0f, MaxAge = 0.46f,
                ButtonType = buttonType,
                BaseAngle = (float)(rng.NextDouble() * 360.0)
            });

            int count = 10;
            Color c1 = buttonType == 0 ? settings.Theme.Primary : (buttonType == 1 ? settings.Theme.Secondary : settings.Theme.Accent);
            Color c2 = buttonType == 0 ? settings.Theme.Secondary : settings.Theme.Primary;

            for (int i = 0; i < count; i++)
            {
                double ang = (Math.PI * 2.0 * i / count) + (rng.NextDouble() - 0.5) * 0.35;
                float speed = (float)(85 + rng.NextDouble() * 115) * settings.Scale;
                sparks.Add(new BubbleSpark
                {
                    X = cx, Y = cy,
                    VX = (float)Math.Cos(ang) * speed,
                    VY = (float)Math.Sin(ang) * speed,
                    Age = 0f,
                    MaxAge = 0.36f + (float)rng.NextDouble() * 0.14f,
                    Col = (i % 2 == 0) ? c1 : c2,
                    Size = (3.4f + (float)rng.NextDouble() * 2.6f) * settings.Scale,
                    IsStar = (i % 3 == 0)
                });
            }
        }

        Rectangle ComputeActiveBounds(float cx, float cy)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            float pad = 30f * settings.Scale;

            if (settings.HaloEnabled)
                ExpandBounds(ref minX, ref minY, ref maxX, ref maxY, cx, cy, 44f * settings.Scale);

            for (int i = 0; i < trail.Count; i++)
                ExpandBounds(ref minX, ref minY, ref maxX, ref maxY, trail[i].X, trail[i].Y, pad);

            for (int i = 0; i < waves.Count; i++)
                ExpandBounds(ref minX, ref minY, ref maxX, ref maxY, waves[i].X, waves[i].Y, 96f * settings.Scale);

            for (int i = 0; i < sparks.Count; i++)
                ExpandBounds(ref minX, ref minY, ref maxX, ref maxY, sparks[i].X, sparks[i].Y, 20f * settings.Scale);

            if (minX > maxX) return Rectangle.Empty;

            int x0 = Math.Max(0, (int)Math.Floor(minX) - 4);
            int y0 = Math.Max(0, (int)Math.Floor(minY) - 4);
            int x1 = Math.Min(screenBounds.Width, (int)Math.Ceiling(maxX) + 4);
            int y1 = Math.Min(screenBounds.Height, (int)Math.Ceiling(maxY) + 4);
            return new Rectangle(x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0));
        }

        static void ExpandBounds(ref float minX, ref float minY, ref float maxX, ref float maxY, float x, float y, float r)
        {
            if (x - r < minX) minX = x - r;
            if (y - r < minY) minY = y - r;
            if (x + r > maxX) maxX = x + r;
            if (y + r > maxY) maxY = y + r;
        }

        void RenderCuteBubbleTrail(Graphics g)
        {
            Color cPri = settings.Theme.Primary;
            Color cSec = settings.Theme.Secondary;
            float sc = settings.Scale;

            for (int i = 1; i < trail.Count; i++)
            {
                TrailNode p0 = trail[i - 1];
                TrailNode p1 = trail[i];
                float life = 1f - (p1.Age / p1.MaxAge);
                if (life <= 0.02f) continue;

                Color segCol = LerpRgb(cPri, cSec, 1f - life);
                int aOuter = ClampAlpha(life * 75f);
                int aMid = ClampAlpha(life * 180f);
                int aCore = ClampAlpha(life * 235f);

                // Plump rounded jelly ribbon!
                float wOuter = (15f * life + 3f) * sc;
                float wMid = (7.2f * life + 1.5f) * sc;
                float wCore = (2.8f * life + 0.8f) * sc;

                using (Pen pOut = new Pen(Color.FromArgb(aOuter, segCol), wOuter) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Pen pMid = new Pen(Color.FromArgb(aMid, segCol), wMid) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Pen pCore = new Pen(Color.FromArgb(aCore, 250, 252, 255), wCore) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pOut, p0.X, p0.Y, p1.X, p1.Y);
                    g.DrawLine(pMid, p0.X, p0.Y, p1.X, p1.Y);
                    g.DrawLine(pCore, p0.X, p0.Y, p1.X, p1.Y);
                }
            }
        }

        void RenderCuteBubbleHalo(Graphics g, float cx, float cy)
        {
            float sc = settings.Scale;
            float pulse = 0.5f + 0.5f * (float)Math.Sin(haloPhase * Math.PI * 2.0);
            float r = (22f + 3f * pulse) * sc;

            // 4 adorable orbiting pastel pearls around cursor!
            for (int i = 0; i < 4; i++)
            {
                double ang = (haloPhase * 2.0 * Math.PI) + i * (Math.PI / 2.0);
                float bx = cx + (float)Math.Cos(ang) * r;
                float by = cy + (float)Math.Sin(ang) * r;
                Color c = (i % 2 == 0) ? settings.Theme.Primary : settings.Theme.Secondary;
                DrawMiniGlossyBubble(g, bx, by, 3.6f * sc, c, 195);
            }
        }

        void RenderCuteClickWaves(Graphics g)
        {
            float sc = settings.Scale;
            for (int i = 0; i < waves.Count; i++)
            {
                ClickWave w = waves[i];
                float p = w.Age / w.MaxAge;
                float ease = 1f - (float)Math.Pow(1.0 - p, 3.0);
                float fade = 1f - p;
                if (fade <= 0.01f) continue;

                Color mainCol = w.ButtonType == 0 ? settings.Theme.Primary :
                               (w.ButtonType == 1 ? settings.Theme.Secondary : settings.Theme.Accent);
                Color secCol = w.ButtonType == 0 ? settings.Theme.Secondary : settings.Theme.Primary;

                float rOuter = (10f + 54f * ease) * sc;
                float rInner = (5f + 32f * ease) * sc;

                int aGlow = ClampAlpha(fade * 95f);
                int aMain = ClampAlpha(fade * 235f);
                int aCore = ClampAlpha(fade * 245f);

                if (w.ButtonType == 1)
                {
                    // Right-click: Cute Rounded 5-Petal Sakura / Clover Flower Bubble Wave! (Zero sharp corners!)
                    PointF[] flower = BuildRoundedFlowerCurve(w.X, w.Y, rOuter, 5, (w.BaseAngle + p * 55f) * (float)Math.PI / 180f);
                    using (Pen pg = new Pen(Color.FromArgb(aGlow, mainCol), 10f * fade * sc + 1f) { LineJoin = LineJoin.Round })
                    using (Pen pm = new Pen(Color.FromArgb(aMain, mainCol), 3.8f * fade * sc + 1f) { LineJoin = LineJoin.Round })
                    using (Pen pc = new Pen(Color.FromArgb(aCore, 250, 250, 255), 1.5f * sc) { LineJoin = LineJoin.Round })
                    {
                        g.DrawClosedCurve(pg, flower);
                        g.DrawClosedCurve(pm, flower);
                        g.DrawClosedCurve(pc, flower);
                    }
                }
                else
                {
                    // Left/Middle click: Soft Pillowy Double Bubble Ring + 4 Cute Mini Pearls
                    using (Pen pg = new Pen(Color.FromArgb(aGlow, mainCol), (11f * fade + 2f) * sc))
                    using (Pen pm = new Pen(Color.FromArgb(aMain, mainCol), (3.8f * fade + 1f) * sc))
                    using (Pen pc = new Pen(Color.FromArgb(aCore, 248, 252, 255), 1.4f * sc))
                    using (Pen pIn = new Pen(Color.FromArgb(ClampAlpha(fade * 195f), secCol), (2.8f * fade + 0.8f) * sc))
                    {
                        g.DrawEllipse(pg, w.X - rOuter, w.Y - rOuter, rOuter * 2, rOuter * 2);
                        g.DrawEllipse(pm, w.X - rOuter, w.Y - rOuter, rOuter * 2, rOuter * 2);
                        g.DrawEllipse(pc, w.X - rOuter, w.Y - rOuter, rOuter * 2, rOuter * 2);
                        g.DrawEllipse(pIn, w.X - rInner, w.Y - rInner, rInner * 2, rInner * 2);
                    }
                }
            }
        }

        void RenderBubbleSparks(Graphics g)
        {
            for (int i = 0; i < sparks.Count; i++)
            {
                BubbleSpark sp = sparks[i];
                float life = 1f - (sp.Age / sp.MaxAge);
                if (life <= 0.02f) continue;

                float r = sp.Size * (0.35f + 0.65f * life);
                int alpha = ClampAlpha(life * 240f);

                if (sp.IsStar)
                {
                    DrawCuteFourPointStar(g, sp.X, sp.Y, r * 1.45f, sp.Col, alpha);
                }
                else
                {
                    DrawMiniGlossyBubble(g, sp.X, sp.Y, r, sp.Col, alpha);
                }
            }
        }

        static void DrawMiniGlossyBubble(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            int aGlow = Math.Max(0, alpha * 38 / 100);
            int aMain = Math.Max(0, alpha * 85 / 100);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(aGlow, col)))
            using (SolidBrush bm = new SolidBrush(Color.FromArgb(aMain, col)))
            using (SolidBrush bs = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            {
                g.FillEllipse(bg, cx - r * 1.8f, cy - r * 1.8f, r * 3.6f, r * 3.6f);
                g.FillEllipse(bm, cx - r, cy - r, r * 2f, r * 2f);
                g.FillEllipse(bs, cx - r * 0.48f, cy - r * 0.48f, r * 0.65f, r * 0.65f);
            }
        }

        static void DrawCuteFourPointStar(Graphics g, float cx, float cy, float r, Color col, int alpha)
        {
            PointF[] pts = new PointF[]
            {
                new PointF(cx, cy - r),
                new PointF(cx + r * 0.36f, cy - r * 0.36f),
                new PointF(cx + r, cy),
                new PointF(cx + r * 0.36f, cy + r * 0.36f),
                new PointF(cx, cy + r),
                new PointF(cx - r * 0.36f, cy + r * 0.36f),
                new PointF(cx - r, cy),
                new PointF(cx - r * 0.36f, cy - r * 0.36f)
            };
            using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, col)))
            using (SolidBrush core = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            {
                g.FillClosedCurve(b, pts, FillMode.Alternate, 0.35f);
                g.FillEllipse(core, cx - r * 0.25f, cy - r * 0.25f, r * 0.5f, r * 0.5f);
            }
        }

        static PointF[] BuildRoundedFlowerCurve(float cx, float cy, float baseR, int petals, float phaseRad)
        {
            int samples = petals * 6;
            PointF[] pts = new PointF[samples];
            for (int i = 0; i < samples; i++)
            {
                double theta = (Math.PI * 2.0 * i / samples);
                float r = baseR * (1f + 0.16f * (float)Math.Cos(petals * theta));
                double a = theta + phaseRad;
                pts[i] = new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
            }
            return pts;
        }

        static Color LerpRgb(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            return Color.FromArgb(255,
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        static int ClampAlpha(float a)
        {
            if (a <= 0f) return 0;
            if (a >= 255f) return 255;
            return (int)(a + 0.5f);
        }

        void PushLayeredUpdate()
        {
            if (memDc == IntPtr.Zero || IsDisposed) return;
            Win32.GdiFlush();

            IntPtr screenDc = Win32.GetDC(IntPtr.Zero);
            try
            {
                Win32.POINT dstPt = new Win32.POINT(screenBounds.X, screenBounds.Y);
                Win32.SIZE sz = new Win32.SIZE(screenBounds.Width, screenBounds.Height);
                Win32.POINT srcPt = new Win32.POINT(0, 0);
                Win32.BLENDFUNCTION blend = new Win32.BLENDFUNCTION
                {
                    BlendOp = Win32.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = Win32.AC_SRC_ALPHA
                };
                Win32.UpdateLayeredWindow(Handle, screenDc, ref dstPt, ref sz, memDc, ref srcPt, 0, ref blend, Win32.ULW_ALPHA);
            }
            finally
            {
                Win32.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        protected override void Dispose(bool disposing)
        {
            SetHighResTimer(false);
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (disposing && frameTimer != null) frameTimer.Dispose();
            FreeDibSurface();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // CUTE ROUNDED CONTROL CENTER + SYSTEM TRAY UI
    // =========================================================================
    class ControlCenterForm : Form
    {
        readonly EffectSettings settings;
        readonly NeonOverlayForm overlay;
        readonly NotifyIcon trayIcon;
        readonly Icon appIcon;

        Label lblCursorStatus;
        CheckBox chkMaster;
        CheckBox chkClick;
        CheckBox chkTrail;
        CheckBox chkHalo;
        CheckBox chkAutostart;
        ComboBox cmbTheme;
        TrackBar trkScale;
        Label lblScaleVal;
        bool allowExit = false;

        static readonly Color BgMain = Color.FromArgb(14, 13, 28);
        static readonly Color BgCard = Color.FromArgb(24, 21, 46);
        static readonly Color NeonCyan = Color.FromArgb(45, 245, 255);
        static readonly Color NeonPink = Color.FromArgb(255, 75, 185);
        static readonly Color TextBright = Color.FromArgb(242, 246, 255);
        static readonly Color TextMuted = Color.FromArgb(164, 168, 206);

        public ControlCenterForm(EffectSettings cfg, NeonOverlayForm ovl, bool startMinimized)
        {
            settings = cfg;
            overlay = ovl;
            appIcon = BuildCuteAppIcon();

            Text = "Cute Bubble Neon Cursor & 120 FPS FX Studio";
            Icon = appIcon;
            ClientSize = new Size(560, 616);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgMain;
            ForeColor = TextBright;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            BuildUi();
            RefreshCursorStatus();

            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Mở Bảng điều khiển Cute Neon Studio", null, (s, e) => RestoreFromTray());
            trayMenu.Items.Add("Bật / Tắt Hiệu ứng màn hình 120 FPS", null, (s, e) => { chkMaster.Checked = !chkMaster.Checked; });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Kích hoạt Bộ Chuột Tròn Cute (.ani)", null, (s, e) => ApplyNeonCursors());
            trayMenu.Items.Add("Khôi phục Chuột Windows Mặc định", null, (s, e) => RestoreDefaultCursors());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Thoát hoàn toàn", null, (s, e) => ExitApplication());

            trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "Cute Bubble Neon Cursor & 120 FPS Studio",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            trayIcon.DoubleClick += (s, e) => RestoreFromTray();

            if (startMinimized)
            {
                WindowState = FormWindowState.Minimized;
                ShowInTaskbar = false;
                Load += (s, e) => BeginInvoke(new Action(() => Hide()));
            }
        }

        static GraphicsPath CreateRoundRect(int x, int y, int w, int h, int radius)
        {
            int d = radius * 2;
            GraphicsPath gp = new GraphicsPath();
            gp.AddArc(x, y, d, d, 180, 90);
            gp.AddArc(x + w - d, y, d, d, 270, 90);
            gp.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            gp.AddArc(x, y + h - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        void BuildUi()
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(19, 17, 38) };
            header.Paint += (s, e) =>
            {
                using (LinearGradientBrush br = new LinearGradientBrush(new Point(0, 75), new Point(560, 75), NeonCyan, NeonPink))
                using (Pen p = new Pen(br, 3f))
                {
                    e.Graphics.DrawLine(p, 0, 76, header.Width, 76);
                }
            };

            Label lblTitle = new Label
            {
                Text = "✨ CUTE BUBBLE NEON STUDIO (120 FPS)",
                Font = new Font("Segoe UI", 14.2f, FontStyle.Bold),
                ForeColor = NeonCyan,
                Location = new Point(22, 13),
                AutoSize = true
            };
            Label lblSub = new Label
            {
                Text = "Bộ 17 Con Trỏ Tròn Bầu Cute + Hiệu Ứng Bong Bóng & Sao Màn Hình 120 FPS",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = TextMuted,
                Location = new Point(24, 44),
                AutoSize = true
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            Controls.Add(header);

            // CARD 1
            Panel card1 = CreateRoundedCard(20, 94, 520, 178, NeonCyan);
            Label c1Title = new Label
            {
                Text = "1. BỘ CON TRỎ WINDOWS TRÒN CUTE (17 CON TRỎ ĐỘNG .ANI)",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = NeonCyan,
                Location = new Point(18, 14),
                AutoSize = true
            };
            lblCursorStatus = new Label
            {
                Text = "Trạng thái: Đang kiểm tra...",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                ForeColor = TextBright,
                Location = new Point(18, 40),
                Size = new Size(484, 22)
            };

            Button btnApply = CreateRoundedButton("✨ KÍCH HOẠT CHUỘT TRÒN CUTE", 18, 70, 240, 42, Color.FromArgb(0, 130, 165), NeonCyan);
            btnApply.Click += (s, e) => ApplyNeonCursors();

            Button btnRestore = CreateRoundedButton("↩ KHÔI PHỤC MẶC ĐỊNH", 268, 70, 234, 42, Color.FromArgb(46, 42, 82), TextBright);
            btnRestore.Click += (s, e) => RestoreDefaultCursors();

            Button btnMouseCpl = CreateRoundedButton("🖱 Cài đặt Chuột Windows", 18, 122, 240, 38, Color.FromArgb(32, 28, 60), TextMuted);
            btnMouseCpl.Click += (s, e) => { try { Process.Start("main.cpl"); } catch { } };

            Button btnPreview = CreateRoundedButton("🌐 Xem Trước 120 FPS (Web)", 268, 122, 234, 38, Color.FromArgb(32, 28, 60), NeonPink);
            btnPreview.Click += (s, e) => OpenHtmlPreview();

            card1.Controls.AddRange(new Control[] { c1Title, lblCursorStatus, btnApply, btnRestore, btnMouseCpl, btnPreview });
            Controls.Add(card1);

            // CARD 2
            Panel card2 = CreateRoundedCard(20, 286, 520, 258, NeonPink);
            Label c2Title = new Label
            {
                Text = "2. HIỆU ỨNG BONG BÓNG & SAO MÀN HÌNH (SIÊU MƯỢT 120+ FPS)",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = NeonPink,
                Location = new Point(18, 14),
                AutoSize = true
            };

            chkMaster = CreateCheck("Bật Hiệu ứng Màn hình Siêu Mượt (xuyên qua mọi cửa sổ)", 18, 42, settings.MasterEnabled, NeonCyan);
            chkMaster.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            chkMaster.CheckedChanged += (s, e) => settings.MasterEnabled = chkMaster.Checked;

            chkClick = CreateCheck("Hiệu ứng Bong bóng đôi, Hoa 5 cánh & Sao lấp lánh khi Click chuột", 18, 70, settings.ClickRippleEnabled, TextBright);
            chkClick.CheckedChanged += (s, e) => settings.ClickRippleEnabled = chkClick.Checked;

            chkTrail = CreateCheck("Hiệu ứng Đuôi kẹo Neon tròn mượt & Bong bóng bay khi di chuột", 18, 96, settings.TrailEnabled, TextBright);
            chkTrail.CheckedChanged += (s, e) => settings.TrailEnabled = chkTrail.Checked;

            chkHalo = CreateCheck("Vòng 4 hạt Ngọc Neon xoay tròn quanh mũi chuột", 18, 122, settings.HaloEnabled, TextBright);
            chkHalo.CheckedChanged += (s, e) => settings.HaloEnabled = chkHalo.Checked;

            chkAutostart = CreateCheck("Tự động chạy hiệu ứng khi khởi động Windows", 18, 148, IsAutostartEnabled(), TextMuted);
            chkAutostart.CheckedChanged += (s, e) => SetAutostart(chkAutostart.Checked);

            Label lblTheme = new Label { Text = "Màu kẹo Neon:", Location = new Point(18, 182), AutoSize = true, ForeColor = TextMuted };
            cmbTheme = new ComboBox
            {
                Location = new Point(132, 178),
                Width = 242,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(34, 30, 64),
                ForeColor = TextBright,
                FlatStyle = FlatStyle.Flat
            };
            cmbTheme.Items.AddRange(EffectSettings.Themes);
            cmbTheme.SelectedIndex = 0;
            cmbTheme.SelectedIndexChanged += (s, e) =>
            {
                NeonTheme sel = cmbTheme.SelectedItem as NeonTheme;
                if (sel != null) settings.Theme = sel;
            };

            ComboBox cmbFps = new ComboBox
            {
                Location = new Point(384, 178),
                Width = 118,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(34, 30, 64),
                ForeColor = NeonCyan,
                FlatStyle = FlatStyle.Flat
            };
            cmbFps.Items.AddRange(new object[] { "120 FPS (Mượt)", "144 FPS", "240 FPS", "60 FPS" });
            cmbFps.SelectedIndex = 0; // Default 120 FPS!
            cmbFps.SelectedIndexChanged += (s, e) =>
            {
                int[] map = new int[] { 120, 144, 240, 60 };
                settings.TargetFps = map[Math.Max(0, Math.Min(3, cmbFps.SelectedIndex))];
            };

            Label lblScale = new Label { Text = "Kích thước hiệu ứng:", Location = new Point(18, 218), AutoSize = true, ForeColor = TextMuted };
            trkScale = new TrackBar
            {
                Location = new Point(152, 210),
                Width = 282,
                Minimum = 50,
                Maximum = 180,
                Value = 100,
                TickFrequency = 25,
                BackColor = BgCard
            };
            lblScaleVal = new Label { Text = "100%", Location = new Point(445, 218), AutoSize = true, ForeColor = NeonCyan, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            trkScale.Scroll += (s, e) =>
            {
                settings.Scale = trkScale.Value / 100f;
                lblScaleVal.Text = trkScale.Value + "%";
            };

            card2.Controls.AddRange(new Control[] {
                c2Title, chkMaster, chkClick, chkTrail, chkHalo, chkAutostart,
                lblTheme, cmbTheme, cmbFps, lblScale, trkScale, lblScaleVal
            });
            Controls.Add(card2);

            Button btnHideTray = CreateRoundedButton("🔽 Ẩn xuống Khay hệ thống (Chạy nền)", 20, 558, 332, 42, Color.FromArgb(32, 28, 62), NeonCyan);
            btnHideTray.Click += (s, e) => MinimizeToTray(true);

            Button btnQuit = CreateRoundedButton("✖ Thoát hẳn App", 364, 558, 176, 42, Color.FromArgb(76, 24, 52), Color.FromArgb(255, 175, 205));
            btnQuit.Click += (s, e) => ExitApplication();

            Controls.Add(btnHideTray);
            Controls.Add(btnQuit);
        }

        Panel CreateRoundedCard(int x, int y, int w, int h, Color borderAccent)
        {
            Panel p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = BgCard };
            using (GraphicsPath regPath = CreateRoundRect(0, 0, w, h, 18))
            {
                p.Region = new Region(regPath);
            }
            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath bp = CreateRoundRect(1, 1, p.Width - 3, p.Height - 3, 17))
                using (Pen pen = new Pen(Color.FromArgb(120, borderAccent), 1.6f))
                {
                    e.Graphics.DrawPath(pen, bp);
                }
            };
            return p;
        }

        Button CreateRoundedButton(string text, int x, int y, int w, int h, Color bg, Color fg)
        {
            Button b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = fg,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            using (GraphicsPath gp = CreateRoundRect(0, 0, w, h, 13))
            {
                b.Region = new Region(gp);
            }
            b.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath bp = CreateRoundRect(1, 1, b.Width - 3, b.Height - 3, 12))
                using (Pen pen = new Pen(Color.FromArgb(145, fg), 1.5f))
                {
                    e.Graphics.DrawPath(pen, bp);
                }
            };
            return b;
        }

        CheckBox CreateCheck(string text, int x, int y, bool initial, Color fg)
        {
            return new CheckBox
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Checked = initial,
                ForeColor = fg
            };
        }

        void RefreshCursorStatus()
        {
            bool active = CursorInstaller.IsNeonActive();
            if (active)
            {
                lblCursorStatus.Text = "✔ Trạng thái: ĐANG SỬ DỤNG Bộ Chuột Tròn Cute Neon (Bấm Kích hoạt để cập nhật bản mới)";
                lblCursorStatus.ForeColor = Color.FromArgb(80, 255, 185);
            }
            else
            {
                lblCursorStatus.Text = "• Trạng thái: Đang dùng Chuột Windows mặc định (Bấm Kích hoạt để đổi ngay)";
                lblCursorStatus.ForeColor = TextMuted;
            }
        }

        void ApplyNeonCursors()
        {
            try
            {
                string dir = CursorInstaller.InstallNeonScheme();
                RefreshCursorStatus();
                MessageBox.Show(
                    "Đã kích hoạt thành công trọn bộ 17 Con Trỏ Tròn Cute Neon!\n\nThư mục lưu an toàn tại:\n" + dir,
                    "Cute Bubble Neon Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi cài đặt bộ chuột:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void RestoreDefaultCursors()
        {
            try
            {
                CursorInstaller.RestoreDefaultScheme();
                RefreshCursorStatus();
                MessageBox.Show("Đã khôi phục bộ con trỏ chuột Windows mặc định!", "Cute Bubble Neon Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi khôi phục chuột:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void OpenHtmlPreview()
        {
            string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Preview.html");
            if (File.Exists(p))
            {
                try { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); } catch { }
            }
            else
            {
                MessageBox.Show("Không tìm thấy file Preview.html tại: " + p, "Thông báo");
            }
        }

        bool IsAutostartEnabled()
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    return rk != null && rk.GetValue("NeonCyberpunkStudio") != null;
                }
            }
            catch { return false; }
        }

        void SetAutostart(bool enable)
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (enable)
                        rk.SetValue("NeonCyberpunkStudio", "\"" + Application.ExecutablePath + "\" --minimized");
                    else
                        rk.DeleteValue("NeonCyberpunkStudio", false);
                }
            }
            catch { }
        }

        void MinimizeToTray(bool showBalloon)
        {
            Hide();
            ShowInTaskbar = false;
            if (showBalloon)
            {
                trayIcon.ShowBalloonTip(2000, "Cute Bubble Neon Studio (120 FPS) đang chạy nền",
                    "Hiệu ứng chuột 120 FPS vẫn đang hoạt động mượt mà! Nháy đúp biểu tượng ở khay hệ thống để mở lại.", ToolTipIcon.Info);
            }
        }

        void RestoreFromTray()
        {
            Show();
            ShowInTaskbar = true;
            WindowState = FormWindowState.Normal;
            Activate();
            RefreshCursorStatus();
        }

        void ExitApplication()
        {
            allowExit = true;
            trayIcon.Visible = false;
            overlay.Close();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MinimizeToTray(true);
                return;
            }
            trayIcon.Visible = false;
            base.OnFormClosing(e);
        }

        static Icon BuildCuteAppIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(245, 22, 18, 44)))
                using (Pen ring = new Pen(Color.FromArgb(255, 255, 75, 185), 2.5f))
                using (Pen arrowPen = new Pen(Color.FromArgb(255, 45, 245, 255), 3.2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(255, 40, 32, 78)))
                {
                    g.FillEllipse(bg, 1, 1, 29, 29);
                    g.DrawEllipse(ring, 2, 2, 27, 27);
                    PointF[] pts = new PointF[]
                    {
                        new PointF(10, 7), new PointF(10.5f, 22), new PointF(14.5f, 19),
                        new PointF(17, 24), new PointF(20.5f, 22.5f), new PointF(18, 17.5f), new PointF(23, 17)
                    };
                    g.FillClosedCurve(fill, pts, FillMode.Alternate, 0.25f);
                    g.DrawClosedCurve(arrowPen, pts, 0.25f, FillMode.Alternate);
                }
                IntPtr hIcon = bmp.GetHicon();
                Icon cloned = (Icon)Icon.FromHandle(hIcon).Clone();
                Win32.DestroyIcon(hIcon);
                return cloned;
            }
        }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Win32.SetProcessDPIAware();

            foreach (string arg in args)
            {
                if (arg.Equals("--install-cursors", StringComparison.OrdinalIgnoreCase))
                {
                    try { CursorInstaller.InstallNeonScheme(); return 0; }
                    catch { return 1; }
                }
                if (arg.Equals("--restore-cursors", StringComparison.OrdinalIgnoreCase))
                {
                    try { CursorInstaller.RestoreDefaultScheme(); return 0; }
                    catch { return 1; }
                }
            }

            bool startMinimized = false;
            foreach (string arg in args)
                if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase))
                    startMinimized = true;

            bool createdNew;
            using (System.Threading.Mutex mutex = new System.Threading.Mutex(true, "NeonCyberpunkStudio_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Cute Bubble Neon Studio đang chạy sẵn ở khay hệ thống (góc dưới bên phải màn hình)!\nHãy chuột phải biểu tượng ở góc phải -> Thoát hoàn toàn rồi mở lại để nạp phiên bản mới.",
                        "Cute Bubble Neon Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                EffectSettings cfg = new EffectSettings();
                NeonOverlayForm overlay = new NeonOverlayForm(cfg);
                overlay.Show();

                ControlCenterForm mainForm = new ControlCenterForm(cfg, overlay, startMinimized);
                Application.Run(mainForm);
            }
            return 0;
        }
    }
}
