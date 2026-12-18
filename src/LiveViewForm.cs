using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TrackpadPlus
{
    /// <summary>Shows the fingers on the trackpad in real time.</summary>
    public class LiveViewForm : Form
    {
        static readonly Color[] Palette =
        {
            Color.FromArgb(0x3B, 0x82, 0xF6), Color.FromArgb(0xEF, 0x44, 0x44), Color.FromArgb(0x10, 0xB9, 0x81),
            Color.FromArgb(0xF5, 0x9E, 0x0B), Color.FromArgb(0x8B, 0x5C, 0xF6), Color.FromArgb(0xEC, 0x48, 0x99),
        };

        TouchFrame frame = new TouchFrame();
        double aspect = 1.5;
        readonly Dictionary<int, List<PointF>> trails = new Dictionary<int, List<PointF>>();
        string lastGesture = "-";
        DateTime lastGestureAt = DateTime.MinValue;
        int reports, rate;
        string battery = "-";
        readonly Timer timer = new Timer { Interval = 1000 };
        readonly Font font = new Font("Leelawadee UI", 10f);
        readonly Font idFont = new Font("Segoe UI", 9f, FontStyle.Bold);

        public LiveViewForm()
        {
            Text = "TrackpadPlus – มุมมองนิ้วสด";
            ClientSize = new Size(720, 540);
            MinimumSize = new Size(420, 340);
            DoubleBuffered = true;
            BackColor = Color.FromArgb(0x18, 0x1B, 0x22);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = TrayApp.AppIcon;
            timer.Tick += delegate { rate = reports; reports = 0; Invalidate(); };
            timer.Start();
        }

        public void OnFrame(TouchFrame f, double padAspect)
        {
            frame = f; aspect = padAspect; reports++;
            var alive = new HashSet<int>();
            foreach (var c in f.Contacts)
            {
                alive.Add(c.Id);
                List<PointF> t;
                if (!trails.TryGetValue(c.Id, out t)) trails[c.Id] = t = new List<PointF>();
                t.Add(new PointF((float)c.X, (float)c.Y));
                if (t.Count > 40) t.RemoveAt(0);
            }
            foreach (var id in new List<int>(trails.Keys)) if (!alive.Contains(id)) trails.Remove(id);
            Invalidate();
        }

        public void OnGesture(string key, string action)
        {
            lastGesture = GestureNames.Label(key) + "  →  " + Actions.LabelFor(action);
            lastGestureAt = DateTime.Now;
            Invalidate();
        }

        public void OnDrag(bool active)
        {
            lastGesture = active ? "ลากด้วย 3 นิ้ว (กดเมาส์ซ้ายค้าง)" : "ลากด้วย 3 นิ้ว: ปล่อยแล้ว";
            lastGestureAt = DateTime.Now;
            Invalidate();
        }

        public void SetBattery(int percent) { battery = percent < 0 ? "-" : percent + "%"; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int infoH = 64;
            var area = new RectangleF(20, 20, ClientSize.Width - 40, ClientSize.Height - 40 - infoH);
            float w = area.Width, h = (float)(w / aspect);
            if (h > area.Height) { h = area.Height; w = (float)(h * aspect); }
            var pad = new RectangleF(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);

            using (var path = Rounded(pad, 18))
            {
                using (var b = new SolidBrush(frame.ButtonDown ? Color.FromArgb(0x3A, 0x41, 0x52) : Color.FromArgb(0x2A, 0x2F, 0x3A)))
                    g.FillPath(b, path);
                using (var p = new Pen(Color.FromArgb(0x4B, 0x55, 0x63), 2)) g.DrawPath(p, path);
            }

            float r = Math.Max(14, pad.Height / 14);
            foreach (var kv in trails)
            {
                var color = Palette[Math.Abs(kv.Key) % Palette.Length];
                var pts = kv.Value;
                for (int i = 1; i < pts.Count; i++)
                {
                    int alpha = 30 + 150 * i / pts.Count;
                    using (var p = new Pen(Color.FromArgb(alpha, color), 3))
                        g.DrawLine(p, Map(pad, pts[i - 1]), Map(pad, pts[i]));
                }
            }
            foreach (var c in frame.Contacts)
            {
                var color = Palette[Math.Abs(c.Id) % Palette.Length];
                var pt = Map(pad, new PointF((float)c.X, (float)c.Y));
                using (var b = new SolidBrush(Color.FromArgb(200, color))) g.FillEllipse(b, pt.X - r, pt.Y - r, 2 * r, 2 * r);
                using (var p = new Pen(Color.White, 2)) g.DrawEllipse(p, pt.X - r, pt.Y - r, 2 * r, 2 * r);
                var s = c.Id.ToString();
                var sz = g.MeasureString(s, idFont);
                g.DrawString(s, idFont, Brushes.White, pt.X - sz.Width / 2, pt.Y - sz.Height / 2);
            }

            if (rate == 0 && frame.Contacts.Count == 0)
            {
                const string hint = "แตะ trackpad เพื่อดูตำแหน่งนิ้ว";
                var sz = g.MeasureString(hint, font);
                using (var b = new SolidBrush(Color.FromArgb(0x9C, 0xA3, 0xAF)))
                    g.DrawString(hint, font, b, pad.X + (pad.Width - sz.Width) / 2, pad.Y + (pad.Height - sz.Height) / 2);
            }

            float y = ClientSize.Height - infoH;
            string line1 = string.Format("นิ้ว: {0}     คลิก: {1}     รายงาน/วินาที: {2}     แบตเตอรี่: {3}",
                frame.Contacts.Count, frame.ButtonDown ? "กดอยู่" : "-", rate, battery);
            g.DrawString(line1, font, Brushes.Gainsboro, 20, y);
            bool fresh = (DateTime.Now - lastGestureAt).TotalSeconds < 3;
            using (var b = new SolidBrush(fresh ? Color.FromArgb(0x34, 0xD3, 0x99) : Color.FromArgb(0x9C, 0xA3, 0xAF)))
                g.DrawString("gesture ล่าสุด: " + lastGesture, font, b, 20, y + 26);
        }

        static PointF Map(RectangleF pad, PointF n)
        {
            return new PointF(pad.X + n.X * pad.Width, pad.Y + n.Y * pad.Height);
        }

        static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Dispose(); font.Dispose(); idFont.Dispose();
            base.OnFormClosed(e);
        }
    }

    public static class GestureNames
    {
        public static string Label(string key)
        {
            var parts = key.Split('.');
            string fingers = parts[0] == "3" ? "3 นิ้ว" : "4 นิ้ว";
            switch (parts[1])
            {
                case "up": return "ปัด" + fingers + "ขึ้น";
                case "down": return "ปัด" + fingers + "ลง";
                case "left": return "ปัด" + fingers + "ไปซ้าย";
                case "right": return "ปัด" + fingers + "ไปขวา";
                default: return "แตะ" + fingers;
            }
        }
    }
}
