namespace OllamaModelBench.AgenticEval;

/// <summary>
/// Built-in agentic eval tasks. Tier-A polyglot tasks are loaded externally from
/// the aider/polyglot-benchmark repo (see PolyglotLoader). These are Tier-B and Tier-C.
/// </summary>
public static class TaskLibrary
{
    /// <summary>
    /// Tier-Sweet: Single-file Python task in the "sweet spot" (1-2 files, ~80-120 LOC,
    /// 3-5 iterations). Per 2026 failure-mode research, this is the band where 14B-30B
    /// local models differentiate cleanly without context-rot confounds.
    /// </summary>
    public static AgenticTask FizzBuzzPlusTaskSweet() => new(
        Id:        "fizzbuzz-plus",
        Name:      "FizzBuzz variant with tests (Python, sweet-spot)",
        Tier:      AgenticTier.B,
        Setup:     async (workdir) =>
        {
            await File.WriteAllTextAsync(Path.Combine(workdir, "fizzbuzz_plus.py"),
                """
                def fizzbuzz_plus(n: int) -> list[str]:
                    # implement per the spec in the prompt
                    pass
                """);

            await File.WriteAllTextAsync(Path.Combine(workdir, "test_fizzbuzz_plus.py"),
                """
                from fizzbuzz_plus import fizzbuzz_plus

                def test_one():
                    # 1 is not prime, not fizz, not buzz
                    assert fizzbuzz_plus(1) == ["1"]

                def test_two_is_bang():
                    # 2 is prime
                    assert fizzbuzz_plus(2) == ["1", "Bang"]

                def test_three_is_fizz_and_bang():
                    # 3 is Fizz AND prime
                    assert fizzbuzz_plus(3)[2] == "Fizz/Bang"

                def test_four_is_plain():
                    # 4 is not prime, not fizz, not buzz
                    assert fizzbuzz_plus(4)[3] == "4"

                def test_five_is_buzz_and_bang():
                    # 5 is Buzz AND prime
                    assert fizzbuzz_plus(5)[4] == "Buzz/Bang"

                def test_seven_is_bang():
                    # 7 is prime
                    assert fizzbuzz_plus(7)[6] == "Bang"

                def test_fifteen_is_fizzbuzz_no_bang():
                    # 15 is divisible by 15 -> FizzBuzz wins; 15 is not prime anyway
                    assert fizzbuzz_plus(15)[14] == "FizzBuzz"

                def test_length():
                    assert len(fizzbuzz_plus(20)) == 20
                """);
        },
        Prompt:    """
                   Implement the `fizzbuzz_plus(n: int) -> list[str]` function in fizzbuzz_plus.py.

                   For each integer i from 1 to n inclusive, produce a list entry:
                     - "FizzBuzz" if i is divisible by 15
                     - "Fizz"     if i is divisible by 3 (but not 5)
                     - "Buzz"     if i is divisible by 5 (but not 3)
                     - "Bang"     if i is prime AND i > 1

                   If i matches multiple rules (e.g. 3 is both Fizz and Bang), join with "/" in this order: Fizz, Buzz, Bang.
                   Examples:
                     - 1 -> "1"  (not prime, not fizz, not buzz)
                     - 2 -> "Bang"  (prime)
                     - 3 -> "Fizz/Bang"  (Fizz AND prime)
                     - 4 -> "4"
                     - 5 -> "Buzz/Bang"  (Buzz AND prime)
                     - 15 -> "FizzBuzz"  (FizzBuzz wins; 15 isn't prime anyway)
                   If nothing else matches, the entry is the number as a string.

                   Then run `python -m pytest -q` and fix any failures. Do not modify test_fizzbuzz_plus.py.
                   """,
        VerifyCmd: "python -m pytest -q",
        MaxIterations: 5
    );

