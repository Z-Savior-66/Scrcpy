using System.Diagnostics;
using System.IO;
using System.Text;

namespace ScrcpyLauncher.Services;

/// <summary>
/// 复用一条 adb shell 会话，通过命令回显的往返耗时测量设备链路延迟。
/// </summary>
public sealed class LatencyProbe : IDisposable
{
    private static readonly TimeSpan PingTimeout = TimeSpan.FromMilliseconds(800);
    private const int SampleCount = 3;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private Process? _process;
    private StreamWriter? _input;
    private StreamReader? _output;
    private int _sequence;
    private bool _warmedUp;

    public LatencyProbe(string adbPath, string serial)
    {
        AdbPath = adbPath;
        Serial = serial;
    }

    public string AdbPath { get; }

    public string Serial { get; }

    public async Task<int?> MeasureAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var coldStart = _process is not { HasExited: false };
            if (!EnsureStarted()) return null;

            if (coldStart || !_warmedUp)
            {
                if (await PingAsync("__warmup__", ct) == null) return null;
                _warmedUp = true;
            }

            // 连续采样取中位数，抑制偶发调度抖动
            var samples = new double[SampleCount];
            for (var i = 0; i < SampleCount; ++i)
            {
                var elapsed = await PingAsync($"__ping_{++_sequence}__", ct);
                if (elapsed == null) return null;
                samples[i] = elapsed.Value.TotalMilliseconds;
            }
            Array.Sort(samples);
            return (int)Math.Round(samples[SampleCount / 2]);
        }
        catch (OperationCanceledException)
        {
            ResetProcess();
            return null;
        }
        catch (Exception)
        {
            ResetProcess();
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<TimeSpan?> PingAsync(string token, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        await _input!.WriteLineAsync($"echo {token}");
        await _input.FlushAsync(ct);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(PingTimeout);

        while (true)
        {
            var line = await _output!.ReadLineAsync(timeout.Token);
            if (line == null)
            {
                ResetProcess();
                return null;
            }
            if (line.Trim() == token)
            {
                stopwatch.Stop();
                return stopwatch.Elapsed;
            }
        }
    }

    private bool EnsureStarted()
    {
        if (_process is { HasExited: false }) return true;
        ResetProcess();

        var psi = new ProcessStartInfo(AdbPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            StandardInputEncoding = new UTF8Encoding(false),
        };
        psi.ArgumentList.Add("-s");
        psi.ArgumentList.Add(Serial);
        psi.ArgumentList.Add("shell");

        try
        {
            var process = Process.Start(psi);
            if (process == null) return false;

            _process = process;
            _input = process.StandardInput;
            _output = process.StandardOutput;
            _ = process.StandardError.ReadToEndAsync();
            _warmedUp = false;
            return true;
        }
        catch
        {
            ResetProcess();
            return false;
        }
    }

    private void ResetProcess()
    {
        var process = _process;
        _process = null;
        _input = null;
        _output = null;
        _warmedUp = false;
        if (process == null) return;

        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch
        {
        }
        try { process.Dispose(); } catch { }
    }

    public void Dispose() => ResetProcess();
}
