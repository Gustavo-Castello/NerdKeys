using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using NerdKeys.Core;

namespace NerdKeys.UI;

/// <summary>
/// Ponto de entrada da aplicação. Configura injeção de dependência, carrega o
/// appsettings.json, inicia o hook de teclado e mantém um ícone na bandeja do sistema.
/// </summary>
public partial class App : System.Windows.Application
{
    private readonly AppConfig _config;
    private readonly KeyMapperOptions _options;
    private readonly KeyRemapper _remapper;
    private readonly KeyboardHook _hook;
    private BrightnessOsd? _brightnessOsd;
    private ChargingOsd? _chargingOsd;
    private System.Windows.Threading.DispatcherTimer? _chargeTimer;
    private bool _chargeBusy;
    private bool? _wasCharging;
    private readonly NotifyIcon _tray;
    private MainWindow? _mainWindow;
    private ToolStripMenuItem? _miToggle;
    private ToolStripMenuItem? _miStatus;
    private ToolStripMenuItem? _miStartup;
    private ToolStripMenuItem? _miApple;
    private ToolStripMenuItem? _miAppleFull;
    private ToolStripMenuItem? _miPatch;
    private ToolStripMenuItem? _miCable;
    private bool _cableBusy;
    private ToolStripMenuItem? _miUpdate;
    private ToolStripMenuItem? _miAutoUpdate;
    private System.Windows.Forms.Timer? _updateTimer;
    private UpdateInfo? _pendingUpdate;
    private bool _updating;
    private AppleKeyboardWatcher? _appleWatcher;
    private KeyboardLayoutSwitcher? _layoutSwitcher;
    private bool _autoPatching;
    private System.Windows.Threading.DispatcherTimer? _topRowTimer;
    private System.Windows.Threading.DispatcherTimer? _usbTimer;
    private bool _usbWasPlugged;
    private bool _startupPairChecked;
    private bool _btWasPaired;
    private int _unpairedTicks;
    private DateTime _pairQuietUntil = DateTime.MinValue;
    private bool _usbChecking;
    private PairWindow? _pairWindow;
    private bool _hookEnabled = true;
    private Exception? _hookStartError;
    private SingleInstance? _instance;
    private int _uiErrors;
    private DateTime _uiErrorsSince = DateTime.UtcNow;

