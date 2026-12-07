using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace LecusUtility.Services;

public sealed record ToolResult(bool Success, string Title, string Message, string Details = "");
public sealed record ProcessRow(int Id, string Name, double CpuSeconds, double MemoryMb);

public static class WindowsTools
{
    public static async Task<ToolResult> RunSfcAsync(CancellationToken ct = default)
    {
        string log = Path.Combine(Path.GetTempPath(), "Lecus_SFC_" + Guid.NewGuid().ToString("N") + ".txt");
        string script = "$ProgressPreference='SilentlyContinue'; $OutputEncoding=[Console]::OutputEncoding=[System.Text.UTF8Encoding]::new(); " +
                        "$p=Start-Process -FilePath 'sfc.exe' -ArgumentList '/scannow' -Verb RunAs -Wait -PassThru; " +
                        "'LECUS_EXIT_CODE=' + $p.ExitCode | Out-File -LiteralPath '" + log.Replace("'", "''") + "' -Encoding utf8; exit $p.ExitCode;";
        try
        {
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "`\"") + "\"")
            { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
            using var p = Process.Start(psi) ?? throw new InvalidOperationException("Не удалось запустить PowerShell.");
            await p.WaitForExitAsync(ct);
            string details = File.Exists(log) ? await File.ReadAllTextAsync(log, Encoding.UTF8, ct) : "";
            // sfc writes its detailed report to CBS.log; exit code is used only as a technical signal.
            string cbs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Logs", "CBS", "CBS.log");
            string[] srLines = File.Exists(cbs) ? File.ReadLines(cbs).Where(line => line.Contains("[SR]", StringComparison.OrdinalIgnoreCase)).TakeLast(100).ToArray() : Array.Empty<string>();
            string tail = srLines.Length > 0 ? string.Join(Environment.NewLine, srLines) : "В CBS.log пока нет строк SFC [SR].";
            string lower = tail.ToLowerInvariant();
            string summary = lower.Contains("did not find any integrity violations")
                ? "Повреждений защищённых системных файлов не обнаружено."
                : lower.Contains("successfully repaired") || lower.Contains("repaired them")
                    ? "Windows обнаружила повреждения и сообщила об успешном восстановлении."
                    : lower.Contains("unable to fix") || lower.Contains("could not repair")
                        ? "Windows обнаружила файлы, которые не удалось восстановить. Рекомендуется DISM, затем повторный SFC."
                        : p.ExitCode == 0
                            ? "SFC завершилась. В журнале пока нет однозначного итогового маркера; открой подробности CBS."
                            : "SFC завершилась с ошибкой или была отменена. Проверь права администратора и журнал CBS.";
            return new ToolResult(p.ExitCode == 0, "Проверка системных файлов", summary, details + Environment.NewLine + tail);
        }
        catch (Exception ex) { return new ToolResult(false, "Проверка системных файлов", "Не удалось выполнить SFC: " + ex.Message); }
        finally { try { if (File.Exists(log)) File.Delete(log); } catch { } }
    }

    public static ToolResult NetworkDiagnostics()
    {
        var sb = new StringBuilder();
        bool hasInterface = false, hasGateway = false, hasDns = false;
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback))
        {
            var ip = nic.GetIPProperties();
            var ipv4 = ip.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "не назначен";
            var gateway = ip.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "не найден";
            var dns = string.Join(", ", ip.DnsAddresses.Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()));
            if (string.IsNullOrWhiteSpace(dns)) dns = "не назначен";
            hasInterface = true; hasGateway |= gateway != "не найден"; hasDns |= dns != "не назначен";
            sb.AppendLine($"Адаптер: {nic.Name} ({nic.Description})");
            sb.AppendLine($"IPv4: {ipv4}"); sb.AppendLine($"Шлюз: {gateway}"); sb.AppendLine($"DNS: {dns}"); sb.AppendLine();
        }
        bool internet = false;
        try { using var ping = new Ping(); internet = ping.Send("1.1.1.1", 1800).Status == IPStatus.Success; } catch { }
        string summary = !hasInterface ? "Нет активного сетевого адаптера." : internet ? "Подключение к интернету работает." : "Сетевой адаптер активен, но проверка доступа в интернет не прошла.";
        sb.AppendLine("Итог:"); sb.AppendLine($"Активный адаптер: {(hasInterface ? "да" : "нет")}"); sb.AppendLine($"Шлюз: {(hasGateway ? "найден" : "не найден")}"); sb.AppendLine($"DNS: {(hasDns ? "настроен" : "не настроен")}"); sb.AppendLine($"Интернет: {(internet ? "доступен" : "не подтверждён")}");
        return new ToolResult(hasInterface && internet, "Диагностика сети", summary, sb.ToString());
    }

    public static IReadOnlyList<ProcessRow> GetProcesses() => Process.GetProcesses().Select(p =>
    {
        try { return new ProcessRow(p.Id, p.ProcessName, p.TotalProcessorTime.TotalSeconds, p.WorkingSet64 / 1024d / 1024d); }
        catch { return new ProcessRow(p.Id, p.ProcessName, 0, 0); }
    }).OrderByDescending(p => p.MemoryMb).ToList();

    public static IReadOnlyList<string> GetVolumes() => DriveInfo.GetDrives().Where(d => d.IsReady).Select(d =>
        $"{d.Name}  •  {d.DriveFormat}  •  {FormatBytes(d.TotalSize - d.AvailableFreeSpace)} занято из {FormatBytes(d.TotalSize)}  •  свободно {FormatBytes(d.AvailableFreeSpace)}").ToList();

    public static string GetSystemSummary()
    {
        string os = System.Runtime.InteropServices.RuntimeInformation.OSDescription;
        string cpu = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Не определён";
        return $"ОС: {os}\nПроцессор: {cpu}\nЛогических потоков: {Environment.ProcessorCount}\nОЗУ: {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024d / 1024d / 1024d:0.0} ГБ доступно приложению\nРазрядность ОС: {(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")}";
    }
    private static string FormatBytes(long bytes) => bytes >= 1024L * 1024 * 1024 ? $"{bytes / 1024d / 1024d / 1024d:0.0} ГБ" : $"{bytes / 1024d / 1024d:0} МБ";
}
