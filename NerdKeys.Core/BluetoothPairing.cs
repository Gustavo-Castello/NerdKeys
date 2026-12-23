using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace NerdKeys.Core;

/// <summary>Teclado Bluetooth achado na busca.</summary>
/// <param name="Address">Endereço Bluetooth (48 bits).</param>
/// <param name="Name">Nome anunciado (ex.: "Magic Keyboard").</param>
/// <param name="Paired">Já pareado (autenticado) com este PC.</param>
/// <param name="Connected">Conectado agora.</param>
public sealed record BluetoothKeyboard(ulong Address, string Name, bool Paired, bool Connected)
{
    /// <summary>Nome com cara de teclado Apple (o usuário pode ter renomeado).</summary>
    public bool LooksApple =>
        Name.Contains("Magic Keyboard", StringComparison.OrdinalIgnoreCase) ||
        Name.Contains("Apple", StringComparison.OrdinalIgnoreCase);

    public string AddressText => BluetoothPairing.FormatAddress(Address);

    public override string ToString() => $"{Name} ({AddressText})";
}

/// <summary>Resultado do pareamento.</summary>
public enum PairResult { Paired, Cancelled, Failed, NoRadio }

/// <summary>
/// Pareamento do teclado pelo Bluetooth com as APIs públicas do Windows (bthprops.cpl),
/// sem passar pela tela de Configurações. Busca teclados visíveis (o Magic Keyboard fica
/// visível por alguns minutos depois de ser desligado e ligado), pareia, responde à
/// confirmação do Windows e liga o serviço de teclado (HID).
///
/// O "pareamento pelo cabo" do Mac usa um protocolo da Apple que não é público; aqui o cabo
/// só serve de gatilho para abrir o assistente.
/// </summary>
public static class BluetoothPairing
{
    // ---------- Busca ----------

    /// <summary>
    /// Procura teclados Bluetooth por perto. Bloqueia por ~1,28 s × <paramref name="timeoutMultiplier"/>.
    /// Devolve os teclados ainda não pareados e também os já pareados (para saber o estado).
    /// </summary>
    public static List<BluetoothKeyboard> Discover(byte timeoutMultiplier = 5, bool issueInquiry = true)
    {
        var found = new Dictionary<ulong, BluetoothKeyboard>();
        if (!HasRadio()) return new List<BluetoothKeyboard>();

        var search = new BLUETOOTH_DEVICE_SEARCH_PARAMS
        {
            dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
            fReturnAuthenticated = 1,
            fReturnRemembered = 1,
            fReturnUnknown = 1,
            fReturnConnected = 1,
            fIssueInquiry = issueInquiry ? 1 : 0,
            cTimeoutMultiplier = Math.Clamp(timeoutMultiplier, (byte)1, (byte)48),
            hRadio = IntPtr.Zero,
        };
        var info = NewDeviceInfo();

        IntPtr find = BluetoothFindFirstDevice(ref search, ref info);
        if (find == IntPtr.Zero) return new List<BluetoothKeyboard>();
        try
        {
            do
            {
                if (IsKeyboardClass(info.ulClassofDevice) || (info.szName ?? "").Contains("Keyboard", StringComparison.OrdinalIgnoreCase))
                {
                    found[info.Address] = new BluetoothKeyboard(info.Address,
                        string.IsNullOrWhiteSpace(info.szName) ? FormatAddress(info.Address) : info.szName,
                        info.fAuthenticated != 0, info.fConnected != 0);
                }
                info = NewDeviceInfo();
            } while (BluetoothFindNextDevice(find, ref info));
        }
        finally { BluetoothFindDeviceClose(find); }

        return found.Values.ToList();
    }

    /// <summary>
    /// Escolhe o teclado a parear: não pareado, com nome Apple de preferência. null se não há
    /// nenhum candidato óbvio (aí a interface mostra a lista).
    /// </summary>
    public static BluetoothKeyboard? PickCandidate(IEnumerable<BluetoothKeyboard> found)
    {
        var unpaired = found.Where(k => !k.Paired).ToList();
        var apple = unpaired.Where(k => k.LooksApple).ToList();
        if (apple.Count == 1) return apple[0];
        if (apple.Count == 0 && unpaired.Count == 1) return unpaired[0];
        return null;
    }

    /// <summary>true quando há um adaptador Bluetooth ligado.</summary>
    public static bool HasRadio()
    {
        IntPtr radio = OpenRadio();
        if (radio == IntPtr.Zero) return false;
        CloseHandle(radio);
        return true;
    }

