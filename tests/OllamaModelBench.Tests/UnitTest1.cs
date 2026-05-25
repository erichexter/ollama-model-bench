using OllamaModelBench.AgenticEval;
using OllamaModelBench.Models;
using OllamaModelBench.Reporting;
using OllamaModelBench.Runners;
using OllamaModelBench.Scoring;

namespace OllamaModelBench.Tests;

// --- Agentic scoring ---

public class AgenticResultTests
{
    [Fact]
    public void Score_AllPass_Returns100()
    {
        var r = new AgenticResult
        {
            VerifyPassed = true, IterationsUsed = 1,
            NoCompileErrors = true, EditFormatClean = true,
        };
        Assert.Equal(100, r.Score);
    }

    [Fact]
    public void Score_VerifyPassedButTooManyIterations_Loses20()
    {
        var r = new AgenticResult
        {
            VerifyPassed = true, IterationsUsed = 3,
            NoCompileErrors = true, EditFormatClean = true,
        };
        Assert.Equal(80, r.Score);
    }

    [Fact]
    public void Score_VerifyFailed_CapAt20()
    {
        var r = new AgenticResult
        {
            VerifyPassed = false, IterationsUsed = 1,
            NoCompileErrors = true, EditFormatClean = true,
        };
        Assert.Equal(20, r.Score);
    }

    [Fact]
    public void Score_NothingWorks_Returns0()
    {
        Assert.Equal(0, new AgenticResult().Score);
    }
}

// --- Context tracker token parsing ---

public class ContextTrackerTests
{
    [Fact]
    public void ParseAiderTokens_PlainInts()
    {
        var (sent, recv, turns) = ContextTracker.ParseAiderTokens("Tokens: 822 sent, 22 received.");
        Assert.Equal(822, sent);
        Assert.Equal(22, recv);
        Assert.Equal(1, turns);
    }

    [Fact]
    public void ParseAiderTokens_KiloSuffix()
    {
        var (sent, recv, turns) = ContextTracker.ParseAiderTokens("Tokens: 2.5k sent, 61 received.");
        Assert.Equal(2500, sent);
        Assert.Equal(61, recv);
        Assert.Equal(1, turns);
    }

    [Fact]
    public void ParseAiderTokens_TracksPeakAcrossTurns()
    {
        var stdout = """
            Tokens: 1.2k sent, 50 received.
            Tokens: 3.4k sent, 100 received.
            Tokens: 2k sent, 80 received.
            """;
        var (peakSent, peakRecv, turns) = ContextTracker.ParseAiderTokens(stdout);
        Assert.Equal(3400, peakSent);
        Assert.Equal(100, peakRecv);
        Assert.Equal(3, turns);
    }

    [Fact]
    public void ParseAiderTokens_NoMatches_ReturnsZeros()
    {
        var (s, r, t) = ContextTracker.ParseAiderTokens("no tokens here");
        Assert.Equal(0, s);
        Assert.Equal(0, r);
        Assert.Equal(0, t);
    }
}

// --- Polyglot loader ---

public class PolyglotLoaderTests
{
    [Fact]
    public void Load_NonexistentRepo_Throws()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            PolyglotLoader.Load(@"C:\nope\does-not-exist", "python", 5));
    }

    [Fact]
    public void Load_UnsupportedLanguage_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            PolyglotLoader.Load(@"C:\tmp", "cobol", 5));
    }
}

// --- ModelResult scoring ---

public class ModelResultTests
{
    [Fact]
    public void TotalScore_AllTrue_Returns6()
    {
        var r = new ModelResult
        {
            ChatOk = true, CodeCompiles = true, CodeCorrect = true,
            ToolSupported = true, ToolCallValid = true, InstructionFollowed = true
        };
        Assert.Equal(6, r.TotalScore);
    }

    [Fact]
    public void TotalScore_AllFalse_Returns0()
    {
        var r = new ModelResult();
        Assert.Equal(0, r.TotalScore);
    }

    [Fact]
    public void TotalScore_ThinkRequired_DoesNotAffectScore()
    {
        var r = new ModelResult { ChatOk = true, ThinkRequired = true };
        Assert.Equal(1, r.TotalScore);
    }
}

// --- RoslynEvaluator ---

public class RoslynEvaluatorTests
{
    [Fact]
    public void ExtractCode_StripsMarkdownFence()
    {
        var input = "```csharp\npublic int SumEvens(IEnumerable<int> nums) => 0;\n```";
        var code = RoslynEvaluator.ExtractCode(input);
        Assert.DoesNotContain("```", code);
        Assert.Contains("SumEvens", code);
    }

    [Fact]
    public void ExtractCode_NoFence_ReturnsRaw()
    {
        var input = "public int SumEvens(IEnumerable<int> nums) => 0;";
        Assert.Equal(input, RoslynEvaluator.ExtractCode(input));
    }

    [Fact]
    public async Task EvaluateSumEvens_CorrectImpl_ReturnsCompilesTrueCorrectTrue()
    {
        var code = "public static int SumEvens(System.Collections.Generic.IEnumerable<int> nums) { int sum = 0; foreach (var n in nums) if (n % 2 == 0) sum += n; return sum; }";
        var (compiles, correct) = await RoslynEvaluator.EvaluateSumEvensAsync(code);
        Assert.True(compiles);
        Assert.True(correct);
    }

