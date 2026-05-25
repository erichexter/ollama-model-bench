using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using System.Text.RegularExpressions;

namespace OllamaModelBench.Runners;

public static partial class RoslynEvaluator
{
    [GeneratedRegex(@"```(?:csharp|cs)?\s*(.*?)```", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex CodeBlockRegex();

    public static string ExtractCode(string response)
    {
        var m = CodeBlockRegex().Match(response);
        return m.Success ? m.Groups[1].Value.Trim() : response.Trim();
    }

    public static async Task<(bool Compiles, bool Correct)> EvaluateSumEvensAsync(string response)
    {
        var code = ExtractCode(response);
        // Wrap bare method in a class so Roslyn can compile it
        var wrapped = $$"""
            using System.Collections.Generic;
            using System.Linq;

            public static class Gen
            {
                {{code}}

                public static int Run() => SumEvens(new[] { 1, 2, 3, 4, 5 });
            }

            Gen.Run()
            """;

        try
        {
            var opts = ScriptOptions.Default
                .WithReferences(typeof(Enumerable).Assembly)
                .WithImports("System", "System.Collections.Generic", "System.Linq");

            var result = await CSharpScript.EvaluateAsync<int>(wrapped, opts);
            return (true, result == 6);
        }
        catch (CompilationErrorException)
        {
            return (false, false);
        }
        catch
        {
            return (true, false);
        }
    }
}
