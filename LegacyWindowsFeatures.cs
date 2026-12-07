using System.Data;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace LecusUtility.Services;

/// <summary>Windows-native queries/actions ported from the legacy LECUS utility.</summary>
public static class LegacyWindowsFeatures
{
    public static async Task<DataTable> QueryAsync(string kind, string filter = "")
    {
        string script = kind switch
        {
            "processes" => "Get-CimInstance Win32_Process | Select-Object ProcessId,Name,ExecutablePath,CommandLine,@{n='MemoryMB';e={[math]::Round($_.WorkingSetSize/1MB,1)}}",
            "services" => "Get-CimInstance Win32_Service | Select-Object Name,DisplayName,State,StartMode,StartName",
            "tasks" => "Get-ScheduledTask | Select-Object TaskName,TaskPath,State,@{n='Author';e={$_.Author}}",
            "startup" => "Get-CimInstance Win32_StartupCommand | Select-Object Name,Command,Location,User",
            "system" => "Get-CimInstance Win32_ComputerSystem | Select-Object Manufacturer,Model,TotalPhysicalMemory,UserName; Get-CimInstance Win32_OperatingSystem | Select-Object Caption,Version,BuildNumber,LastBootUpTime,OSArchitecture; Get-CimInstance Win32_Processor | Select-Object Name,NumberOfCores,NumberOfLogicalProcessors,MaxClockSpeed",
            "gpu" => "Get-CimInstance Win32_VideoController | Select-Object Name,AdapterRAM,DriverVersion,DriverDate,VideoProcessor,CurrentHorizontalResolution,CurrentVerticalResolution",
            "security" => "Get-MpComputerStatus | Select-Object AMServiceEnabled,AntivirusEnabled,AntispywareEnabled,RealTimeProtectionEnabled,BehaviorMonitorEnabled,IoavProtectionEnabled,AntivirusSignatureLastUpdated,QuickScanAge,FullScanAge",
            "threats" => "Get-MpThreatDetection | Select-Object ThreatID,ThreatName,Resources,InitialDetectionTime,ActionSuccess",
            "volumes" => "Get-CimInstance Win32_LogicalDisk -Filter \"DriveType=3\" | Select-Object DeviceID,VolumeName,FileSystem,@{n='SizeGB';e={[math]::Round($_.Size/1GB,1)}},@{n='FreeGB';e={[math]::Round($_.FreeSpace/1GB,1)}},@{n='FreePercent';e={if($_.Size){[math]::Round($_.FreeSpace/$_.Size*100,1)}else{0}}}",
            _ => "@()"
        };
        string json = await RunPowerShellAsync(script + " | ConvertTo-Json -Depth 5 -Compress");
        return JsonTable(json, filter);
    }

