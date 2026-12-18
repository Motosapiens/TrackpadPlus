using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace TrackpadPlus
{
    public class TrayApp : ApplicationContext
    {
        public static Icon AppIcon;

        readonly NotifyIcon tray;
        readonly TouchReader reader;
        readonly GestureEngine engine = new GestureEngine();
        readonly System.Windows.Forms.Timer batteryTimer = new System.Windows.Forms.Timer { Interval = 60000 };
        readonly System.Windows.Forms.Timer watchdog = new System.Windows.Forms.Timer { Interval = 50 };
        ToolStripMenuItem miDrag;
        readonly ToolStripMenuItem miBattery, miGestures;
        Settings settings;
        LiveViewForm live;
        SettingsForm settingsForm;
        int battery = -1;
        bool lowWarned;
        IntPtr currentIcon = IntPtr.Zero;

        public TrayApp()
        {
            settings = Settings.Load();
            try { AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            if (AppIcon == null) AppIcon = MakeIcon(-1, 32);

            var menu = new ContextMenuStrip { Font = new Font("Leelawadee UI", 9.75f) };
            miBattery = new ToolStripMenuItem("แบตเตอรี่: -") { Enabled = false };
            miGestures = new ToolStripMenuItem("เปิดใช้ gesture", null, delegate { ToggleGestures(); }) { Checked = settings.GesturesEnabled };
            menu.Items.Add(miBattery);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("มุมมองนิ้วสด", null, delegate { ShowLive(); }) { Font = new Font(menu.Font, FontStyle.Bold) });
            menu.Items.Add(new ToolStripMenuItem("ตั้งค่า…", null, delegate { ShowSettings(); }));
            menu.Items.Add(miGestures);
            miDrag = new ToolStripMenuItem("ลากด้วยสามนิ้ว", null, delegate { ToggleDrag(); }) { Checked = settings.ThreeFingerDrag };
            menu.Items.Add(miDrag);
            menu.Items.Add(new ToolStripMenuItem("การตั้งค่าทัชแพดของ Windows", null, delegate { SettingsForm.OpenTouchpadSettings(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("ออก", null, delegate { ExitThread(); }));

            tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true, Text = "TrackpadPlus" };
            tray.DoubleClick += delegate { ShowLive(); };

            engine.GetSettings = delegate { return settings; };
            engine.Recognized += OnGesture;
            engine.DragChanged += delegate(bool on)
            {
                Log.Write(on ? "three finger drag start" : "three finger drag end");
                if (live != null && !live.IsDisposed) live.OnDrag(on);
            };
            watchdog.Tick += delegate { engine.Watchdog(); };
            watchdog.Start();

            reader = new TouchReader();
            reader.FrameReceived += OnFrame;

            batteryTimer.Tick += delegate { RefreshBattery(); };
            batteryTimer.Start();
            RefreshBattery();
            Log.Write("started" + (AppPackage.IsPackaged ? " (package " + AppPackage.FamilyName + ")" : ""));
        }

        void OnFrame(TouchFrame f)
        {
            if (settings.GesturesEnabled) engine.Process(f, reader.LastAspect);
            else engine.Reset();
            if (live != null && !live.IsDisposed) live.OnFrame(f, reader.LastAspect);
        }

        void OnGesture(string key)
        {
            string action = settings.GetAction(key);
            Log.Write("gesture " + key + " -> " + action);
            if (live != null && !live.IsDisposed) live.OnGesture(key, action);
            Actions.Execute(action);
        }

        void ToggleGestures()
        {
            settings.GesturesEnabled = !settings.GesturesEnabled;
            miGestures.Checked = settings.GesturesEnabled;
            settings.Save();
        }

        void ToggleDrag()
        {
            settings.ThreeFingerDrag = !settings.ThreeFingerDrag;
            miDrag.Checked = settings.ThreeFingerDrag;
            if (!settings.ThreeFingerDrag) engine.Reset();
            settings.Save();
        }

        /// <summary>First launch: show that we are running, since the app otherwise lives only in the tray.</summary>
        public void Welcome()
        {
            try { settings.Save(); } catch (Exception ex) { Log.Write("save: " + ex.Message); }
            ShowLive();
            tray.ShowBalloonTip(10000, "TrackpadPlus ทำงานอยู่ในถาดระบบ",
                "คลิกขวาที่ไอคอนตรงมุมขวาล่างเพื่อเปิดการตั้งค่า หรือดับเบิลคลิกเพื่อดูนิ้วแบบสด", ToolTipIcon.Info);
        }

        public void ShowLive()
        {
            if (live == null || live.IsDisposed)
            {
                live = new LiveViewForm();
                live.SetBattery(battery);
            }
            live.Show();
            if (live.WindowState == FormWindowState.Minimized) live.WindowState = FormWindowState.Normal;
            live.Activate();
        }

        void ShowSettings()
        {
            if (settingsForm == null || settingsForm.IsDisposed)
            {
                settingsForm = new SettingsForm(Settings.Load());
                settingsForm.Saved += delegate
                {
                    settings = Settings.Load();
                    miGestures.Checked = settings.GesturesEnabled;
                    miDrag.Checked = settings.ThreeFingerDrag;
                    engine.Reset();
                };
            }
            settingsForm.Show();
            settingsForm.Activate();
        }

        void RefreshBattery()
        {
            string id;
            int b = Battery.Read(out id);
            battery = b;
            miBattery.Text = b < 0 ? "แบตเตอรี่: ไม่พบ (trackpad ไม่ได้เชื่อมต่อ?)" : "แบตเตอรี่ Magic Trackpad: " + b + "%";
            tray.Text = b < 0 ? "TrackpadPlus" : "TrackpadPlus – แบต " + b + "%";
            SetTrayIcon(MakeIcon(b, 16));
            if (live != null && !live.IsDisposed) live.SetBattery(b);

            if (b >= 0 && settings.LowBatteryPercent > 0)
            {
                if (b <= settings.LowBatteryPercent && !lowWarned)
                {
                    lowWarned = true;
                    tray.ShowBalloonTip(8000, "แบต Magic Trackpad ใกล้หมด", "เหลือ " + b + "% ควรชาร์จเร็วๆ นี้", ToolTipIcon.Warning);
                }
                else if (b > settings.LowBatteryPercent + 5) lowWarned = false;
            }
        }

        void SetTrayIcon(Icon icon)
        {
            var old = tray.Icon;
            IntPtr oldHandle = currentIcon;
            tray.Icon = icon;
            currentIcon = icon.Handle;
            if (old != null && old != AppIcon) { old.Dispose(); if (oldHandle != IntPtr.Zero) Native.DestroyIcon(oldHandle); }
        }

        /// <summary>A rounded trackpad shape with a battery bar along the bottom.</summary>
        static Icon MakeIcon(int battery, int size)
        {
            using (var bmp = new Bitmap(size, size))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float s = size / 16f;
                    var body = new RectangleF(0.5f * s, 2f * s, 15f * s, 11.5f * s);
                    using (var path = new GraphicsPath())
                    {
                        float d = 3.5f * s;
                        path.AddArc(body.X, body.Y, d, d, 180, 90);
                        path.AddArc(body.Right - d, body.Y, d, d, 270, 90);
                        path.AddArc(body.Right - d, body.Bottom - d, d, d, 0, 90);
                        path.AddArc(body.X, body.Bottom - d, d, d, 90, 90);
                        path.CloseFigure();
                        using (var b = new SolidBrush(Color.FromArgb(0xE5, 0xE7, 0xEB))) g.FillPath(b, path);
                        using (var p = new Pen(Color.FromArgb(0x6B, 0x72, 0x80), Math.Max(1f, s))) g.DrawPath(p, path);
                    }
                    if (battery >= 0)
                    {
                        Color c = battery <= 20 ? Color.FromArgb(0xEF, 0x44, 0x44) : battery <= 40 ? Color.FromArgb(0xF5, 0x9E, 0x0B) : Color.FromArgb(0x10, 0xB9, 0x81);
                        float full = 15f * s;
                        using (var b = new SolidBrush(Color.FromArgb(0x37, 0x41, 0x51))) g.FillRectangle(b, 0.5f * s, 13.5f * s, full, 2.5f * s);
                        using (var b = new SolidBrush(c)) g.FillRectangle(b, 0.5f * s, 13.5f * s, full * Math.Min(100, battery) / 100f, 2.5f * s);
                    }
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        protected override void ExitThreadCore()
        {
            tray.Visible = false;
            tray.Dispose();
            batteryTimer.Dispose();
            watchdog.Dispose();
            engine.Reset();   // never leave the left button held
            reader.Dispose();
            Log.Write("exit");
            base.ExitThreadCore();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool created;
            using (var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "TrackpadPlus.Show"))
            using (var mutex = new Mutex(true, "TrackpadPlus.SingleInstance", out created))
            {
                if (!created)
                {
                    // Already running (e.g. started with Windows): opening it again from Start shows the live view.
                    showSignal.Set();
                    return;
                }
                bool firstRun = !Settings.Exists;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log.Write("ui error: " + e.Exception); };
                var app = new TrayApp();
                if (firstRun) app.Welcome();
                else if (Array.IndexOf(args, "--live") >= 0) app.ShowLive();
                var poll = new System.Windows.Forms.Timer { Interval = 300 };
                poll.Tick += delegate { if (showSignal.WaitOne(0)) app.ShowLive(); };
                poll.Start();
                Application.Run(app);
                poll.Dispose();
            }
        }
    }
}
