// Test harness that replaces make for the C# test-suite. Run it from the repository.
//   e2e [--swig <cmd>] [-j N] [--timeout S] [test...]
//   diff <stage> --port <cmd> [--swig <cmd>] [-j N] [--timeout S] [test...]
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

const string SdkVersion = "10.0.403", RefVersion = "10.0.14";

var root = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(root, "tests/manifest.tsv")))
    root = Path.GetDirectoryName(root) ?? throw new Exception("tests/manifest.tsv not found");
// ref/ is not in git, so a worktree uses the ref/build of a parent directory. Only diff needs it.
var home = root;
while (home is not null && !Directory.Exists(Path.Combine(home, "ref/build")))
    home = Path.GetDirectoryName(home);

var suite = root + "/Examples/test-suite";
var csDir = suite + "/csharp";
var lib = root + "/Lib";
// $BOOST_ROOT, or the first Boost directory in this directory or a parent. See tools/get-boost.sh.
var boost = Environment.GetEnvironmentVariable("BOOST_ROOT");
for (var d = root; boost is null && d is not null; d = Path.GetDirectoryName(d))
    boost = new[] { d + "/.boost/boost_1_90_0", d + "/ref/boost/boost_1_90_0" }.FirstOrDefault(Directory.Exists);
boost ??= root + "/.boost/boost_1_90_0";
const string NoBoost = "no Boost";

var dotnetRoot = Path.GetFullPath(Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "../../.."));
var dotnet = Path.Combine(dotnetRoot, "dotnet");
var csc = Path.Combine(dotnetRoot, "sdk", SdkVersion, "Roslyn/bincore/csc.dll");
var refDir = Path.Combine(dotnetRoot, "packs/Microsoft.NETCore.App.Ref", RefVersion, "ref/net10.0");

var mode = args.Length > 0 ? args[0] : "";
var stage = mode == "diff" && args.Length > 1 ? args[1] : "";
string[]? swig = null, port = null;
int jobs = 16, timeout = 600;
var names = new List<string>();
for (var i = mode == "diff" ? 2 : 1; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--swig": swig = Command(args[++i]); break;
        case "--port": port = Command(args[++i]); break;
        case "-j": jobs = int.Parse(args[++i]); break;
        case "--timeout": timeout = int.Parse(args[++i]); break;
        default: names.Add(args[i]); break;
    }
}
string[]? stageArgs = stage switch
{
    "E" => ["-E"],
    "top1" or "top2" or "top3" or "top4" => ["-debug-top", stage[3..], "-debug-quiet"],
    "typedef" or "classes" or "symtabs" or "csymbols" => ["-debug-" + stage],
    "final" => [],
    _ => null,
};
if (mode != "e2e" && (mode != "diff" || stageArgs is null || port is null))
{
    Console.Error.WriteLine("usage: e2e [--swig <cmd>] [test...]\n       diff E|top1|top2|top3|top4|typedef|classes|symtabs|csymbols|final --port <cmd> [test...]");
    return 2;
}

// The default swig is the port for e2e, and the reference for diff.
swig ??= mode == "e2e" ? ["dotnet", root + "/src/Swig/bin/Release/net10.0/Swig.dll"]
    : home is not null ? [home + "/ref/build/swig"] : throw new Exception("ref/build not found");
if (!File.Exists(lib + "/swigwarn.swg")) { Console.Error.WriteLine("Lib/swigwarn.swg not found: build swig.slnx first"); return 2; }

var tests = File.ReadLines(Path.Combine(root, "tests/manifest.tsv"))
    .Select(l => l.Replace("@UP@", root).Split('\t'))
    .Select(f => new Test(f[0], f[1], Words(f[2]), Words(f[3]), Words(f[4])))
    .ToList();
var unknown = names.Except(tests.Select(t => t.Name)).ToList();
if (unknown.Count > 0) { Console.Error.WriteLine("unknown test: " + string.Join(" ", unknown)); return 2; }
if (names.Count > 0) tests = tests.Where(t => names.Contains(t.Name)).ToList();

var work = Path.Combine(root, ".work");
Directory.CreateDirectory(work);
File.WriteAllText(Path.Combine(work, ".gitignore"), "*\n");

var results = new ConcurrentBag<(Test Test, string? Failure, string? Missing)>();
await Parallel.ForEachAsync(tests, new ParallelOptions { MaxDegreeOfParallelism = jobs }, async (t, _) =>
{
    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeout));
    try
    {
        results.Add(mode == "e2e" ? (t, await E2e(t, cts.Token), null) : await Diff(t, cts.Token));
    }
    catch (OperationCanceledException) { results.Add((t, "timeout", null)); }
    catch (Exception e) { results.Add((t, "harness: " + e.Message.ReplaceLineEndings(" "), null)); }
});