    /// <summary>
    /// true quando algum Magic Keyboard (VID Apple 0x004C) já está pareado pelo Bluetooth neste PC.
    /// Leitura do registro, sem rádio.
    /// </summary>
    public static bool HasPairedAppleKeyboard()
    {
        try
        {
            using var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices");
            if (root == null) return false;
            foreach (var mac in root.GetSubKeyNames())
            {
                using var dev = root.OpenSubKey(mac);
                if (dev?.GetValue("VID") is int vid && vid == 0x004C &&
                    dev.GetValue("PID") is int pid && AppleKeyboardPids.Contains(pid))
                    return true;
            }
        }
        catch { /* sem acesso: trata como não pareado */ }
        return false;
    }

    /// <summary>PIDs de Magic Keyboard tratados pelo app (iguais no USB e no Bluetooth).</summary>
    /// <remarks>Os mesmos IDs estão em patch-fn-lock.ps1 e cable-charge-only.ps1: mude os três juntos.</remarks>
    public static readonly int[] AppleKeyboardPids =
    {
        0x0267, // Magic Keyboard (2015)
        0x026C, // Magic Keyboard com teclado numérico (2017)
        0x029C, // Magic Keyboard (2021)
        0x029A, // Magic Keyboard com Touch ID (2021)
        0x029F, // Magic Keyboard com Touch ID e teclado numérico (2021)
        0x0320, // Magic Keyboard USB-C (2024)
        0x0321, // Magic Keyboard USB-C com Touch ID (2024)
        0x0322, // Magic Keyboard USB-C com Touch ID e teclado numérico (2024)
    };

    /// <summary>true se o PID é de um Magic Keyboard conhecido.</summary>
    public static bool IsAppleKeyboardPid(int pid) => Array.IndexOf(AppleKeyboardPids, pid) >= 0;

    // ---------- Pareamento ----------

    /// <summary>
    /// Pareia o teclado. Bloqueante (chame fora da thread de UI). Se o Windows pedir um código
    /// para digitar no teclado, <paramref name="showPasskey"/> é chamado com ele (6 dígitos;
    /// o usuário digita no teclado e aperta Enter).
    /// </summary>
    public static PairResult Pair(ulong address, Action<string>? showPasskey, out int error)
    {
        error = 0;
        IntPtr radio = OpenRadio();
        if (radio == IntPtr.Zero) return PairResult.NoRadio;
        try { return PairWithRadio(radio, address, showPasskey, out error); }
        finally { CloseHandle(radio); }
    }

    /// <summary>Abre o primeiro adaptador Bluetooth (feche com CloseHandle). IntPtr.Zero se não há.</summary>
    private static IntPtr OpenRadio()
    {
        try
        {
            var p = new BLUETOOTH_FIND_RADIO_PARAMS { dwSize = (uint)Marshal.SizeOf<BLUETOOTH_FIND_RADIO_PARAMS>() };
            IntPtr find = BluetoothFindFirstRadio(ref p, out IntPtr radio);
            if (find == IntPtr.Zero) return IntPtr.Zero;
            BluetoothFindRadioClose(find);
            return radio;
        }
        catch (DllNotFoundException) { return IntPtr.Zero; }
        catch (EntryPointNotFoundException) { return IntPtr.Zero; }
    }

    private static PairResult PairWithRadio(IntPtr radio, ulong address, Action<string>? showPasskey, out int error)
    {
        var info = NewDeviceInfo();
        info.Address = address;
        error = BluetoothGetDeviceInfo(radio, ref info);
        if (error != 0) { info = NewDeviceInfo(); info.Address = address; }

        // Pareamento antigo quebrado (o teclado foi pareado com outro aparelho): o Windows
        // acha que está pareado mas o teclado não aceita mais. Apaga e pareia de novo.
        if (info.fAuthenticated != 0 && info.fConnected == 0)
        {
            ulong a = address;
            BluetoothRemoveDevice(ref a);
            Thread.Sleep(500);
            info = NewDeviceInfo();
            info.Address = address;
            BluetoothGetDeviceInfo(radio, ref info);
        }

        var state = new CallbackState(showPasskey);
        PFN_AUTHENTICATION_CALLBACK_EX cb = state.OnAuth;
        IntPtr reg = IntPtr.Zero;
        try
        {
            error = BluetoothRegisterForAuthenticationEx(ref info, out reg, cb, IntPtr.Zero);
            if (error != 0) reg = IntPtr.Zero;   // segue mesmo assim: o Windows pode mostrar o próprio aviso

            error = BluetoothAuthenticateDeviceEx(IntPtr.Zero, radio, ref info, IntPtr.Zero,
                MITMProtectionNotRequiredGeneralBonding);
        }
        finally
        {
            if (reg != IntPtr.Zero) BluetoothUnregisterAuthentication(reg);
            GC.KeepAlive(cb);
        }

        if (error == ERROR_CANCELLED) return PairResult.Cancelled;
        if (error != 0 && error != ERROR_NO_MORE_ITEMS /* já pareado */) return PairResult.Failed;

        // Liga o serviço de teclado (HID). Em geral o Windows já liga sozinho; repetir não faz mal.
        var hid = HidServiceClass;
        BluetoothSetServiceState(radio, ref info, ref hid, BLUETOOTH_SERVICE_ENABLE);
        error = 0;
        return PairResult.Paired;
    }