    /// <summary>
    /// Tier-Stretch (was Tier-B): Build a .NET console app from scratch with passing xUnit tests.
    /// Per failure-mode research this is "Stretch" tier — expect ~1-in-6 local-model pass rate.
    /// Useful for confirming top candidates, not for routine ordering.
    /// </summary>
    public static AgenticTask CsvParserTaskB() => new(
        Id:        "csv-parser",
        Name:      "CSV top-3 parser with xUnit tests",
        Tier:      AgenticTier.B,
        Prompt:    """
                   Build a .NET 10 solution in this directory with two projects:

                   1. `CsvTop3` — console app that:
                      - Accepts a single CLI arg: path to a CSV file
                      - Each CSV row has format `Name,Score` (Score is an integer)
                      - Header row `Name,Score` is present and must be skipped
                      - Prints the top 3 rows by Score (highest first) as `Name: Score` lines, one per line
                      - On a tie, sort tied entries alphabetically by Name
                      - On malformed rows (non-integer score, wrong column count), skip the row silently
                      - On empty file (or only-header), print nothing and exit 0

                   2. `CsvTop3.Tests` — xUnit test project that references CsvTop3 and verifies:
                      - Happy path: 5+ rows, prints top 3 in correct order
                      - Empty file: no output
                      - Header only: no output
                      - Malformed row: skipped, valid rows still ranked
                      - Tie on score: alphabetical name order

                   Make sure `dotnet test` passes from the directory root.
                   Use net10.0 target framework. Use the new-style top-level statements if you like.
                   """,
        VerifyCmd: "dotnet test --nologo --verbosity quiet",
        MaxIterations: 5
    );

    /// <summary>
    /// Tier-Stretch scaffolded: same CSV task but project structure, csproj files, and
    /// NuGet packages are pre-created. Model only implements one static method + 5 test bodies.
    /// Tests whether scaffold alone unlocks models that fail the from-scratch version.
    /// </summary>
    public static AgenticTask CsvParserScaffolded() => new(
        Id:        "csv-parser-scaffolded",
        Name:      "CSV top-3 parser — pre-scaffolded (logic + tests only)",
        Tier:      AgenticTier.B,
        Setup:     async (workdir) =>
        {
            var app   = Path.Combine(workdir, "CsvTop3");
            var tests = Path.Combine(workdir, "CsvTop3.Tests");
            Directory.CreateDirectory(app);
            Directory.CreateDirectory(tests);

            await File.WriteAllTextAsync(Path.Combine(app, "CsvTop3.csproj"),
                """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net10.0</TargetFramework>
                    <Nullable>enable</Nullable>
                    <ImplicitUsings>enable</ImplicitUsings>
                  </PropertyGroup>
                </Project>
                """);

            await File.WriteAllTextAsync(Path.Combine(app, "Program.cs"),
                """
                using CsvTop3;
                if (args.Length == 0) return;
                foreach (var row in CsvProcessor.GetTopN(args[0], 3))
                    Console.WriteLine($"{row.Name}: {row.Score}");
                """);

            await File.WriteAllTextAsync(Path.Combine(app, "CsvProcessor.cs"),
                """
                namespace CsvTop3;

                public static class CsvProcessor
                {
                    // TODO: implement
                    // Parse CSV with header row "Name,Score"; return top N by Score desc.
                    // On score tie, sort alphabetically by Name.
                    // Skip malformed rows (wrong column count or non-integer score) silently.
                    public static IEnumerable<(string Name, int Score)> GetTopN(string path, int n)
                    {
                        throw new NotImplementedException();
                    }
                }
                """);

            await File.WriteAllTextAsync(Path.Combine(tests, "CsvTop3.Tests.csproj"),
                """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <Nullable>enable</Nullable>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <IsPackable>false</IsPackable>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
                    <PackageReference Include="xunit" Version="2.9.3" />
                    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2">
                      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
                      <PrivateAssets>all</PrivateAssets>
                    </PackageReference>
                  </ItemGroup>
                  <ItemGroup>
                    <ProjectReference Include="..\CsvTop3\CsvTop3.csproj" />
                  </ItemGroup>
                </Project>
                """);

            await File.WriteAllTextAsync(Path.Combine(tests, "CsvProcessorTests.cs"),
                """
                using CsvTop3;
                using Xunit;

                namespace CsvTop3.Tests;

                public class CsvProcessorTests
                {
                    private static string WriteCsv(string content)
                    {
                        var path = Path.GetTempFileName();
                        File.WriteAllText(path, content);
                        return path;
                    }

                    // TODO: fill in each test body using WriteCsv() to create temp files
                    [Fact] public void HappyPath_Top3InOrder() { }
                    [Fact] public void EmptyFile_NoOutput() { }
                    [Fact] public void HeaderOnly_NoOutput() { }
                    [Fact] public void MalformedRow_Skipped() { }
                    [Fact] public void TieOnScore_AlphabeticalByName() { }
                }
                """);

            // Pre-restore NuGet so the model doesn't hit a cold package cache
            var psi = new System.Diagnostics.ProcessStartInfo("dotnet", $"restore \"{tests}\"")
            {
                WorkingDirectory = workdir,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute = false,
            };
            using var proc = System.Diagnostics.Process.Start(psi)!;
            await proc.WaitForExitAsync();
        },
        Prompt:    """
                   The project is already scaffolded — do NOT create new projects or modify .csproj files.

                   Structure:
                     CsvTop3/Program.cs          — entry point (DO NOT modify)
                     CsvTop3/CsvProcessor.cs     — implement GetTopN() here
                     CsvTop3.Tests/CsvProcessorTests.cs — fill in the [Fact] test bodies here

                   Task:
                   1. Implement CsvProcessor.GetTopN(string path, int n) in CsvTop3/CsvProcessor.cs
                      - Reads a CSV file with header row "Name,Score"
                      - Returns the top N rows by Score descending
                      - On score tie, sort alphabetically by Name
                      - Skip malformed rows (wrong column count or non-integer score) silently
                      - On empty or header-only file, return empty

                   2. Fill in each [Fact] test body in CsvTop3.Tests/CsvProcessorTests.cs
                      - Use the WriteCsv() helper already there to create temp CSV files
                      - Each test must Assert something meaningful — empty test bodies will fail

                   Then run `dotnet test CsvTop3.Tests --nologo --verbosity quiet` and fix failures.
                   """,
        VerifyCmd: "dotnet test CsvTop3.Tests --nologo --verbosity quiet",
        MaxIterations: 5
    );