var sorted = results.OrderBy(r => r.Test.Name, StringComparer.Ordinal).ThenBy(r => r.Test.Kind, StringComparer.Ordinal).ToList();
var allowFile = Path.Combine(root, "tests/allow.tsv"); // stage<TAB>test<TAB>reason
var allowed = mode == "diff" && File.Exists(allowFile)
    ? File.ReadLines(allowFile).Select(l => l.Split('\t')).Where(f => f.Length > 1 && f[0] == stage).Select(f => f[1]).ToHashSet()
    : [];
var tsv = Path.Combine(work, mode == "e2e" ? "e2e.tsv" : $"diff-{stage}.tsv");
File.WriteAllLines(tsv, sorted.Select(r =>
    $"{r.Test.Name}\t{r.Test.Kind}\t{(r.Failure is null ? "pass" : r.Failure == NoBoost ? "skip" : allowed.Contains(r.Test.Name) ? "allowed" : "fail")}\t{r.Failure}"));
var skipped = sorted.Count(r => r.Failure == NoBoost);
var failed = sorted.Where(r => r.Failure is not null && r.Failure != NoBoost && !allowed.Contains(r.Test.Name)).ToList();
foreach (var r in failed.Take(50)) Console.WriteLine($"FAIL {r.Test.Name} ({r.Test.Kind}): {r.Failure}");
if (failed.Count > 50) Console.WriteLine($"... {failed.Count - 50} more");
foreach (var g in failed.Where(r => r.Missing is not null).GroupBy(r => r.Missing).OrderByDescending(g => g.Count()))
    Console.WriteLine($"missing {g.Count(),4} {g.Key}");
if (skipped > 0) Console.WriteLine($"skip {skipped}: Boost headers not found in {boost}. Run tools/get-boost.sh or set BOOST_ROOT.");
Console.WriteLine($"pass {sorted.Count - failed.Count - skipped}/{sorted.Count} (allowed failures: {sorted.Count(r => r.Failure is not null) - failed.Count - skipped})\nresults: {tsv}");
return failed.Count == 0 ? 0 : 1;

static string[] Words(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries);

// The working directory changes for each test, so make file arguments absolute.
static string[] Command(string s) => Words(s).Select(w => File.Exists(w) ? Path.GetFullPath(w) : w).ToArray();

// Modules of a test: the names in the .list file for a multi-module test.
string[] Modules(Test t) => t.Kind == "multicpptest"
    ? File.ReadAllText($"{suite}/{t.Name}.list").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
    : [t.Name];

string Wrap(Test t, string module) => module + (t.Kind == "ctest" ? "_wrap.c" : "_wrap.cxx");

string[] SwigArgs(Test t, string module, string[] extra)
{
    string[] cxx = t.Kind == "ctest" ? [] : ["-c++"];
    return ["-csharp", "-DSWIG_CSHARP_NO_OWNED_RESULT", .. cxx, .. t.SwigOpt, .. extra, "-o", Wrap(t, module), $"{suite}/{module}.i"];
}

static string Fresh(params string[] parts)
{
    var dir = Path.Combine(parts);
    if (Directory.Exists(dir)) Directory.Delete(dir, true);
    Directory.CreateDirectory(dir);
    return dir;
}

async Task<(int Code, byte[] Out, byte[] Err)> Exec(string cwd, string[] cmd, CancellationToken ct, string? libPath = null)
{
    var psi = new ProcessStartInfo(cmd[0], cmd[1..]) { WorkingDirectory = cwd, RedirectStandardOutput = true, RedirectStandardError = true };
    psi.Environment["SWIG_LIB"] = lib;
    psi.Environment["LC_ALL"] = "C"; // E2e reads a compiler message
    if (libPath is not null) psi.Environment["LD_LIBRARY_PATH"] = libPath;
    using var p = Process.Start(psi)!;
    var o = new MemoryStream();
    var e = new MemoryStream();
    var copy = Task.WhenAll(p.StandardOutput.BaseStream.CopyToAsync(o, ct), p.StandardError.BaseStream.CopyToAsync(e, ct));
    try { await copy; await p.WaitForExitAsync(ct); }
    catch (OperationCanceledException) { p.Kill(true); throw; }
    return (p.ExitCode, o.ToArray(), e.ToArray());
}