    public static async Task<string> ActionAsync(string kind, string action, string[] values)
    {
        string q(int i) => (i < values.Length ? values[i] : "").Replace("'", "''");
        string command = (kind, action) switch
        {
            ("processes", "stop") => $"$id={int.Parse(values[0])}; if($id -in @(0,4,$PID)){{throw 'Защищённый системный PID'}}; Stop-Process -Id $id -Force -ErrorAction Stop; 'Процесс завершён'",
            ("services", "start") => $"Start-Service -Name '{q(0)}' -ErrorAction Stop; 'Служба запущена'",
            ("services", "stop") => $"Stop-Service -Name '{q(0)}' -Force -ErrorAction Stop; 'Служба остановлена'",
            ("tasks", "run") => $"Start-ScheduledTask -TaskName '{q(0)}' -TaskPath '{q(1)}' -ErrorAction Stop; 'Задание запущено'",
            ("tasks", "enable") => $"Enable-ScheduledTask -TaskName '{q(0)}' -TaskPath '{q(1)}' -ErrorAction Stop; 'Задание включено'",
            ("tasks", "disable") => $"Disable-ScheduledTask -TaskName '{q(0)}' -TaskPath '{q(1)}' -ErrorAction Stop; 'Задание отключено'",
            ("startup", "disable") => $"$n='{q(0)}'; $keys=@('HKCU:\Software\Microsoft\Windows\CurrentVersion\Run','HKLM:\Software\Microsoft\Windows\CurrentVersion\Run','HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run'); $found=$false; foreach($k in $keys){{if(Test-Path $k){{$v=Get-ItemProperty -LiteralPath $k -Name $n -ErrorAction SilentlyContinue;if($null -ne $v){{$value=$v.$n;$b=Join-Path $env:APPDATA 'LecusUtility\startup_backup.txt';New-Item -ItemType Directory -Force -Path (Split-Path $b)|Out-Null;Add-Content -LiteralPath $b -Value ($k+'|'+$n+'|'+$value);Remove-ItemProperty -LiteralPath $k -Name $n -ErrorAction Stop;$found=$true}}}}}};if(-not $found){{throw 'Запись Run не найдена (элемент может находиться в папке автозагрузки)'}};'Отключено. Резервная копия сохранена в AppData.'",
            ("disks", "optimize") => $"Optimize-Volume -DriveLetter '{q(0)}' -Verbose | Out-String",
            ("scan", "remove") => $"Remove-MpThreat -ThreatID '{q(0)}' -ErrorAction Stop; 'Команда удаления угроз передана Defender'",
            _ => throw new InvalidOperationException("Неизвестное действие")
        };
        return await RunPowerShellAsync(command, elevated: true, timeout: 900);
    }

    public static async Task<string> RunPowerShellAsync(string command, bool elevated = false, int timeout = 180)
    {
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes("$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';" + command));
        var psi = new ProcessStartInfo("powershell.exe", "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded)
        { UseShellExecute = elevated, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
        if (elevated) psi.Verb = "runas";
        if (!elevated) { psi.UseShellExecute = false; psi.RedirectStandardOutput = true; psi.RedirectStandardError = true; psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8; }
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Не удалось запустить PowerShell");
        if (elevated) { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(timeout)); return "Команда выполнена. Если Windows запросила UAC, подтверди его. Код: " + process.ExitCode; }
        var stdoutTask = process.StandardOutput.ReadToEndAsync(); var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(timeout));
        string output = await stdoutTask, error = await stderrTask;
        if (process.ExitCode != 0) throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? output : error);
        return string.IsNullOrWhiteSpace(error) ? output : output + Environment.NewLine + error;
    }

    private static DataTable JsonTable(string json, string filter)
    {
        var table = new DataTable();
        if (string.IsNullOrWhiteSpace(json)) return table;
        using var doc = JsonDocument.Parse(json);
        var rows = doc.RootElement.ValueKind == JsonValueKind.Array ? doc.RootElement.EnumerateArray().ToArray() : new[] { doc.RootElement };
        foreach (var row in rows.Where(x => x.ValueKind == JsonValueKind.Object))
            foreach (var prop in row.EnumerateObject()) if (!table.Columns.Contains(prop.Name)) table.Columns.Add(prop.Name);
        foreach (var row in rows.Where(x => x.ValueKind == JsonValueKind.Object))
        {
            var values = table.Columns.Cast<DataColumn>().Select(c => row.TryGetProperty(c.ColumnName, out var v) ? (object)JsonValue(v) : "").ToArray();
            if (string.IsNullOrWhiteSpace(filter) || string.Join(" ", values).Contains(filter, StringComparison.OrdinalIgnoreCase)) table.Rows.Add(values);
        }
        return table;
    }
    private static string JsonValue(JsonElement v) => v.ValueKind switch { JsonValueKind.Null => "", JsonValueKind.Array => string.Join("; ", v.EnumerateArray().Select(JsonValue)), JsonValueKind.Object => v.ToString(), _ => v.ToString() };
}
