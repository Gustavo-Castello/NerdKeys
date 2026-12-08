using System.Collections.Generic;

namespace NerdKeys.Core;

/// <summary>
/// Layouts oferecidos na tela "Layout do teclado". São layouts que já vêm no
/// Windows; o NerdKeys usa sempre o idioma do Windows com o layout escolhido
/// (ex.: Português (Brasil) + Estados Unidos-Internacional) e adiciona o layout
/// à lista do Windows na primeira vez que ele for usado.
/// </summary>
public static class LayoutCatalog
{
    /// <summary>Uma opção da tela. <see cref="Klid"/> vazio = "Não trocar".</summary>
    /// <param name="Group">Seção da lista (chave de tradução).</param>
    /// <param name="Badge">Sigla curta mostrada no selo (país/região).</param>
    public sealed record Entry(string Setting, string Klid, string? DescriptionKey, string Group, string Badge,
        bool Recommended = false);

    // Layouts "estilo Mac" do próprio NerdKeys (DLLs em layouts\, instaladas pelo Setup).
    public const string MacAbcKlid = "A0000409";        // ABC - Mac
    public const string MacBrazilKlid = "A0000416";     // Português (Brasil) - Mac (acentos ' ` ~ ^ ")
    public const string MacIntlKlid = "A0010409";       // EUA Internacional - Mac (mesma tabela)

    /// <summary>true para os KLIDs dos layouts Mac do NerdKeys.</summary>
    public static bool IsMacKlid(string? klid) =>
        klid != null && (klid.Equals(MacAbcKlid, System.StringComparison.OrdinalIgnoreCase)
            || klid.Equals(MacBrazilKlid, System.StringComparison.OrdinalIgnoreCase)
            || klid.Equals(MacIntlKlid, System.StringComparison.OrdinalIgnoreCase)
            || IsCldrKlid(klid));

