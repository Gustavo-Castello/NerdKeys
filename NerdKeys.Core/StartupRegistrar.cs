using System;
using Microsoft.Win32;

namespace NerdKeys.Core;

/// <summary>
/// Registra/remove o aplicativo na inicialização automática do Windows
/// (chave HKCU\Software\Microsoft\Windows\CurrentVersion\Run).
///
/// O Windows segura os programas da chave Run por até ~2 minutos depois do logon, e
/// nesse tempo o Magic Keyboard digita no layout padrão. Por isso o instalador também
/// cria a tarefa agendada <see cref="LogonTaskName"/> ("ao fazer logon", sem esse
/// atraso). As duas abrem o app com <see cref="StartupArg"/>; a que chegar depois só
/// encontra o app já aberto e sai quieta. A chave Run continua sendo o liga/desliga:
/// aberto pela tarefa com a opção desligada, o app fecha na hora.
/// </summary>
public static class StartupRegistrar
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string AppName = "NerdKeys";

    /// <summary>Argumento de quem abre o app sozinho ao entrar no Windows.</summary>
    public const string StartupArg = "--startup";

    /// <summary>Tarefa agendada criada pelo instalador (ao fazer logon, qualquer usuário).</summary>
    public const string LogonTaskName = @"NerdKeys\Startup";

    /// <summary>true quando o app foi aberto pela inicialização do Windows.</summary>
    public static bool LaunchedAtStartup(string[] args) =>
        Array.Exists(args, a => string.Equals(a, StartupArg, StringComparison.OrdinalIgnoreCase));

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(AppName) != null;
        }
        catch { return false; }
    }

    public static void SetEnabled(bool enabled, string? exePath = null)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                           ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

            if (key == null) return;

            if (enabled)
            {
                exePath ??= Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                {
                    key.SetValue(AppName, $"\"{exePath}\" {StartupArg}");
                }
            }
            else
            {
                key.DeleteValue(AppName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Falha silenciosa: a inicialização automática é opcional.
        }
    }

    /// <summary>
    /// Até a 3.4.2 a chave Run abria o app sem <see cref="StartupArg"/>. Sem ele, a cópia
    /// que a chave Run abre depois da tarefa de logon mostraria a janela da primeira.
    /// Acrescenta o argumento quando a chave aponta para este mesmo executável.
    /// </summary>
    public static void AddStartupArg(string? exePath = null)
    {
        try
        {
            exePath ??= Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath)) return;
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key?.GetValue(AppName) is not string value) return;
            string bare = value.Trim();
            if (bare.EndsWith(StartupArg, StringComparison.OrdinalIgnoreCase)) return;
            if (!string.Equals(bare.Trim('"'), exePath, StringComparison.OrdinalIgnoreCase)) return;
            key.SetValue(AppName, $"\"{exePath}\" {StartupArg}");
        }
        catch { }
    }
}
