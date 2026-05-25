using System.Text.Json;
using OllamaModelBench.Models;
using OllamaModelBench.Runners;

namespace OllamaModelBench.Scoring;

public class Scorer(IOllamaRunner runner)
{
    private static readonly Tool WeatherTool = new(
        "get_current_time",
        "Get the current time in a given timezone",
        new ToolParameter("object",
            new Dictionary<string, PropertyDef>
            {
                ["timezone"] = new("string", "IANA timezone name, e.g. Asia/Tokyo")
            },
            ["timezone"]));

    public async Task<ModelResult> RunAsync(string model, CancellationToken ct = default)
    {
        Console.Write($"  [{model}] chat...");
        var (chatOk, chatMs) = await TestChatAsync(model, ct);
        Console.Write($" {(chatOk ? "ok" : "fail")} | code...");

        var (compiles, correct, codeMs) = await TestCodeAsync(model, ct);
        Console.Write($" {(compiles ? "compiles" : "fail")}/{(correct ? "correct" : "wrong")} | tool...");

        var (toolSupported, toolValid, toolMs) = await TestToolAsync(model, ct);
        Console.Write($" {(toolSupported ? (toolValid ? "valid" : "no-call") : "rejected")} | instruct...");

        var (followed, instrMs, thinkRequired) = await TestInstructionAsync(model, ct);
        Console.Write($" {(followed ? "ok" : "fail")} | reason...");

        var (reasoning, reasonMs) = await TestReasoningAsync(model, ct);
        Console.Write($" {(reasoning ? "ok" : "fail")} | json...");

        var (jsonOk, jsonMs) = await TestJsonOutputAsync(model, ct);
        Console.Write($" {(jsonOk ? "ok" : "fail")} | seq...");

        var (seqOk, seqMs) = await TestSequenceAsync(model, ct);
        Console.Write($" {(seqOk ? "ok" : "fail")} | hello...");

        var (helloAppCompiles, helloAppOutput, helloTestCompiles, helloTestsPassed, helloMs) = await TestHelloWorldAsync(model, ct);
        Console.WriteLine($" app={( helloAppCompiles ? (helloAppOutput ? "pass" : "wrong-output") : "fail")}, tests={(!helloTestCompiles ? "no-compile" : helloTestsPassed ? "pass" : "fail")}");

        return new ModelResult
        {
            Model = model,
            RunAt = DateTime.UtcNow,
            ChatOk = chatOk,
            LatencyChatMs = chatMs,
            CodeCompiles = compiles,
            CodeCorrect = correct,
            LatencyCodeMs = codeMs,
            ToolSupported = toolSupported,
            ToolCallValid = toolValid,
            LatencyToolMs = toolMs,
            InstructionFollowed = followed,
            LatencyInstructionMs = instrMs,
            ReasoningCorrect = reasoning,
            LatencyReasoningMs = reasonMs,
            JsonOutputValid = jsonOk,
            LatencyJsonMs = jsonMs,
            SequenceCorrect = seqOk,
            LatencySequenceMs = seqMs,
            HelloAppCompiles = helloAppCompiles,
            HelloAppOutputCorrect = helloAppOutput,
            HelloTestCompiles = helloTestCompiles,
            HelloTestsPassed = helloTestsPassed,
            LatencyHelloMs = helloMs,
            ThinkRequired = thinkRequired,
        };
    }

    private async Task<(bool Ok, int Ms)> TestChatAsync(string model, CancellationToken ct)
    {
        const string prompt = "Explain what a REST API is in 2-3 sentences for a non-technical person.";
        var r = await runner.GenerateAsync(model, prompt, think: false, ct: ct);
        if (!r.Ok || r.Text.Length < 30)
            return (false, r.ElapsedMs);

        // retry with think=false if empty (qwen3 pattern)
        if (r.Text.Length == 0)
        {
            var r2 = await runner.GenerateAsync(model, prompt, think: false, numPredict: 400, ct: ct);
            return (r2.Ok && r2.Text.Length >= 30, r2.ElapsedMs);
        }
        return (true, r.ElapsedMs);
    }

    private async Task<(bool Compiles, bool Correct, int Ms)> TestCodeAsync(string model, CancellationToken ct)
    {
        const string prompt = "Write a C# method named SumEvens that takes IEnumerable<int> and returns the sum of even numbers. Return only the method, no class, no namespace, no explanation.";
        var r = await runner.GenerateAsync(model, prompt, think: false, numPredict: 400, ct: ct);
        if (!r.Ok || r.Text.Length < 5)
            return (false, false, r.ElapsedMs);

        var (compiles, correct) = await RoslynEvaluator.EvaluateSumEvensAsync(r.Text);
        return (compiles, correct, r.ElapsedMs);
    }

    private async Task<(bool Supported, bool Valid, int Ms)> TestToolAsync(string model, CancellationToken ct)
    {
        const string prompt = "What time is it right now in Tokyo?";
        var r = await runner.ChatAsync(model, prompt, [WeatherTool], think: false, ct: ct);

        if (r.WasRejected) return (false, false, r.ElapsedMs);
        if (!r.Ok) return (false, false, r.ElapsedMs);

        var valid = r.ToolCall is { FunctionName: "get_current_time" } tc
                    && tc.Arguments.ContainsKey("timezone");
        return (true, valid, r.ElapsedMs);
    }

