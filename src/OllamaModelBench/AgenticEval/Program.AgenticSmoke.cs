// Run with: dotnet run -- --agentic-smoke <model>
// Standalone entrypoint for ad-hoc smoke tests; not used by the main bench yet.

using OllamaModelBench.AgenticEval;

namespace OllamaModelBench.AgenticEval;

public static class AgenticSmoke
{
    public static async Task<int> RunAsync(string model)
    {
        Console.WriteLine($"Agentic smoke test — model={model}");

        var task = new AgenticTask(
            Id:        "smoke-hello-py",
            Name:      "Python smoke (return 'hello')",
            Tier:      AgenticTier.B,
            Setup:     async (workdir) =>
            {
                await File.WriteAllTextAsync(Path.Combine(workdir, "greet.py"),
                    "def greet():\n    pass\n");
                await File.WriteAllTextAsync(Path.Combine(workdir, "test_greet.py"),
                    "from greet import greet\n\n" +
                    "def test_returns_hello():\n" +
                    "    assert greet() == 'hello'\n");
            },
            Prompt:    "Edit greet.py so greet() returns the string 'hello'. Do not modify test_greet.py.",
            VerifyCmd: "python -m pytest -q",
            MaxIterations: 2
        );

        var runner = new AiderRunner(taskTimeoutSec: 300);
        var result = await runner.RunAsync(model, task);

        Console.WriteLine();
        Console.WriteLine($"  verify_passed:    {result.VerifyPassed}");
        Console.WriteLine($"  score:            {result.Score}/100");
        Console.WriteLine($"  iterations:       {result.IterationsUsed}");
        Console.WriteLine($"  no_compile_err:   {result.NoCompileErrors}");
        Console.WriteLine($"  edit_format_ok:   {result.EditFormatClean}");
        Console.WriteLine($"  wall_time:        {result.WallTimeMs}ms");
        if (result.FailureReason is not null)
            Console.WriteLine($"  failure:          {result.FailureReason}");
        Console.WriteLine();
        Console.WriteLine("--- stdout tail ---");
        Console.WriteLine(result.StdoutTail);
        return result.VerifyPassed ? 0 : 1;
    }
}
