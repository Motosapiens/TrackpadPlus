using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TrackpadPlus
{
    public class SettingsForm : Form
    {
        readonly Settings settings;
        readonly Dictionary<string, ComboBox> combos = new Dictionary<string, ComboBox>();
        CheckBox chkDrag;
        TrackBar trkDrag, trkRelease;
        Label lblDrag, lblRelease;
        CheckBox chkGestures, chkTap, chkTwoTap, chkPan, chkZoom, chkReverse, chkStartup;
        TrackBar trkThreshold, trkSpeed;
        NumericUpDown numScroll, numLowBattery;
        Label lblSpeed, lblThreshold;
        TouchpadParams tp;

        public event Action Saved;

        public SettingsForm(Settings s)
        {
            settings = s;
            Text = "TrackpadPlus – ตั้งค่า";
            Font = new Font("Leelawadee UI", 9.75f);
            ClientSize = new Size(640, 600);
            MinimumSize = new Size(560, 520);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = TrayApp.AppIcon;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildGestureTab());
            tabs.TabPages.Add(BuildPointerTab());
            tabs.TabPages.Add(BuildGeneralTab());

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 48, Padding = new Padding(8) };
            var btnCancel = new Button { Text = "ยกเลิก", AutoSize = true, DialogResult = DialogResult.Cancel };
            var btnSave = new Button { Text = "บันทึก", AutoSize = true };
            btnSave.Click += delegate { if (SaveAll()) Close(); };
            btnCancel.Click += delegate { Close(); };
            buttons.Controls.Add(btnCancel);
            buttons.Controls.Add(btnSave);
            AcceptButton = btnSave; CancelButton = btnCancel;

            Controls.Add(tabs);
            Controls.Add(buttons);
        }

        TabPage BuildGestureTab()
        {
            var page = new TabPage("Gesture") { Padding = new Padding(10), AutoScroll = true };
            var t = NewTable(2);
            chkGestures = new CheckBox { Text = "เปิดใช้ gesture ของ TrackpadPlus", Checked = settings.GesturesEnabled, AutoSize = true };
            AddSpan(t, chkGestures);

            chkDrag = new CheckBox { Text = "ลากด้วยสามนิ้ว (three finger drag แบบ Mac): วาง 3 นิ้วแล้วลาก = กดเมาส์ซ้ายค้างแล้วลาก", Checked = settings.ThreeFingerDrag, AutoSize = true };
            chkDrag.CheckedChanged += delegate { UpdateDragState(); };
            AddSpan(t, chkDrag);
            trkDrag = new TrackBar { Minimum = 40, Maximum = 250, TickFrequency = 20, Dock = DockStyle.Fill,
                Value = Clamp((int)Math.Round(settings.DragSpeed * 100), 40, 250) };
            lblDrag = new Label { AutoSize = true };
            trkDrag.ValueChanged += delegate { UpdateLabels(); };
            AddRow(t, "ความเร็วลากสามนิ้ว", trkDrag);
            AddSpan(t, lblDrag);
            trkRelease = new TrackBar { Minimum = 0, Maximum = 20, TickFrequency = 2, Dock = DockStyle.Fill,
                Value = Clamp((int)Math.Round(settings.DragReleaseMs / 100.0), 0, 20) };
            lblRelease = new Label { AutoSize = true };
            trkRelease.ValueChanged += delegate { UpdateLabels(); };
            AddRow(t, "เวลาหน่วงก่อนปล่อยปุ่ม", trkRelease);
            AddSpan(t, lblRelease);

            foreach (var key in Settings.GestureKeys)
            {
                var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Dock = DockStyle.Fill };
                foreach (var p in Actions.Presets) cb.Items.Add(p);
                cb.Text = Actions.LabelFor(settings.GetAction(key));
                combos[key] = cb;
                AddRow(t, GestureNames.Label(key), cb);
            }

            trkThreshold = new TrackBar { Minimum = 8, Maximum = 35, TickFrequency = 3, Dock = DockStyle.Fill,
                Value = Clamp((int)Math.Round(settings.SwipeThreshold * 100), 8, 35) };
            lblThreshold = new Label { AutoSize = true };
            trkThreshold.ValueChanged += delegate { UpdateLabels(); };
            AddRow(t, "ระยะปัดขั้นต่ำ", trkThreshold);
            AddSpan(t, lblThreshold);

            AddSpan(t, new Label
            {
                AutoSize = true, MaximumSize = new Size(580, 0), ForeColor = Color.DimGray,
                Text = "ช่องคำสั่งพิมพ์เองได้ เช่น keys:Ctrl+Shift+Esc, run:notepad.exe, run:https://www.google.com, mouse:Middle\n\n" +
                       "Windows มี gesture 3/4 นิ้วของตัวเองอยู่แล้ว ถ้าต้องการให้ใช้ของ TrackpadPlus อย่างเดียว ให้ตั้ง gesture 3 และ 4 นิ้วใน Windows เป็น \"ไม่ทำอะไร\" (Nothing) ก่อน ไม่อย่างนั้นจะทำงานซ้อนกัน"
            });
            var link = new LinkLabel { Text = "เปิดการตั้งค่าทัชแพดของ Windows", AutoSize = true };
            link.LinkClicked += delegate { OpenTouchpadSettings(); };
            AddSpan(t, link);
            page.Controls.Add(t);
            UpdateDragState();
            return page;
        }

        void UpdateDragState()
        {
            bool drag = chkDrag.Checked;
            trkDrag.Enabled = drag;
            trkRelease.Enabled = drag;
            foreach (var kv in combos)
                if (kv.Key.StartsWith("3.") && kv.Key != "3.tap") kv.Value.Enabled = !drag;
            UpdateLabels();
        }

        TabPage BuildPointerTab()
        {
            var page = new TabPage("เคอร์เซอร์และการเลื่อน") { Padding = new Padding(10), AutoScroll = true };
            var t = NewTable(2);
            tp = TouchpadParams.Read();

            trkSpeed = new TrackBar { Minimum = 0, Maximum = 20, TickFrequency = 2, Dock = DockStyle.Fill, Value = Clamp(tp.CursorSpeed, 0, 20) };
            lblSpeed = new Label { AutoSize = true };
            trkSpeed.ValueChanged += delegate { UpdateLabels(); };
            AddRow(t, "ความเร็วเคอร์เซอร์ทัชแพด", trkSpeed);
            AddSpan(t, lblSpeed);

            chkTap = new CheckBox { Text = "แตะเพื่อคลิก", Checked = tp.TapEnabled, AutoSize = true };
            chkTwoTap = new CheckBox { Text = "แตะสองนิ้วเพื่อคลิกขวา", Checked = tp.TwoFingerTapEnabled, AutoSize = true };
            chkPan = new CheckBox { Text = "ลากสองนิ้วเพื่อเลื่อน", Checked = tp.PanEnabled, AutoSize = true };
            chkReverse = new CheckBox { Text = "กลับทิศการเลื่อน (สลับจากค่าเริ่มต้นของ Windows)", Checked = tp.ScrollReversed, AutoSize = true };
            chkZoom = new CheckBox { Text = "ถ่างหรือหุบสองนิ้วเพื่อย่อขยาย", Checked = tp.ZoomEnabled, AutoSize = true };
            foreach (var c in new Control[] { chkTap, chkTwoTap, chkPan, chkReverse, chkZoom }) AddSpan(t, c);

            numScroll = new NumericUpDown { Minimum = 1, Maximum = 20, Value = Clamp(PointerSettings.ScrollLines, 1, 20), Width = 80 };
            AddRow(t, "จำนวนบรรทัดต่อการเลื่อน (ล้อเมาส์)", numScroll);

            if (!tp.Available)
            {
                foreach (var c in new Control[] { trkSpeed, chkTap, chkTwoTap, chkPan, chkReverse, chkZoom }) c.Enabled = false;
                AddSpan(t, new Label { AutoSize = true, ForeColor = Color.Firebrick, MaximumSize = new Size(580, 0),
                    Text = "Windows รุ่นนี้ไม่เปิดให้โปรแกรมอื่นปรับค่าทัชแพด ให้ใช้ปุ่มด้านล่างแทน" });
            }
            var link = new LinkLabel { Text = "เปิดการตั้งค่าทัชแพดของ Windows", AutoSize = true };
            link.LinkClicked += delegate { OpenTouchpadSettings(); };
            AddSpan(t, link);
            page.Controls.Add(t);
            return page;
        }

        TabPage BuildGeneralTab()
        {
            var page = new TabPage("ทั่วไป") { Padding = new Padding(10) };
            var t = NewTable(2);
            if (AppPackage.IsPackaged)
            {
                // Store install: start-up is the package's StartupTask, switched in Windows Settings.
                var startupLink = new LinkLabel { Text = "เปิดโปรแกรมพร้อม Windows: ตั้งค่าได้ที่ Settings › Apps › Startup", AutoSize = true };
                startupLink.LinkClicked += delegate { try { Process.Start("ms-settings:startupapps"); } catch { } };
                AddSpan(t, startupLink);
            }
            else
            {
                chkStartup = new CheckBox { Text = "เปิดโปรแกรมพร้อม Windows", Checked = Settings.StartWithWindows, AutoSize = true };
                AddSpan(t, chkStartup);
            }
            numLowBattery = new NumericUpDown { Minimum = 0, Maximum = 80, Value = Clamp(settings.LowBatteryPercent, 0, 80), Width = 80 };
            AddRow(t, "เตือนเมื่อแบตต่ำกว่า (%) (0 = ไม่เตือน)", numLowBattery);
            var link = new LinkLabel { Text = "เปิดโฟลเดอร์ตั้งค่าและ log", AutoSize = true };
            link.LinkClicked += delegate
            {
                System.IO.Directory.CreateDirectory(Settings.Folder);
                Process.Start("explorer.exe", "\"" + AppPackage.VisibleSettingsFolder + "\"");
            };
            AddSpan(t, link);
            page.Controls.Add(t);
            UpdateLabels();
            return page;
        }

        void UpdateLabels()
        {
            if (lblThreshold != null && trkThreshold != null)
                lblThreshold.Text = string.Format("    ต้องลากนิ้วอย่างน้อย {0}% ของความสูง trackpad (ยิ่งน้อยยิ่งไว)", trkThreshold.Value);
            if (lblDrag != null && trkDrag != null)
                lblDrag.Text = chkDrag != null && chkDrag.Checked
                    ? string.Format("    {0}%   (ขณะเปิดอยู่ การปัด 3 นิ้วจะถูกปิด แต่การแตะ 3 นิ้วยังใช้ได้)", trkDrag.Value)
                    : string.Format("    {0}%", trkDrag.Value);
            if (lblRelease != null && trkRelease != null)
                lblRelease.Text = string.Format("    {0:0.0} วินาที: ยกนิ้วแล้วปุ่มยังค้างไว้ วาง 3 นิ้วกลับมาภายในเวลานี้เพื่อลากต่อ (กดคลิกเพื่อปล่อยทันที)", trkRelease.Value / 10.0);
            if (lblSpeed != null && trkSpeed != null)
                lblSpeed.Text = string.Format("    ระดับ {0} จาก 20", trkSpeed.Value);
        }

        bool SaveAll()
        {
            var newActions = new Dictionary<string, string>();
            foreach (var kv in combos)
            {
                string action = Actions.ActionFor(kv.Value.Text);
                string err = Actions.Validate(action);
                if (err != null)
                {
                    MessageBox.Show(this, GestureNames.Label(kv.Key) + ": " + err, "คำสั่งไม่ถูกต้อง", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    kv.Value.Focus();
                    return false;
                }
                newActions[kv.Key] = action;
            }
            settings.Gestures = newActions;
            settings.GesturesEnabled = chkGestures.Checked;
            settings.SwipeThreshold = trkThreshold.Value / 100.0;
            settings.LowBatteryPercent = (int)numLowBattery.Value;
            settings.ThreeFingerDrag = chkDrag.Checked;
            settings.DragSpeed = trkDrag.Value / 100.0;
            settings.DragReleaseMs = trkRelease.Value * 100;
            settings.Save();

            try { if (chkStartup != null) Settings.StartWithWindows = chkStartup.Checked; }
            catch (Exception ex) { Log.Write("startup: " + ex.Message); }

            if (tp.Available)
            {
                tp.CursorSpeed = trkSpeed.Value;
                tp.TapEnabled = chkTap.Checked;
                tp.TwoFingerTapEnabled = chkTwoTap.Checked;
                tp.PanEnabled = chkPan.Checked;
                tp.ScrollReversed = chkReverse.Checked;
                tp.ZoomEnabled = chkZoom.Checked;
                if (!tp.Write()) Log.Write("SPI_SETTOUCHPADPARAMETERS failed: " + System.Runtime.InteropServices.Marshal.GetLastWin32Error());
            }
            if (PointerSettings.ScrollLines != (int)numScroll.Value) PointerSettings.ScrollLines = (int)numScroll.Value;

            var h = Saved;
            if (h != null) h();
            return true;
        }

        public static void OpenTouchpadSettings()
        {
            try { Process.Start(new ProcessStartInfo("ms-settings:devices-touchpad") { UseShellExecute = true }); }
            catch (Exception ex) { Log.Write("open settings: " + ex.Message); }
        }

        // ---- layout helpers ----
        static TableLayoutPanel NewTable(int cols)
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = cols, Padding = new Padding(4) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return t;
        }

        static void AddRow(TableLayoutPanel t, string label, Control c)
        {
            int row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, row);
            c.Margin = new Padding(3, 4, 3, 4);
            t.Controls.Add(c, 1, row);
        }

        static void AddSpan(TableLayoutPanel t, Control c)
        {
            int row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            c.Margin = new Padding(3, 6, 3, 6);
            t.Controls.Add(c, 0, row);
            t.SetColumnSpan(c, 2);
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }
}