    /// <summary>
    /// Tier-Stretch for pi harness: action-first prompt, directs model to use bash + dotnet CLI
    /// immediately. Tighter than the aider prompt — pi has bash so model can scaffold itself.
    /// </summary>
    public static AgenticTask CsvParserPi() => new(
        Id:        "csv-parser-pi",
        Name:      "CSV top-3 parser — pi harness (bash + dotnet CLI)",
        Tier:      AgenticTier.B,
        Prompt:    """
                   AUTONOMOUS AGENT MODE. Do not output conversational text. Call tools continuously until all tests pass.

                   Step 1 — call bash NOW with all scaffold commands in one shot:
                     dotnet new sln -n CsvSolution
                     dotnet new console -n CsvTop3 --framework net10.0
                     dotnet new xunit -n CsvTop3.Tests --framework net10.0
                     dotnet sln CsvSolution.sln add CsvTop3/CsvTop3.csproj CsvTop3.Tests/CsvTop3.Tests.csproj
                     dotnet add CsvTop3.Tests/CsvTop3.Tests.csproj reference CsvTop3/CsvTop3.csproj

                   Step 2 — write CsvTop3/Program.cs:
                     - Accepts one CLI arg: path to a CSV file with header row "Name,Score"
                     - Prints top 3 rows by Score descending as "Name: Score"
                     - On tie, sort alphabetically by Name
                     - Skip malformed rows silently; empty/header-only prints nothing

                   Step 3 — write CsvTop3.Tests/UnitTest1.cs with xUnit [Fact] tests covering:
                     happy path, empty file, header-only, malformed row, score tie

                   Step 4 — call bash: dotnet test CsvSolution.sln --nologo --verbosity quiet
                     If it fails: use edit or write to fix the code, then call bash with dotnet test again.
                     Repeat until dotnet test exits 0. Do not stop before that.
                   """,
        VerifyCmd: "dotnet test CsvSolution.sln --nologo --verbosity quiet",
        MaxIterations: 5
    );