    /// <summary>Layouts do macOS gerados do Unicode CLDR: KLID "A1nnLLLL".</summary>
    public static bool IsCldrKlid(string? klid) =>
        klid is { Length: 8 } && klid.StartsWith("A1", System.StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Todos os layouts do macOS instalados pelo Setup (registro do Windows: KLID A1xxxxxx com
    /// DLL kbdnk*.dll), agrupados por idioma. O idioma do Windows vem primeiro.
    /// </summary>
    public static IReadOnlyList<Entry> MacLayouts()
    {
        var found = new List<(Entry Entry, string Language, string Name)>();
        try
        {
            using var root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Keyboard Layouts");
            if (root == null) return new List<Entry>();
            foreach (var name in root.GetSubKeyNames())
            {
                if (!IsCldrKlid(name)) continue;
                using var k = root.OpenSubKey(name);
                if (k?.GetValue("Layout File") is not string file
                    || !file.StartsWith("kbdnk", System.StringComparison.OrdinalIgnoreCase)) continue;
                ushort lang = System.Convert.ToUInt16(name.Substring(4), 16);
                string language = LanguageName(lang, out string badge);
                string klid = name.ToUpperInvariant();
                found.Add((new Entry(klid, klid, "layoutwin.desc.macCldr",
                    Loc.T("layoutwin.group.macLang", language.ToUpper(System.Globalization.CultureInfo.CurrentCulture)), badge),
                    language, k.GetValue("Layout Text") as string ?? klid));
            }
        }
        catch { }
        string mine = LanguageName(KeyboardLayoutSwitcher.DefaultInputLanguage(), out _);
        var cmp = System.StringComparer.CurrentCultureIgnoreCase;
        found.Sort((a, b) =>
        {
            int ma = a.Language == mine ? 0 : 1, mb = b.Language == mine ? 0 : 1;
            if (ma != mb) return ma - mb;
            int c = cmp.Compare(a.Language, b.Language);
            return c != 0 ? c : cmp.Compare(a.Name, b.Name);
        });
        return found.ConvertAll(f => f.Entry);
    }

    // Idiomas com IME (método de entrada) no Windows e a sigla do selo.
    private static readonly (ushort Lang, string Badge)[] ImeLanguages =
    {
        (0x0804, "简"), (0x1004, "简"), (0x0404, "繁"), (0x0C04, "繁"), (0x1404, "繁"),
        (0x0411, "あ"), (0x0412, "한"),
    };

    /// <summary>
    /// IMEs de chinês, japonês e coreano registrados no Windows (TSF). O tip completo
    /// ("LLLL:{CLSID}{perfil}") vira a opção; o Windows adiciona o idioma na primeira vez.
    /// </summary>
    public static IReadOnlyList<Entry> Imes()
    {
        var list = new List<Entry>();
        try
        {
            using var tips = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\CTF\TIP");
            if (tips == null) return list;
            var clsids = tips.GetSubKeyNames();
            foreach (var (lang, badge) in ImeLanguages)
                foreach (var clsid in clsids)
                {
                    using var lp = tips.OpenSubKey($@"{clsid}\LanguageProfile\0x0000{lang:x4}");
                    if (lp == null) continue;
                    foreach (var profile in lp.GetSubKeyNames())
                    {
                        string tip = $"{lang:X4}:{clsid.ToUpperInvariant()}{profile.ToUpperInvariant()}";
                        if (!KeyboardLayoutSwitcher.IsImeTip(tip) || KeyboardLayoutSwitcher.ImeName(tip) == null) continue;
                        list.Add(new Entry(tip, tip, "layoutwin.desc.ime." + lang.ToString("x4"),
                            "layoutwin.group.cjk", badge));
                    }
                }
        }
        catch { }
        return list;
    }

    /// <summary>Nome do idioma (na língua do Windows) e a sigla do selo (país ou idioma).</summary>
    private static string LanguageName(ushort lang, out string badge)
    {
        try
        {
            var c = System.Globalization.CultureInfo.GetCultureInfo(lang);
            string[] parts = c.Name.Split('-');
            string last = parts[^1];
            badge = (last.Length <= 3 && parts.Length > 1 ? last : parts[0]).ToUpperInvariant();
            if (badge.Length > 3) badge = badge[..3];
            string display = c.Parent is { Name.Length: > 0 } p && parts.Length > 1 && p.Name == parts[0]
                ? p.DisplayName : c.DisplayName;
            return display.Length > 0 ? char.ToUpper(display[0]) + display[1..] : c.Name;
        }
        catch
        {
            badge = "";
            return $"{lang:X4}";
        }
    }

    /// <summary>Se o layout está registrado no Windows (os do Mac só existem depois do Setup).</summary>
    public static bool IsInstalled(string klid)
    {
        if (klid.Length == 0) return true;
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{klid}");
            return k != null;
        }
        catch { return false; }
    }

    /// <summary>
    /// Layout do "Automático": o Mac internacional (acentos + símbolos do Option) quando
    /// instalado, no português do Brasil o "Português (Brasil) - Mac"; senão EUA-Internacional.
    /// </summary>
    public static string AutoKlid(ushort language)
    {
        string mac = language == 0x0416 ? MacBrazilKlid : MacIntlKlid;
        return IsInstalled(mac) ? mac : KeyboardLayoutSwitcher.UsInternationalKlid;
    }

    /// <summary>Opções da tela (os layouts do Mac só aparecem se estiverem instalados).</summary>
    public static IReadOnlyList<Entry> Available()
    {
        var list = new List<Entry>();
        foreach (var e in Entries)
        {
            if (e.Setting == KeyboardLayoutSwitcher.Auto)
                list.Add(e with { Klid = AutoKlid(KeyboardLayoutSwitcher.DefaultInputLanguage()) });
            else if (e.Setting == KeyboardLayoutSwitcher.Off) { list.AddRange(Imes()); list.AddRange(MacLayouts()); list.Add(e); }
            else if (IsInstalled(e.Klid)) list.Add(e);
        }
        return list;
    }

    public static IReadOnlyList<Entry> Entries { get; } = new List<Entry>
    {
        // Automático = idioma do Windows + layout internacional do Mac (ou EUA-Internacional).
        new(KeyboardLayoutSwitcher.Auto, KeyboardLayoutSwitcher.UsInternationalKlid, "layoutwin.desc.auto", "layoutwin.group.recommended", "A", Recommended: true),
        new(MacBrazilKlid, MacBrazilKlid, "layoutwin.desc.macIntl", "layoutwin.group.mac", "BR"),
        new(MacIntlKlid, MacIntlKlid, "layoutwin.desc.macIntl", "layoutwin.group.mac", "US"),
        new(MacAbcKlid, MacAbcKlid, "layoutwin.desc.macAbc", "layoutwin.group.mac", "ABC"),
        new("00000409", "00000409", "layoutwin.desc.us", "layoutwin.group.english", "US"),
        new("00010409", "00010409", "layoutwin.desc.dvorak", "layoutwin.group.english", "DV"),
        new("00000809", "00000809", "layoutwin.desc.uk", "layoutwin.group.english", "UK"),
        new("00000416", "00000416", "layoutwin.desc.abnt", "layoutwin.group.portuguese", "BR"),
        new("00010416", "00010416", "layoutwin.desc.abnt", "layoutwin.group.portuguese", "BR"),
        new("00000816", "00000816", "layoutwin.desc.iso", "layoutwin.group.portuguese", "PT"),
        new("0000040A", "0000040A", "layoutwin.desc.iso", "layoutwin.group.other", "ES"),
        new("0000080A", "0000080A", "layoutwin.desc.iso", "layoutwin.group.other", "LA"),
        new("0000040C", "0000040C", "layoutwin.desc.iso", "layoutwin.group.other", "FR"),
        new("00000407", "00000407", "layoutwin.desc.iso", "layoutwin.group.other", "DE"),
        new("00000410", "00000410", "layoutwin.desc.iso", "layoutwin.group.other", "IT"),
        new(KeyboardLayoutSwitcher.Off, "", "layoutwin.desc.off", "layoutwin.group.advanced", ""),
    };

    /// <summary>
    /// Valor gravado na opção para uma escolha da tela: "auto", "off" ou o tip
    /// "idioma do Windows:KLID".
    /// </summary>
    public static string SettingFor(Entry e) =>
        e.Setting is KeyboardLayoutSwitcher.Auto or KeyboardLayoutSwitcher.Off || KeyboardLayoutSwitcher.IsImeTip(e.Setting)
            ? e.Setting
            : $"{LanguageFor(e.Klid):X4}:{e.Klid}";

    /// <summary>
    /// Idioma usado com o layout: o do Windows quando o layout é do mesmo idioma ou de
    /// inglês (ex.: Português (Brasil) + EUA-Internacional); senão o do próprio layout
    /// (ex.: Russo - Mac fica com o idioma russo, para o Windows e os apps saberem).
    /// </summary>
    public static ushort LanguageFor(string klid)
    {
        ushort windows = KeyboardLayoutSwitcher.DefaultInputLanguage();
        if (klid.Length != 8) return windows;
        ushort lang = System.Convert.ToUInt16(klid.Substring(4), 16);
        int primary = lang & 0x3FF;
        return primary == 0x09 || primary == (windows & 0x3FF) ? windows : lang;
    }

    /// <summary>KLID de uma opção gravada ("auto" = EUA-Internacional; "off" = vazio).</summary>
    public static string KlidOf(string setting)
    {
        if (setting == KeyboardLayoutSwitcher.Off) return "";
        if (KeyboardLayoutSwitcher.IsImeTip(setting)) return setting;
        if (setting == KeyboardLayoutSwitcher.Auto || string.IsNullOrWhiteSpace(setting))
            return AutoKlid(KeyboardLayoutSwitcher.DefaultInputLanguage());
        return KeyboardLayoutSwitcher.TryParseTip(setting, out _, out var klid) ? klid : KeyboardLayoutSwitcher.UsInternationalKlid;
    }

    /// <summary>
    /// Teclas do Magic Keyboard (padrão americano) por fileira, em scan codes, para a prévia.
    /// </summary>
    public static readonly ushort[][] Rows =
    {
        new ushort[] { 0x29, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D },
        new ushort[] { 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1A, 0x1B, 0x2B },
        new ushort[] { 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28 },
        new ushort[] { 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35 },
    };
}
