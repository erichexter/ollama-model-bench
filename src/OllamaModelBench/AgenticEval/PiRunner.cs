using System.Diagnostics;
using System.Text.Json;

namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Drives the pi coding agent (earendil-works/pi) against a local Ollama model.
/// Pi has built-in Bash/Write/Edit/Read tools — model can run dotnet new, dotnet test, etc. directly.
/// No edit-format constraints vs aider.
///
/// Uses --mode json for TTY-free structured output. Each line is a JSON event.
/// Interesting event types: tool_execution_start, tool_execution_end, message_end (has usage).
/// </summary>
public class PiRunner
{
    private readonly TimeSpan _taskTimeout;

    // Git Bash path — Process.Start("bash") finds WSL on this machine, not Git Bash.
    private const string GitBash = @"C:\Program Files\Git\bin\bash.exe";
    // npm global bin where pi lives; not in non-interactive bash PATH.
    // Override with OLLAMA_BENCH_NPM_BIN env var if your npm global bin is elsewhere.
    private static readonly string NpmBin =
        Environment.GetEnvironmentVariable("OLLAMA_BENCH_NPM_BIN")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm")
               .Replace('\\', '/').Replace("C:", "/c");

    // System prompt injected into every pi run to keep the model in tool-calling mode.
    // pi exits when the model produces a text-only response, so we must prevent that.
    private const string AgentSystemPrompt =
        "You are an autonomous coding agent. Complete tasks by calling tools only. " +
        "Never output a text-only response — always follow text with at least one tool call. " +
        "Keep calling tools until the task is fully complete and verified. " +
        "For coding tasks, run the test command after every code change and fix failures immediately.";

    public PiRunner(int taskTimeoutSec = 900)
    {
        _taskTimeout = TimeSpan.FromSeconds(taskTimeoutSec);
    }