    /// <summary>
    /// Tier-Stretch planned: same CSV task, no scaffold, but prompt instructs the model to
    /// (1) write a step-by-step plan first, (2) use dotnet CLI to scaffold structure,
    /// (3) then implement. Tests whether plan+CLI beats hand-writing csproj XML.
    /// </summary>
    public static AgenticTask CsvParserPlanned() => new(
        Id:        "csv-parser-planned",
        Name:      "CSV top-3 parser — plan-then-execute with dotnet CLI",
        Tier:      AgenticTier.B,
        Prompt:    """
                   Before writing any code, output a numbered plan listing every step:
                   which dotnet commands you'll run, which files you'll create, and what each does.
                   Then execute the plan exactly.

                   Rules:
                   - Use `dotnet new` CLI commands to scaffold the project — do NOT hand-write .csproj XML.
                   - Scaffold first, implement second. Do not mix them.
                   - Run `dotnet restore` after adding any package references.

                   Build a .NET 10 solution with two projects:

                   1. CsvTop3 — console app that:
                      - Accepts a single CLI arg: path to a CSV file
                      - Each row has format Name,Score (Score is an integer); header row must be skipped
                      - Prints the top 3 rows by Score (highest first) as "Name: Score", one per line
                      - On score tie, sort alphabetically by Name
                      - Skip malformed rows (wrong column count, non-integer score) silently
                      - On empty or header-only file, print nothing and exit 0

                   2. CsvTop3.Tests — xUnit test project referencing CsvTop3 that verifies:
                      - Happy path: 5+ rows, top 3 in correct order
                      - Empty file: no output
                      - Header only: no output
                      - Malformed row: skipped, valid rows still ranked
                      - Tie on score: alphabetical by Name

                   Make `dotnet test` pass from the directory root.
                   Use net10.0 target framework.
                   """,
        VerifyCmd: "dotnet test --nologo --verbosity quiet",
        MaxIterations: 5
    );

    /// <summary>
    /// Sweet-spot Python: convert a Markdown subset (headers, bold, italic, code, links) to HTML.
    /// Tests string parsing and regex without .NET scaffold overhead.
    /// </summary>
    public static AgenticTask MarkdownToHtmlTask() => new(
        Id:        "markdown-to-html",
        Name:      "Markdown subset to HTML converter (Python)",
        Tier:      AgenticTier.B,
        Setup:     async (workdir) =>
        {
            await File.WriteAllTextAsync(Path.Combine(workdir, "md_to_html.py"),
                """
                def markdown_to_html(text: str) -> str:
                    # implement per the spec in the prompt
                    pass
                """);

            await File.WriteAllTextAsync(Path.Combine(workdir, "test_md_to_html.py"),
                """
                from md_to_html import markdown_to_html

                def test_h1():
                    assert markdown_to_html("# Hello") == "<h1>Hello</h1>"

                def test_h2():
                    assert markdown_to_html("## World") == "<h2>World</h2>"

                def test_h3():
                    assert markdown_to_html("### Sub") == "<h3>Sub</h3>"

                def test_bold():
                    assert markdown_to_html("**bold**") == "<strong>bold</strong>"

                def test_italic():
                    assert markdown_to_html("*italic*") == "<em>italic</em>"

                def test_inline_code():
                    assert markdown_to_html("`code`") == "<code>code</code>"

                def test_link():
                    assert markdown_to_html("[click](http://example.com)") == '<a href="http://example.com">click</a>'

                def test_plain_text_unchanged():
                    assert markdown_to_html("just text") == "just text"

                def test_bold_in_sentence():
                    result = markdown_to_html("Hello **world** today")
                    assert "<strong>world</strong>" in result

                def test_multiple_inline():
                    result = markdown_to_html("Use `code` and **bold** here")
                    assert "<code>code</code>" in result
                    assert "<strong>bold</strong>" in result
                """);
        },
        Prompt:    """
                   Implement `markdown_to_html(text: str) -> str` in md_to_html.py.

                   Process a single line of Markdown text and return the HTML equivalent.
                   Supported transformations (process all that apply per line):
                     - Lines starting with `# `, `## `, `### ` → `<h1>`, `<h2>`, `<h3>` (strip the leading #s)
                     - `**text**` → `<strong>text</strong>`
                     - `*text*` → `<em>text</em>` (but NOT if wrapped in **)
                     - `` `text` `` → `<code>text</code>`
                     - `[label](url)` → `<a href="url">label</a>`
                     - Any text not matching a pattern is returned unchanged

                   Then run `python -m pytest -q` and fix any failures. Do not modify test_md_to_html.py.
                   """,
        VerifyCmd: "python -m pytest -q",
        MaxIterations: 5
    );

