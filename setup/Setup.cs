using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("TrackpadPlus Setup")]
[assembly: AssemblyProduct("TrackpadPlus")]
[assembly: AssemblyCompany("motosapiens")]
[assembly: AssemblyCopyright("Copyright (c) 2026 motosapiens. MIT License.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace TrackpadPlusSetup
{
    /// <summary>
    /// Per-user installer (no admin rights): installs to %LOCALAPPDATA%\Programs\TrackpadPlus,
    /// adds Start menu / desktop shortcuts and an entry in Settings › Apps.
    /// Run with /uninstall to remove. TrackpadPlus.exe is embedded as a resource.
    /// </summary>
    static class Setup
    {
        public const string AppName = "TrackpadPlus";
        public const string Version = "1.0.0";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TrackpadPlus";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName); }
        }
        static string StartMenuLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); }
        }
        static string DesktopLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); }
        }
        static string AppExe { get { return Path.Combine(InstallDir, "TrackpadPlus.exe"); } }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool quiet = Array.Exists(args, a => a.Equals("/quiet", StringComparison.OrdinalIgnoreCase));
            try
            {
                if (Array.Exists(args, a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)))
                    return Uninstall(quiet) ? 0 : 1;
                if (quiet) { Install(true, false, false); return 0; }
                Application.Run(new InstallForm());
                return 0;
            }
            catch (Exception ex)
            {
                if (!quiet) MessageBox.Show(ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }
        }

        public static void Install(bool startMenu, bool desktop, bool startup)
        {
            StopRunningApp();
            Directory.CreateDirectory(InstallDir);

            using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("TrackpadPlus.exe"))
            using (var file = File.Create(AppExe))
                res.CopyTo(file);
            string self = Assembly.GetExecutingAssembly().Location;
            string uninstaller = Path.Combine(InstallDir, "uninstall.exe");
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstaller), StringComparison.OrdinalIgnoreCase))
                File.Copy(self, uninstaller, true);

            if (startMenu) CreateShortcut(StartMenuLink, AppExe);
            if (desktop) CreateShortcut(DesktopLink, AppExe);
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (startup) k.SetValue(AppName, "\"" + AppExe + "\"");
                else k.DeleteValue(AppName, false);
            }

            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "motosapiens");
                k.SetValue("DisplayIcon", AppExe);
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /uninstall /quiet");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(new FileInfo(AppExe).Length / 1024 + 64), RegistryValueKind.DWord);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            }
        }

        static bool Uninstall(bool quiet)
        {
            if (!quiet && MessageBox.Show("ถอนการติดตั้ง TrackpadPlus ออกจากเครื่องนี้?", AppName,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;

            bool removeSettings = !quiet && MessageBox.Show(
                "ลบการตั้งค่า gesture ที่บันทึกไว้ด้วยไหม?\n(เลือก No เพื่อเก็บไว้ใช้ตอนติดตั้งใหม่)", AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

            StopRunningApp();
            TryDelete(StartMenuLink);
            TryDelete(DesktopLink);
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (k != null) k.DeleteValue(AppName, false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            if (removeSettings)
            {
                try { Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName), true); }
                catch { }
            }

            TryDelete(AppExe);
            // uninstall.exe is running, so remove it and the folder once this process has exited
            string self = Assembly.GetExecutingAssembly().Location;
            if (self.StartsWith(InstallDir, StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 > nul & del /f /q \"" + self + "\" & rmdir /s /q \"" + InstallDir + "\"")
                {
                    CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            else
            {
                try { Directory.Delete(InstallDir, true); } catch { }
            }
            if (!quiet) MessageBox.Show("ถอนการติดตั้ง TrackpadPlus เรียบร้อยแล้ว", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        static void StopRunningApp()
        {
            foreach (var p in Process.GetProcessesByName("TrackpadPlus"))
            {
                try
                {
                    string path = null;
                    try { path = p.MainModule.FileName; } catch { }
                    if (path == null || path.StartsWith(InstallDir, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        static void CreateShortcut(string link, string target)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            try
            {
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Gestures and three finger drag for Magic Trackpad" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(sc);
            }
            finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(shell); }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        /// <summary>True if a Magic Trackpad currently shows up as a Windows Precision Touchpad.</summary>
        public static bool PrecisionDriverPresent()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\AmtPtpHidFilter"))
                    if (k != null) return true;
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\AmtPtpDeviceUsbUm"))
                    if (k != null) return true;
            }
            catch { }
            return false;
        }
    }

    class InstallForm : Form
    {
        readonly CheckBox chkStartMenu, chkDesktop, chkStartup, chkLaunch;

        public InstallForm()
        {
            Text = "ติดตั้ง TrackpadPlus " + Setup.Version;
            Font = new Font("Leelawadee UI", 9.75f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(500, 380);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(20), WrapContents = false };
            flow.Controls.Add(new Label { Text = "TrackpadPlus", Font = new Font("Leelawadee UI", 16f, FontStyle.Bold), AutoSize = true });
            flow.Controls.Add(new Label
            {
                AutoSize = true, MaximumSize = new Size(460, 0),
                Text = "Gesture กำหนดเอง, ลากด้วยสามนิ้ว, มุมมองนิ้วสด และแบตเตอรี่ในถาด สำหรับ Apple Magic Trackpad"
            });
            flow.Controls.Add(new Label { AutoSize = true, ForeColor = Color.DimGray, MaximumSize = new Size(460, 0),
                Text = "ติดตั้งที่: " + Setup.InstallDir + "  (เฉพาะผู้ใช้นี้ ไม่ต้องใช้สิทธิ์ผู้ดูแลระบบ)", Margin = new Padding(3, 8, 3, 8) });

            chkStartMenu = new CheckBox { Text = "สร้างทางลัดใน Start menu", Checked = true, AutoSize = true };
            chkDesktop = new CheckBox { Text = "สร้างทางลัดบนเดสก์ท็อป", Checked = false, AutoSize = true };
            chkStartup = new CheckBox { Text = "เปิดโปรแกรมพร้อม Windows", Checked = true, AutoSize = true };
            chkLaunch = new CheckBox { Text = "เปิดโปรแกรมหลังติดตั้งเสร็จ", Checked = true, AutoSize = true };
            flow.Controls.AddRange(new Control[] { chkStartMenu, chkDesktop, chkStartup, chkLaunch });

            if (!Setup.PrecisionDriverPresent())
            {
                var warn = new LinkLabel
                {
                    AutoSize = true, MaximumSize = new Size(460, 0), Margin = new Padding(3, 10, 3, 3),
                    Text = "ยังไม่พบไดรเวอร์ MagicTrackpad2ForWindows: TrackpadPlus ต้องใช้ไดรเวอร์นี้เพื่อให้ Magic Trackpad เป็น Precision Touchpad (คลิกเพื่อเปิดหน้าดาวน์โหลด)"
                };
                warn.LinkColor = Color.Firebrick;
                warn.LinkClicked += delegate { Process.Start("https://github.com/vitoplantamura/MagicTrackpad2ForWindows/releases"); };
                flow.Controls.Add(warn);
            }

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 52, Padding = new Padding(12) };
            var btnCancel = new Button { Text = "ยกเลิก", AutoSize = true };
            var btnInstall = new Button { Text = "ติดตั้ง", AutoSize = true };
            btnCancel.Click += delegate { Close(); };
            btnInstall.Click += delegate { DoInstall(btnInstall); };
            buttons.Controls.Add(btnCancel);
            buttons.Controls.Add(btnInstall);
            AcceptButton = btnInstall; CancelButton = btnCancel;

            Controls.Add(flow);
            Controls.Add(buttons);
        }

        void DoInstall(Button btn)
        {
            btn.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                Setup.Install(chkStartMenu.Checked, chkDesktop.Checked, chkStartup.Checked);
                if (chkLaunch.Checked)
                    Process.Start(new ProcessStartInfo(Path.Combine(Setup.InstallDir, "TrackpadPlus.exe")) { UseShellExecute = true });
                MessageBox.Show(this, "ติดตั้ง TrackpadPlus เรียบร้อยแล้ว\nไอคอนอยู่ในถาดระบบ (มุมขวาล่าง) คลิกขวาเพื่อเปิดเมนู\n\nถอนการติดตั้งได้ที่ Settings › Apps › Installed apps",
                    "TrackpadPlus", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                btn.Enabled = true;
                MessageBox.Show(this, "ติดตั้งไม่สำเร็จ: " + ex.Message, "TrackpadPlus", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
