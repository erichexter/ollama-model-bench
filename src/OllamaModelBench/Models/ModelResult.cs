using System.Text.Json.Serialization;

namespace OllamaModelBench.Models;

public record ModelResult
{
    public string Model { get; init; } = "";
    public string Engine { get; init; } = "ollama";  // ollama | llamacpp | tabby
    public DateTime RunAt { get; init; } = DateTime.UtcNow;

    // Chat
    public bool ChatOk { get; init; }
    public int LatencyChatMs { get; init; }

    // Code gen
    public bool CodeCompiles { get; init; }
    public bool CodeCorrect { get; init; }
    public int LatencyCodeMs { get; init; }

    // Tool calling
    public bool ToolSupported { get; init; }
    public bool ToolCallValid { get; init; }
    public int LatencyToolMs { get; init; }

    // Instruction following
    public bool InstructionFollowed { get; init; }
    public int LatencyInstructionMs { get; init; }

    // Hello World app + tests (full compile + run)
    public bool HelloAppCompiles { get; init; }
    public bool HelloAppOutputCorrect { get; init; }
    public bool HelloTestCompiles { get; init; }
    public bool HelloTestsPassed { get; init; }
    public int LatencyHelloMs { get; init; }

    // Reasoning (math word problem — exact numeric answer)
    public bool ReasoningCorrect { get; init; }
    public int LatencyReasoningMs { get; init; }

    // Structured output (JSON array)
    public bool JsonOutputValid { get; init; }
    public int LatencyJsonMs { get; init; }

    // Sequence instruction (output 1-5 one per line, nothing else)
    public bool SequenceCorrect { get; init; }
    public int LatencySequenceMs { get; init; }

    // Think-mode metadata (not scored)
    public bool ThinkRequired { get; init; }

    [JsonIgnore]
    public int TotalScore =>
        (ChatOk ? 1 : 0) +
        (CodeCompiles ? 1 : 0) +
        (CodeCorrect ? 1 : 0) +
        (ToolSupported ? 1 : 0) +
        (ToolCallValid ? 1 : 0) +
        (InstructionFollowed ? 1 : 0) +
        (ReasoningCorrect ? 1 : 0) +
        (JsonOutputValid ? 1 : 0) +
        (SequenceCorrect ? 1 : 0) +
        (HelloAppCompiles ? 1 : 0) +
        (HelloAppOutputCorrect ? 1 : 0) +
        (HelloTestCompiles ? 1 : 0) +
        (HelloTestsPassed ? 1 : 0);
}
