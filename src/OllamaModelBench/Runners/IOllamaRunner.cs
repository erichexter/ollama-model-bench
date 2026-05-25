namespace OllamaModelBench.Runners;

public interface IOllamaRunner
{
    Task<GenerateResponse> GenerateAsync(string model, string prompt, bool think = false, int numPredict = 300, CancellationToken ct = default);
    Task<ChatResponse> ChatAsync(string model, string prompt, IReadOnlyList<Tool> tools, bool think = false, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken ct = default);
    Task UnloadAsync(string model, CancellationToken ct = default);
}

public record GenerateResponse(bool Ok, string Text, int ElapsedMs, string? Error = null);
public record ChatResponse(bool Ok, string? TextContent, ToolCall? ToolCall, int ElapsedMs, bool WasRejected = false, string? Error = null);
public record ToolCall(string FunctionName, Dictionary<string, object?> Arguments);
public record Tool(string Name, string Description, ToolParameter Parameters);
public record ToolParameter(string Type, Dictionary<string, PropertyDef> Properties, string[] Required);
public record PropertyDef(string Type, string Description);
