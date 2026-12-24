using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace NerdKeys.Core;

/// <summary>
/// Troca o layout do teclado do Windows conforme o teclado em que a pessoa está
/// digitando: no Magic Keyboard usa um layout com acentuação no padrão americano
/// (por padrão, o idioma do Windows + "Estados Unidos-Internacional"); ao voltar a
/// digitar em outro teclado, volta ao layout que estava antes.
///
/// O hook de baixo nível não diz de qual aparelho veio a tecla, então aqui usamos
/// Raw Input (RIDEV_INPUTSINK) numa janela só de mensagens: cada WM_INPUT traz o
/// handle do aparelho, e o caminho dele (VID 004C no Bluetooth, 05AC no cabo) diz
/// se é o teclado da Apple. Só lê as teclas; não bloqueia nem altera nada.
/// </summary>
public sealed class KeyboardLayoutSwitcher : IDisposable
{
    /// <summary>KLID do layout "Estados Unidos-Internacional".</summary>
    public const string UsInternationalKlid = "00020409";

    /// <summary>Valor da opção: automático (idioma do Windows + EUA-Internacional).</summary>
    public const string Auto = "auto";

    /// <summary>Valor da opção: não trocar o layout.</summary>
    public const string Off = "off";

    private Thread? _thread;
    private uint _threadId;
    private IntPtr _hwnd;
    private WndProc? _wndProc; // mantido vivo enquanto a janela existir
    private readonly ManualResetEventSlim _started = new(false);
    private readonly Dictionary<IntPtr, bool> _isApple = new();

    private volatile string _setting = Auto;
    private bool? _lastWasApple;
    private bool _pending;           // trocou de teclado e ainda falta aplicar o layout
    private IntPtr _pendingFrom;     // layout em uso quando a troca começou
    private IntPtr _otherHkl;        // layout que estava em uso no outro teclado
    private IntPtr _appleHkl;        // layout resolvido para o Magic Keyboard
    private string? _appleHklFor;    // para qual valor da opção o _appleHkl foi resolvido
    private string? _installTriedFor; // tenta instalar uma vez por escolha
    private IntPtr _awaiting;        // layout pedido que o app da frente ainda não mostrou
    private int _attempts;           // pedidos feitos para o _awaiting

    // Teclado Apple ligado ao PC agora (lista do Raw Input) e de qual teclado veio a
    // última tecla. O hook usa os dois para só fazer as ações do Mac com o Magic Keyboard.
    private volatile bool _applePresent;
    private volatile int _lastKeySource; // 0 = ainda nenhuma, 1 = Apple, 2 = outro teclado

    /// <summary>A janela do Raw Input está de pé (sem ela, presença e origem não são conhecidas).</summary>
    public bool IsRunning => _hwnd != IntPtr.Zero;

    /// <summary>Há um teclado Apple conectado agora (Bluetooth ou cabo).</summary>
    public bool ApplePresent => _applePresent;

    /// <summary>
    /// As ações do Mac valem agora: há teclado Apple conectado e a última tecla não veio de
    /// outro teclado. O hook de baixo nível roda antes do Raw Input, então quem decide é a
    /// tecla anterior; fn/Lock (F24/F23) só existem no Magic Keyboard e marcam na hora.
    /// </summary>
    public bool AppleKeysActive => _applePresent && _lastKeySource != 2;

    /// <summary>Disparado (na thread do Raw Input) quando o teclado Apple conecta ou desconecta.</summary>
    public event Action<bool>? ApplePresenceChanged;

    /// <summary>Disparado (na thread do Raw Input) quando a sessão volta: desbloqueio, logon ou reconexão.</summary>
    public event Action? SessionResumed;

    /// <summary>O hook viu uma tecla que só o Magic Keyboard manda (fn/Lock): a origem é a Apple.</summary>
    public void MarkAppleKey() => _lastKeySource = 1;

    /// <summary>Quantas vezes tenta aplicar o layout antes de desistir (até a próxima troca de teclado).</summary>
    public const int MaxAttempts = 5;

    /// <summary>
    /// Opção do usuário: <see cref="Auto"/>, <see cref="Off"/> ou um layout no formato
    /// "LLLL:KKKKKKKK" (idioma:KLID, ex.: "0416:00020409").
    /// </summary>
    public string Setting
    {
        get => _setting;
        set => _setting = string.IsNullOrWhiteSpace(value) ? Auto : value.Trim();
    }