    [Fact]
    public async Task EvaluateSumEvens_WrongResult_ReturnsCompilesTrueCorrectFalse()
    {
        var code = "public static int SumEvens(System.Collections.Generic.IEnumerable<int> nums) => 0;";
        var (compiles, correct) = await RoslynEvaluator.EvaluateSumEvensAsync(code);
        Assert.True(compiles);
        Assert.False(correct);
    }

    [Fact]
    public async Task EvaluateSumEvens_GarbageCode_ReturnsFalse()
    {
        var (compiles, correct) = await RoslynEvaluator.EvaluateSumEvensAsync("this is not code at all @@##");
        Assert.False(compiles);
        Assert.False(correct);
    }
}

// --- Scorer with mock runner ---

public class ScorerTests
{
    [Fact]
    public async Task RunAsync_AllPass_Returns6Score()
    {
        var mock = new MockRunner(
            chat: new GenerateResponse(true, "A REST API is an interface that lets software talk over HTTP using standard methods like GET and POST. It is stateless and resource-oriented.", 200),
            code: new GenerateResponse(true, "public static int SumEvens(System.Collections.Generic.IEnumerable<int> nums) { int s = 0; foreach (var n in nums) if (n % 2 == 0) s += n; return s; }", 300),
            tool: new ChatResponse(true, null, new ToolCall("get_current_time", new Dictionary<string, object?> { ["timezone"] = "Asia/Tokyo" }), 250),
            instruction: new GenerateResponse(true, "Three simple words", 150)
        );

        var scorer = new Scorer(mock);
        var result = await scorer.RunAsync("test-model");

        Assert.True(result.ChatOk);
        Assert.True(result.CodeCompiles);
        Assert.True(result.CodeCorrect);
        Assert.True(result.ToolSupported);
        Assert.True(result.ToolCallValid);
        Assert.True(result.InstructionFollowed);
        Assert.Equal(6, result.TotalScore);
    }

    [Fact]
    public async Task RunAsync_ToolRejected_ToolScoresZero()
    {
        var mock = new MockRunner(
            chat: new GenerateResponse(true, "A REST API allows communication between systems over HTTP in a stateless manner.", 200),
            code: new GenerateResponse(true, "public static int SumEvens(System.Collections.Generic.IEnumerable<int> nums) => 0;", 200),
            tool: new ChatResponse(false, null, null, 50, WasRejected: true),
            instruction: new GenerateResponse(true, "Three simple words", 100)
        );

        var scorer = new Scorer(mock);
        var result = await scorer.RunAsync("test-model");

        Assert.False(result.ToolSupported);
        Assert.False(result.ToolCallValid);
    }

    [Fact]
    public async Task RunAsync_InstructionTooManyWords_MarkedFailed()
    {
        var mock = new MockRunner(
            chat: new GenerateResponse(true, "A REST API is a web service interface.", 200),
            code: new GenerateResponse(true, "public static int SumEvens(System.Collections.Generic.IEnumerable<int> nums) => 0;", 200),
            tool: new ChatResponse(false, null, null, 50, WasRejected: true),
            instruction: new GenerateResponse(true, "Here are three words for you plus extra ones", 100)
        );

        var scorer = new Scorer(mock);
        var result = await scorer.RunAsync("test-model");

        Assert.False(result.InstructionFollowed);
    }
}

// --- ConsoleReporter diff detection ---

public class ConsoleReporterTests
{
    [Fact]
    public void PrintTable_DoesNotThrow_WithNoPriorResults()
    {
        var results = new List<ModelResult>
        {
            new() { Model = "test", ChatOk = true, CodeCompiles = true, CodeCorrect = true,
                    ToolSupported = true, ToolCallValid = true, InstructionFollowed = true }
        };
        var prior = new Dictionary<string, ModelResult?> { ["test"] = null };

        var ex = Record.Exception(() => ConsoleReporter.PrintTable(results, prior));
        Assert.Null(ex);
    }

    [Fact]
    public void PrintTable_DoesNotThrow_WithRegression()
    {
        var prev = new ModelResult { Model = "m", ChatOk = true, CodeCompiles = true, CodeCorrect = true,
            ToolSupported = true, ToolCallValid = true, InstructionFollowed = true };
        var cur  = new ModelResult { Model = "m", ChatOk = false };
        var prior = new Dictionary<string, ModelResult?> { ["m"] = prev };

        var ex = Record.Exception(() => ConsoleReporter.PrintTable([cur], prior));
        Assert.Null(ex);
    }
}

// --- Mock runner ---

file class MockRunner(
    GenerateResponse chat,
    GenerateResponse code,
    ChatResponse tool,
    GenerateResponse instruction) : IOllamaRunner
{
    private int _generateCall = 0;

    public Task<GenerateResponse> GenerateAsync(string model, string prompt, bool think = false, int numPredict = 300, CancellationToken ct = default)
    {
        // calls: 0=chat, 1=code, 2=instruction
        return _generateCall++ switch
        {
            0 => Task.FromResult(chat),
            1 => Task.FromResult(code),
            _ => Task.FromResult(instruction)
        };
    }

    public Task<ChatResponse> ChatAsync(string model, string prompt, IReadOnlyList<Tool> tools, bool think = false, CancellationToken ct = default)
        => Task.FromResult(tool);

    public Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<string>>(["test-model"]);

    public Task UnloadAsync(string model, CancellationToken ct = default)
        => Task.CompletedTask;
}
