using System.Diagnostics;
using System.Text;

namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Drives aider in headless mode against a local Ollama model. One task per invocation.
/// Workflow per task:
///   1. Make a fresh temp workdir, git init it
///   2. Run task Setup (if any) to seed files
///   3. Write the task prompt to message.md
///   4. shell out: aider --model ollama_chat/&lt;model&gt; --message-file message.md --yes-always --no-auto-commits --map-tokens 0 --exit
///   5. Run task VerifyCmd in the workdir, capture exit
///   6. Score the run
///   7. Delete workdir
/// </summary>
public class AiderRunner
{
    private readonly string _aiderPath;
    private readonly TimeSpan _taskTimeout;
    private readonly string? _editFormatOverride;
    private readonly string? _architectModel;  // when set, the per-task "model" becomes editor

    public AiderRunner(string aiderPath = "aider", int taskTimeoutSec = 600,
                       string? editFormatOverride = null, string? architectModel = null)
    {
        _aiderPath = aiderPath;
        _taskTimeout = TimeSpan.FromSeconds(taskTimeoutSec);
        _editFormatOverride = editFormatOverride;
        _architectModel = architectModel;
    }

    public async Task<AgenticResult> RunAsync(string model, AgenticTask task, CancellationToken ct = default)
    {
        var workdir = Path.Combine(Path.GetTempPath(), "agentic-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(workdir);

        var sw = Stopwatch.StartNew();
        try
        {
            // 1. git init (aider expects a repo)
            await ShellAsync("git", ["init", "-q"], workdir, ct);
            await ShellAsync("git", ["config", "user.email", "bench@localhost"], workdir, ct);
            await ShellAsync("git", ["config", "user.name", "bench"], workdir, ct);

            // 2. task setup
            if (task.Setup is not null)
                await task.Setup(workdir);

            // commit seed so aider can diff against it
            await ShellAsync("git", ["add", "-A"], workdir, ct);
            await ShellAsync("git", ["commit", "-q", "-m", "seed", "--allow-empty"], workdir, ct);

            // 3. write task prompt
            var msgPath = Path.Combine(workdir, "message.md");
            await File.WriteAllTextAsync(msgPath, task.Prompt, ct);

            // 4. run aider with iteration loop:
            //   --auto-test + --test-cmd feeds test failures back to the model after each edit.
            //   Aider keeps iterating until tests pass or the model stops making changes.
            //   --exit terminates after the full loop finishes; taskTimeoutSec caps wall.
            // Locate .aider.model.settings.yml — search upward from assembly location
            var settingsFile = FindModelSettingsFile();

            var argList = new List<string>
            {
                "--message-file", msgPath,
                "--yes-always",
                "--no-auto-commits",
                "--no-show-model-warnings",
                "--no-pretty",
                "--map-tokens", "0",
                "--no-stream",
                "--auto-test",
                "--test-cmd", task.VerifyCmd,
                "--exit",
            };
            if (settingsFile is not null)
            {
                argList.Add("--model-settings-file");
                argList.Add(settingsFile);
            }

            if (!string.IsNullOrEmpty(_architectModel))
            {
                // Architect mode: architect plans, editor (the per-task model) writes code
                argList.Add("--architect");
                argList.Add("--model");
                argList.Add($"ollama_chat/{_architectModel}");
                argList.Add("--editor-model");
                argList.Add($"ollama_chat/{model}");
                argList.Add("--editor-edit-format");
                argList.Add(_editFormatOverride ?? "editor-diff");
            }
            else
            {
                argList.Add("--model");
                argList.Add($"ollama_chat/{model}");
                if (!string.IsNullOrEmpty(_editFormatOverride))
                {
                    argList.Add("--edit-format");
                    argList.Add(_editFormatOverride);
                }
            }
            string[] aiderArgs = [.. argList];
            var aider = await ShellAsync(_aiderPath, aiderArgs, workdir, ct, _taskTimeout);

            // 5. verify
            var verify = await ShellAsync("cmd", ["/c", task.VerifyCmd], workdir, ct, TimeSpan.FromSeconds(120));

            sw.Stop();

            var tail = TakeTail(aider.StdOut + "\n--- stderr ---\n" + aider.StdErr, 2048);
            var noCompileErr = !ContainsCompileError(aider.StdOut + aider.StdErr + verify.StdOut + verify.StdErr);
            var editFormat   = !ContainsEditFormatError(aider.StdOut + aider.StdErr);
            var iters        = CountIterations(aider.StdOut);

            // context tracking: parse aider token logs, fetch model max ctx
            var (peakSent, peakRecv, turns) = ContextTracker.ParseAiderTokens(aider.StdOut);
            var maxCtx = await ContextTracker.GetMaxContextAsync(model);

            return new AgenticResult
            {
                Model              = model,
                TaskId             = task.Id,
                Tier               = task.Tier,
                VerifyPassed       = verify.ExitCode == 0,
                IterationsUsed     = iters,
                NoCompileErrors    = noCompileErr,
                EditFormatClean    = editFormat,
                WallTimeMs         = (int)sw.ElapsedMilliseconds,
                TokensConsumed     = -1,
                PeakTokensSent     = peakSent,
                PeakTokensReceived = peakRecv,
                PromptTurns        = turns,
                MaxContextWindow   = maxCtx,
                StdoutTail         = tail,
                FailureReason      = verify.ExitCode == 0 ? null : $"verify exited {verify.ExitCode}",
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new AgenticResult
            {
                Model         = model,
                TaskId        = task.Id,
                Tier          = task.Tier,
                VerifyPassed  = false,
                WallTimeMs    = (int)sw.ElapsedMilliseconds,
                FailureReason = ex.Message,
            };
        }
        finally
        {
            try { Directory.Delete(workdir, recursive: true); } catch { }
        }
    }

    private record ShellResult(int ExitCode, string StdOut, string StdErr);

    private static async Task<ShellResult> ShellAsync(string exe, string[] args, string cwd, CancellationToken ct, TimeSpan? timeout = null)
    {
        var psi = new ProcessStartInfo(exe)
        {
            WorkingDirectory       = cwd,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var proc = Process.Start(psi) ?? throw new Exception($"Failed to start {exe}");
        using var cts  = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout ?? TimeSpan.FromMinutes(2));

        var stdoutTask = proc.StandardOutput.ReadToEndAsync(cts.Token);
        var stderrTask = proc.StandardError.ReadToEndAsync(cts.Token);
        try
        {
            await proc.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            return new ShellResult(-1, await SafeRead(stdoutTask), "TIMEOUT");
        }
        return new ShellResult(proc.ExitCode, await stdoutTask, await stderrTask);
    }

    private static async Task<string> SafeRead(Task<string> t)
    {
        try { return await t; } catch { return ""; }
    }

    private static string TakeTail(string s, int maxChars) =>
        s.Length <= maxChars ? s : "...[truncated]...\n" + s[^maxChars..];

    private static bool ContainsCompileError(string s) =>
        s.Contains("error CS", StringComparison.OrdinalIgnoreCase) ||
        s.Contains("SyntaxError", StringComparison.OrdinalIgnoreCase) ||
        s.Contains("compilation failed", StringComparison.OrdinalIgnoreCase);

    private static bool ContainsEditFormatError(string s) =>
        s.Contains("malformed", StringComparison.OrdinalIgnoreCase) ||
        s.Contains("could not apply", StringComparison.OrdinalIgnoreCase) ||
        s.Contains("did not find", StringComparison.OrdinalIgnoreCase);

    private static int CountIterations(string s)
    {
        // aider prints "Commit" or "Applied edit" per iteration; rough count
        var count = 0;
        foreach (var line in s.Split('\n'))
            if (line.StartsWith("Applied edit", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("Commit ",      StringComparison.OrdinalIgnoreCase))
                count++;
        return Math.Max(1, count);
    }

    private static string? FindModelSettingsFile()
    {
        // Walk from assembly location upward looking for .aider.model.settings.yml
        var dir = Path.GetDirectoryName(typeof(AiderRunner).Assembly.Location);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir, ".aider.model.settings.yml");
            if (File.Exists(candidate)) return candidate;
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }
}
