using OllamaModelBench.Models;

namespace OllamaModelBench.Reporting;

public static class ConsoleReporter
{
    private const string Reset  = "\x1b[0m";
    private const string Red    = "\x1b[31m";
    private const string Green  = "\x1b[32m";
    private const string Yellow = "\x1b[33m";
    private const string Cyan   = "\x1b[36m";
    private const string Bold   = "\x1b[1m";

    public static void PrintTable(IReadOnlyList<ModelResult> results, Dictionary<string, ModelResult?> prior)
    {
        Console.WriteLine();
        Console.WriteLine($"{Bold}{"Model",-28} {"Score",6}  {"Chat",4}  {"Code",4}  {"Tool",4}  {"Inst",4}  {"Rsn",3}  {"Json",4}  {"Seq",3}  {"HApp",4}  {"HTst",4}  {"Think",5}  {"ChatMs",6}  {"CodeMs",6}  {"HlloMs",7}{Reset}");
        Console.WriteLine(new string('─', 136));

        foreach (var r in results.OrderByDescending(r => r.TotalScore))
        {
            var p = prior.GetValueOrDefault(r.Model);
            var scoreDiff  = p is null ? 0 : r.TotalScore - p.TotalScore;
            var scoreColor = scoreDiff > 0 ? Green : scoreDiff < 0 ? Red : "";
            var maxScore   = 13;

            var score = $"{scoreColor}{r.TotalScore}/{maxScore}{(scoreDiff != 0 ? $"({scoreDiff:+#;-#})" : "")}{Reset}";
            var chat  = Bool(r.ChatOk, p?.ChatOk);
            var code  = r.CodeCompiles ? (r.CodeCorrect ? $"{Green}pass{Reset}" : $"{Yellow}comp{Reset}") : $"{Red}fail{Reset}";
            var tool  = !r.ToolSupported ? $"{Red}no  {Reset}" : r.ToolCallValid ? $"{Green}ok  {Reset}" : $"{Yellow}text{Reset}";
            var inst  = Bool(r.InstructionFollowed, p?.InstructionFollowed);
            var rsn   = Bool(r.ReasoningCorrect, p?.ReasoningCorrect);
            var json  = Bool(r.JsonOutputValid, p?.JsonOutputValid);
            var seq   = Bool(r.SequenceCorrect, p?.SequenceCorrect);
            var happ  = !r.HelloAppCompiles ? $"{Red}fail{Reset}" : r.HelloAppOutputCorrect ? $"{Green}pass{Reset}" : $"{Yellow}out?{Reset}";
            var htst  = !r.HelloTestCompiles ? $"{Red}fail{Reset}" : r.HelloTestsPassed ? $"{Green}pass{Reset}" : $"{Yellow}err {Reset}";
            var think = r.ThinkRequired ? $"{Yellow}yes{Reset}" : "no ";

            Console.WriteLine(
                $"{Cyan}{r.Model,-28}{Reset} {score,18}  {chat,4}  {code,4}  {tool,4}  {inst,4}  {rsn,3}  {json,4}  {seq,3}  {happ,4}  {htst,4}  {think,5}  {r.LatencyChatMs,6}  {r.LatencyCodeMs,6}  {r.LatencyHelloMs,7}");
        }

        Console.WriteLine(new string('─', 136));
        Console.WriteLine($"  Code : {Green}pass{Reset}=compiles+correct  {Yellow}comp{Reset}=compiles,wrong answer  {Red}fail{Reset}=compile error");
        Console.WriteLine($"  Tool : {Green}ok{Reset}=proper tool_call  {Yellow}text{Reset}=JSON as text  {Red}no{Reset}=400 rejected");
        Console.WriteLine($"  Rsn  : {Green}ok{Reset}=correct math answer ($4.50)  {Red}no{Reset}=wrong/no answer");
        Console.WriteLine($"  Json : {Green}ok{Reset}=valid JSON array ≥3 strings  {Red}no{Reset}=invalid/empty");
        Console.WriteLine($"  Seq  : {Green}ok{Reset}=exactly 1-5 one per line  {Red}no{Reset}=wrong format/extra text");
        Console.WriteLine($"  HApp : {Green}pass{Reset}=built+prints Hello World  {Yellow}out?{Reset}=built,wrong output  {Red}fail{Reset}=compile error");
        Console.WriteLine($"  HTst : {Green}pass{Reset}=tests compile+pass  {Yellow}err{Reset}=compiled,tests fail  {Red}fail{Reset}=compile error");
    }

    private static string Bool(bool cur, bool? prev)
    {
        var indicator = cur ? $"{Green}ok{Reset}" : $"{Red}no{Reset}";
        if (prev is null) return indicator;
        if (cur && !prev.Value) return $"{Green}ok↑{Reset}";
        if (!cur && prev.Value) return $"{Red}no↓{Reset}";
        return indicator;
    }
}
