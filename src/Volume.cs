// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class Devices
{
}
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface EnumDev
{
    void m0(); void Default(int flow, int role, out Device dev); void Get([MarshalAs(UnmanagedType.LPWStr)] string id, out Device dev);
}
[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device
{
    void Activate(ref Guid iid, int context, IntPtr param, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    void m1(); void Id([MarshalAs(UnmanagedType.LPWStr)] out string id);
}
[Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Vol
{
    void m0(); void m1(); void m2(); void m3(); void m4(); void Set(float value, ref Guid eventId); void Get(out float v);
    void m7(); void m8(); void m9(); void m10(); void m11(); void Muted(out int mute);
}
static class Endpoint
{
    public static int Volume(int set = -1)
    {
        object enumerator = null;
        Device device = null;
        object vol = null;
        try
        {
            enumerator = new Devices();
            ((EnumDev)enumerator).Default(0, 1, out device);
            string id;
            device.Id(out id);
            int offset = id.LastIndexOf('{');
            if (offset < 0)
                return -1;
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\" + id.Substring(offset) + @"\Properties"))
            {
                if (k == null || !string.Equals(k.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6") as string, "vivo TWS 4 Hi-Fi", StringComparison.OrdinalIgnoreCase))
                    return -1;
            }
            Guid g = typeof(Vol).GUID;
            device.Activate(ref g, 23, IntPtr.Zero, out vol);
            var v = (Vol)vol;
            if (set >= 0 && set <= 100)
            {
                var context = Guid.Empty;
                v.Set(set / 100f, ref context);
            }
            float level;
            v.Get(out level);
            return (int)Math.Round(level * 100);
        }
        catch { return -1; }
        finally { foreach (object o in new object[] { vol, device, enumerator }) if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
    }
}