    public async Task<AgenticResult> RunAsync(string model, AgenticTask task, CancellationToken ct = default)
    {
        var workdir = Path.Combine(Path.GetTempPath(), "pi-bench-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(workdir);

        var sw = Stopwatch.StartNew();
        try
        {
            if (task.Setup is not null)
                await task.Setup(workdir);

            // Escape single-quotes in system prompt for bash single-quote string
            var sysEsc = AgentSystemPrompt.Replace("'", "'\\''");
            var thinkingFlag = IsThinkingModel(model) ? "--thinking off " : "";

            var maxIter     = task.MaxIterations;
            var msgPath     = Path.Combine(workdir, "message.md");
            var totalTools  = 0;
            var totalTurns  = 0;
            var totalTokens = 0;
            var peakIn      = 0;
            var peakOut     = 0;
            var allStdOut   = new System.Text.StringBuilder();
            var verifyPassed = false;
            string verifyErr = "";

            for (int iter = 0; iter < maxIter && !verifyPassed; iter++)
            {
                // First iteration: task prompt. Subsequent: inject previous failure output.
                var prompt = iter == 0
                    ? task.Prompt
                    : $"The {task.VerifyCmd} command failed. Fix the code. Error output:\n```\n{verifyErr[..Math.Min(1000, verifyErr.Length)]}\n```\n\nCall bash with the verify command again after fixing.";
                await File.WriteAllTextAsync(msgPath, prompt, ct);

                // Run pi via Git Bash with PATH fixed and --mode json for TTY-free structured output
                var piCmd = $"export PATH=\"$PATH:{NpmBin}\" && pi --provider ollama --model {model} " +
                            $"--no-session --no-context-files --no-extensions --no-skills " +
                            $"--system-prompt '{sysEsc}' " +
                            $"{thinkingFlag}" +
                            $"--mode json -p @message.md 2>&1";
                var pi = await ShellAsync(GitBash, ["-c", piCmd], workdir, ct, _taskTimeout);

                var parsed = ParseJsonOutput(pi.StdOut);
                totalTools  += parsed.ToolCalls;
                totalTurns  += parsed.Turns;
                totalTokens += parsed.TotalTokens;
                if (parsed.PeakInputTokens  > peakIn)  peakIn  = parsed.PeakInputTokens;
                if (parsed.PeakOutputTokens > peakOut) peakOut = parsed.PeakOutputTokens;
                allStdOut.Append(pi.StdOut).Append('\n');

                var verify = await ShellAsync("cmd", ["/c", task.VerifyCmd], workdir, ct, TimeSpan.FromSeconds(120));
                verifyPassed = verify.ExitCode == 0;
                verifyErr    = verify.StdOut + verify.StdErr;
            }

            sw.Stop();
            var combined    = allStdOut.ToString();
            var tail        = TakeTail(combined, 2048);
            var noCompileErr = !ContainsCompileError(combined + verifyErr);

            return new AgenticResult
            {
                Model              = model,
                TaskId             = task.Id,
                Tier               = task.Tier,
                VerifyPassed       = verifyPassed,
                IterationsUsed     = Math.Max(1, totalTools),
                NoCompileErrors    = noCompileErr,
                EditFormatClean    = true,
                WallTimeMs         = (int)sw.ElapsedMilliseconds,
                TokensConsumed     = totalTokens,
                PeakTokensSent     = peakIn,
                PeakTokensReceived = peakOut,
                PromptTurns        = totalTurns,
                MaxContextWindow   = 0,
                StdoutTail         = tail,
                FailureReason      = verifyPassed ? null : $"verify exited 1 after {maxIter} iterations",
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

    private record PiStats(int ToolCalls, int Turns, int TotalTokens, int PeakInputTokens, int PeakOutputTokens);

    private static PiStats ParseJsonOutput(string raw)
    {
        int toolCalls = 0, turns = 0, totalTokens = 0, peakIn = 0, peakOut = 0;
        foreach (var line in raw.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                using var doc = JsonDocument.Parse(line.Trim());
                var root = doc.RootElement;
                if (!root.TryGetProperty("type", out var typeProp)) continue;
                var type = typeProp.GetString();

                switch (type)
                {
                    case "tool_execution_start":
                        toolCalls++;
                        break;
                    case "turn_start":
                        turns++;
                        break;
                    case "message_end":
                        if (root.TryGetProperty("message", out var msg) &&
                            msg.TryGetProperty("usage", out var usage))
                        {
                            var inp = usage.TryGetProperty("input",  out var i) ? i.GetInt32() : 0;
                            var out_ = usage.TryGetProperty("output", out var o) ? o.GetInt32() : 0;
                            totalTokens += inp + out_;
                            if (inp  > peakIn)  peakIn  = inp;
                            if (out_ > peakOut) peakOut = out_;
                        }
                        break;
                }
            }
            catch { /* malformed line — skip */ }
        }
        return new PiStats(toolCalls, Math.Max(1, turns), totalTokens, peakIn, peakOut);
    }

    private record ShellResult(int ExitCode, string StdOut, string StdErr);

    private static async Task<ShellResult> ShellAsync(string exe, string[] args, string cwd,
                                                       CancellationToken ct, TimeSpan? timeout = null)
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
        try { await proc.WaitForExitAsync(cts.Token); }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            return new ShellResult(-1, await SafeRead(stdoutTask), "TIMEOUT");
        }
        return new ShellResult(proc.ExitCode, await stdoutTask, await stderrTask);
    }

    private static async Task<string> SafeRead(Task<string> t) { try { return await t; } catch { return ""; } }

    private static string TakeTail(string s, int maxChars) =>
        s.Length <= maxChars ? s : "...[truncated]...\n" + s[^maxChars..];

    private static bool ContainsCompileError(string s) =>
        s.Contains("error CS", StringComparison.OrdinalIgnoreCase) ||
        s.Contains("SyntaxError", StringComparison.OrdinalIgnoreCase) ||
        s.Contains("compilation failed", StringComparison.OrdinalIgnoreCase);

    // Models that spend token budget on <think> blocks before responding.
    // Pi's --thinking off suppresses this via the Ollama API.
    private static bool IsThinkingModel(string model) =>
        model.StartsWith("qwen3", StringComparison.OrdinalIgnoreCase) ||
        model.StartsWith("deepseek-r1", StringComparison.OrdinalIgnoreCase) ||
        model.StartsWith("cogito", StringComparison.OrdinalIgnoreCase) ||
        model.StartsWith("gpt-oss", StringComparison.OrdinalIgnoreCase) ||
        model.StartsWith("magistral", StringComparison.OrdinalIgnoreCase);
}