    private sealed class CallbackState
    {
        private readonly Action<string>? _show;
        public CallbackState(Action<string>? show) => _show = show;

        public bool OnAuth(IntPtr pvParam, IntPtr p)
        {
            try
            {
                ulong addr = (ulong)Marshal.ReadInt64(p, 8);
                int method = Marshal.ReadInt32(p, CallbackMethodOffset);
                uint value = (uint)Marshal.ReadInt32(p, CallbackValueOffset);

                var resp = new BLUETOOTH_AUTHENTICATE_RESPONSE { bthAddressRemote = addr, authMethod = method };
                switch (method)
                {
                    case AUTH_NUMERIC_COMPARISON:   // "Just works" / confirmar número: aceita
                        resp.v0 = value;
                        break;
                    case AUTH_PASSKEY_NOTIFICATION: // mostrar o código para digitar no teclado
                        _show?.Invoke(value.ToString("D6"));
                        resp.v0 = value;
                        break;
                    case AUTH_LEGACY:               // teclados antigos: PIN que o usuário digita no teclado
                    {
                        string pin = Random.Shared.Next(0, 10000).ToString("D4");
                        _show?.Invoke(pin);
                        byte[] b = new byte[16];
                        for (int i = 0; i < pin.Length; i++) b[i] = (byte)pin[i];
                        resp.v0 = BitConverter.ToUInt32(b, 0);
                        resp.pinLength = (byte)pin.Length;
                        break;
                    }
                    default:                        // OOB / passkey digitado no PC: não suportado
                        resp.negativeResponse = 1;
                        break;
                }
                BluetoothSendAuthenticationResponseEx(IntPtr.Zero, ref resp);
            }
            catch (Exception ex) { CrashLog.Write(ex, "bt-pair"); }
            return true;
        }
    }

    // ---------- Utilidades ----------

    /// <summary>Funções nativas usadas; o smoke test confere que todas existem na DLL.</summary>
    public static readonly string[] NativeFunctions =
    {
        "BluetoothFindFirstRadio", "BluetoothFindRadioClose", "BluetoothFindFirstDevice", "BluetoothFindNextDevice",
        "BluetoothFindDeviceClose", "BluetoothGetDeviceInfo", "BluetoothRemoveDevice", "BluetoothAuthenticateDeviceEx",
        "BluetoothRegisterForAuthenticationEx", "BluetoothUnregisterAuthentication",
        "BluetoothSendAuthenticationResponseEx", "BluetoothSetServiceState",
    };

    /// <summary>Funções de <see cref="NativeFunctions"/> que a DLL não exporta (vazio = tudo certo).</summary>
    public static List<string> MissingNativeFunctions()
    {
        if (!NativeLibrary.TryLoad(Dll, typeof(BluetoothPairing).Assembly, null, out IntPtr h))
            return NativeFunctions.ToList();
        return NativeFunctions.Where(f => !NativeLibrary.TryGetExport(h, f, out _)).ToList();
    }

    /// <summary>Tamanhos das estruturas nativas (para o smoke test conferir com o SDK do Windows x64).</summary>
    public static (int DeviceInfo, int SearchParams, int AuthResponse) NativeSizes()
        => (Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>(), Marshal.SizeOf<BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
            Marshal.SizeOf<BLUETOOTH_AUTHENTICATE_RESPONSE>());

    public static string FormatAddress(ulong a)
        => string.Join(":", Enumerable.Range(0, 6).Select(i => ((a >> (8 * (5 - i))) & 0xFF).ToString("X2")));

    /// <summary>Classe de dispositivo Bluetooth: periférico (major 0x05) com o bit de teclado.</summary>
    public static bool IsKeyboardClass(uint cod) => ((cod >> 8) & 0x1F) == 0x05 && (cod & 0x40) != 0;

    private static BLUETOOTH_DEVICE_INFO NewDeviceInfo()
        => new() { dwSize = (uint)Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>(), szName = "" };

    // ---------- P/Invoke (bthprops.cpl) ----------