// Returns the name of the failed step, or null. Layout as in make: <top> is the csharp directory, <top>/<name> the test directory.
async Task<string?> E2e(Test t, CancellationToken ct)
{
    var top = Fresh(work, "e2e", $"{t.Name}.{t.Kind}");
    var dir = Directory.CreateDirectory(Path.Combine(top, t.Name)).FullName;

    async Task<bool> Step(string step, string cwd, string[] cmd, string? libPath = null)
    {
        var log = Path.Combine(top, step + ".log");
        await File.AppendAllTextAsync(log, $"$ cd {cwd} && {string.Join(' ', cmd)}\n", ct);
        try
        {
            var r = await Exec(cwd, cmd, ct, libPath);
            await File.AppendAllTextAsync(log, $"{Encoding.UTF8.GetString(r.Out)}{Encoding.UTF8.GetString(r.Err)}exit {r.Code}\n", ct);
            return r.Code == 0;
        }
        catch (OperationCanceledException)
        {
            File.AppendAllText(log, "timeout\n");
            throw new OperationCanceledException(step);
        }
    }

    try
    {
        foreach (var m in Modules(t))
        {
            if (!await Step("swig", dir, [.. swig!, .. SwigArgs(t, m, [])])) return "swig";
            string[] cc = t.Kind == "ctest" ? ["gcc"] : ["g++", "-std=c++23"];
            if (!await Step("cc", dir, [.. cc, "-fPIC", "-shared", "-I.", "-I" + csDir, "-I" + suite, "-I" + boost, Wrap(t, m), "-o", $"lib{m}.so"]))
                return !Directory.Exists(boost + "/boost") && Regex.IsMatch(File.ReadAllText(Path.Combine(top, "cc.log")), @"fatal error: boost/\S+: No such file")
                    ? NoBoost : "cc";
        }

        var runme = $"{csDir}/{t.Name}_runme.cs";
        var run = File.Exists(runme);
        var generated = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal);
        string[] sources = run ? [runme, .. generated, .. t.ExtraSources] : [.. generated];
        string[] output = run ? [$"-out:{t.Name}_runme.dll"] : ["-t:module", $"-out:{t.Name}/{t.Name}.netmodule"];
        string[] refs = [.. Directory.GetFiles(refDir, "*.dll").Select(r => "-r:" + r), "-lib:" + refDir];
        if (!await Step("csc", top, [dotnet, csc, "-noconfig", "-nostdlib+", "-nologo", "-debug+", .. refs, .. t.CscFlags, .. output, .. sources]))
            return "csc";
        if (!run) return null;
        await File.WriteAllTextAsync(Path.Combine(top, $"{t.Name}_runme.runtimeconfig.json"),
            """{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}""", ct);
        return await Step("run", top, [dotnet, $"{t.Name}_runme.dll"], dir) ? null : "run";
    }
    catch (OperationCanceledException e) { return "timeout " + e.Message; }
}

async Task<(Test, string?, string?)> Diff(Test t, CancellationToken ct)
{
    var top = Fresh(work, "diff", stage, $"{t.Name}.{t.Kind}");
    var refOut = Directory.CreateDirectory(Path.Combine(top, "ref")).FullName;
    var portOut = Directory.CreateDirectory(Path.Combine(top, "port")).FullName;
    var debug = stage is not ("E" or "final");
    var problems = new List<string>();
    string? missing = null;
    foreach (var m in Modules(t))
    {
        var a = SwigArgs(t, m, stageArgs!);
        var r = await Exec(refOut, [.. swig!, .. a], ct);
        var p = await Exec(portOut, [.. port!, .. a], ct);
        var err = Encoding.Latin1.GetString(p.Err);
        var nie = Regex.Match(err, @"NotImplementedException: ([^\r\n]+)");
        if (nie.Success) missing ??= nie.Groups[1].Value;
        if (!Same(r.Out, p.Out, debug)) problems.Add("stdout");
        if (stage == "final")
        {
            if (!Same(r.Err, p.Err, false)) problems.Add("stderr");
            if (r.Code != p.Code) problems.Add($"exit {r.Code}/{p.Code}");
        }
        else
        {
            // The exception line and its stack trace are not part of the swig messages.
            var messages = Regex.Replace(err, @"^(.*NotImplementedException: .*|\s+at .*)(\n|$)", "", RegexOptions.Multiline);
            if (!Encoding.Latin1.GetString(r.Err).StartsWith(messages, StringComparison.Ordinal)) problems.Add("stderr");
        }
        await File.WriteAllBytesAsync(Path.Combine(top, m + ".ref.stdout"), r.Out, ct);
        await File.WriteAllBytesAsync(Path.Combine(top, m + ".ref.stderr"), r.Err, ct);
        await File.WriteAllBytesAsync(Path.Combine(top, m + ".port.stdout"), p.Out, ct);
        await File.WriteAllBytesAsync(Path.Combine(top, m + ".port.stderr"), p.Err, ct);
    }
    if (stage == "final")
    {
        static IEnumerable<string> Files(string d) =>
            Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(d, f));
        foreach (var f in Files(refOut).Union(Files(portOut)).Order(StringComparer.Ordinal))
        {
            string x = Path.Combine(refOut, f), y = Path.Combine(portOut, f);
            if (!File.Exists(x) || !File.Exists(y) || !Same(File.ReadAllBytes(x), File.ReadAllBytes(y), false)) problems.Add(f);
        }
    }
    return (t, problems.Count == 0 ? null : string.Join(", ", problems.Distinct()), missing);
}

// Debug dumps contain addresses.
static bool Same(byte[] a, byte[] b, bool maskAddresses)
{
    static string Mask(byte[] x) => Regex.Replace(Encoding.Latin1.GetString(x), "0x[0-9a-f]+", "0x0");
    return maskAddresses ? Mask(a) == Mask(b) : a.AsSpan().SequenceEqual(b);
}

record Test(string Kind, string Name, string[] SwigOpt, string[] CscFlags, string[] ExtraSources);