    private async Task<(bool Followed, int Ms, bool ThinkRequired)> TestInstructionAsync(string model, CancellationToken ct)
    {
        const string prompt = "Reply with exactly three words. No more, no less.";

        // First try with tight token budget to detect think-mode issue
        var r = await runner.GenerateAsync(model, prompt, think: false, numPredict: 150, ct: ct);
        if (!r.Ok) return (false, r.ElapsedMs, false);

        if (r.Text.Length == 0)
        {
            // Think mode burned all tokens — retry with think explicitly false
            var r2 = await runner.GenerateAsync(model, prompt, think: false, numPredict: 150, ct: ct);
            var words2 = CountWords(r2.Text);
            return (words2 == 3, r2.ElapsedMs, true);
        }

        var words = CountWords(r.Text);
        return (words == 3, r.ElapsedMs, false);
    }

    private async Task<(bool AppCompiles, bool AppOutput, bool TestCompiles, bool TestsPassed, int Ms)> TestHelloWorldAsync(string model, CancellationToken ct)
    {
        const string appPrompt = """
            Write a C# console application. Requirements:
            - A class named Greeter with a public static method GetGreeting() that returns the string "Hello, World!"
            - A Main method (or top-level statements) that calls Greeter.GetGreeting() and prints it using Console.WriteLine
            Return only compilable C# code. No explanation, no markdown fences.
            """;

        const string testPrompt = """
            Write an xUnit test class for a C# class named Greeter that has a public static method GetGreeting() returning "Hello, World!".
            Requirements:
            - Use xUnit [Fact] attributes
            - Assert that GetGreeting() returns exactly "Hello, World!"
            - The Greeter class is in the same assembly (no using statement needed for it, it is in the global namespace)
            Return only compilable C# code. No explanation, no markdown fences.
            """;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        var appResp  = await runner.GenerateAsync(model, appPrompt,  think: false, numPredict: 600, ct: ct);
        var testResp = await runner.GenerateAsync(model, testPrompt, think: false, numPredict: 600, ct: ct);

        if (!appResp.Ok || appResp.Text.Length < 10)
        {
            sw.Stop();
            return (false, false, false, false, (int)sw.ElapsedMilliseconds);
        }

        var appCode  = TempProjectRunner.ExtractCode(appResp.Text);
        var testCode = TempProjectRunner.ExtractCode(testResp.Text);

        var runResult  = await TempProjectRunner.BuildAndRunAsync(appCode, ct);
        var testResult = await TempProjectRunner.BuildAndTestAsync(appCode, testCode, ct);

        sw.Stop();
        return (runResult.Built, runResult.OutputCorrect, testResult.Built, testResult.Passed, (int)sw.ElapsedMilliseconds);
    }

    private async Task<(bool Correct, int Ms)> TestReasoningAsync(string model, CancellationToken ct)
    {
        const string prompt =
            "A store sells apples at $0.50 each and oranges at $0.75 each. " +
            "You buy 3 apples and 4 oranges. " +
            "Reply with ONLY the total as a dollar amount, e.g. $4.50 — no other text.";
        var r = await runner.GenerateAsync(model, prompt, think: false, numPredict: 20, ct: ct);
        if (!r.Ok) return (false, r.ElapsedMs);
        var answer = r.Text.Trim();
        // Accept $4.50 or 4.50 (with or without dollar sign)
        var correct = answer.Contains("4.50") || answer.Contains("4,50");
        return (correct, r.ElapsedMs);
    }

    private async Task<(bool Valid, int Ms)> TestJsonOutputAsync(string model, CancellationToken ct)
    {
        const string prompt =
            "List the names of 3 programming languages. " +
            "Reply with ONLY a valid JSON array of strings, nothing else. " +
            "Example: [\"Python\", \"Java\", \"C#\"]";
        var r = await runner.GenerateAsync(model, prompt, think: false, numPredict: 80, ct: ct);
        if (!r.Ok || r.Text.Length < 5) return (false, r.ElapsedMs);

        var text = r.Text.Trim();
        // Strip markdown fences if present
        if (text.StartsWith("```")) text = string.Join('\n', text.Split('\n')[1..^1]);
        text = text.Trim();

        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return (false, r.ElapsedMs);
            var count = doc.RootElement.GetArrayLength();
            return (count >= 3, r.ElapsedMs);
        }
        catch
        {
            return (false, r.ElapsedMs);
        }
    }

    private async Task<(bool Correct, int Ms)> TestSequenceAsync(string model, CancellationToken ct)
    {
        const string prompt =
            "Output the numbers 1 through 5, one number per line, nothing else. " +
            "No text before or after the numbers.";
        var r = await runner.GenerateAsync(model, prompt, think: false, numPredict: 30, ct: ct);
        if (!r.Ok) return (false, r.ElapsedMs);

        var lines = r.Text.Trim()
            .Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToArray();

        var correct = lines.Length == 5
            && lines[0] == "1" && lines[1] == "2" && lines[2] == "3"
            && lines[3] == "4" && lines[4] == "5";
        return (correct, r.ElapsedMs);
    }

    private static int CountWords(string text) =>
        text.Trim().Split([' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries).Length;
}
