using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrackpadPlus
{
    /// <summary>
    /// Action strings:
    ///   none
    ///   keys:Ctrl+Win+Right      (any System.Windows.Forms.Keys names, plus Ctrl/Alt/Shift/Win)
    ///   mouse:Left|Right|Middle
    ///   run:notepad.exe [args]   (also URLs or ms-settings: links)
    /// </summary>
    public static class Actions
    {
        public class Preset
        {
            public string Label, Action;
            public Preset(string label, string action) { Label = label; Action = action; }
            public override string ToString() { return Label; }
        }

        public static readonly Preset[] Presets =
        {
            new Preset("ไม่ทำอะไร", "none"),
            new Preset("Task View (Win+Tab)", "keys:Win+Tab"),
            new Preset("แสดงเดสก์ท็อป (Win+D)", "keys:Win+D"),
            new Preset("เดสก์ท็อปเสมือนถัดไป", "keys:Ctrl+Win+Right"),
            new Preset("เดสก์ท็อปเสมือนก่อนหน้า", "keys:Ctrl+Win+Left"),
            new Preset("สลับแอป (Alt+Tab)", "keys:Alt+Tab"),
            new Preset("ย้อนกลับ (Alt+Left)", "keys:Alt+Left"),
            new Preset("ไปข้างหน้า (Alt+Right)", "keys:Alt+Right"),
            new Preset("แท็บถัดไป (Ctrl+Tab)", "keys:Ctrl+Tab"),
            new Preset("แท็บก่อนหน้า (Ctrl+Shift+Tab)", "keys:Ctrl+Shift+Tab"),
            new Preset("ปิดแท็บ (Ctrl+W)", "keys:Ctrl+W"),
            new Preset("เปิดแท็บที่ปิดไป (Ctrl+Shift+T)", "keys:Ctrl+Shift+T"),
            new Preset("ค้นหา (Win+S)", "keys:Win+S"),
            new Preset("Quick Settings (Win+A)", "keys:Win+A"),
            new Preset("การแจ้งเตือน (Win+N)", "keys:Win+N"),
            new Preset("จับภาพหน้าจอ (Win+Shift+S)", "keys:Win+Shift+S"),
            new Preset("เล่น/หยุดเพลง", "keys:MediaPlayPause"),
            new Preset("เพลงถัดไป", "keys:MediaNextTrack"),
            new Preset("เพลงก่อนหน้า", "keys:MediaPreviousTrack"),
            new Preset("เพิ่มเสียง", "keys:VolumeUp"),
            new Preset("ลดเสียง", "keys:VolumeDown"),
            new Preset("ปิดเสียง", "keys:VolumeMute"),
            new Preset("คลิกกลาง", "mouse:Middle"),
            new Preset("คลิกขวา", "mouse:Right"),
            new Preset("เปิด File Explorer", "run:explorer.exe"),
        };

        public static string LabelFor(string action)
        {
            foreach (var p in Presets) if (string.Equals(p.Action, action, StringComparison.OrdinalIgnoreCase)) return p.Label;
            return action;
        }

        public static string ActionFor(string labelOrAction)
        {
            var t = (labelOrAction ?? "").Trim();
            foreach (var p in Presets) if (p.Label == t) return p.Action;
            if (t.Length == 0) return "none";
            return t;
        }

        /// <summary>Returns null if valid, else an error message.</summary>
        public static string Validate(string action)
        {
            if (action == "none") return null;
            if (action.StartsWith("keys:", StringComparison.OrdinalIgnoreCase))
            {
                string bad;
                return ParseKeys(action.Substring(5), out bad) == null ? "ไม่รู้จักปุ่ม: " + bad : null;
            }
            if (action.StartsWith("mouse:", StringComparison.OrdinalIgnoreCase))
            {
                var b = action.Substring(6).Trim().ToLowerInvariant();
                return (b == "left" || b == "right" || b == "middle") ? null : "mouse: ต้องเป็น Left, Right หรือ Middle";
            }
            if (action.StartsWith("run:", StringComparison.OrdinalIgnoreCase))
                return action.Length > 4 ? null : "run: ต้องมีคำสั่งตามหลัง";
            return "ต้องขึ้นต้นด้วย keys:, mouse:, run: หรือเลือกจากรายการ";
        }

        public static void Execute(string action)
        {
            if (string.IsNullOrEmpty(action) || action == "none") return;
            try
            {
                if (action.StartsWith("keys:", StringComparison.OrdinalIgnoreCase)) SendKeys(action.Substring(5));
                else if (action.StartsWith("mouse:", StringComparison.OrdinalIgnoreCase)) Click(action.Substring(6).Trim());
                else if (action.StartsWith("run:", StringComparison.OrdinalIgnoreCase)) Run(action.Substring(4).Trim());
            }
            catch (Exception ex) { Log.Write("action '" + action + "' failed: " + ex.Message); }
        }

        static void Run(string cmd)
        {
            string file = cmd, args = "";
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                if (end > 0) { file = cmd.Substring(1, end - 1); args = cmd.Substring(end + 1).Trim(); }
            }
            else
            {
                int sp = cmd.IndexOf(' ');
                if (sp > 0 && !cmd.Contains("://")) { file = cmd.Substring(0, sp); args = cmd.Substring(sp + 1); }
            }
            Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
        }

        static void Click(string button)
        {
            uint down, up;
            switch (button.ToLowerInvariant())
            {
                case "left": down = Native.MOUSEEVENTF_LEFTDOWN; up = Native.MOUSEEVENTF_LEFTUP; break;
                case "right": down = Native.MOUSEEVENTF_RIGHTDOWN; up = Native.MOUSEEVENTF_RIGHTUP; break;
                default: down = Native.MOUSEEVENTF_MIDDLEDOWN; up = Native.MOUSEEVENTF_MIDDLEUP; break;
            }
            var inputs = new Native.INPUT[2];
            inputs[0].type = Native.INPUT_MOUSE; inputs[0].mi_dwFlags = down;
            inputs[1].type = Native.INPUT_MOUSE; inputs[1].mi_dwFlags = up;
            Native.SendInput(2, inputs, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        /// <summary>Presses or releases the left mouse button (used by three finger drag).</summary>
        public static void MouseButton(bool down)
        {
            var inputs = new Native.INPUT[1];
            inputs[0].type = Native.INPUT_MOUSE;
            inputs[0].mi_dwFlags = down ? Native.MOUSEEVENTF_LEFTDOWN : Native.MOUSEEVENTF_LEFTUP;
            Native.SendInput(1, inputs, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        public static void MoveRelative(int dx, int dy)
        {
            var inputs = new Native.INPUT[1];
            inputs[0].type = Native.INPUT_MOUSE;
            inputs[0].mi_dx = dx; inputs[0].mi_dy = dy;
            inputs[0].mi_dwFlags = Native.MOUSEEVENTF_MOVE;
            Native.SendInput(1, inputs, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        static readonly Dictionary<string, Keys> Aliases = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase)
        {
            { "Ctrl", Keys.LControlKey }, { "Control", Keys.LControlKey },
            { "Alt", Keys.LMenu }, { "Shift", Keys.LShiftKey },
            { "Win", Keys.LWin }, { "Windows", Keys.LWin },
            { "Esc", Keys.Escape }, { "Del", Keys.Delete }, { "Ins", Keys.Insert },
            { "PgUp", Keys.PageUp }, { "PgDn", Keys.PageDown },
            { "Plus", Keys.Oemplus }, { "Minus", Keys.OemMinus },
            { "PlayPause", Keys.MediaPlayPause }, { "Next", Keys.MediaNextTrack }, { "Prev", Keys.MediaPreviousTrack },
            { "Backspace", Keys.Back }, { "PrintScreen", Keys.PrintScreen },
        };

        static readonly HashSet<Keys> Extended = new HashSet<Keys>
        {
            Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown,
            Keys.Insert, Keys.Delete, Keys.LWin, Keys.RWin, Keys.Apps, Keys.RControlKey, Keys.RMenu,
            Keys.Divide, Keys.NumLock, Keys.PrintScreen,
            Keys.MediaPlayPause, Keys.MediaNextTrack, Keys.MediaPreviousTrack, Keys.MediaStop,
            Keys.VolumeUp, Keys.VolumeDown, Keys.VolumeMute,
            Keys.BrowserBack, Keys.BrowserForward, Keys.BrowserHome, Keys.BrowserRefresh, Keys.BrowserSearch
        };

        static List<Keys> ParseKeys(string combo, out string bad)
        {
            bad = null;
            var list = new List<Keys>();
            foreach (var part in combo.Split('+'))
            {
                var p = part.Trim();
                if (p.Length == 0) continue;
                Keys k;
                if (Aliases.TryGetValue(p, out k)) { list.Add(k); continue; }
                if (p.Length == 1 && char.IsDigit(p[0])) { list.Add(Keys.D0 + (p[0] - '0')); continue; }
                if (Enum.TryParse(p, true, out k) && (int)k > 0 && (int)k < 256) { list.Add(k); continue; }
                bad = p;
                return null;
            }
            if (list.Count == 0) { bad = "(ว่าง)"; return null; }
            return list;
        }

        static void SendKeys(string combo)
        {
            string bad;
            var keys = ParseKeys(combo, out bad);
            if (keys == null) { Log.Write("bad key combo: " + combo); return; }
            var inputs = new List<Native.INPUT>();
            foreach (var k in keys) inputs.Add(Key(k, false));
            for (int i = keys.Count - 1; i >= 0; i--) inputs.Add(Key(keys[i], true));
            Native.SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(Native.INPUT)));
        }

        static Native.INPUT Key(Keys k, bool up)
        {
            var i = new Native.INPUT();
            i.type = Native.INPUT_KEYBOARD;
            i.ki_wVk = (ushort)k;
            i.ki_wScan = (ushort)Native.MapVirtualKey((uint)k, 0);
            i.ki_dwFlags = (up ? Native.KEYEVENTF_KEYUP : 0) | (Extended.Contains(k) ? Native.KEYEVENTF_EXTENDEDKEY : 0);
            return i;
        }
    }
}
