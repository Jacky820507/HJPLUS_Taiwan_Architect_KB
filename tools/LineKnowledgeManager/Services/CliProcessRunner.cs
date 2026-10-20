using System.Diagnostics;
using System.Text;

namespace LineKnowledgeManager.Services;

public sealed record CliResult(int ExitCode, string StandardOutput, string StandardError);

public sealed class CliProcessRunner
{
    private static readonly string[] WindowsLauncherExtensions =
    [
        ".exe",
        ".com",
        ".cmd",
        ".bat",
        ".ps1",
    ];

    public async Task<CliResult> RunAsync(
        string command,
        IReadOnlyList<string> arguments,
        string? standardInput = null,
        bool clearAnthropicApiEnvironment = false,
        CancellationToken cancellationToken = default)
    {
        var resolved = ResolveCommand(command);
        var startInfo = new ProcessStartInfo
        {
            FileName = resolved.FileName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        foreach (var prefix in resolved.PrefixArguments)
        {
            startInfo.ArgumentList.Add(prefix);
        }

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (clearAnthropicApiEnvironment)
        {
            startInfo.Environment.Remove("ANTHROPIC_API_KEY");
            startInfo.Environment.Remove("ANTHROPIC_AUTH_TOKEN");
            startInfo.Environment.Remove("CLAUDE_CODE_OAUTH_TOKEN");
        }

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        if (!process.Start())
        {
            throw new InvalidOperationException($"無法啟動指令：{command}");
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        var inputWriteFailed = false;

        try
        {
            if (!string.IsNullOrEmpty(standardInput))
            {
                await process.StandardInput.WriteAsync(standardInput);
            }
        }
        catch (IOException) when (process.HasExited)
        {
            // A CLI can fail before consuming stdin (for example, invalid
            // configuration). Keep reading stderr so the caller receives the
            // real CLI error instead of the generic broken-pipe exception.
            inputWriteFailed = true;
        }
        finally
        {
            try
            {
                process.StandardInput.Close();
            }
            catch (IOException) when (process.HasExited)
            {
                inputWriteFailed = true;
            }
        }

        await process.WaitForExitAsync(cancellationToken);

        var result = new CliResult(process.ExitCode, await stdoutTask, await stderrTask);
        if (inputWriteFailed && result.ExitCode == 0 && string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            throw new InvalidOperationException($"指令提前結束，未能接收輸入：{command}");
        }

        return result;
    }

    private static (string FileName, IReadOnlyList<string> PrefixArguments) ResolveCommand(string command)
    {
        if (OperatingSystem.IsWindows())
        {
            var located = LocateWindowsCommand(command);
            if (located is not null)
            {
                var extension = Path.GetExtension(located);
                if (extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase)
                    || extension.Equals(".bat", StringComparison.OrdinalIgnoreCase))
                {
                    return ("cmd.exe", ["/d", "/c", located]);
                }

                if (extension.Equals(".ps1", StringComparison.OrdinalIgnoreCase))
                {
                    return ("powershell.exe", ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", located]);
                }

                return (located, []);
            }
        }

        return (command, []);
    }

    private static string? LocateWindowsCommand(string command)
    {
        if (Path.IsPathRooted(command))
        {
            var rootedCandidates = new List<string> { command };
            rootedCandidates.AddRange(WindowsLauncherExtensions.Select(extension => command + extension));
            return SelectWindowsCandidate(rootedCandidates);
        }

        var candidates = new List<string>();
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "where.exe",
                Arguments = command,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });

            if (process is not null)
            {
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit(2000);
                candidates.AddRange(output.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
        }
        catch
        {
            return null;
        }

        if (IsCodexCommand(command))
        {
            var desktopCli = LocateCodexDesktopCli(candidates);
            if (desktopCli is not null)
            {
                return desktopCli;
            }
        }

        return SelectWindowsCandidate(candidates);
    }

    private static bool IsCodexCommand(string command)
    {
        var name = Path.GetFileNameWithoutExtension(command.Trim().Trim('"'));
        return name.Equals("codex", StringComparison.OrdinalIgnoreCase);
    }

    private static string? LocateCodexDesktopCli(IEnumerable<string> whereCandidates)
    {
        var configuredPath = Environment.GetEnvironmentVariable("CODEX_CLI_PATH");
        if (!string.IsNullOrWhiteSpace(configuredPath)
            && File.Exists(configuredPath)
            && Path.GetExtension(configuredPath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return configuredPath;
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var desktopBin = Path.Combine(localAppData, "OpenAI", "Codex", "bin");
        try
        {
            var installedCli = Directory.EnumerateFiles(desktopBin, "codex.exe", SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
            if (installedCli is not null)
            {
                return installedCli;
            }
        }
        catch (IOException)
        {
            // Fall back to PATH candidates when the desktop app directory is unavailable.
        }
        catch (UnauthorizedAccessException)
        {
            // Fall back to PATH candidates when the desktop app directory is unavailable.
        }

        return whereCandidates.FirstOrDefault(candidate =>
            Path.GetFileName(candidate).Equals("codex.exe", StringComparison.OrdinalIgnoreCase)
            && candidate.Contains("OpenAI.Codex_", StringComparison.OrdinalIgnoreCase));
    }

    private static string? SelectWindowsCandidate(IEnumerable<string> candidates)
    {
        foreach (var candidate in candidates
                     .Where(File.Exists)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var extension = Path.GetExtension(candidate);
            if (WindowsLauncherExtensions.Any(knownExtension =>
                    extension.Equals(knownExtension, StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }

            // npm also puts an extensionless POSIX shell script beside its Windows
            // launcher. It exists, but Windows cannot execute it as a process.
            if (string.IsNullOrEmpty(extension) && IsWindowsExecutable(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsWindowsExecutable(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[2];
            return stream.Read(header) == header.Length
                && header[0] == (byte)'M'
                && header[1] == (byte)'Z';
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
