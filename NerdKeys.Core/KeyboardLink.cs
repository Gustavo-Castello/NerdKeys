using System;

namespace NerdKeys.Core;

/// <summary>Como o teclado Apple está ligado ao PC, do ponto de vista do app.</summary>
public enum KeyboardLinkState
{
    /// <summary>Teclado presente (Bluetooth, ou USB com o cabo funcionando): app liberado.</summary>
    Connected,
    /// <summary>Bluetooth desligado ou ausente.</summary>
    BluetoothOff,
    /// <summary>Nenhum Magic Keyboard pareado pelo Bluetooth.</summary>
    NotPaired,
    /// <summary>Pareado, mas desligado ou fora de alcance.</summary>
    Disconnected,
}

/// <summary>
/// Decide o estado mostrado na janela principal. Enquanto não é <see cref="KeyboardLinkState.Connected"/>,
/// o app fica cinza e só oferece ligar o Bluetooth, parear ou esperar o teclado ligar.
/// </summary>
public static class KeyboardLink
{
    /// <param name="keyboardPresent">Teclado Apple visível agora (leitura HID da bateria).</param>
    /// <param name="hasRadio">Há adaptador Bluetooth ligado (só consultado se preciso).</param>
    /// <param name="isPaired">Há Magic Keyboard pareado pelo Bluetooth (só consultado se preciso).</param>
    public static KeyboardLinkState Evaluate(bool keyboardPresent, Func<bool> hasRadio, Func<bool> isPaired)
    {
        if (keyboardPresent) return KeyboardLinkState.Connected;
        try
        {
            if (!hasRadio()) return KeyboardLinkState.BluetoothOff;
            if (!isPaired()) return KeyboardLinkState.NotPaired;
        }
        catch { /* leitura falhou: trata como desconectado */ }
        return KeyboardLinkState.Disconnected;
    }
}