    public void Start()
    {
        if (_thread != null) return;
        _started.Reset();
        _thread = new Thread(Run) { IsBackground = true, Name = "NerdKeys.LayoutSwitcher" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _started.Wait(TimeSpan.FromSeconds(5));
    }

    public void Stop()
    {
        if (_thread == null) return;
        if (_threadId != 0) PostThreadMessage(_threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        _thread.Join(TimeSpan.FromSeconds(2));
        _thread = null;
    }

    public void Dispose()
    {
        Stop();
        _started.Dispose();
    }

    // ------------------------------------------------------------------ thread

    private void Run()
    {
        try
        {
            _threadId = GetCurrentThreadId();
            _wndProc = WindowProc;
            var wc = new WNDCLASSEX
            {
                cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
                hInstance = GetModuleHandle(null),
                lpszClassName = "NerdKeys.LayoutSwitcher." + Environment.ProcessId,
            };
            RegisterClassEx(ref wc);
            _hwnd = CreateWindowEx(0, wc.lpszClassName, "", 0, 0, 0, 0, 0, HWND_MESSAGE, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
            if (_hwnd == IntPtr.Zero)
            {
                CrashLog.Info("layout", $"CreateWindowEx falhou ({Marshal.GetLastWin32Error()})");
                return;
            }

            var rid = new[]
            {
                new RAWINPUTDEVICE { usUsagePage = 0x01, usUsage = 0x06, dwFlags = RIDEV_INPUTSINK | RIDEV_DEVNOTIFY, hwndTarget = _hwnd },
            };
            if (!RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
                CrashLog.Info("layout", $"RegisterRawInputDevices falhou ({Marshal.GetLastWin32Error()})");

            // Presença do teclado Apple: na hora, a cada aparelho que entra/sai e, por
            // garantia, a cada 5 s (um teclado Bluetooth que desliga nem sempre avisa).
            RefreshPresence();
            SetTimer(_hwnd, PresenceTimerId, 5000, IntPtr.Zero);

            // Avisos de bloquear/desbloquear: na tela de bloqueio o Windows volta ao layout
            // padrão e as teclas digitadas lá (senha/PIN) não chegam aqui.
            try
            {
                if (!WTSRegisterSessionNotification(_hwnd, NOTIFY_FOR_THIS_SESSION))
                    CrashLog.Info("layout", $"WTSRegisterSessionNotification falhou ({Marshal.GetLastWin32Error()})");
            }
            catch (Exception ex) { CrashLog.Info("layout", $"WTSRegisterSessionNotification indisponível: {ex.Message}"); }
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "layout");
            return;
        }
        finally
        {
            _started.Set();
        }

        while (GetMessage(out MSG msg, IntPtr.Zero, 0, 0) > 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        try { KillTimer(_hwnd, PresenceTimerId); } catch { }
        try { WTSUnRegisterSessionNotification(_hwnd); } catch { }
        try { DestroyWindow(_hwnd); } catch { }
        _hwnd = IntPtr.Zero;
    }

    private IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (msg == WM_INPUT) OnRawInput(lParam);
            else if (msg == WM_INPUT_DEVICE_CHANGE)
            {
                _isApple.Remove(lParam); // handle pode ser reaproveitado
                RefreshPresence();
            }
            else if (msg == WM_TIMER && wParam == (IntPtr)PresenceTimerId) RefreshPresence();
            else if (msg == WM_WTSSESSION_CHANGE && wParam.ToInt64() is WTS_SESSION_UNLOCK or WTS_SESSION_LOGON
                     or WTS_CONSOLE_CONNECT or WTS_REMOTE_CONNECT)
            {
                ForgetKeyboard();
                SessionResumed?.Invoke();
            }
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "layout");
        }
        return DefWindowProc(hwnd, msg, wParam, lParam);
    }

    private readonly byte[] _buffer = new byte[64];

    private void OnRawInput(IntPtr hRawInput)
    {
        uint headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
        uint size = (uint)_buffer.Length;
        var handle = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
        RAWINPUTHEADER header;
        RAWKEYBOARD kb;
        try
        {
            IntPtr p = handle.AddrOfPinnedObject();
            if (GetRawInputData(hRawInput, RID_INPUT, p, ref size, headerSize) == unchecked((uint)-1)) return;
            header = Marshal.PtrToStructure<RAWINPUTHEADER>(p);
            if (header.dwType != RIM_TYPEKEYBOARD) return;
            kb = Marshal.PtrToStructure<RAWKEYBOARD>(p + (int)headerSize);
        }
        finally { handle.Free(); }

        // Tecla injetada (SendInput, inclusive as do próprio NerdKeys) vem sem aparelho.
        if (header.hDevice == IntPtr.Zero) return;
        if ((kb.Flags & RI_KEY_BREAK) != 0) return; // só o pressionar decide

        bool apple = IsAppleDevice(header.hDevice);
        _lastKeySource = apple ? 1 : 2;
        if (apple && !_applePresent) RefreshPresence(); // digitou nele: está conectado

        bool shortcut = kb.VKey is VK_LWIN or VK_RWIN or VK_MENU or 0xA4 or 0xA5 or VK_SHIFT or 0xA0 or 0xA1
            or VK_CONTROL or 0xA2 or 0xA3
            || KeyDown(VK_LWIN) || KeyDown(VK_RWIN) || KeyDown(VK_MENU);

        if (_lastWasApple != apple)
        {
            _lastWasApple = apple;
            _pending = true;
            _awaiting = IntPtr.Zero;
            ForegroundTarget(out _pendingFrom);
        }
        else if (!_pending && _awaiting != IntPtr.Zero)
        {
            // O último pedido de troca ainda não pegou (ex.: logo depois de ligar o
            // Windows não há janela em primeiro plano, ou a janela recusou a mensagem).
            // Tenta de novo na próxima tecla que digita, até confirmar.
            ConfirmOrRetry(apple, kb);
            return;
        }
        else if (!_pending)
        {
            // Mesmo teclado de antes: no outro teclado, acompanha o layout em uso (inclusive
            // uma troca manual com Win+Espaço), para voltar a ele da próxima vez.
            if (!apple) RememberOtherLayout();
            return;
        }

        // A troca só vale na primeira tecla que digita. Win+Espaço, Alt+Shift, Ctrl, Shift
        // e atalhos com Win/Alt esperam: se a pessoa trocar o layout à mão nesse meio
        // tempo, a escolha dela é respeitada.
        if (shortcut) return;
        _pending = false;
        ForegroundTarget(out IntPtr now);
        bool manual = _pendingFrom != IntPtr.Zero && now != IntPtr.Zero && !SameHkl(now, _pendingFrom);
        OnKeyboardChanged(apple, kb.MakeCode, (kb.Flags & RI_KEY_E0) != 0, manual);
    }

    private bool IsAppleDevice(IntPtr hDevice)
    {
        if (!_isApple.TryGetValue(hDevice, out bool apple))
        {
            apple = IsAppleDevicePath(GetDeviceName(hDevice));
            _isApple[hDevice] = apple;
        }
        return apple;
    }

    /// <summary>Confere na lista do Raw Input se há teclado Apple conectado e avisa se mudou.</summary>
    private void RefreshPresence()
    {
        bool present = false;
        try
        {
            uint count = 0;
            uint itemSize = (uint)Marshal.SizeOf<RAWINPUTDEVICELIST>();
            if (GetRawInputDeviceList(null, ref count, itemSize) != unchecked((uint)-1) && count > 0)
            {
                var list = new RAWINPUTDEVICELIST[count + 4];
                count = (uint)list.Length;
                uint n = GetRawInputDeviceList(list, ref count, itemSize);
                if (n != unchecked((uint)-1))
                {
                    for (int i = 0; i < n && !present; i++)
                        present = list[i].dwType == RIM_TYPEKEYBOARD && IsAppleDevice(list[i].hDevice);
                }
            }
        }
        catch (Exception ex) { CrashLog.Write(ex, "presence"); return; }

        if (present == _applePresent) return;
        _applePresent = present;
        if (!present) _lastKeySource = 0;
        CrashLog.Info("presence", present
            ? "teclado Apple conectado: ações do Mac ligadas"
            : "nenhum teclado Apple conectado: ações do Mac desligadas");
        try { ApplePresenceChanged?.Invoke(present); } catch (Exception ex) { CrashLog.Write(ex, "presence"); }
    }

    /// <summary>
    /// Depois de desbloquear (ou voltar à sessão), o Windows pode ter voltado ao layout
    /// padrão sem que nenhuma tecla tenha passado por aqui. Esquece qual teclado foi o
    /// último, para a próxima tecla valer como a primeira depois de ligar: no Magic
    /// Keyboard aplica de novo o layout do Mac.
    /// </summary>
    private void ForgetKeyboard()
    {
        _lastWasApple = null;
        _pending = false;
        _awaiting = IntPtr.Zero;
        CrashLog.Info("layout", "sessão desbloqueada: a próxima tecla escolhe o layout de novo");
    }

    /// <summary>Guarda o layout em uso no outro teclado (se não for o do Magic Keyboard).</summary>
    private void RememberOtherLayout()
    {
        if (_appleHkl == IntPtr.Zero) return;
        ForegroundTarget(out IntPtr current);
        if (current != IntPtr.Zero && !SameHkl(current, _appleHkl) && !SameHkl(current, _otherHkl))
        {
            _otherHkl = current;
            CrashLog.Info("layout", $"outro teclado agora usa {current.ToInt64() & 0xFFFFFFFFL:X8}");
        }
    }

    // ------------------------------------------------------------------ troca

    private void OnKeyboardChanged(bool apple, ushort scan, bool e0, bool manual)
    {
        string setting = _setting;
        if (setting == Off)
        {
            if (_appleHklFor != Off) { _appleHklFor = Off; _appleHkl = IntPtr.Zero; RemoveUnusedAdded(null, null); }
            return;
        }

        IntPtr target = ForegroundTarget(out IntPtr current);
        IntPtr appleHkl = ResolveAppleLayout(setting);
        if (appleHkl == IntPtr.Zero) return;

        // Saindo do outro teclado: guarda o layout dele (o que estava em uso, se não
        // for o do Magic Keyboard). Assim uma troca manual no outro teclado vale da
        // próxima vez também.
        if (apple && current != IntPtr.Zero && !SameHkl(current, appleHkl) && !manual) _otherHkl = current;

        // Trocou o layout à mão logo ao mudar de teclado: vale a escolha da pessoa.
        if (manual)
        {
            if (!apple && !SameHkl(current, appleHkl)) _otherHkl = current;
            CrashLog.Info("layout", $"troca manual respeitada ({(apple ? "Magic Keyboard" : "outro teclado")})");
            return;
        }

        // Sempre aplica o layout do teclado em uso, mesmo depois de uma troca manual
        // (Win+Espaço): a escolha manual vale até a próxima troca de teclado.
        IntPtr wanted = apple ? appleHkl : OtherLayout(appleHkl);
        if (wanted == IntPtr.Zero || SameHkl(current, wanted)) return;
        _awaiting = wanted;
        _attempts = 0;
        Apply(apple, target, current, wanted, scan, e0);
    }

    private void Apply(bool apple, IntPtr target, IntPtr current, IntPtr wanted, ushort scan, bool e0)
    {
        _attempts++;
        bool ok = RequestLayout(target, out int error, wanted);
        string retry = _attempts > 1 ? $", tentativa {_attempts}" : "";
        CrashLog.Info("layout", $"{(apple ? "Magic Keyboard" : "outro teclado")}: {current.ToInt64() & 0xFFFFFFFFL:X8} -> {wanted.ToInt64() & 0xFFFFFFFFL:X8} ({(ok ? "ok" : $"falhou, erro {error}")}{retry})");
        if (ok) RetypeFirstKey(current, wanted, scan, e0);
        if (!ok && _attempts >= MaxAttempts) _awaiting = IntPtr.Zero;
    }

    /// <summary>
    /// Mesmo teclado de antes com um pedido de troca ainda não confirmado: se o app da
    /// frente já está no layout pedido, confirma; senão pede de novo (até
    /// <see cref="MaxAttempts"/> vezes). Atalho de troca (Win, Alt, Ctrl) nesse meio
    /// tempo é escolha da pessoa e encerra as tentativas.
    /// </summary>
    private void ConfirmOrRetry(bool apple, RAWKEYBOARD kb)
    {
        if (kb.VKey is VK_LWIN or VK_RWIN or VK_MENU or 0xA4 or 0xA5 or VK_CONTROL or 0xA2 or 0xA3
            || KeyDown(VK_LWIN) || KeyDown(VK_RWIN) || KeyDown(VK_MENU) || KeyDown(VK_CONTROL))
        {
            _awaiting = IntPtr.Zero;
            return;
        }
        if (kb.VKey is VK_SHIFT or 0xA0 or 0xA1) return; // espera a tecla que digita

        IntPtr target = ForegroundTarget(out IntPtr current);
        if (current != IntPtr.Zero && SameHkl(current, _awaiting))
        {
            _awaiting = IntPtr.Zero; // pegou
            return;
        }
        if (_attempts >= MaxAttempts || FindLoaded(_awaiting) == IntPtr.Zero)
        {
            CrashLog.Info("layout", $"desisti de trocar para {_awaiting.ToInt64() & 0xFFFFFFFFL:X8} depois de {_attempts} tentativas");
            _awaiting = IntPtr.Zero;
            return;
        }
        Apply(apple, target, current, _awaiting, kb.MakeCode, (kb.Flags & RI_KEY_E0) != 0);
    }

    /// <summary>
    /// Layout do outro teclado: o último usado nele; se ainda não houver, o layout
    /// padrão do Windows; e, se esse for o do Magic Keyboard, o primeiro da lista
    /// que não seja.
    /// </summary>
    private IntPtr OtherLayout(IntPtr appleHkl)
    {
        if (_otherHkl != IntPtr.Zero && FindLoaded(_otherHkl) != IntPtr.Zero) return _otherHkl;
        IntPtr def = IntPtr.Zero;
        if (SystemParametersInfo(SPI_GETDEFAULTINPUTLANG, 0, ref def, 0) && def != IntPtr.Zero
            && !SameHkl(def, appleHkl) && FindLoaded(def) is var loaded && loaded != IntPtr.Zero)
            return _otherHkl = loaded;
        foreach (var h in LoadedLayouts())
            if (!SameHkl(h, appleHkl)) return _otherHkl = h;
        return IntPtr.Zero;
    }

    /// <summary>Resolve (e instala, se faltar) o layout a usar no Magic Keyboard.</summary>
    private IntPtr ResolveAppleLayout(string setting)
    {
        if (_appleHkl != IntPtr.Zero && _appleHklFor == setting) return _appleHkl;

        string tip = setting == Auto ? AutoTip() : setting;
        if (!TryParseTip(tip, out ushort lang, out string klid)) return IntPtr.Zero;

        IntPtr hkl = ComputeHkl(lang, klid, ReadLayoutId(klid));
        if (FindLoaded(hkl) == IntPtr.Zero && _installTriedFor != tip)
        {
            _installTriedFor = tip;
            InstallLayout(tip, lang);
            for (int i = 0; i < 20 && FindLoaded(hkl) == IntPtr.Zero; i++) Thread.Sleep(100);
        }
        IntPtr loaded = FindLoaded(hkl);
        if (loaded != IntPtr.Zero) hkl = loaded; // usa exatamente o valor que o Windows devolve
        else
        {
            CrashLog.Info("layout", $"layout {tip} (HKL {hkl.ToInt64():X8}) não está disponível");
            return IntPtr.Zero;
        }

        _appleHkl = hkl;
        _appleHklFor = setting;
        RemoveUnusedAdded(tip, _otherHkl != IntPtr.Zero ? TipFromHkl(_otherHkl) : null);
        return hkl;
    }

    // ------------------------------------------------------------------ limpeza

    private static readonly object AddedGate = new();
    private static string AddedFile => System.IO.Path.Combine(CrashLog.Directory, "added-layouts.txt");

    /// <summary>
    /// Layouts que o próprio NerdKeys pôs na lista do Windows. Na primeira vez, recupera
    /// os de versões antigas pelo log ("InstallLayoutOrTip(...) = True").
    /// </summary>
    private static List<string> ReadAdded()
    {
        try
        {
            if (System.IO.File.Exists(AddedFile))
                return new List<string>(System.IO.File.ReadAllLines(AddedFile)).FindAll(l => l.Length > 0);
            var found = new List<string>();
            if (System.IO.File.Exists(CrashLog.FilePath))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                    System.IO.File.ReadAllText(CrashLog.FilePath), @"InstallLayoutOrTip\(([0-9A-Fa-f]{4}:[^)]+)\) = True"))
                    if (!found.Contains(m.Groups[1].Value)) found.Add(m.Groups[1].Value);
            // Até a 3.3 o "Automático" punha o EUA-Internacional no idioma do Windows.
            // Agora o Automático usa o layout do Mac, então esse sai da lista também.
            string oldAuto = $"{DefaultInputLanguage():X4}:{UsInternationalKlid}";
            if (LayoutCatalog.IsInstalled(LayoutCatalog.MacIntlKlid)
                && Array.Exists(LoadedLayouts(), h => string.Equals(TipFromHkl(h), oldAuto, StringComparison.OrdinalIgnoreCase))
                && !found.Exists(t => t.Equals(oldAuto, StringComparison.OrdinalIgnoreCase)))
                found.Add(oldAuto);
            return found;
        }
        catch { return new List<string>(); }
    }

    private static void WriteAdded(List<string> tips)
    {
        try
        {
            System.IO.Directory.CreateDirectory(CrashLog.Directory);
            System.IO.File.WriteAllLines(AddedFile, tips);
        }
        catch { }
    }

    private static void RememberAdded(string tip)
    {
        lock (AddedGate)
        {
            var tips = ReadAdded();
            if (!tips.Exists(t => t.Equals(tip, StringComparison.OrdinalIgnoreCase))) tips.Add(tip);
            WriteAdded(tips);
        }
    }

    /// <summary>
    /// Tira da lista do Windows os layouts que o NerdKeys adicionou e não usa mais (ex.: o
    /// EUA-Internacional da 3.3 depois de passar para o layout do Mac), para sobrar só o
    /// layout do outro teclado + o do Magic Keyboard. Nunca tira o layout padrão do Windows
    /// nem um que a pessoa já tinha (só os que o NerdKeys pôs).
    /// </summary>
    private static void RemoveUnusedAdded(string? keep, string? alsoKeep)
    {
        lock (AddedGate)
        {
            var tips = ReadAdded();
            if (tips.Count == 0) { WriteAdded(tips); return; }
            IntPtr def = IntPtr.Zero;
            string? defTip = SystemParametersInfo(SPI_GETDEFAULTINPUTLANG, 0, ref def, 0) ? TipFromHkl(def) : null;
            var left = new List<string>();
            foreach (var tip in tips)
            {
                if (tip.Equals(keep, StringComparison.OrdinalIgnoreCase)
                    || tip.Equals(alsoKeep, StringComparison.OrdinalIgnoreCase)
                    || tip.Equals(defTip, StringComparison.OrdinalIgnoreCase)) { left.Add(tip); continue; }
                bool ok = false;
                try { ok = InstallLayoutOrTip(tip, ILOT_UNINSTALL); } catch { }
                CrashLog.Info("layout", $"removido da lista do Windows: {tip} ({(ok ? "ok" : "falhou")})");
                if (!ok) left.Add(tip);
            }
            WriteAdded(left);
        }
    }

    /// <summary>
    /// Tip automático: idioma do layout padrão do Windows + EUA-Internacional
    /// (ex.: Português (Brasil) → "0416:00020409").
    /// </summary>
    public static string AutoTip()
    {
        ushort lang = DefaultInputLanguage();
        return $"{lang:X4}:{LayoutCatalog.AutoKlid(lang)}";
    }

    /// <summary>Idioma do layout de entrada padrão do Windows (LANGID).</summary>
    public static ushort DefaultInputLanguage()
    {
        IntPtr hkl = IntPtr.Zero;
        if (SystemParametersInfo(SPI_GETDEFAULTINPUTLANG, 0, ref hkl, 0) && hkl != IntPtr.Zero)
            return (ushort)(hkl.ToInt64() & 0xFFFF);
        return (ushort)(GetKeyboardLayout(0).ToInt64() & 0xFFFF);
    }

    private static void InstallLayout(string tip, ushort lang)
    {
        try
        {
            bool ok = InstallLayoutOrTip(tip, 0);
            CrashLog.Info("layout", $"InstallLayoutOrTip({tip}) = {ok}");
            if (ok) { RememberAdded(tip); return; }
        }
        catch (Exception ex) { CrashLog.Info("layout", $"InstallLayoutOrTip indisponível: {ex.Message}"); }

        // Plano B: lista de idiomas do usuário pelo PowerShell (sem admin).
        try
        {
            string tag = CultureInfo.GetCultureInfo(lang).Name;
            string script =
                "$l = Get-WinUserLanguageList; " +
                $"$x = $l | Where-Object LanguageTag -eq '{tag}'; " +
                $"if (-not $x) {{ $l.Add('{tag}'); $x = $l | Where-Object LanguageTag -eq '{tag}' }}; " +
                $"if ($x.InputMethodTips -notcontains '{tip}') {{ $x.InputMethodTips.Add('{tip}') }}; " +
                "Set-WinUserLanguageList $l -Force";
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -Command \"" + script + "\"",
                CreateNoWindow = true,
                UseShellExecute = false,
            });
            p?.WaitForExit(15000);
            RememberAdded(tip);
        }
        catch (Exception ex) { CrashLog.Info("layout", $"Set-WinUserLanguageList falhou: {ex.Message}"); }
    }

    /// <summary>
    /// Janela que deve receber o pedido de troca (a com o foco, dentro do app em
    /// primeiro plano) e o layout em uso nela.
    /// </summary>
    private static IntPtr ForegroundTarget(out IntPtr currentHkl)
    {
        currentHkl = IntPtr.Zero;
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return IntPtr.Zero;
        uint tid = GetWindowThreadProcessId(fg, out _);
        currentHkl = GetKeyboardLayout(tid);
        var info = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };
        if (GetGUIThreadInfo(tid, ref info) && info.hwndFocus != IntPtr.Zero) return info.hwndFocus;
        return fg;
    }

    private static bool RequestLayout(IntPtr target, out int error, IntPtr hkl)
    {
        error = 0;
        if (target == IntPtr.Zero) { error = -1; return false; } // nenhuma janela em primeiro plano
        if (PostMessage(target, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl)) return true;
        error = Marshal.GetLastWin32Error();
        // A janela com o foco recusou: tenta a janela de primeiro plano dela.
        IntPtr fg = GetForegroundWindow();
        if (fg != IntPtr.Zero && fg != target && PostMessage(fg, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl)) return true;
        return false;
    }

    /// <summary>
    /// A primeira tecla depois de trocar de teclado já chegou ao app no layout antigo
    /// (o Windows só diz de qual aparelho ela veio depois de entregá-la). Se ela saiu
    /// diferente do que sairia no layout novo, desfaz e digita de novo: Backspace (ou
    /// Espaço + Backspace, se no layout antigo ela era um acento pendente) e a mesma
    /// tecla física, que o app já lê no layout novo. O pedido de troca foi postado
    /// antes, e mensagens postadas passam na frente das teclas na fila do app.
    /// </summary>
    private static void RetypeFirstKey(IntPtr oldHkl, IntPtr newHkl, ushort scan, bool e0)
    {
        try
        {
            if (scan == 0 || oldHkl == IntPtr.Zero) return;
            // Atalhos (Ctrl, Alt, AltGr, ⊞/⌘) não digitam texto: nada a corrigir.
            if (KeyDown(VK_CONTROL) || KeyDown(VK_MENU) || KeyDown(VK_LWIN) || KeyDown(VK_RWIN)) return;

            var state = new byte[256];
            if (KeyDown(VK_SHIFT)) state[VK_SHIFT] = 0x80;
            if ((GetKeyState(VK_CAPITAL) & 1) != 0) state[VK_CAPITAL] = 0x01;

            var before = Translate(scan, e0, state, oldHkl);
            var after = Translate(scan, e0, state, newHkl);
            var plan = PlanRetype(before, after);
            if (plan.Count == 0) return;

            var inputs = new List<INPUT>();
            foreach (var step in plan)
            {
                if (step == RetypeStep.Space) AddScan(inputs, 0x39, false);
                else if (step == RetypeStep.Backspace) AddScan(inputs, 0x0E, false);
                else AddScan(inputs, scan, e0);
            }
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        }
        catch (Exception ex) { CrashLog.Write(ex, "layout"); }
    }

    /// <summary>Passos para redigitar a primeira tecla no layout novo.</summary>
    public enum RetypeStep { Space, Backspace, Key }

    /// <summary>
    /// O que a tecla produz num layout: texto (vazio = nada) e se é acento pendente.
    /// </summary>
    public readonly record struct KeyResult(string Text, bool Dead);

    /// <summary>
    /// Decide como redigitar (função pura, testada). Vazio quando a tecla dá o mesmo
    /// resultado nos dois layouts ou quando não digita nada em nenhum deles.
    /// </summary>
    public static List<RetypeStep> PlanRetype(KeyResult before, KeyResult after)
    {
        var plan = new List<RetypeStep>();
        if (before == after) return plan;
        if (!before.Dead && before.Text.Length == 0 && !after.Dead && after.Text.Length == 0) return plan;

        // Acento pendente no layout antigo: Espaço o solta como caractere e o
        // Backspace o apaga, deixando o app sem acento à espera.
        if (before.Dead) { plan.Add(RetypeStep.Space); plan.Add(RetypeStep.Backspace); }
        else if (before.Text.Length > 0) { for (int i = 0; i < before.Text.Length; i++) plan.Add(RetypeStep.Backspace); }
        plan.Add(RetypeStep.Key);
        return plan;
    }

    private static KeyResult Translate(ushort scan, bool e0, byte[] state, IntPtr hkl)
    {
        uint vk = MapVirtualKeyEx(scan | (e0 ? 0xE000u : 0u), MAPVK_VSC_TO_VK_EX, hkl);
        if (vk == 0) return new KeyResult("", false);
        var buf = new StringBuilder(8);
        // Flag 4: não mexe no estado de acento pendente (Windows 10 1607+).
        int n = ToUnicodeEx(vk, scan, state, buf, buf.Capacity, 4, hkl);
        // Acento pendente: o buffer traz o acento (ex.: ~ no ABNT, ' no EUA-Internacional),
        // para diferenciar acentos diferentes na mesma tecla física.
        if (n < 0) return new KeyResult(buf.Length > 0 ? buf.ToString(0, 1) : "?", true);
        string text = n > 0 ? buf.ToString(0, Math.Min(n, buf.Length)) : "";
        // Controles (Enter, Tab, Esc, Backspace) são iguais em qualquer layout.
        if (text.Length == 1 && char.IsControl(text[0])) text = "";
        return new KeyResult(text, false);
    }

    private static void AddScan(List<INPUT> inputs, ushort scan, bool e0)
    {
        uint flags = KEYEVENTF_SCANCODE | (e0 ? KEYEVENTF_EXTENDEDKEY : 0);
        foreach (bool up in new[] { false, true })
        {
            inputs.Add(new INPUT
            {
                type = INPUT_KEYBOARD,
                ki = new KEYBDINPUT
                {
                    wScan = scan,
                    dwFlags = flags | (up ? KEYEVENTF_KEYUP : 0),
                    dwExtraInfo = NativeMethods.InjectedMarker,
                },
            });
        }
    }

    private static bool KeyDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    /// <summary>O HKL como está na lista do Windows (compara só os 32 bits baixos), ou zero.</summary>
    private static IntPtr FindLoaded(IntPtr hkl)
    {
        foreach (var h in LoadedLayouts()) if (SameHkl(h, hkl)) return h;
        return IntPtr.Zero;
    }

    /// <summary>Compara HKLs pelos 32 bits baixos (o 64 bits pode estender o sinal).</summary>
    public static bool SameHkl(IntPtr a, IntPtr b) =>
        (a.ToInt64() & 0xFFFFFFFFL) == (b.ToInt64() & 0xFFFFFFFFL);

    /// <summary>Layouts na lista de idiomas do usuário (os que o Win+Espaço alterna).</summary>
    public static IntPtr[] LoadedLayouts()
    {
        int n = GetKeyboardLayoutList(0, null);
        if (n <= 0) return Array.Empty<IntPtr>();
        var list = new IntPtr[n];
        n = GetKeyboardLayoutList(n, list);
        if (n < list.Length) Array.Resize(ref list, Math.Max(n, 0));
        return list;
    }

    // ------------------------------------------------------------------ nomes

    /// <summary>Converte um HKL carregado em tip "LLLL:KKKKKKKK" (para gravar na opção).</summary>
    public static string? TipFromHkl(IntPtr hkl)
    {
        long v = hkl.ToInt64();
        ushort lang = (ushort)(v & 0xFFFF);
        ushort device = (ushort)((v >> 16) & 0xFFFF);
        string? klid = null;
        if ((device & 0xF000) == 0xF000)
        {
            int layoutId = device & 0x0FFF;
            try
            {
                using var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts");
                if (root != null)
                {
                    foreach (var name in root.GetSubKeyNames())
                    {
                        using var k = root.OpenSubKey(name);
                        if (k?.GetValue("Layout Id") is string id &&
                            int.TryParse(id, NumberStyles.HexNumber, null, out int parsed) && parsed == layoutId)
                        {
                            klid = name.ToUpperInvariant();
                            break;
                        }
                    }
                }
            }
            catch { }
        }
        else
        {
            klid = device.ToString("X8");
        }
        return klid == null ? null : $"{lang:X4}:{klid}";
    }

    /// <summary>Nome amigável de um tip, ex.: "Português (Brasil) – Estados Unidos-Internacional".</summary>
    public static string DescribeTip(string tip)
    {
        if (!TryParseTip(tip, out ushort lang, out string klid)) return tip;
        if (ImeName(tip) is string ime) klid = tip;
        string language;
        try { language = CultureInfo.GetCultureInfo(lang).NativeName; } catch { language = $"{lang:X4}"; }
        if (language.Length > 0) language = char.ToUpper(language[0]) + language[1..];
        return $"{language} – {LayoutName(klid)}";
    }

    /// <summary>Nome do layout no idioma do Windows (ex.: "Estados Unidos-Internacional").</summary>
    public static string LayoutName(string klid)
    {
        if (IsImeTip(klid))
        {
            // "Microsoft IME" existe em japonês e em coreano: mostra o idioma junto.
            string ime = ImeName(klid) ?? klid;
            try
            {
                var c = CultureInfo.GetCultureInfo(ushort.Parse(klid[..4], NumberStyles.HexNumber));
                string lang = c.DisplayName;
                if (lang.Length > 0) return $"{char.ToUpper(lang[0])}{lang[1..]} – {ime}";
            }
            catch { }
            return ime;
        }
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{klid}");
            if (k?.GetValue("Layout Display Name") is string res && res.StartsWith('@'))
            {
                var sb = new StringBuilder(256);
                if (SHLoadIndirectString(res, sb, sb.Capacity, IntPtr.Zero) == 0) return sb.ToString();
            }
            if (k?.GetValue("Layout Text") is string text) return text;
        }
        catch { }
        return klid;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<long, bool> MacHkl = new();

    /// <summary>
    /// true quando o app da frente está com um layout do Mac do NerdKeys (usado pelo hook
    /// para o ⌥ esquerdo digitar os símbolos). Rápido: o resultado por HKL fica em cache.
    /// </summary>
    /// <summary>Idioma (LANGID) do layout em uso no app da frente.</summary>
    public static ushort ForegroundLanguage()
    {
        IntPtr fg = GetForegroundWindow();
        IntPtr hkl = GetKeyboardLayout(fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, out _));
        return (ushort)(hkl.ToInt64() & 0xFFFF);
    }

    public static bool IsMacLayoutInForeground()
    {
        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return false;
        IntPtr hkl = GetKeyboardLayout(GetWindowThreadProcessId(fg, out _));
        long key = hkl.ToInt64() & 0xFFFFFFFFL;
        if ((key >> 28) != 0xF) return false; // layouts do Mac sempre têm Layout Id (F0xx)
        return MacHkl.GetOrAdd(key, k =>
        {
            var tip = TipFromHkl(hkl);
            return tip != null && TryParseTip(tip, out _, out var klid) && LayoutCatalog.IsMacKlid(klid);
        });
    }

    // ------------------------------------------------------------------ prévia

    /// <summary>O que uma tecla digita: normal, com Shift e com ⌥ direito (AltGr); "*" no fim = acento.</summary>
    public readonly record struct KeyFace(string Normal, string Shift, string AltGr);

    /// <summary>
    /// Como cada tecla (por scan code) sai num layout, para desenhar a prévia. Usa o
    /// layout já carregado no Windows quando houver (qualquer idioma); senão carrega só
    /// para ler e descarrega em seguida.
    /// </summary>
    public static Dictionary<ushort, KeyFace> Preview(string klid, IEnumerable<ushort> scans)
    {
        var result = new Dictionary<ushort, KeyFace>();
        if (IsImeTip(klid)) klid = "00000409"; // IMEs digitam pelas teclas do layout americano
        IntPtr hkl = IntPtr.Zero;
        bool loadedHere = false;
        foreach (var h in LoadedLayouts())
        {
            var tip = TipFromHkl(h);
            if (tip != null && tip.EndsWith(":" + klid, StringComparison.OrdinalIgnoreCase)) { hkl = h; break; }
        }
        if (hkl == IntPtr.Zero)
        {
            var before = LoadedLayouts();
            hkl = LoadKeyboardLayout(klid, KLF_NOTELLSHELL);
            loadedHere = hkl != IntPtr.Zero && !Array.Exists(before, h => SameHkl(h, hkl));
        }
        if (hkl == IntPtr.Zero) return result;
        try
        {
            var normal = new byte[256];
            var shift = new byte[256]; shift[VK_SHIFT] = 0x80;
            var altgr = new byte[256]; altgr[VK_CONTROL] = 0x80; altgr[VK_MENU] = 0x80;
            foreach (var sc in scans)
            {
                result[sc] = new KeyFace(Face(sc, normal, hkl), Face(sc, shift, hkl), Face(sc, altgr, hkl));
            }
        }
        finally
        {
            if (loadedHere) UnloadKeyboardLayout(hkl);
        }
        return result;
    }

    private static string Face(ushort scan, byte[] state, IntPtr hkl)
    {
        var r = Translate(scan, false, state, hkl);
        if (r.Dead) return r.Text + "*";
        return r.Text.Length == 1 && !char.IsWhiteSpace(r.Text[0]) ? r.Text : "";
    }

    // ------------------------------------------------------------------ funções puras (testadas)

    /// <summary>
    /// true para o caminho de um aparelho Apple: Bluetooth (VID 004C, fonte Bluetooth SIG,
    /// "VID&amp;0001004c") ou cabo (VID 05AC, "VID_05AC" ou "VID&amp;000205ac").
    /// </summary>
    public static bool IsAppleDevicePath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        string p = path.ToUpperInvariant();
        return p.Contains("VID&0001004C") || p.Contains("VID_05AC") || p.Contains("VID&000205AC")
            || p.Contains("VID_004C&"); // alguns caminhos BLE usam a forma curta
    }

    /// <summary>true para um tip de IME: "LLLL:{CLSID}{perfil}".</summary>
    public static bool IsImeTip(string? tip) =>
        tip is { Length: 81 } && tip[4] == ':' && tip[5] == '{' && tip[42] == '}' && tip[43] == '{' && tip[80] == '}';

    /// <summary>Nome de um IME instalado no Windows (registro do TSF), ou null.</summary>
    public static string? ImeName(string tip)
    {
        if (!IsImeTip(tip)) return null;
        try
        {
            string clsid = tip.Substring(5, 38), profile = tip.Substring(43, 38);
            using var k = Registry.LocalMachine.OpenSubKey(
                $@"SOFTWARE\Microsoft\CTF\TIP\{clsid}\LanguageProfile\0x0000{tip[..4]}\{profile}");
            if (k == null) return null;
            if (k.GetValue("Display Description") is string res && res.StartsWith('@'))
            {
                var sb = new StringBuilder(256);
                if (SHLoadIndirectString(res, sb, sb.Capacity, IntPtr.Zero) == 0 && sb.Length > 0) return sb.ToString();
            }
            return k.GetValue("Description") as string;
        }
        catch { return null; }
    }

    /// <summary>Lê "LLLL:KKKKKKKK" ou o tip de um IME ("LLLL:{CLSID}{perfil}").</summary>
    public static bool TryParseTip(string? tip, out ushort lang, out string klid)
    {
        lang = 0;
        klid = "";
        if (string.IsNullOrWhiteSpace(tip)) return false;
        var parts = tip.Split(':');
        if (parts.Length != 2 || parts[0].Length != 4) return false;
        if (!ushort.TryParse(parts[0], NumberStyles.HexNumber, null, out lang)) return false;
        if (IsImeTip(tip))
        {
            // IME (chinês, japonês, coreano): o HKL é o do idioma com o layout base dele.
            klid = $"0000{lang:X4}";
            return true;
        }
        if (parts[1].Length != 8) return false;
        if (!uint.TryParse(parts[1], NumberStyles.HexNumber, null, out _)) return false;
        klid = parts[1].ToUpperInvariant();
        return true;
    }

    /// <summary>
    /// HKL que o Windows usa para idioma + KLID. Layouts variantes (com "Layout Id" no
    /// registro, como o EUA-Internacional = 0001) viram 0xF00n_LLLL; os demais usam a
    /// parte baixa do KLID: 0xKKKK_LLLL.
    /// </summary>
    public static IntPtr ComputeHkl(ushort lang, string klid, int? layoutId)
    {
        uint k = uint.Parse(klid, NumberStyles.HexNumber);
        uint device = layoutId is int id ? 0xF000u | (uint)(id & 0x0FFF) : (k & 0xFFFF);
        // O HKL é um handle de 32 bits que o Windows de 64 bits devolve com extensão de
        // sinal (F0010416 vira FFFFFFFFF0010416): converte via int para bater com a lista.
        return new IntPtr(unchecked((int)((device << 16) | lang)));
    }

    private static int? ReadLayoutId(string klid)
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{klid}");
            if (k?.GetValue("Layout Id") is string id && int.TryParse(id, NumberStyles.HexNumber, null, out int v))
                return v;
        }
        catch { }
        return null;
    }

    private static string? GetDeviceName(IntPtr hDevice)
    {
        uint size = 0;
        GetRawInputDeviceInfo(hDevice, RIDI_DEVICENAME, null, ref size);
        if (size == 0) return null;
        var sb = new StringBuilder((int)size + 1);
        return GetRawInputDeviceInfo(hDevice, RIDI_DEVICENAME, sb, ref size) > 0 ? sb.ToString() : null;
    }

    // ------------------------------------------------------------------ Win32

    private const uint WM_TIMER = 0x0113;
    private const int PresenceTimerId = 1;
    [DllImport("user32.dll")] private static extern IntPtr SetTimer(IntPtr hwnd, IntPtr id, uint ms, IntPtr proc);
    private static IntPtr SetTimer(IntPtr hwnd, int id, uint ms, IntPtr proc) => SetTimer(hwnd, (IntPtr)id, ms, proc);
    [DllImport("user32.dll")] private static extern bool KillTimer(IntPtr hwnd, IntPtr id);
    private static bool KillTimer(IntPtr hwnd, int id) => KillTimer(hwnd, (IntPtr)id);

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICELIST { public IntPtr hDevice; public uint dwType; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputDeviceList([In, Out] RAWINPUTDEVICELIST[]? list, ref uint count, uint size);

    private const uint WM_QUIT = 0x0012, WM_INPUT = 0x00FF, WM_INPUT_DEVICE_CHANGE = 0x00FE, WM_WTSSESSION_CHANGE = 0x02B1;
    private const long WTS_CONSOLE_CONNECT = 0x1, WTS_REMOTE_CONNECT = 0x3, WTS_SESSION_LOGON = 0x5, WTS_SESSION_UNLOCK = 0x8;
    private const uint NOTIFY_FOR_THIS_SESSION = 0;
    [DllImport("wtsapi32.dll", SetLastError = true)] private static extern bool WTSRegisterSessionNotification(IntPtr hwnd, uint flags);
    [DllImport("wtsapi32.dll")] private static extern bool WTSUnRegisterSessionNotification(IntPtr hwnd);
    private const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
    private const uint RIDEV_INPUTSINK = 0x00000100, RIDEV_DEVNOTIFY = 0x00002000;
    private const uint RID_INPUT = 0x10000003, RIDI_DEVICENAME = 0x20000007;
    private const uint RIM_TYPEKEYBOARD = 1;
    private const ushort RI_KEY_BREAK = 1, RI_KEY_E0 = 2;
    private const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_CAPITAL = 0x14, VK_LWIN = 0x5B, VK_RWIN = 0x5C;
    private const uint MAPVK_VSC_TO_VK_EX = 3;
    private const uint INPUT_KEYBOARD = 1, KEYEVENTF_EXTENDEDKEY = 0x1, KEYEVENTF_KEYUP = 0x2, KEYEVENTF_SCANCODE = 0x8;

    // INPUT só com o teclado: o union tem o tamanho do MOUSEINPUT, então o tamanho é fixado.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct INPUT
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk, wScan;
        public uint dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    private const uint KLF_NOTELLSHELL = 0x80;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadKeyboardLayout(string klid, uint flags);
    [DllImport("user32.dll")] private static extern bool UnloadKeyboardLayout(IntPtr hkl);
    [DllImport("user32.dll")] private static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] private static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] private static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr hkl);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, StringBuilder buf, int size, uint flags, IntPtr hkl);
    private const uint SPI_GETDEFAULTINPUTLANG = 0x0059;
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private delegate IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public uint cbSize, style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam, lParam;
        public uint time;
        public int x, y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort usUsagePage, usUsage;
        public uint dwFlags;
        public IntPtr hwndTarget;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint dwType, dwSize;
        public IntPtr hDevice, wParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWKEYBOARD
    {
        public ushort MakeCode, Flags, Reserved, VKey;
        public uint Message, ExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public uint cbSize, flags;
        public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public RECT rcCaret;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WNDCLASSEX wc);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(uint exStyle, string cls, string name, uint style, int x, int y, int w, int h,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern int GetMessage(out MSG msg, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG msg);
    [DllImport("user32.dll")] private static extern IntPtr DispatchMessage(ref MSG msg);
    [DllImport("user32.dll")] private static extern bool PostThreadMessage(uint threadId, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(IntPtr hRawInput, uint command, IntPtr data, ref uint size, uint headerSize);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfo(IntPtr hDevice, uint command, StringBuilder? data, ref uint size);

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(uint threadId);
    [DllImport("user32.dll")] private static extern int GetKeyboardLayoutList(int n, IntPtr[]? list);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);
    [DllImport("user32.dll")] private static extern bool SystemParametersInfo(uint action, uint param, ref IntPtr value, uint winIni);

    [DllImport("input.dll", CharSet = CharSet.Unicode)]
    private static extern bool InstallLayoutOrTip(string tip, uint flags);
    private const uint ILOT_UNINSTALL = 0x00000001;

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    private static extern int SHLoadIndirectString(string source, StringBuilder output, int size, IntPtr reserved);
}
