namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Definition of an agentic coding task. The harness drops the model into a fresh
/// workdir prepared by Setup, hands it Prompt, and grades based on whether VerifyCmd
/// exits 0 against the model-written files.
/// </summary>
public record AgenticTask(
    string Id,                 // stable id, used in result keys
    string Name,               // human label
    AgenticTier Tier,          // A=polyglot, B=build-from-scratch, C=multi-file refactor
    string Prompt,             // what the model is asked to do
    string VerifyCmd,          // shell command run in workdir; exit 0 = pass
    Func<string, Task>? Setup = null,  // optional async setup (writes seed files into workdir)
    int MaxIterations = 5      // cap on aider iterations
);

public enum AgenticTier { A, B, C }

public record AgenticResult
{
    public string Model { get; init; } = "";
    public string TaskId { get; init; } = "";
    public AgenticTier Tier { get; init; }
    public DateTime RunAt { get; init; } = DateTime.UtcNow;

    public string? EditFormat { get; init; }   // override forced via --edit-format, null = settings/default
    public bool VerifyPassed { get; init; }
    public int  IterationsUsed { get; init; }
    public bool NoCompileErrors { get; init; }
    public bool EditFormatClean { get; init; }
    public int  WallTimeMs { get; init; }
    public int  TokensConsumed { get; init; }   // -1 if unknown
    public int  PeakTokensSent { get; init; }   // largest aider prompt; how close to ctx ceiling
    public int  PeakTokensReceived { get; init; }
    public int  PromptTurns { get; init; }      // number of model API calls during the run
    public int  MaxContextWindow { get; init; } // model's hard ceiling
    public string? StdoutTail { get; init; }    // last ~2KB for forensics
    public string? FailureReason { get; init; }

    public double ContextUtilization =>
        MaxContextWindow > 0 ? (double)PeakTokensSent / MaxContextWindow : 0.0;

    public int Score
    {
        get
        {
            int s = 0;
            if (VerifyPassed)    s += 60;
            if (VerifyPassed && IterationsUsed <= 2) s += 20;
            if (NoCompileErrors) s += 10;
            if (EditFormatClean) s += 10;
            return s;
        }
    }
}