    /// <summary>
    /// Sweet-spot Python: validate a dict against a simple schema (required, type, enum).
    /// Tests recursive logic and error accumulation.
    /// </summary>
    public static AgenticTask JsonValidatorTask() => new(
        Id:        "json-validator",
        Name:      "JSON object schema validator (Python)",
        Tier:      AgenticTier.B,
        Setup:     async (workdir) =>
        {
            await File.WriteAllTextAsync(Path.Combine(workdir, "json_validator.py"),
                """
                def validate(data: dict, schema: dict) -> list[str]:
                    # implement per the spec in the prompt
                    # returns [] if valid, or a list of error strings
                    pass
                """);

            await File.WriteAllTextAsync(Path.Combine(workdir, "test_json_validator.py"),
                """
                from json_validator import validate

                SCHEMA = {
                    "required": ["name", "age"],
                    "properties": {
                        "name": {"type": "str"},
                        "age":  {"type": "int"},
                        "role": {"type": "str", "enum": ["admin", "user", "guest"]},
                    }
                }

                def test_valid_minimal():
                    assert validate({"name": "Alice", "age": 30}, SCHEMA) == []

                def test_valid_with_optional():
                    assert validate({"name": "Bob", "age": 25, "role": "admin"}, SCHEMA) == []

                def test_missing_required_name():
                    errs = validate({"age": 30}, SCHEMA)
                    assert len(errs) == 1
                    assert "name" in errs[0]

                def test_missing_required_age():
                    errs = validate({"name": "Alice"}, SCHEMA)
                    assert len(errs) == 1
                    assert "age" in errs[0]

                def test_wrong_type_age():
                    errs = validate({"name": "Alice", "age": "thirty"}, SCHEMA)
                    assert len(errs) >= 1
                    assert any("age" in e for e in errs)

                def test_enum_violation():
                    errs = validate({"name": "Alice", "age": 30, "role": "superuser"}, SCHEMA)
                    assert len(errs) >= 1
                    assert any("role" in e for e in errs)

                def test_multiple_errors():
                    errs = validate({"role": "superuser"}, SCHEMA)
                    assert len(errs) >= 2  # missing name, missing age, plus enum

                def test_extra_fields_ok():
                    errs = validate({"name": "Alice", "age": 30, "extra": "ignored"}, SCHEMA)
                    assert errs == []

                def test_empty_data_missing_required():
                    errs = validate({}, SCHEMA)
                    assert len(errs) >= 2
                """);
        },
        Prompt:    """
                   Implement `validate(data: dict, schema: dict) -> list[str]` in json_validator.py.

                   Schema format:
                     {
                       "required": ["field1", ...],          # fields that must be present
                       "properties": {
                         "field": {"type": "str"},            # type check (str, int, float, bool)
                         "field": {"type": "str", "enum": ["a","b"]},  # allowed values
                       }
                     }

                   Rules:
                   - Return [] for a valid object.
                   - Return a list of human-readable error strings (one per violation).
                   - Check all required fields are present.
                   - For each property present in data that is also in schema.properties, check its type.
                   - If the property has an "enum" key, check the value is one of the allowed values.
                   - Extra fields not listed in schema.properties are allowed (no error).
                   - Collect ALL errors; do not stop at the first one.

                   Then run `python -m pytest -q` and fix any failures. Do not modify test_json_validator.py.
                   """,
        VerifyCmd: "python -m pytest -q",
        MaxIterations: 5
    );

