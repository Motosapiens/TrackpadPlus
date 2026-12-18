using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrackpadPlus
{
    /// <summary>One finger in a frame. X/Y are normalized 0..1 (left/top = 0).</summary>
    public struct Contact
    {
        public int Id;
        public double X;
        public double Y;
    }

    public class TouchFrame
    {
        public List<Contact> Contacts = new List<Contact>();
        public bool ButtonDown;
        public IntPtr Device;
        public string DeviceName;
        public DateTime Time;
    }

    /// <summary>
    /// Reads Windows Precision Touchpad reports (HID digitizer page 0x0D, usage 0x05) through Raw Input.
    /// Works for any precision touchpad, including the Magic Trackpad with a PTP driver.
    /// </summary>
    public class TouchReader : NativeWindow, IDisposable
    {
        const ushort PAGE_GENERIC = 0x01, PAGE_DIGITIZER = 0x0D, PAGE_BUTTON = 0x09;
        const ushort USAGE_X = 0x30, USAGE_Y = 0x31;
        const ushort USAGE_TIP = 0x42, USAGE_CONTACT_ID = 0x51, USAGE_CONTACT_COUNT = 0x54;

        class Slot
        {
            public ushort Link;
            public int MinX, MaxX, MinY, MaxY;
        }

        class DeviceInfo
        {
            public IntPtr Handle;
            public string Name;
            public IntPtr Preparsed;      // HGlobal, freed on dispose
            public List<Slot> Slots = new List<Slot>();
            public bool HasContactCount;
            public ushort ContactCountLink;
            public bool Usable;
            public double Aspect = 1.5;   // width / height
            // hybrid reporting: contacts may arrive over several reports
            public int Expected;
            public TouchFrame Pending;
        }

        readonly Dictionary<IntPtr, DeviceInfo> devices = new Dictionary<IntPtr, DeviceInfo>();
        byte[] buffer = new byte[4096];

        public event Action<TouchFrame> FrameReceived;

        /// <summary>Width/height of the last touchpad that sent data.</summary>
        public double LastAspect = 1.5;
        public int ReportCount;

        public TouchReader()
        {
            CreateHandle(new CreateParams { Caption = "TrackpadPlus.RawInput" });
            var rid = new Native.RAWINPUTDEVICE[1];
            rid[0].usUsagePage = PAGE_DIGITIZER;
            rid[0].usUsage = 0x05; // touch pad
            rid[0].dwFlags = Native.RIDEV_INPUTSINK | Native.RIDEV_DEVNOTIFY;
            rid[0].hwndTarget = Handle;
            if (!Native.RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE))))
                throw new InvalidOperationException("RegisterRawInputDevices failed: " + Marshal.GetLastWin32Error());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_INPUT)
            {
                try { HandleInput(m.LParam); }
                catch (Exception ex) { Log.Write("input error: " + ex); }
            }
            else if (m.Msg == Native.WM_INPUT_DEVICE_CHANGE)
            {
                // device removed (wParam 2): forget it so it is re-read when it returns
                if ((int)m.WParam == 2) Forget(m.LParam);
            }
            base.WndProc(ref m);
        }

        void HandleInput(IntPtr hRaw)
        {
            uint headerSize = (uint)Marshal.SizeOf(typeof(Native.RAWINPUTHEADER));
            uint size = 0;
            Native.GetRawInputData(hRaw, Native.RID_INPUT, IntPtr.Zero, ref size, headerSize);
            if (size == 0) return;
            IntPtr mem = Marshal.AllocHGlobal((int)size);
            try
            {
                if (Native.GetRawInputData(hRaw, Native.RID_INPUT, mem, ref size, headerSize) != size) return;
                var header = (Native.RAWINPUTHEADER)Marshal.PtrToStructure(mem, typeof(Native.RAWINPUTHEADER));
                if (header.dwType != Native.RIM_TYPEHID) return;
                int sizeHid = Marshal.ReadInt32(mem, (int)headerSize);
                int count = Marshal.ReadInt32(mem, (int)headerSize + 4);
                if (sizeHid <= 0 || count <= 0) return;
                var dev = GetDevice(header.hDevice);
                if (dev == null || !dev.Usable) return;
                if (buffer.Length < sizeHid) buffer = new byte[sizeHid];
                for (int i = 0; i < count; i++)
                {
                    Marshal.Copy(IntPtr.Add(mem, (int)headerSize + 8 + i * sizeHid), buffer, 0, sizeHid);
                    ParseReport(dev, buffer, (uint)sizeHid);
                }
            }
            finally { Marshal.FreeHGlobal(mem); }
        }

        void ParseReport(DeviceInfo dev, byte[] report, uint len)
        {
            ReportCount++;
            IntPtr pp = dev.Preparsed;
            int contactCount = -1;
            if (dev.HasContactCount)
            {
                uint v;
                if (Native.HidP_GetUsageValue(Native.HidP_Input, PAGE_DIGITIZER, dev.ContactCountLink, USAGE_CONTACT_COUNT,
                    out v, pp, report, len) == Native.HIDP_STATUS_SUCCESS)
                    contactCount = (int)v;
            }

            // A report with a non-zero contact count starts a new frame (hybrid mode support).
            if (dev.Pending == null || contactCount > 0)
            {
                dev.Pending = new TouchFrame { Device = dev.Handle, DeviceName = dev.Name };
                dev.Expected = contactCount < 0 ? dev.Slots.Count : contactCount;
            }
            var frame = dev.Pending;

            // physical click: button page usage 1 in the top-level collection
            ushort[] usages = new ushort[16];
            uint n = (uint)usages.Length;
            if (Native.HidP_GetUsages(Native.HidP_Input, PAGE_BUTTON, 0, usages, ref n, pp, report, len) == Native.HIDP_STATUS_SUCCESS)
            {
                for (int i = 0; i < n; i++) if (usages[i] == 1) frame.ButtonDown = true;
            }

            // In hybrid mode the first report carries the total count and later reports carry the rest,
            // so read only as many entries as are still expected; unused slots are padding.
            int toRead = Math.Min(dev.Slots.Count, Math.Max(0, dev.Expected));
            for (int s = 0; s < toRead; s++)
            {
                var slot = dev.Slots[s];
                n = (uint)usages.Length;
                bool tip = false;
                if (Native.HidP_GetUsages(Native.HidP_Input, PAGE_DIGITIZER, slot.Link, usages, ref n, pp, report, len) == Native.HIDP_STATUS_SUCCESS)
                    for (int i = 0; i < n; i++) if (usages[i] == USAGE_TIP) tip = true;
                if (!tip) continue;
                uint x, y, id;
                if (Native.HidP_GetUsageValue(Native.HidP_Input, PAGE_GENERIC, slot.Link, USAGE_X, out x, pp, report, len) != Native.HIDP_STATUS_SUCCESS) continue;
                if (Native.HidP_GetUsageValue(Native.HidP_Input, PAGE_GENERIC, slot.Link, USAGE_Y, out y, pp, report, len) != Native.HIDP_STATUS_SUCCESS) continue;
                if (Native.HidP_GetUsageValue(Native.HidP_Input, PAGE_DIGITIZER, slot.Link, USAGE_CONTACT_ID, out id, pp, report, len) != Native.HIDP_STATUS_SUCCESS) id = slot.Link;
                var c = new Contact
                {
                    Id = (int)id,
                    X = Clamp01(((double)x - slot.MinX) / Math.Max(1, slot.MaxX - slot.MinX)),
                    Y = Clamp01(((double)y - slot.MinY) / Math.Max(1, slot.MaxY - slot.MinY))
                };
                frame.Contacts.Add(c);
            }

            // emit when complete
            dev.Expected -= toRead;
            if (dev.Expected <= 0)
            {
                dev.Pending = null;
                frame.Time = DateTime.UtcNow;
                LastAspect = dev.Aspect;
                var h = FrameReceived;
                if (h != null) h(frame);
            }
        }

        static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }

        DeviceInfo GetDevice(IntPtr h)
        {
            DeviceInfo dev;
            if (devices.TryGetValue(h, out dev)) return dev;
            dev = new DeviceInfo { Handle = h };
            devices[h] = dev;

            uint size = 0;
            Native.GetRawInputDeviceInfo(h, Native.RIDI_DEVICENAME, IntPtr.Zero, ref size);
            if (size > 0)
            {
                IntPtr nameMem = Marshal.AllocHGlobal((int)size * 2);
                try
                {
                    if (Native.GetRawInputDeviceInfo(h, Native.RIDI_DEVICENAME, nameMem, ref size) > 0)
                        dev.Name = Marshal.PtrToStringUni(nameMem);
                }
                finally { Marshal.FreeHGlobal(nameMem); }
            }

            size = 0;
            Native.GetRawInputDeviceInfo(h, Native.RIDI_PREPARSEDDATA, IntPtr.Zero, ref size);
            if (size == 0) return dev;
            dev.Preparsed = Marshal.AllocHGlobal((int)size);
            if (Native.GetRawInputDeviceInfo(h, Native.RIDI_PREPARSEDDATA, dev.Preparsed, ref size) == unchecked((uint)-1)) return dev;

            var caps = new Native.HIDP_CAPS();
            if (Native.HidP_GetCaps(dev.Preparsed, ref caps) != Native.HIDP_STATUS_SUCCESS) return dev;
            ushort nv = caps.NumberInputValueCaps;
            var vc = new byte[nv * Native.VALUE_CAPS_SIZE];
            if (Native.HidP_GetValueCaps(Native.HidP_Input, vc, ref nv, dev.Preparsed) != Native.HIDP_STATUS_SUCCESS) return dev;

            var xs = new Dictionary<ushort, int[]>();   // link -> min,max,physMax
            var ys = new Dictionary<ushort, int[]>();
            for (int i = 0; i < nv; i++)
            {
                int o = i * Native.VALUE_CAPS_SIZE;
                ushort page = BitConverter.ToUInt16(vc, o);
                ushort link = BitConverter.ToUInt16(vc, o + 6);
                bool isRange = vc[o + 12] != 0;
                int lmin = BitConverter.ToInt32(vc, o + 40), lmax = BitConverter.ToInt32(vc, o + 44);
                int pmax = BitConverter.ToInt32(vc, o + 52);
                ushort usageMin = BitConverter.ToUInt16(vc, o + 56);
                ushort usageMax = isRange ? BitConverter.ToUInt16(vc, o + 58) : usageMin;
                for (int u = usageMin; u <= usageMax; u++)
                {
                    if (page == PAGE_GENERIC && u == USAGE_X) xs[link] = new[] { lmin, lmax, pmax };
                    else if (page == PAGE_GENERIC && u == USAGE_Y) ys[link] = new[] { lmin, lmax, pmax };
                    else if (page == PAGE_DIGITIZER && u == USAGE_CONTACT_COUNT) { dev.HasContactCount = true; dev.ContactCountLink = link; }
                }
            }
            var links = new List<ushort>(xs.Keys);
            links.Sort();
            foreach (var link in links)
            {
                if (!ys.ContainsKey(link)) continue;
                int[] x = xs[link], y = ys[link];
                dev.Slots.Add(new Slot { Link = link, MinX = x[0], MaxX = x[1], MinY = y[0], MaxY = y[1] });
                if (dev.Slots.Count == 1)
                {
                    double w = x[2] > 0 ? x[2] : x[1] - x[0];
                    double hgt = y[2] > 0 ? y[2] : y[1] - y[0];
                    if (w > 0 && hgt > 0) dev.Aspect = w / hgt;
                }
            }
            dev.Usable = dev.Slots.Count > 0;
            Log.Write(string.Format("touchpad {0}: slots={1} contactCount={2} aspect={3:0.00}",
                dev.Name, dev.Slots.Count, dev.HasContactCount, dev.Aspect));
            return dev;
        }

        void Forget(IntPtr h)
        {
            DeviceInfo dev;
            if (!devices.TryGetValue(h, out dev)) return;
            devices.Remove(h);
            if (dev.Preparsed != IntPtr.Zero) Marshal.FreeHGlobal(dev.Preparsed);
        }

        public void Dispose()
        {
            foreach (var h in new List<IntPtr>(devices.Keys)) Forget(h);
            DestroyHandle();
        }
    }
}
