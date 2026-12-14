using System.Diagnostics;
using System.IO;
using System.Text;
using ScrcpyLauncher.Helpers;

namespace ScrcpyLauncher.Services;

public sealed class ScrcpySession : IDisposable
{
    private Process? _process;
    private bool _disposed;

    public event Action<string>? LogReceived;
    public event Action<int>? Exited;

    public string DeviceSerial { get; private set; } = "";
    public int? ExitCode { get; private set; }

    public bool IsRunning
    {
        get
        {
            var process = _process;
            return !_disposed && process != null && !process.HasExited;
        }
    }

    public int? CurrentExitCode
    {
        get
        {
            var process = _process;
            if (process != null && !_disposed && process.HasExited)
            {
                try { return process.ExitCode; } catch { }
            }
            return ExitCode;
        }
    }

    public void Start(string scrcpyPath, string? adbPath, string serial, IEnumerable<string> args)
    {
        if (_process != null) throw new InvalidOperationException("会话已启动");

        DeviceSerial = serial;

        var psi = new ProcessStartInfo(scrcpyPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(scrcpyPath) ?? Environment.CurrentDirectory,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }
        if (!string.IsNullOrEmpty(adbPath))
        {
            psi.Environment["ADB"] = adbPath;
        }

        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null) LogReceived?.Invoke(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) LogReceived?.Invoke(e.Data);
        };
        process.Exited += (_, _) =>
        {
            process.WaitForExit();
            ExitCode = process.ExitCode;
            Exited?.Invoke(process.ExitCode);
        };

        if (!process.Start()) throw new InvalidOperationException("无法启动 scrcpy");

        _process = process;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public async Task StopAsync(TimeSpan? grace = null)
    {
        var process = _process;
        if (_disposed || process == null || process.HasExited) return;

        // 关闭 scrcpy 窗口相当于正常结束，服务端清理逻辑会执行
        WindowHelper.CloseWindowsOfProcess(process.Id);

        try
        {
            using var cts = new CancellationTokenSource(grace ?? TimeSpan.FromSeconds(3));
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        var process = _process;
        _process = null;
        if (process is { HasExited: true })
        {
            process.Dispose();
        }
    }
}