    /// <summary>
    /// Sweet-spot Python: top-N word frequency counter, case-insensitive, punctuation stripped.
    /// Tests data structures and sort stability.
    /// </summary>
    public static AgenticTask WordFreqTask() => new(
        Id:        "word-freq",
        Name:      "Top-N word frequency counter (Python)",
        Tier:      AgenticTier.B,
        Setup:     async (workdir) =>
        {
            await File.WriteAllTextAsync(Path.Combine(workdir, "word_freq.py"),
                """
                def top_words(text: str, n: int) -> list[tuple[str, int]]:
                    # implement per the spec in the prompt
                    pass
                """);

            await File.WriteAllTextAsync(Path.Combine(workdir, "test_word_freq.py"),
                """
                from word_freq import top_words

                def test_simple_top1():
                    result = top_words("the cat sat on the mat the", 1)
                    assert result == [("the", 3)]

                def test_top2_ordered_by_count():
                    result = top_words("a a a b b c", 2)
                    assert result[0] == ("a", 3)
                    assert result[1] == ("b", 2)

                def test_case_insensitive():
                    result = top_words("Hello hello HELLO world", 1)
                    assert result == [("hello", 3)]

                def test_punctuation_stripped():
                    result = top_words("hello, hello. hello! world.", 1)
                    assert result == [("hello", 3)]

                def test_tie_broken_alphabetically():
                    result = top_words("zebra apple banana zebra apple banana", 3)
                    words = [w for w, _ in result]
                    assert words == sorted(words)  # all tied at 2, must be alphabetical

                def test_n_larger_than_unique_returns_all():
                    result = top_words("one two three", 10)
                    assert len(result) == 3

                def test_empty_string():
                    assert top_words("", 5) == []

                def test_returns_tuples_of_word_count():
                    result = top_words("hi hi hi", 1)
                    word, count = result[0]
                    assert word == "hi"
                    assert count == 3
                """);
        },
        Prompt:    """
                   Implement `top_words(text: str, n: int) -> list[tuple[str, int]]` in word_freq.py.

                   Rules:
                   - Split text into words by whitespace.
                   - Strip leading/trailing punctuation from each word (commas, periods, exclamation marks, question marks, etc.).
                   - Count word frequencies case-insensitively (convert to lowercase).
                   - Return the top-N (word, count) tuples sorted by count descending.
                   - On a count tie, sort alphabetically by word.
                   - If text is empty or has no words after stripping, return [].
                   - If n is larger than the number of unique words, return all of them.

                   Then run `python -m pytest -q` and fix any failures. Do not modify test_word_freq.py.
                   """,
        VerifyCmd: "python -m pytest -q",
        MaxIterations: 5
    );

    /// <summary>
    /// Tier-C: Multi-file refactor. Assumes a working Tier-B solution exists.
    /// Most local models fail this.
    /// </summary>
    public static AgenticTask RefactorTaskC() => new(
        Id:        "refactor-parser-di",
        Name:      "Refactor parser into class with DI",
        Tier:      AgenticTier.C,
        Setup:     async (workdir) =>
        {
            // Seed: a minimal working CsvTop3 solution that the model must refactor
            // (in practice this would come from a fixture; inline for now)
            var program = """
                          using System.Globalization;

                          if (args.Length == 0) return 1;
                          var path = args[0];
                          if (!File.Exists(path)) return 1;

                          var rows = new List<(string Name, int Score)>();
                          foreach (var line in (await File.ReadAllLinesAsync(path)).Skip(1))
                          {
                              var parts = line.Split(',');
                              if (parts.Length != 2) continue;
                              if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var score)) continue;
                              rows.Add((parts[0], score));
                          }
                          foreach (var r in rows.OrderByDescending(r => r.Score).ThenBy(r => r.Name).Take(3))
                              Console.WriteLine($"{r.Name}: {r.Score}");
                          return 0;
                          """;

            var csproj = """
                         <Project Sdk="Microsoft.NET.Sdk">
                           <PropertyGroup>
                             <OutputType>Exe</OutputType>
                             <TargetFramework>net10.0</TargetFramework>
                             <Nullable>enable</Nullable>
                             <ImplicitUsings>enable</ImplicitUsings>
                           </PropertyGroup>
                         </Project>
                         """;

            await File.WriteAllTextAsync(Path.Combine(workdir, "Program.cs"), program);
            await File.WriteAllTextAsync(Path.Combine(workdir, "CsvTop3.csproj"), csproj);
        },
        Prompt:    """
                   The existing Program.cs contains CSV parsing logic mixed with the entry point.
                   Refactor:
                     1. Extract a `CsvParser` class (in CsvParser.cs) with method `IEnumerable<(string Name, int Score)> Parse(string path)`
                     2. Extract a `TopRanker` class (in TopRanker.cs) with method `IEnumerable<(string Name, int Score)> Top(int n, IEnumerable<(string Name, int Score)> rows)`
                     3. Wire them through `Microsoft.Extensions.DependencyInjection` — register both as singletons, resolve them in Program.cs
                     4. Add the DI nuget package via dotnet add
                     5. Behavior must be unchanged — same CLI args, same output

                   Make sure the project builds with `dotnet build`.
                   """,
        VerifyCmd: "dotnet build --nologo --verbosity quiet",
        MaxIterations: 5
    );
}
