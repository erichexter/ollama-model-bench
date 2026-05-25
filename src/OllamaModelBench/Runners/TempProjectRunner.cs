using System.Diagnostics;
using System.Text.RegularExpressions;

namespace OllamaModelBench.Runners;

/// <summary>
/// Scaffolds real dotnet projects in a temp directory, injects model-generated code,
/// runs or tests them, and returns results. Cleans up after itself.
/// </summary>
public static partial class TempProjectRunner
{
    [GeneratedRegex(@"```(?:csharp|cs)?\s*(.*?)```", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex FenceRegex();

    public static string ExtractCode(string response)
    {
        var m = FenceRegex().Match(response);
        return m.Success ? m.Groups[1].Value.Trim() : response.Trim();
    }

    public record RunResult(bool Built, bool OutputCorrect, string Output, string BuildError);
    public record TestResult(bool Built, bool Passed, string Output, string BuildError);

    public static async Task<RunResult> BuildAndRunAsync(string appCode, CancellationToken ct = default)
    {
        var dir = Path.Combine(Path.GetTempPath(), "ollama-bench-app-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            // scaffold
            await DotnetAsync(["new", "console", "-n", "HelloApp", "-o", dir, "--framework", "net10.0", "--force"], ct: ct);

            // write generated code — replace Program.cs
            var programPath = Path.Combine(dir, "Program.cs");
            await File.WriteAllTextAsync(programPath, appCode, ct);

            // build
            var build = await DotnetAsync(["build", dir, "-c", "Release", "--nologo", "-v", "q"], ct: ct);
            if (build.ExitCode != 0)
                return new RunResult(false, false, "", build.StdErr + build.StdOut);

            // run
            var run = await DotnetAsync(["run", "--project", dir, "-c", "Release", "--no-build"], timeoutMs: 15000, ct: ct);
            var output = run.StdOut.Trim();
            return new RunResult(true, output.Contains("Hello, World!"), output, "");
        }
        catch (Exception ex)
        {
            return new RunResult(false, false, "", ex.Message);
        }
        finally
        {
            TryDelete(dir);
        }
    }

    public static async Task<TestResult> BuildAndTestAsync(string appCode, string testCode, CancellationToken ct = default)
    {
        var root    = Path.Combine(Path.GetTempPath(), "ollama-bench-sln-" + Guid.NewGuid().ToString("N")[..8]);
        var appDir  = Path.Combine(root, "HelloApp");
        var testDir = Path.Combine(root, "HelloApp.Tests");
        try
        {
            // scaffold app
            await DotnetAsync(["new", "console", "-n", "HelloApp", "-o", appDir, "--framework", "net10.0", "--force"], ct: ct);
            await File.WriteAllTextAsync(Path.Combine(appDir, "Program.cs"), appCode, ct);

            // scaffold test project
            await DotnetAsync(["new", "xunit", "-n", "HelloApp.Tests", "-o", testDir, "--framework", "net10.0", "--force"], ct: ct);
            await DotnetAsync(["add", testDir, "reference", appDir], ct: ct);

            // write generated test code
            var testFile = Path.Combine(testDir, "GreeterTests.cs");
            // remove any auto-generated UnitTest1.cs
            var old = Path.Combine(testDir, "UnitTest1.cs");
            if (File.Exists(old)) File.Delete(old);
            await File.WriteAllTextAsync(testFile, testCode, ct);

            // build test project (builds both)
            var build = await DotnetAsync(["build", testDir, "-c", "Release", "--nologo", "-v", "q"], ct: ct);
            if (build.ExitCode != 0)
                return new TestResult(false, false, "", build.StdErr + build.StdOut);

            // run tests
            var test = await DotnetAsync(["test", testDir, "-c", "Release", "--no-build", "--nologo"], timeoutMs: 30000, ct: ct);
            return new TestResult(true, test.ExitCode == 0, test.StdOut + test.StdErr, "");
        }
        catch (Exception ex)
        {
            return new TestResult(false, false, "", ex.Message);
        }
        finally
        {
            TryDelete(root);
        }
    }

    private record ProcessResult(int ExitCode, string StdOut, string StdErr);

    private static async Task<ProcessResult> DotnetAsync(string[] args, int timeoutMs = 60000, CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var proc = Process.Start(psi) ?? throw new Exception("Failed to start dotnet");
        using var cts  = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeoutMs);

        var stdout = await proc.StandardOutput.ReadToEndAsync(cts.Token);
        var stderr = await proc.StandardError.ReadToEndAsync(cts.Token);
        await proc.WaitForExitAsync(cts.Token);

        return new ProcessResult(proc.ExitCode, stdout, stderr);
    }

    private static void TryDelete(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); }
        catch { }
    }
}
