using System;
using System.Diagnostics;
using System.Globalization;

namespace Example.Binding;

public sealed class Slots
{
    private int occupied;

    public void Reserve() => Invoke("reserve");
    public void Release() => Invoke("release");

    private void Invoke(string operation)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("ELK_RUNWAY_PYTHON"))
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "-I", Environment.GetEnvironmentVariable("ELK_RUNWAY_SUT"),
                occupied.ToString(CultureInfo.InvariantCulture), operation }
        };
        using var process = Process.Start(start);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(10000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("Python did not respond");
        }
        var reason = errors.GetAwaiter().GetResult().Trim();
        if (process.ExitCode == 3) throw new InvalidOperationException(reason);
        if (process.ExitCode != 0) throw new ApplicationException($"Python failed: {reason}");
        occupied = int.Parse(output.GetAwaiter().GetResult(), CultureInfo.InvariantCulture);
    }
}
