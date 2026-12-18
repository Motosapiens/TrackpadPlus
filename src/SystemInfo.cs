using System;
using System.Runtime.InteropServices;
using System.Text;

namespace TrackpadPlus
{
    /// <summary>Reads the Bluetooth battery level Windows stores for the trackpad (DEVPKEY_Bluetooth_Battery).</summary>
    public static class Battery
    {
        static Native.DEVPROPKEY Key = new Native.DEVPROPKEY
        {
            fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"),
            pid = 2
        };

        /// <summary>Returns battery percent, or -1 if no Apple trackpad battery is reported.</summary>
        public static int Read(out string deviceId)
        {
            deviceId = null;
            IntPtr set = Native.SetupDiGetClassDevs(IntPtr.Zero, null, IntPtr.Zero, Native.DIGCF_PRESENT | Native.DIGCF_ALLCLASSES);
            if (set == new IntPtr(-1)) return -1;
            try
            {
                var data = new Native.SP_DEVINFO_DATA();
                data.cbSize = (uint)Marshal.SizeOf(typeof(Native.SP_DEVINFO_DATA));
                var sb = new StringBuilder(512);
                var buf = new byte[16];
                for (uint i = 0; Native.SetupDiEnumDeviceInfo(set, i, ref data); i++)
                {
                    int req;
                    if (!Native.SetupDiGetDeviceInstanceId(set, ref data, sb, sb.Capacity, out req)) continue;
                    string id = sb.ToString().ToUpperInvariant();
                    // Apple Bluetooth vendor id 0x004C, Apple USB vendor id 0x05AC
                    if (id.IndexOf("VID&0001004C", StringComparison.Ordinal) < 0 && id.IndexOf("VID_05AC", StringComparison.Ordinal) < 0) continue;
                    uint type, got;
                    if (Native.SetupDiGetDeviceProperty(set, ref data, ref Key, out type, buf, (uint)buf.Length, out got, 0) && got >= 1)
                    {
                        deviceId = id;
                        return buf[0];
                    }
                }
            }
            finally { Native.SetupDiDestroyDeviceInfoList(set); }
            return -1;
        }
    }

    /// <summary>
    /// Windows 11 touchpad settings through SPI_GET/SETTOUCHPADPARAMETERS (same values as Settings > Touchpad).
    /// Layout of TOUCHPAD_PARAMETERS v1 (44 bytes): see winuser.h.
    /// </summary>
    public class TouchpadParams
    {
        byte[] raw = new byte[44];
        public bool Available;

        public static TouchpadParams Read()
        {
            var p = new TouchpadParams();
            BitConverter.GetBytes(1u).CopyTo(p.raw, 0); // versionNumber
            p.Available = Native.SystemParametersInfo(Native.SPI_GETTOUCHPADPARAMETERS, (uint)p.raw.Length, p.raw, 0);
            return p;
        }

        public bool Write()
        {
            return Native.SystemParametersInfo(Native.SPI_SETTOUCHPADPARAMETERS, (uint)raw.Length, raw,
                Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
        }

        uint Bits2 { get { return BitConverter.ToUInt32(raw, 16); } set { BitConverter.GetBytes(value).CopyTo(raw, 16); } }
        bool Bit(int i) { return (Bits2 & (1u << i)) != 0; }
        void SetBit(int i, bool v) { Bits2 = v ? (Bits2 | (1u << i)) : (Bits2 & ~(1u << i)); }

        public bool TouchpadPresent { get { return (BitConverter.ToUInt32(raw, 12) & 1u) != 0; } }
        public bool TapEnabled { get { return Bit(2); } set { SetBit(2, value); } }
        public bool TwoFingerTapEnabled { get { return Bit(4); } set { SetBit(4, value); } }
        public bool PanEnabled { get { return Bit(7); } set { SetBit(7, value); } }
        public bool ZoomEnabled { get { return Bit(8); } set { SetBit(8, value); } }
        public bool ScrollReversed { get { return Bit(9); } set { SetBit(9, value); } }
        /// <summary>0..20</summary>
        public int CursorSpeed
        {
            get { return (int)BitConverter.ToUInt32(raw, 24); }
            set { BitConverter.GetBytes((uint)Math.Max(0, Math.Min(20, value))).CopyTo(raw, 24); }
        }
    }

    public static class PointerSettings
    {
        public static int ScrollLines
        {
            get { uint v = 3; Native.SystemParametersInfo(Native.SPI_GETWHEELSCROLLLINES, 0, ref v, 0); return (int)v; }
            set
            {
                Native.SystemParametersInfo(Native.SPI_SETWHEELSCROLLLINES, (uint)value, IntPtr.Zero,
                    Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
            }
        }
    }
}