    private const int ERROR_CANCELLED = 1223, ERROR_NO_MORE_ITEMS = 259;
    private const int MITMProtectionNotRequiredGeneralBonding = 4;
    private const uint BLUETOOTH_SERVICE_ENABLE = 1;
    private const int AUTH_LEGACY = 1, AUTH_NUMERIC_COMPARISON = 3, AUTH_PASSKEY_NOTIFICATION = 4;
    private static readonly Guid HidServiceClass = new("00001124-0000-1000-8000-00805F9B34FB");

    // BLUETOOTH_AUTHENTICATION_CALLBACK_PARAMS = BLUETOOTH_DEVICE_INFO (560) + method, ioCap, authReq, valor.
    internal const int DeviceInfoSize = 560;
    private const int CallbackMethodOffset = DeviceInfoSize;
    private const int CallbackValueOffset = DeviceInfoSize + 12;

    [StructLayout(LayoutKind.Sequential)]
    internal struct SYSTEMTIME { public ushort y, mo, dow, d, h, mi, s, ms; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct BLUETOOTH_DEVICE_INFO
    {
        public uint dwSize;
        public ulong Address;
        public uint ulClassofDevice;
        public int fConnected, fRemembered, fAuthenticated;
        public SYSTEMTIME stLastSeen, stLastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string szName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BLUETOOTH_DEVICE_SEARCH_PARAMS
    {
        public uint dwSize;
        public int fReturnAuthenticated, fReturnRemembered, fReturnUnknown, fReturnConnected, fIssueInquiry;
        public byte cTimeoutMultiplier;
        public IntPtr hRadio;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct BLUETOOTH_FIND_RADIO_PARAMS { public uint dwSize; }

    /// <summary>
    /// BLUETOOTH_AUTHENTICATE_RESPONSE (48 bytes no x64). A união começa no byte 12: para
    /// confirmação/código vale só o primeiro ULONG (v0); para PIN, os 16 bytes v0..v3 + tamanho.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 48)]
    internal struct BLUETOOTH_AUTHENTICATE_RESPONSE
    {
        [FieldOffset(0)] public ulong bthAddressRemote;
        [FieldOffset(8)] public int authMethod;
        [FieldOffset(12)] public uint v0;
        [FieldOffset(16)] public uint v1;
        [FieldOffset(20)] public uint v2;
        [FieldOffset(24)] public uint v3;
        [FieldOffset(28)] public byte pinLength;
        [FieldOffset(44)] public byte negativeResponse;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate bool PFN_AUTHENTICATION_CALLBACK_EX(IntPtr pvParam, IntPtr pAuthCallbackParams);

    // bthprops.cpl tem todas as funções. BluetoothApis.dll não exporta BluetoothAuthenticateDeviceEx
    // (dava "Entry point was not found" na hora de parear).
    internal const string Dll = "bthprops.cpl";

    [DllImport(Dll, SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS p, out IntPtr radio);
    [DllImport(Dll)]
    private static extern bool BluetoothFindRadioClose(IntPtr find);
    [DllImport(Dll, SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS p, ref BLUETOOTH_DEVICE_INFO info);
    [DllImport(Dll, SetLastError = true)]
    private static extern bool BluetoothFindNextDevice(IntPtr find, ref BLUETOOTH_DEVICE_INFO info);
    [DllImport(Dll)]
    private static extern bool BluetoothFindDeviceClose(IntPtr find);
    [DllImport(Dll)]
    private static extern int BluetoothGetDeviceInfo(IntPtr radio, ref BLUETOOTH_DEVICE_INFO info);
    [DllImport(Dll)]
    private static extern int BluetoothRemoveDevice(ref ulong address);
    [DllImport(Dll)]
    private static extern int BluetoothAuthenticateDeviceEx(IntPtr hwnd, IntPtr radio, ref BLUETOOTH_DEVICE_INFO info, IntPtr oob, int requirement);
    [DllImport(Dll)]
    private static extern int BluetoothRegisterForAuthenticationEx(ref BLUETOOTH_DEVICE_INFO info, out IntPtr reg, PFN_AUTHENTICATION_CALLBACK_EX cb, IntPtr param);
    [DllImport(Dll)]
    private static extern bool BluetoothUnregisterAuthentication(IntPtr reg);
    [DllImport(Dll)]
    private static extern int BluetoothSendAuthenticationResponseEx(IntPtr radio, ref BLUETOOTH_AUTHENTICATE_RESPONSE resp);
    [DllImport(Dll)]
    private static extern int BluetoothSetServiceState(IntPtr radio, ref BLUETOOTH_DEVICE_INFO info, ref Guid service, uint flags);
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr h);
}
