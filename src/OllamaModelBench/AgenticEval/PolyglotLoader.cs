namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Loads tasks from the aider polyglot benchmark repo
/// (https://github.com/Aider-AI/polyglot-benchmark). Each exercise becomes an AgenticTask:
///   - stub file is seeded into workdir
///   - instructions.md becomes the prompt (with explicit "do not edit the test file" guard)
///   - verify_cmd runs the language-specific test runner
/// </summary>
public static class PolyglotLoader
{
    public record LanguageProfile(string Language, string StubGlob, string TestGlob, string VerifyCmd);

    private static readonly Dictionary<string, LanguageProfile> Profiles = new()
    {
        ["python"]     = new("python",     "*.py",  "*_test.py",     "python -m pytest -q"),
        ["javascript"] = new("javascript", "*.js",  "*.spec.js",     "npm test --silent"),
        ["go"]         = new("go",         "*.go",  "*_test.go",     "go test ./..."),
        ["rust"]       = new("rust",       "*.rs",  "tests/*.rs",    "cargo test --quiet"),
    };

    public static List<AgenticTask> Load(string repoPath, string language, int max)
    {
        if (!Profiles.TryGetValue(language, out var profile))
            throw new ArgumentException($"Unsupported language: {language}");

        var practiceDir = Path.Combine(repoPath, language, "exercises", "practice");
        if (!Directory.Exists(practiceDir))
            throw new DirectoryNotFoundException($"Polyglot practice dir not found: {practiceDir}");

        var exercises = Directory.GetDirectories(practiceDir)
            .OrderBy(d => d)
            .Take(max)
            .ToList();

        var tasks = new List<AgenticTask>(exercises.Count);
        foreach (var exDir in exercises)
        {
            var name = Path.GetFileName(exDir);
            var instructionsPath = Path.Combine(exDir, ".docs", "instructions.md");
            if (!File.Exists(instructionsPath)) continue;

            var instructions = File.ReadAllText(instructionsPath);

            // Find stub files (not test files, not in .meta/.docs)
            var stubFiles = Directory.GetFiles(exDir, profile.StubGlob, SearchOption.TopDirectoryOnly)
                .Where(f => !IsTestFile(f, profile.TestGlob))
                .ToList();
            var testFiles = Directory.GetFiles(exDir, profile.TestGlob, SearchOption.AllDirectories)
                .Where(f => !f.Contains(".meta") && !f.Contains(".docs"))
                .ToList();

            if (stubFiles.Count == 0 || testFiles.Count == 0) continue;

            tasks.Add(new AgenticTask(
                Id:        $"polyglot-{profile.Language}-{name}",
                Name:      $"{profile.Language}/{name}",
                Tier:      AgenticTier.A,
                Prompt:    BuildPrompt(instructions, stubFiles, testFiles, exDir),
                VerifyCmd: profile.VerifyCmd,
                Setup:     async (workdir) =>
                {
                    // Copy all stub+test files (preserving relative paths)
                    foreach (var src in stubFiles.Concat(testFiles))
                    {
                        var rel = Path.GetRelativePath(exDir, src);
                        var dst = Path.Combine(workdir, rel);
                        var dstDir = Path.GetDirectoryName(dst);
                        if (dstDir is not null) Directory.CreateDirectory(dstDir);
                        File.Copy(src, dst, overwrite: true);
                    }
                    await Task.CompletedTask;
                },
                MaxIterations: 3
            ));
        }

        return tasks;
    }

    private static bool IsTestFile(string path, string testGlob)
    {
        var fname = Path.GetFileName(path);
        // Translate simple globs to a contains check
        var marker = testGlob.Replace("*", "");
        return fname.Contains(marker, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildPrompt(string instructions, List<string> stubs, List<string> tests, string baseDir)
    {
        var stubList = string.Join(", ", stubs.Select(s => Path.GetFileName(s)));
        var testList = string.Join(", ", tests.Select(t => Path.GetRelativePath(baseDir, t)));
        return $"""
                # Task

                {instructions}

                ## Rules
                - Edit only the stub file(s): {stubList}
                - DO NOT modify the test file(s): {testList}
                - The grading command is run after you finish. Make the tests pass.
                """;
    }
}
