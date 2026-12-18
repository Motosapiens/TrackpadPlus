using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace TrackpadPlus
{
    static class Log
    {
        static readonly object gate = new object();
        public static string FilePath { get { return Path.Combine(Settings.Folder, "trackpadplus.log"); } }

        public static void Write(string line)
        {
            try
            {
                lock (gate)
                {
                    Directory.CreateDirectory(Settings.Folder);
                    var fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > 512 * 1024) fi.Delete();
                    File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ") + line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    /// <summary>Whether we run from an MSIX package (Microsoft Store install).</summary>
    static class AppPackage
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetCurrentPackageFamilyName(ref int length, StringBuilder name);

        /// <summary>Package family name, or null when not packaged (plain exe install).</summary>
        public static readonly string FamilyName = ReadFamilyName();
        public static bool IsPackaged { get { return FamilyName != null; } }

        static string ReadFamilyName()
        {
            try
            {
                int len = 0;
                if (GetCurrentPackageFamilyName(ref len, null) != 122 /* ERROR_INSUFFICIENT_BUFFER */) return null;
                var sb = new StringBuilder(len);
                return GetCurrentPackageFamilyName(ref len, sb) == 0 ? sb.ToString() : null;
            }
            catch { return null; }   // API missing on very old Windows
        }

        /// <summary>Where Explorer actually sees our settings. A packaged app's writes to
        /// %APPDATA% are redirected into the package's LocalCache folder.</summary>
        public static string VisibleSettingsFolder
        {
            get
            {
                if (!IsPackaged) return Settings.Folder;
                string redirected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Packages", FamilyName, "LocalCache", "Roaming", "TrackpadPlus");
                return Directory.Exists(redirected) ? redirected : Settings.Folder;
            }
        }
    }

    /// <summary>Gesture identifiers: "3.up", "3.down", "3.left", "3.right", "3.tap", same for 4.</summary>
    public class Settings
    {
        public static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TrackpadPlus");
        static string FilePath { get { return Path.Combine(Folder, "settings.ini"); } }
        public static bool Exists { get { return File.Exists(FilePath); } }

        public bool GesturesEnabled = true;
        public double SwipeThreshold = 0.16;   // fraction of pad height the fingers must travel
        public int TapMaxMs = 300;
        public int LowBatteryPercent = 20;
        public bool ThreeFingerDrag = false;
        public double DragSpeed = 1.0;    // 1.0 = 100%
        public int DragReleaseMs = 500;   // how long the button stays held after the fingers lift
        public Dictionary<string, string> Gestures = new Dictionary<string, string>();

        public static readonly string[] GestureKeys =
        {
            "3.up", "3.down", "3.left", "3.right", "3.tap",
            "4.up", "4.down", "4.left", "4.right", "4.tap"
        };

        public static Settings Defaults()
        {
            var s = new Settings();
            s.Gestures["3.up"] = "keys:Win+Tab";
            s.Gestures["3.down"] = "keys:Win+D";
            s.Gestures["3.left"] = "keys:Alt+Left";
            s.Gestures["3.right"] = "keys:Alt+Right";
            s.Gestures["3.tap"] = "mouse:Middle";
            s.Gestures["4.up"] = "keys:Win+A";
            s.Gestures["4.down"] = "none";
            s.Gestures["4.left"] = "keys:Ctrl+Win+Right";
            s.Gestures["4.right"] = "keys:Ctrl+Win+Left";
            s.Gestures["4.tap"] = "keys:MediaPlayPause";
            return s;
        }

        public string GetAction(string key)
        {
            string a;
            return Gestures.TryGetValue(key, out a) ? a : "none";
        }

        public static Settings Load()
        {
            var s = Defaults();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (var raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    if (k == "gestures.enabled") s.GesturesEnabled = v == "1";
                    else if (k == "swipe.threshold") double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out s.SwipeThreshold);
                    else if (k == "tap.maxms") int.TryParse(v, out s.TapMaxMs);
                    else if (k == "battery.low") int.TryParse(v, out s.LowBatteryPercent);
                    else if (k == "drag.enabled") s.ThreeFingerDrag = v == "1";
                    else if (k == "drag.release") int.TryParse(v, out s.DragReleaseMs);
                    else if (k == "drag.speed") double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out s.DragSpeed);
                    else if (k.StartsWith("gesture.")) s.Gestures[k.Substring(8)] = v;
                }
            }
            catch (Exception ex) { Log.Write("settings load: " + ex.Message); }
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(Folder);
            var sb = new StringBuilder();
            sb.AppendLine("# TrackpadPlus settings");
            sb.AppendLine("gestures.enabled=" + (GesturesEnabled ? "1" : "0"));
            sb.AppendLine("swipe.threshold=" + SwipeThreshold.ToString("0.###", CultureInfo.InvariantCulture));
            sb.AppendLine("tap.maxms=" + TapMaxMs);
            sb.AppendLine("battery.low=" + LowBatteryPercent);
            sb.AppendLine("drag.enabled=" + (ThreeFingerDrag ? "1" : "0"));
            sb.AppendLine("drag.release=" + DragReleaseMs);
            sb.AppendLine("drag.speed=" + DragSpeed.ToString("0.##", CultureInfo.InvariantCulture));
            foreach (var k in GestureKeys) sb.AppendLine("gesture." + k + "=" + GetAction(k));
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
        }

        // ---- start with Windows (plain exe install only; the Store package uses its StartupTask) ----
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool StartWithWindows
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("TrackpadPlus") != null;
            }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue("TrackpadPlus", "\"" + System.Windows.Forms.Application.ExecutablePath + "\"");
                    else k.DeleteValue("TrackpadPlus", false);
                }
            }
        }
    }
}
