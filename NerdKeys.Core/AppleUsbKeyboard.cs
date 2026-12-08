using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace NerdKeys.Core;

/// <summary>
/// Diz se um Magic Keyboard está ligado no cabo USB agora. Funciona também com o
/// "cabo só carrega" ligado: o Windows não instala o aparelho, mas ele continua
/// aparecendo na lista de dispositivos presentes (com aviso de política).
/// </summary>
public static class AppleUsbKeyboard
{
    /// <summary>true se algum Magic Keyboard (USB\VID_05AC&amp;PID_...) está no cabo.</summary>
    public static bool IsPlugged()
    {
        try
        {
            IntPtr set = SetupDiGetClassDevsW(IntPtr.Zero, "USB", IntPtr.Zero, DIGCF_PRESENT | DIGCF_ALLCLASSES);
            if (set == IntPtr.Zero || set == new IntPtr(-1)) return false;
            try
            {
                var data = new SP_DEVINFO_DATA { cbSize = Marshal.SizeOf<SP_DEVINFO_DATA>() };
                var sb = new StringBuilder(512);
                for (int i = 0; SetupDiEnumDeviceInfo(set, i, ref data); i++)
                {
                    sb.Clear();
                    if (!SetupDiGetDeviceInstanceIdW(set, ref data, sb, sb.Capacity, out _)) continue;
                    if (MatchesAppleKeyboard(sb.ToString())) return true;
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }
        catch { /* sem SetupAPI: trata como desconectado */ }
        return false;
    }

    /// <summary>true para IDs de instância de Magic Keyboard USB (ex.: USB\VID_05AC&amp;PID_029C\...).</summary>
    public static bool MatchesAppleKeyboard(string instanceId)
        => CableChargeOnly.UsbIds.Any(id => instanceId.StartsWith(id, StringComparison.OrdinalIgnoreCase));

    private const int DIGCF_PRESENT = 0x2, DIGCF_ALLCLASSES = 0x4;

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA { public int cbSize; public Guid ClassGuid; public int DevInst; public IntPtr Reserved; }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevsW(IntPtr classGuid, string enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(IntPtr set, int index, ref SP_DEVINFO_DATA data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInstanceIdW(IntPtr set, ref SP_DEVINFO_DATA data, StringBuilder id, int size, out int required);
    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
}
