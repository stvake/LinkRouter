using System.ComponentModel;
using System.Diagnostics;

namespace LinkRouter.Infrastructure.Linux;

/// <summary>Runs the desktop's command-line tools, such as <c>xdg-mime</c>.</summary>
internal static class ExternalProgram
{
    /// <summary>
    /// Runs a program and waits for it. The arguments are passed one by one
    /// (ArgumentList), so no shell interprets them.
    /// </summary>
    /// <returns>Its output, trimmed; null if it couldn't be started or failed (exit code not 0).</returns>
    public static string? Run(string program, IEnumerable<string> arguments)
    {
        var startInfo = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
        };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
                return null;

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 ? output.Trim() : null;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return null; // e.g. the program isn't installed
        }
    }
}
