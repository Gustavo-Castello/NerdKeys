using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using NerdKeys.Core;

namespace NerdKeys.UI;

/// <summary>
/// Assistente de pareamento Bluetooth: procura o Magic Keyboard por perto e pareia sozinho
/// quando há um candidato claro (senão mostra a lista). Abre sozinho quando o teclado é
/// ligado no cabo e ainda não está pareado pelo Bluetooth.
/// </summary>
public partial class PairWindow : Window
{
    private readonly CancellationTokenSource _cts = new();
    private bool _busy;

    /// <summary>Disparado quando o pareamento termina bem.</summary>
    public event Action? Paired;

    public PairWindow()
    {
        InitializeComponent();
        Theme.Attach(this);
        Loaded += (_, _) => _ = SearchAsync();
        Closed += (_, _) => _cts.Cancel();
    }

    private void SetStatus(string text, bool busy)
    {
        StatusText.Text = text;
        Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Procura por até ~2,5 min; pareia sozinho quando acha um teclado claro.</summary>
    private async Task SearchAsync()
    {
        if (_busy) return;
        _busy = true;
        RetryButton.Visibility = PairButton.Visibility = DeviceList.Visibility = Visibility.Collapsed;
        PasskeyPanel.Visibility = Visibility.Collapsed;
        try
        {
            if (!await Task.Run(BluetoothPairing.HasRadio))
            {
                SetStatus(Loc.T("pair.noRadio"), false);
                RetryButton.Visibility = Visibility.Visible;
                return;
            }

            SetStatus(Loc.T("pair.searching"), true);
            for (int i = 0; i < 24 && !_cts.IsCancellationRequested; i++)
            {
                var found = await Task.Run(() => BluetoothPairing.Discover(5));
                if (_cts.IsCancellationRequested) return;

                var pick = BluetoothPairing.PickCandidate(found);
                if (pick != null) { _busy = false; await PairAsync(pick); return; }

                // Vários teclados (ou só pareados que não conectam): deixa a pessoa escolher.
                var options = found.Where(k => !k.Paired || !k.Connected).ToList();
                if (options.Count > 1 || (options.Count == 1 && options[0].Paired))
                {
                    DeviceList.ItemsSource = options;
                    DeviceList.SelectedIndex = 0;
                    DeviceList.Visibility = PairButton.Visibility = RetryButton.Visibility = Visibility.Visible;
                    SetStatus(Loc.T("pair.choose"), false);
                    return;
                }

                SetStatus(Loc.T("pair.notFound"), true);
            }
            SetStatus(Loc.T("pair.notFound"), false);
            RetryButton.Visibility = Visibility.Visible;
        }
        finally { _busy = false; }
    }

    private async Task PairAsync(BluetoothKeyboard k)
    {
        if (_busy) return;
        _busy = true;
        RetryButton.Visibility = PairButton.Visibility = DeviceList.Visibility = Visibility.Collapsed;
        SetStatus(Loc.T("pair.pairing", k.Name), true);
        try
        {
            int err = 0;
            var result = await Task.Run(() => BluetoothPairing.Pair(k.Address,
                code => Dispatcher.BeginInvoke(() =>
                {
                    PasskeyText.Text = code;
                    PasskeyPanel.Visibility = Visibility.Visible;
                }), out err));
            PasskeyPanel.Visibility = Visibility.Collapsed;

            switch (result)
            {
                case PairResult.Paired:
                    SetStatus(Loc.T("pair.ok", k.Name), false);
                    CrashLog.Info("bt-pair", $"Pareado: {k}");
                    Paired?.Invoke();
                    // Mostra o "pronto" por alguns segundos e fecha sozinho.
                    CloseSoon();
                    break;
                case PairResult.NoRadio:
                    SetStatus(Loc.T("pair.noRadio"), false);
                    RetryButton.Visibility = Visibility.Visible;
                    break;
                case PairResult.Cancelled:
                    SetStatus(Loc.T("pair.cancelled"), false);
                    RetryButton.Visibility = Visibility.Visible;
                    break;
                default:
                    CrashLog.Info("bt-pair", $"Falha ao parear {k}: {err}");
                    SetStatus(Loc.T("pair.fail", err), false);
                    RetryButton.Visibility = Visibility.Visible;
                    break;
            }
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "bt-pair");
            SetStatus(Loc.T("pair.fail", ex.Message), false);
            RetryButton.Visibility = Visibility.Visible;
        }
        finally { _busy = false; }
    }

    private async void CloseSoon()
    {
        await Task.Delay(3000);
        if (IsLoaded) Close();
    }

    private void Retry_Click(object sender, RoutedEventArgs e) => _ = SearchAsync();

    private void Pair_Click(object sender, RoutedEventArgs e)
    {
        if (DeviceList.SelectedItem is BluetoothKeyboard k) _ = PairAsync(k);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