    public App()
    {
        // ---------- Carrega configuração ----------
        _config = new AppConfig();
        CrashLog.Directory = _config.ConfigDirectory;
        _options = _config.Load();
        Loc.Apply(_options.Language);

        // ---------- Uma cópia só ----------
        // Duas cópias = dois hooks = cada tecla mapeada dispara duas vezes. A segunda
        // cópia pede à primeira para abrir a janela e sai antes de instalar qualquer hook.
        bool atStartup = StartupRegistrar.LaunchedAtStartup(Environment.GetCommandLineArgs());
        _instance = SingleInstance.Acquire();
        if (!_instance.IsFirst)
        {
            // Aberto pela inicialização (tarefa de logon + chave Run): a outra cópia já
            // está rodando, então sai sem abrir janela nenhuma.
            if (atStartup) { _instance.Dispose(); Environment.Exit(0); }
            if (!_instance.SignalFirst())
                System.Windows.MessageBox.Show(Loc.T("msg.alreadyRunning"), "NerdKeys",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            _instance.Dispose();
            Environment.Exit(0);
        }

        // Quem vem do MacKeyMapper: "Iniciar com o Windows" passa a abrir o NerdKeys.
        LegacyMigration.MigrateStartup();
        StartupRegistrar.AddStartupArg();

        // A tarefa de logon abre o app sempre; "Iniciar com o Windows" desligado = fecha.
        if (atStartup && !_config.IsFirstRun && !StartupRegistrar.IsEnabled())
        {
            _instance.Dispose();
            Environment.Exit(0);
        }

        // Instalação nova: já deixa abrindo com o Windows, senão o teclado para de
        // funcionar no próximo reinício até alguém abrir o app na mão.
        if (_config.IsFirstRun && _options.StartWithWindows && !StartupRegistrar.IsEnabled())
            StartupRegistrar.SetEnabled(true);

        // ---------- Erros inesperados: registra e segue ----------
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => CrashLog.Write(e.ExceptionObject as Exception, "fatal");
        TaskScheduler.UnobservedTaskException += (_, e) => { CrashLog.Write(e.Exception, "task"); e.SetObserved(); };

        // ---------- Monta os componentes ----------
        _remapper = new KeyRemapper(_options.Maps, _options.LogKeyEvents);
        // fn e Lock chegam como F24/F23 depois do ajuste do descritor HID em
        // cache (tools/hid-probe/patch-fn-lock.ps1). Sem driver de kernel.
        _hook = new KeyboardHook(_remapper)
        {
            AppleEditingShortcuts = _options.AppleEditingShortcuts,
            AppleFullMode = _options.AppleFullMode,
            OptionTypesSymbols = KeyboardLayoutSwitcher.IsMacLayoutInForeground,
            ForegroundLanguage = KeyboardLayoutSwitcher.ForegroundLanguage,
            // Ações do Mac só com o teclado Apple conectado e em uso. Sem o vigia do Raw
            // Input (ainda abrindo ou falhou), mantém o comportamento de antes.
            AppleKeysActive = () => _layoutSwitcher is not { IsRunning: true } s || s.AppleKeysActive,
            AppleKeySeen = () => _layoutSwitcher?.MarkAppleKey(),
        };

        // ---------- Inicia o hook de teclado ----------
        try
        {
            _hook.Start();
        }
        catch (Exception ex)
        {
            // Não derruba o app: o usuário ainda pode abrir a configuração e ver o erro.
            _hookStartError = ex;
        }

        // Menu da bandeja (WinForms) no mesmo tema. Vale para o processo todo, então uma
        // troca de tema com o app aberto chega ao menu no próximo início.
        try
        {
#pragma warning disable WFO5001 // API de modo de cor do WinForms ainda marcada como experimental
            System.Windows.Forms.Application.SetColorMode((_options.Theme ?? "auto") switch
            {
                "dark" => SystemColorMode.Dark,
                "light" => SystemColorMode.Classic,
                _ => SystemColorMode.System,
            });
#pragma warning restore WFO5001
        }
        catch { /* sem suporte: menu claro */ }

        // ---------- Ícone e menu da bandeja ----------
        _tray = new NotifyIcon
        {
            Text = "NerdKeys",
            Visible = true,
            Icon = LoadTrayIcon() ?? TryLoadIcon() ?? SystemIcons.Application,
        };

        var menu = new ContextMenuStrip();

        // Cabeçalho de status (somente leitura), atualizado ao abrir o menu.
        _miStatus = new ToolStripMenuItem(Loc.T("tray.status.app")) { Enabled = false };
        menu.Items.Add(_miStatus);
        menu.Items.Add(new ToolStripSeparator());

        var miOpen = new ToolStripMenuItem(Loc.T("tray.open"));
        miOpen.Click += (_, _) => ShowMainWindow();
        menu.Items.Add(miOpen);

        _miToggle = new ToolStripMenuItem(Loc.T("tray.pause"));
        _miToggle.Click += (_, _) => ToggleHook();
        menu.Items.Add(_miToggle);

        _miStartup = new ToolStripMenuItem(Loc.T("tray.startup")) { CheckOnClick = true };
        _miStartup.Click += (_, _) => StartupRegistrar.SetEnabled(_miStartup.Checked);
        menu.Items.Add(_miStartup);

        _miApple = new ToolStripMenuItem(Loc.T("tray.macShortcuts")) { CheckOnClick = true };
        _miApple.Click += (_, _) =>
        {
            _hook.AppleEditingShortcuts = _miApple.Checked;
            _options.AppleEditingShortcuts = _miApple.Checked;
            try { _config.Save(_options); } catch { /* segue em memória */ }
        };
        menu.Items.Add(_miApple);

        _miAppleFull = new ToolStripMenuItem(Loc.T("tray.macFull")) { CheckOnClick = true };
        _miAppleFull.Click += (_, _) =>
        {
            _hook.AppleFullMode = _miAppleFull.Checked;
            _options.AppleFullMode = _miAppleFull.Checked;
            try { _config.Save(_options); } catch { /* segue em memória */ }
        };
        menu.Items.Add(_miAppleFull);

        _miPatch = new ToolStripMenuItem(Loc.T("tray.patch"))
        {
            ToolTipText = Loc.T("tray.patch.tip"),
        };
        _miPatch.Click += (_, _) => _ = ApplyPatchManuallyAsync();
        menu.Items.Add(_miPatch);

        _miCable = new ToolStripMenuItem(Loc.T("tray.cable"))
        {
            ToolTipText = Loc.T("tray.cable.tip"),
        };
        _miCable.Click += (_, _) => _ = SetCableChargeOnlyAsync(!CableChargeOnly.IsEnabled());
        menu.Items.Add(_miCable);

        var miPair = new ToolStripMenuItem(Loc.T("tray.pair"));
        miPair.Click += (_, _) => ShowPairWindow();
        menu.Items.Add(miPair);

        var miFolder = new ToolStripMenuItem(Loc.T("tray.openFolder"));
        miFolder.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = _config.ConfigDirectory, UseShellExecute = true }); }
            catch { /* ignora */ }
        };
        menu.Items.Add(miFolder);

        var miReport = new ToolStripMenuItem(Loc.T("tray.report"));
        miReport.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo { FileName = ProjectUrl + "/issues/new/choose", UseShellExecute = true }); }
            catch { /* sem navegador */ }
        };
        menu.Items.Add(miReport);

        menu.Items.Add(new ToolStripSeparator());

        _miUpdate = new ToolStripMenuItem(Loc.T("tray.checkUpdates"));
        _miUpdate.Click += (_, _) => _ = OnUpdateMenuClickAsync();
        menu.Items.Add(_miUpdate);

        _miAutoUpdate = new ToolStripMenuItem(Loc.T("tray.updateNotices")) { CheckOnClick = true, Checked = _options.CheckForUpdates };
        _miAutoUpdate.Click += (_, _) =>
        {
            _options.CheckForUpdates = _miAutoUpdate.Checked;
            try { _config.Save(_options); } catch { /* segue em memória */ }
        };
        menu.Items.Add(_miAutoUpdate);

        var miNerd = new ToolStripMenuItem($"Powered by NerdWork · v{UpdateChecker.CurrentVersion}");
        miNerd.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo { FileName = ProjectUrl, UseShellExecute = true }); }
            catch { /* sem navegador */ }
        };
        menu.Items.Add(miNerd);

        var miExit = new ToolStripMenuItem(Loc.T("tray.exit"));
        miExit.Click += (_, _) => ExitApplication();
        menu.Items.Add(miExit);

        // Mantém o menu e a dica do ícone em dia com o estado real.
        menu.Opening += (_, _) => RefreshTrayMenu();

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowMainWindow();

        // Indicador de brilho na tela (o Windows só mostra o dele para as teclas do notebook).
        MonitorBrightness.BrightnessChanged += valor =>
            Dispatcher.BeginInvoke(() => (_brightnessOsd ??= new BrightnessOsd()).ShowValue(valor));

        // Não encerra o app quando a janela principal fecha; a bandeja mantém o processo vivo.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
    }

    /// <summary>Layout do Magic Keyboard ("auto", "off" ou "LLLL:KKKKKKKK"): aplica e salva.</summary>
    public void SetAppleKeyboardLayout(string setting)
    {
        _options.AppleKeyboardLayout = setting;
        if (_layoutSwitcher != null) _layoutSwitcher.Setting = setting;
        try { _config.Save(_options); } catch { /* segue em memória */ }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Tema claro/escuro (segue o Windows no automático, inclusive se ele mudar com o app aberto).
        Theme.Apply(_options.Theme);
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        // Outra cópia foi aberta (atalho, menu Iniciar): mostra a janela desta.
        _instance?.ListenForActivation(() => Dispatcher.BeginInvoke(new Action(ShowMainWindow)));

        if (_config.RecoveredBackupPath != null)
        {
            _tray.ShowBalloonTip(10000, "NerdKeys",
                Loc.T("msg.config.recovered", _config.RecoveredBackupPath), ToolTipIcon.Warning);
        }

        if (_hookStartError != null)
        {
            System.Windows.MessageBox.Show(
                Loc.T("msg.hookFailed", _hookStartError.Message),
                Loc.T("msg.hookFailed.title"), MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // Ativação automática: no primeiro início com o driver presente, aplica o
        // layout do Mac (F1–F12, botão de bloqueio e fn+Delete) sem pedir nada.
        MaybeAutoApplyMacLayout();

        // Vigia teclados Apple novos/re-pareados sem o patch do descritor e reaplica
        // sozinho (via tarefa agendada de sistema, sem UAC), avisando discretamente.
        _appleWatcher = new AppleKeyboardWatcher();
        _appleWatcher.UnpatchedKeyboardDetected += OnUnpatchedKeyboardDetected;
        _appleWatcher.Start();

        // Digitou no Magic Keyboard: Windows vai para o layout com acentos do Mac
        // (idioma do Windows + EUA-Internacional); em outro teclado, volta ao anterior.
        try
        {
            _layoutSwitcher = new KeyboardLayoutSwitcher { Setting = _options.AppleKeyboardLayout };
            _layoutSwitcher.ApplePresenceChanged += _ => Dispatcher.BeginInvoke(new Action(RefreshTrayMenu));
            _layoutSwitcher.SessionResumed += _hook.ForgetHeldKeys;
            _layoutSwitcher.Start();
            RefreshTrayMenu();
        }
        catch (Exception ex) { CrashLog.Write(ex, "layout"); }

        // Teclado no cabo e ainda sem Bluetooth: abre o assistente de pareamento sozinho.
        StartUsbWatch();
        StartChargeWatch();

        // Atualizações: confere 20 s depois de abrir e depois 1x por dia (só avisa; instala com 1 clique).
        _tray.BalloonTipClicked += (_, _) => { if (_pendingUpdate != null) _ = InstallUpdateAsync(_pendingUpdate); };
        _updateTimer = new System.Windows.Forms.Timer { Interval = 20_000 };
        _updateTimer.Tick += (_, _) =>
        {
            _updateTimer.Interval = 24 * 60 * 60 * 1000;
            if (_options.CheckForUpdates) _ = CheckForUpdatesAsync(manual: false);
        };
        _updateTimer.Start();

        if (_options.StartMinimized && _hookStartError == null)
        {
            // Apenas bandeja; janela abre quando o usuário clicar no ícone.
            return;
        }

        ShowMainWindow();
    }

    /// <summary>
    /// Aplica a fileira superior do Mac uma única vez, quando o descritor HID do
    /// teclado já entrega fn/Lock como F24/F23. Sem o ajuste não faz nada (aplicar
    /// F1–F12 "sempre" quebraria as teclas de função), e tenta de novo no próximo
    /// início, quando o teclado estiver pareado e o patch aplicado.
    /// </summary>
    private void MaybeAutoApplyMacLayout()
    {
        if (_options.TopRowApplied) return;
        if (TryApplyMacLayoutNow()) return;

        // Ainda sem o ajuste (instalador acabou de reiniciar o teclado, teclado desligado,
        // ainda não pareado ou no cabo): confere a cada 5 s até conseguir. Antes só havia
        // uma tentativa de 5 s ao abrir, e numa instalação nova o teclado quase sempre
        // ainda estava reconectando, então a fileira superior não vinha ligada.
        _topRowTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _topRowTimer.Tick += (_, _) =>
        {
            if (_options.TopRowApplied || TryApplyMacLayoutNow())
            {
                _topRowTimer?.Stop();
                _topRowTimer = null;
            }
        };
        _topRowTimer.Start();
    }

    /// <summary>Aplica a fileira superior se o fn já chega ao app. true quando aplicou.</summary>
    private bool TryApplyMacLayoutNow()
    {
        // force: o cache de 10 s do IsApplied guardaria o "ainda não" da primeira leitura.
        if (!FnDescriptorPatch.IsApplied(force: true)) return false;

        MacLayout.EnsureTopRow(_options.Maps, withFnKeys: true);
        _options.TopRowApplied = true;
        try
        {
            _config.Save(_options);
            _remapper.Reload(_options.Maps);
        }
        catch { /* sem permissão de escrita: segue com o que está em memória */ }
        _mainWindow?.ReloadMaps();
        CrashLog.Info("layout", "Fileira superior do Mac aplicada automaticamente.");
        return true;
    }

    // ---------- Auto-detecção de teclado Apple sem patch ----------

    /// <summary>Chamado (fora da thread de UI) quando aparece um teclado Apple sem patch.</summary>
    private void OnUnpatchedKeyboardDetected()
        => Dispatcher.BeginInvoke(new Action(async () => await TryAutoPatchAsync()));

    /// <summary>
    /// Reaplica o patch sozinho via tarefa agendada de sistema (sem UAC) e avisa pela
    /// bandeja. Se a tarefa não existir (ex.: build de dev), orienta o uso manual.
    /// </summary>
    private async Task TryAutoPatchAsync()
    {
        if (_autoPatching) return;
        _autoPatching = true;
        try
        {
            _tray.ShowBalloonTip(3000, "NerdKeys", Loc.T("msg.autopatch.detected"), ToolTipIcon.Info);

            // Sem a tarefa agendada (instalação antiga ou que falhou nesse passo), roda o
            // script com o pedido de admin do Windows em vez de só avisar: antes o fn ficava
            // sem ajuste depois de parear de novo e o fn+Delete parava de funcionar.
            bool viaTask = RunAutoPatchTask();
            if (!viaTask)
            {
                CrashLog.Info("autopatch", "Tarefa agendada indisponível: rodando o script com elevação.");
                if (!RunPatchScriptElevated())
                {
                    _tray.ShowBalloonTip(6000, "NerdKeys",
                        Loc.T("msg.autopatch.manual"),
                        ToolTipIcon.Warning);
                    return;
                }
            }

            if (await WaitPatchAppliedAsync(viaTask ? 20 : 90))
            {
                try { _remapper.Reload(_options.Maps); } catch { /* segue */ }
                CrashLog.Info("autopatch", "Ajuste do fn reaplicado.");
                _tray.ShowBalloonTip(4000, "NerdKeys", Loc.T("msg.autopatch.ok"), ToolTipIcon.Info);
            }
            else
            {
                CrashLog.Info("autopatch", "Ajuste do fn não confirmado a tempo.");
                _tray.ShowBalloonTip(6000, "NerdKeys",
                    Loc.T("msg.autopatch.fail"),
                    ToolTipIcon.Warning);
            }
        }
        finally { _autoPatching = false; }
    }

    /// <summary>Ação manual do menu da bandeja: tarefa de sistema ou, se não houver, script com UAC.</summary>
    private async Task ApplyPatchManuallyAsync()
    {
        if (_autoPatching) return;
        _autoPatching = true;
        try
        {
            bool started = RunAutoPatchTask() || RunPatchScriptElevated();
            if (!started)
            {
                _tray.ShowBalloonTip(5000, "NerdKeys", Loc.T("msg.patch.notFound"), ToolTipIcon.Error);
                return;
            }
            _tray.ShowBalloonTip(3000, "NerdKeys", Loc.T("msg.patch.running"), ToolTipIcon.Info);
            if (await WaitPatchAppliedAsync())
            {
                try { _remapper.Reload(_options.Maps); } catch { /* segue */ }
                _appleWatcher?.Rearm();
                _tray.ShowBalloonTip(4000, "NerdKeys", Loc.T("msg.patch.ok"), ToolTipIcon.Info);
            }
        }
        finally { _autoPatching = false; }
    }

    /// <summary>Espera o patch surtir efeito (a aplicação reinicia o teclado).</summary>
    private static async Task<bool> WaitPatchAppliedAsync(int seconds = 20)
    {
        for (int i = 0; i < seconds; i++)
        {
            await Task.Delay(1000);
            if (FnDescriptorPatch.IsFullyApplied()) return true;
        }
        return false;
    }

    /// <summary>Dispara a tarefa agendada de sistema (roda como SYSTEM, sem UAC). true se iniciou.</summary>
    private static bool RunAutoPatchTask()
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", $"/run /tn \"{FnDescriptorPatch.AutoPatchTaskName}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var p = Process.Start(psi);
            if (p == null) return false;
            if (!p.WaitForExit(8000)) return false;
            return p.ExitCode == 0;
        }
        catch { return false; }
    }

    /// <summary>Fallback (sem a tarefa): roda o script, que pede elevação (UAC) por conta própria.</summary>
    private static bool RunPatchScriptElevated()
    {
        var script = FindPatchScript();
        if (script == null) return false;
        try
        {
            Process.Start(new ProcessStartInfo("powershell.exe",
                $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\" -NoPause")
            {
                UseShellExecute = true, // necessário para Verb=runas
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            return true;
        }
        catch { return false; } // usuário cancelou o UAC, por ex.
    }

    private static string? FindPatchScript()
    {
        string exeDir = AppContext.BaseDirectory;
        string[] cands =
        {
            Path.Combine(exeDir, "..", "tools", "patch-fn-lock.ps1"),                 // instalado: app\ + tools\
            Path.Combine(exeDir, "tools", "patch-fn-lock.ps1"),
            Path.Combine(exeDir, "..", "..", "..", "..", "tools", "hid-probe", "patch-fn-lock.ps1"), // dev
        };
        foreach (var c in cands)
        {
            try { string full = Path.GetFullPath(c); if (File.Exists(full)) return full; }
            catch { /* caminho inválido; tenta o próximo */ }
        }
        return null;
    }

    public const string ProjectUrl = "https://github.com/Gustavo-Castello/NerdKeys";

    // ---------- Atualização pelo GitHub Releases ----------

    private async Task OnUpdateMenuClickAsync()
    {
        if (_pendingUpdate != null) await InstallUpdateAsync(_pendingUpdate);
        else await CheckForUpdatesAsync(manual: true);
    }

    /// <summary>Consulta a última release. Automático: só avisa se houver novidade.</summary>
    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updating) return;
        var info = await UpdateChecker.CheckAsync();
        if (info == null)
        {
            if (manual)
                _tray.ShowBalloonTip(4000, "NerdKeys",
                    Loc.T("msg.update.uptodate", UpdateChecker.CurrentVersion.ToString()), ToolTipIcon.Info);
            return;
        }
        _pendingUpdate = info;
        if (_miUpdate != null) _miUpdate.Text = Loc.T("tray.updateTo", info.Version.ToString());
        if (manual) await InstallUpdateAsync(info);
        else
            _tray.ShowBalloonTip(10000, "NerdKeys",
                Loc.T("msg.update.available", info.Version.ToString()), ToolTipIcon.Info);
    }

    /// <summary>Pergunta, baixa, confere e roda o instalador (UAC). O instalador reinicia o app.</summary>
    private async Task InstallUpdateAsync(UpdateInfo info)
    {
        if (_updating) return;
        var r = System.Windows.MessageBox.Show(
            Loc.T("msg.update.ask", info.Version.ToString(), UpdateChecker.CurrentVersion.ToString()),
            Loc.T("msg.update.title"), MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (r != MessageBoxResult.Yes) return;

        _updating = true;
        try
        {
            _tray.ShowBalloonTip(3000, "NerdKeys", Loc.T("msg.update.downloading", info.Version.ToString()), ToolTipIcon.Info);
            string installer = await Task.Run(() => UpdateChecker.DownloadAsync(info));
            if (!UpdateChecker.RunInstaller(installer))
                _tray.ShowBalloonTip(5000, "NerdKeys", Loc.T("msg.update.cancelled"), ToolTipIcon.Warning);
            // Se o UAC foi aceito, o instalador encerra este processo e abre a versão nova.
        }
        catch (Exception ex)
        {
            _tray.ShowBalloonTip(8000, "NerdKeys", Loc.T("msg.update.failed", ex.Message), ToolTipIcon.Error);
        }
        finally { _updating = false; }
    }

    /// <summary>
    /// Liga/desliga o "cabo só carrega" (pede UAC) e devolve o estado final.
    /// Usado pelo menu da bandeja e pela janela principal.
    /// </summary>
    public async Task<bool> SetCableChargeOnlyAsync(bool enable)
    {
        if (_cableBusy) return CableChargeOnly.IsEnabled();
        _cableBusy = true;
        try
        {
            if (CableChargeOnly.FindScript() == null)
            {
                _tray.ShowBalloonTip(5000, "NerdKeys", Loc.T("msg.cable.noScript"), ToolTipIcon.Error);
                return CableChargeOnly.IsEnabled();
            }
            bool final = await Task.Run(() => CableChargeOnly.Set(enable));
            if (final == enable)
            {
                _tray.ShowBalloonTip(5000, "NerdKeys", enable
                    ? Loc.T("win.cable.on")
                    : Loc.T("win.cable.off"), ToolTipIcon.Info);
            }
            if (_miCable != null) _miCable.Checked = final;
            return final;
        }
        finally { _cableBusy = false; }
    }

    /// <summary>Abre (ou traz para frente) o assistente de pareamento Bluetooth.</summary>
    public void ShowPairWindow()
    {
        if (_pairWindow != null && _pairWindow.IsLoaded) { _pairWindow.Activate(); return; }

        // O pareamento aparece sobre a janela do NerdKeys, que fica escurecida por trás.
        ShowMainWindow();
        if (_pairWindow == null || !_pairWindow.IsLoaded)
        {
            _pairWindow = new PairWindow { Owner = _mainWindow };
            _mainWindow?.SetPairing(true);
            _pairWindow.Paired += () =>
            {
                // Logo depois de parear o teclado reconecta e o ajuste do fn o reinicia:
                // nesse meio-tempo ele some por alguns segundos. Não reabre nada nem cobre o app.
                _pairQuietUntil = DateTime.UtcNow.AddSeconds(60);
                _mainWindow?.QuietGateFor(TimeSpan.FromSeconds(60));
                // O teclado recém-pareado chega sem o ajuste do fn (o Windows recria o cache
                // do Bluetooth). Aplica logo, sem esperar a próxima volta do vigia.
                _appleWatcher?.Rearm();
                Dispatcher.BeginInvoke(new Action(async () =>
                {
                    await Task.Delay(3000);   // o Windows termina de gravar o cache do teclado
                    if (FnDescriptorPatch.HasUnpatchedKeyboard()) await TryAutoPatchAsync();
                }));
            };
            _pairWindow.Closed += (_, _) =>
            {
                _pairWindow = null;
                _mainWindow?.SetPairing(false);
                _mainWindow?.Activate();
            };
        }
        _pairWindow.Show();
        _pairWindow.Activate();
    }

    /// <summary>
    /// Confere a cada 4 s se um Magic Keyboard foi ligado no cabo. Quando aparece (ou já
    /// está no cabo ao abrir o app) e nenhum teclado Apple está pareado pelo Bluetooth,
    /// abre o assistente: é o mais perto do "ligou o cabo, pareou" do Mac que dá para fazer
    /// sem o protocolo da Apple. Na primeira conferência depois de abrir o app, abre o
    /// assistente se não há teclado Apple pareado, com ou sem cabo.
    /// </summary>
    private void StartUsbWatch()
    {
        _usbTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _usbTimer.Tick += async (_, _) =>
        {
            if (_usbChecking) return;
            _usbChecking = true;
            try
            {
                var (plugged, paired) = await Task.Run(() =>
                    (AppleUsbKeyboard.IsPlugged(), BluetoothPairing.HasPairedAppleKeyboard()));
                // Só conta "removido" depois de duas leituras seguidas (o Windows reescreve o
                // registro do teclado ao parear e ao aplicar o ajuste do fn).
                _unpairedTicks = paired ? 0 : _unpairedTicks + 1;
                bool quiet = DateTime.UtcNow < _pairQuietUntil || _pairWindow != null;
                if (quiet) { /* acabou de parear ou o assistente já está aberto */ }
                else if (!_startupPairChecked)
                {
                    // Ao abrir o app: sem teclado Apple pareado pelo Bluetooth, abre o assistente
                    // mesmo sem cabo (uma vez por abertura; "Fechar" deixa para a próxima).
                    _startupPairChecked = true;
                    if (!paired)
                    {
                        CrashLog.Info("bt-pair", "App aberto sem teclado Apple pareado pelo Bluetooth: abrindo o assistente.");
                        ShowPairWindow();
                    }
                }
                else if (plugged && !_usbWasPlugged && !paired)
                {
                    CrashLog.Info("bt-pair", "Teclado Apple no cabo sem pareamento Bluetooth: abrindo o assistente.");
                    ShowPairWindow();
                }
                else if (_btWasPaired && _unpairedTicks >= 2)
                {
                    // O teclado foi removido do Bluetooth com o app aberto: pareia de novo.
                    CrashLog.Info("bt-pair", "Teclado Apple removido do Bluetooth: abrindo o assistente.");
                    ShowPairWindow();
                }
                _usbWasPlugged = plugged;
                if (paired) _btWasPaired = true;
                else if (_unpairedTicks >= 2 && !quiet) _btWasPaired = false;
            }
            catch (Exception ex) { CrashLog.Write(ex, "usb-watch"); }
            finally { _usbChecking = false; }
        };
        _usbTimer.Start();
    }

    /// <summary>
    /// Mostra o indicador de carga quando o teclado começa a carregar (cabo ligado): confere a
    /// bateria a cada 2 s, fora da thread de UI, e dispara só na troca "não carregava" -> "carrega".
    /// Se o app abre com o teclado já no cabo, a primeira leitura não dispara (nada mudou).
    /// Se a % ainda não chegou pelo Bluetooth, espera até 3 leituras antes de mostrar.
    /// </summary>
    private void StartChargeWatch()
    {
        int pendingTicks = 0;
        _chargeTimer = new System.Windows.Threading.DispatcherTimer { Interval = BatteryReader.PollInterval };
        _chargeTimer.Tick += async (_, _) =>
        {
            if (_chargeBusy) return;
            _chargeBusy = true;
            try
            {
                var s = await Task.Run(BatteryReader.Read);
                bool charging = s.Present && s.Charging;
                if (_wasCharging is null) { _wasCharging = charging; return; }
                if (!charging) { _wasCharging = false; pendingTicks = 0; return; }
                if (_wasCharging == false)
                {
                    if (s.Percent is null && ++pendingTicks < 3) return; // espera a % chegar
                    pendingTicks = 0;
                    _wasCharging = true;
                    (_chargingOsd ??= new ChargingOsd()).ShowCharging(s.Percent);
                }
            }
            catch (Exception ex) { CrashLog.Write(ex, "charge-watch"); }
            finally { _chargeBusy = false; }
        };
        _chargeTimer.Start();
    }

    private void ShowMainWindow()
    {
        if (_mainWindow == null || !_mainWindow.IsLoaded)
        {
            _mainWindow = new MainWindow(_config, _options, _remapper, _hook);
            _mainWindow.Closed += (_, _) => { /* mantém o app rodando na bandeja */ _mainWindow = null; };
        }

        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    private void ToggleHook()
    {
        if (_hookEnabled)
        {
            _hook.Stop();
            _hookEnabled = false;
        }
        else
        {
            try { _hook.Start(); _hookEnabled = true; _hookStartError = null; }
            catch (Exception ex) { _hookStartError = ex; }
        }
        RefreshTrayMenu();
    }

    /// <summary>Deixa o texto do menu e a dica do ícone coerentes com o estado atual.</summary>
    private void RefreshTrayMenu()
    {
        bool ativo = _hookEnabled && _hookStartError == null;
        string fn = FnDescriptorPatch.IsApplied() ? Loc.T("tray.status.fnOn") : Loc.T("tray.status.fnOff");
        bool semTeclado = _layoutSwitcher is { IsRunning: true, ApplePresent: false };
        string estado = !ativo ? Loc.T("tray.status.paused")
            : semTeclado ? Loc.T("tray.status.noKeyboard")
            : Loc.T("tray.status.active");

        if (_miStatus != null) _miStatus.Text = $"{Loc.T("tray.status.app")} — {estado} · {fn}";
        if (_miToggle != null) _miToggle.Text = ativo ? Loc.T("tray.pause") : Loc.T("tray.resume");
        if (_miStartup != null) _miStartup.Checked = StartupRegistrar.IsEnabled();
        if (_miApple != null) _miApple.Checked = _hook.AppleEditingShortcuts;
        if (_miAppleFull != null) _miAppleFull.Checked = _hook.AppleFullMode;
        if (_miCable != null) _miCable.Checked = CableChargeOnly.IsEnabled();
        _tray.Text = $"NerdKeys ({estado})";
    }

    /// <summary>
    /// Ícone da bandeja no tamanho certo para a escala da tela: ⌘ cinza claro na barra
    /// escura e cinza escuro na barra clara, como os ícones do próprio Windows.
    /// </summary>
    private static Icon? LoadTrayIcon()
    {
        try
        {
            string file = Theme.TaskbarIsLight() ? "TrayLight.ico" : "TrayDark.ico";
            var info = GetResourceStream(new Uri("pack://application:,,,/Assets/" + file));
            if (info == null) return null;
            using var stream = info.Stream;
            return new Icon(stream, SystemInformation.SmallIconSize);
        }
        catch { return null; }
    }

    private static Icon? TryLoadIcon()
    {
        try
        {
            var exe = Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
            {
                return Icon.ExtractAssociatedIcon(exe);
            }
        }
        catch { /* ignora */ }
        return null;
    }

    /// <summary>
    /// Erro inesperado na thread de UI: grava no log e mantém o app vivo (o hook de teclado
    /// continua valendo). Se os erros se repetirem sem parar, deixa o app fechar.
    /// </summary>
    private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        CrashLog.Write(e.Exception, "ui");
        var now = DateTime.UtcNow;
        if (now - _uiErrorsSince > TimeSpan.FromMinutes(1)) { _uiErrorsSince = now; _uiErrors = 0; }
        if (++_uiErrors > 5) return; // em laço: não segura mais

        e.Handled = true;
        if (_uiErrors == 1)
        {
            try { _tray.ShowBalloonTip(8000, "NerdKeys", Loc.T("msg.crash", CrashLog.FilePath), ToolTipIcon.Warning); }
            catch { /* bandeja indisponível */ }
        }
    }

    private void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category != Microsoft.Win32.UserPreferenceCategory.General) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            Theme.Apply(_options.Theme);
            // A barra de tarefas mudou de claro para escuro (ou o contrário): troca o ícone.
            var icon = LoadTrayIcon();
            if (icon != null) _tray.Icon = icon; // o anterior pode ser compartilhado: não descarta
        }));
    }

    private void ExitApplication()
    {
        // Permite que a janela (se existir) feche de verdade e encerra o app.
        _mainWindow?.AllowClose();
        System.Windows.Application.Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _appleWatcher?.Dispose(); } catch { /* ignora */ }
        try { _layoutSwitcher?.Dispose(); } catch { /* ignora */ }
        try { _updateTimer?.Dispose(); } catch { /* ignora */ }
        try { _tray.Visible = false; _tray.Dispose(); } catch { /* ignora */ }
        try { _hook.Dispose(); } catch { /* ignora */ }
        try { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged; } catch { /* ignora */ }
        try { _instance?.Dispose(); } catch { /* ignora */ }
        base.OnExit(e);
    }
}
