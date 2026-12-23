using System;
using Microsoft.Win32;

namespace NerdKeys.Core;

/// <summary>
/// Detecta se o descritor HID em cache do teclado Bluetooth já foi ajustado para
/// entregar fn/Lock como F24/F23 (sem driver de kernel).
///
/// O Windows guarda o descritor em
/// HKLM\SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices\&lt;MAC&gt;\
/// CachedServices e DynamicCachedServices. O patch troca, no mesmo tamanho,
/// a página vendor 0xFF01/0x03 por Keyboard 0x73 (F24).
/// </summary>
public static class FnDescriptorPatch
{
    private const string DevicesKey = @"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices";
    private const int AppleVid = 0x004C;

    // PIDs conhecidos de Magic Keyboard com fn vendor 0xFF01/0x03.
    private static readonly int[] KeyboardPids = BluetoothPairing.AppleKeyboardPids;

    // 06 07 00 09 73 81 02 = Usage Page (Keyboard), Usage 0x73 (F24), Input.
    private static readonly byte[] PatchedFn = { 0x06, 0x07, 0x00, 0x09, 0x73, 0x81, 0x02 };

    // 06 01 FF 09 03 81 02 = Usage Page (vendor 0xFF01), Usage 0x03, Input (fn original, sem patch).
    private static readonly byte[] OrigFn = { 0x06, 0x01, 0xFF, 0x09, 0x03, 0x81, 0x02 };

    /// <summary>Nome da tarefa agendada (SYSTEM) que reaplica o patch sem UAC.</summary>
    public const string AutoPatchTaskName = @"NerdKeys\AutoPatchFn";

    // A leitura do registro é barata, mas o estado é consultado a cada segundo
    // pela interface; um cache curto evita varrer as chaves sem necessidade.
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(10);
    private static readonly object CacheLock = new();
    private static bool _cached;
    private static DateTime _cachedAt;

    /// <summary>True se algum Magic Keyboard pareado tem o patch aplicado.</summary>
    /// <param name="force">Ignora o cache (usado ao aplicar/restaurar o patch).</param>
    public static bool IsApplied(bool force = false)
    {
        lock (CacheLock)
        {
            if (!force && _cached && DateTime.UtcNow - _cachedAt < CacheTtl)
                return _cached;

            _cached = Scan();
            _cachedAt = DateTime.UtcNow;
            return _cached;
        }
    }

    private static bool Scan() => ReadStates().Contains(FnState.Patched);

    /// <summary>
    /// True se existe um Magic Keyboard Apple pareado cujo descritor ainda NÃO foi
    /// ajustado. É o gatilho para a auto-aplicação: teclado novo ou re-pareado perde o
    /// patch do cache.
    /// </summary>
    public static bool HasUnpatchedKeyboard() => ReadStates().Contains(FnState.Unpatched);

    /// <summary>True quando há teclado com o patch e nenhum sem ele (confirma uma reaplicação).</summary>
    public static bool IsFullyApplied()
    {
        var states = ReadStates();
        bool ok = states.Contains(FnState.Patched) && !states.Contains(FnState.Unpatched);
        lock (CacheLock) { _cached = states.Contains(FnState.Patched); _cachedAt = DateTime.UtcNow; }
        return ok;
    }

    /// <summary>Mesma regra de <see cref="IsFullyApplied"/> sobre estados dados (para testes).</summary>
    public static bool IsFullyPatched(System.Collections.Generic.IEnumerable<FnState> states)
    {
        bool any = false;
        foreach (var st in states)
        {
            if (st == FnState.Unpatched) return false;
            if (st == FnState.Patched) any = true;
        }
        return any;
    }

    /// <summary>Estado do fn de um teclado.</summary>
    public enum FnState { Unknown, Patched, Unpatched }

    /// <summary>
    /// Estado de UM teclado a partir dos descritores em cache. O Windows monta o teclado com
    /// o CachedServices quando ele existe; o DynamicCachedServices é regravado pelo Windows a
    /// cada reconexão (volta sem o patch) e só conta quando não há CachedServices. Antes, um
    /// DynamicCachedServices sem patch fazia o app reaplicar sem parar, reiniciando o teclado,
    /// mesmo com o fn funcionando.
    /// </summary>
    public static FnState KeyboardState(System.Collections.Generic.IEnumerable<byte[]> cached,
                                        System.Collections.Generic.IEnumerable<byte[]> dynamic)
    {
        var c = Classify(cached);
        return c != FnState.Unknown ? c : Classify(dynamic);
    }

    private static FnState Classify(System.Collections.Generic.IEnumerable<byte[]> blobs)
    {
        bool patched = false, orig = false;
        foreach (var d in blobs)
        {
            if (Contains(d, PatchedFn)) patched = true;
            if (Contains(d, OrigFn)) orig = true;
        }
        return orig ? FnState.Unpatched : patched ? FnState.Patched : FnState.Unknown;
    }

    /// <summary>Estado de cada Magic Keyboard pareado (leitura do registro).</summary>
    private static System.Collections.Generic.List<FnState> ReadStates()
    {
        var list = new System.Collections.Generic.List<FnState>();
        try
        {
            using var root = Registry.LocalMachine.OpenSubKey(DevicesKey);
            if (root == null) return list;

            foreach (var mac in root.GetSubKeyNames())
            {
                using var dev = root.OpenSubKey(mac);
                if (dev == null) continue;
                if (dev.GetValue("VID") is not int vid || vid != AppleVid) continue;
                if (dev.GetValue("PID") is not int pid || Array.IndexOf(KeyboardPids, pid) < 0) continue;
                list.Add(KeyboardState(Blobs(dev, "CachedServices"), Blobs(dev, "DynamicCachedServices")));
            }
        }
        catch
        {
            // Sem acesso ao registro: trata como não encontrado.
        }
        return list;
    }

    private static System.Collections.Generic.List<byte[]> Blobs(RegistryKey dev, string sub)
    {
        var list = new System.Collections.Generic.List<byte[]>();
        using var services = dev.OpenSubKey(sub);
        if (services == null) return list;
        foreach (var name in services.GetValueNames())
            if (services.GetValue(name) is byte[] data) list.Add(data);
        return list;
    }

    private static bool Contains(byte[] haystack, byte[] needle)
    {
        for (int i = 0; i <= haystack.Length - needle.Length; i++)
        {
            bool ok = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j]) { ok = false; break; }
            }
            if (ok) return true;
        }
        return false;
    }
}
