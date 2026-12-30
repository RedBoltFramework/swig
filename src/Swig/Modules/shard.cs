using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Swig;

// The option -jobs. N processes run the full front end. Each process emits only its own units: the classes, functions,
// enums and constants outside a class. Process 0 is the parent. It merges the text of all units in the serial order.
// All processes emit the other nodes, for example the directives. PORTING.md has the rules that keep the output equal.
public static class Shard {
  private const string ENV = "SWIG_SHARD";  // "k/N" in a child, "serial" in a serial rerun
  private const int COMMON = 0;             // The group of the units that all processes emit
  public const int SKIPPED = -1;            // The value of line_number after a unit of a different process

  // `key` is not null for a text that the serial run emits only one time, for example a fragment.
  private record struct Piece(int sink, string key, string text, int warnings, int errors);
  public record struct Mark(int start, int warnings, int errors);

  // The effects of one unit, or of the nodes between two units.
  private sealed class Segment {
    public readonly List<Piece> pieces = new();
    public readonly List<(string path, byte[] data)> files = new();
    public readonly List<(string name, string type)> types = new();
    public readonly List<string> symbols = new();
    public string file = "";
    public int line;
  }

  private static string[] args;     // For a child: all options, without the program name
  private static string input = "";  // The hash of the options and of the preprocessed text
  private static string state;
  private static int k, n = 1;
  private static Process[] children = [];
  private static PosixSignalRegistration[] signals;  // The garbage collector must not remove them.
  private static bool child, emitting, in_unit;

  private static Doh[] sinks;
  private static Stream[] streams;  // The real streams of the sinks that are a DohFile
  private static long out_written, err_written;  // The size of the messages of the front end
  private static readonly Dictionary<Doh, int> owner = new(ReferenceEqualityComparer.Instance);
  private static Segment current;
  private static readonly List<Segment> gaps = new();             // gaps[i] comes before unit i
  private static readonly Dictionary<int, Segment> units = new();
  private static readonly List<(int sink, string key, int start, int end, int warnings, int errors)> cuts = new();
  private static readonly List<(string path, MemoryStream data)> files = new();
  private static int unit_count, warnings, errors, first_warnings, first_errors;

  public static bool Active => n > 1;

  // True if the options of this process already contain SWIG_FEATURES and the options files.
  public static bool Expanded => state != null;

  // Call this before all other code: a child must not write to its stdout, which is the pipe to the parent.
  public static void Init(string[] program_args) {
    args = program_args;
    state = Environment.GetEnvironmentVariable(ENV);
    if (state == null || state == "serial")
      return;
    string[] part = state.Split('/');
    (k, n, child) = (int.Parse(part[0]), int.Parse(part[1]), true);
    ((DohFile)stdout).filep = Stream.Null;
    ((DohFile)stderr).filep = Stream.Null;
  }

  // Starts the children. They run the front end at the same time as this process.
  public static void Start(int jobs, string[] argv) {
    if (state != null || jobs < 2)
      return;
    args = argv.Skip(1).TakeWhile(a => a != null).Select(to_os).ToArray();
    if (!args.Select(from_os).SequenceEqual(argv.Skip(1).Take(args.Length))) {
      Log("serial: an option is not valid UTF-8");
      return;
    }
    // These options print internal data, stop before the generation, or put all classes into one file.
    if (argv.FirstOrDefault(a => a != null && (a.StartsWith("-debug-", StringComparison.Ordinal) ||
        a is "-v" or "-verbose" or "-E" or "-M" or "-MM" or "-co" or "-external-runtime" or "-outfile")) is string option) {
      Log("serial: option " + option);
      return;
    }
    n = jobs;
    AppDomain.CurrentDomain.ProcessExit += (_, _) => Kill();
    // .NET does not raise ProcessExit for a signal. After the handler, the signal ends this process as before.
    signals = [.. new[] { PosixSignal.SIGTERM, PosixSignal.SIGINT, PosixSignal.SIGHUP }.Select(s => PosixSignalRegistration.Create(s, _ => Kill()))];
    children = new Process[n - 1];
    try {
      for (int i = 1; i < n; i++) {
        children[i - 1] = Process.Start(Command($"{i}/{n}"));
        children[i - 1].ErrorDataReceived += (_, _) => { };  // The text of a crash. The fallback replaces it.
        children[i - 1].BeginErrorReadLine();
      }
    } catch (System.ComponentModel.Win32Exception) {
      Log("serial: cannot start a process");
      Kill();
      n = 1;
    }
  }

  private static ProcessStartInfo Command(string value) {
    string path = Environment.ProcessPath;
    ProcessStartInfo info = new(path) { RedirectStandardOutput = true, RedirectStandardError = true };
    if (Path.GetFileNameWithoutExtension(path) == "dotnet")
      info.ArgumentList.Add(typeof(Shard).Assembly.Location);
    foreach (string arg in args)
      info.ArgumentList.Add(arg);
    info.Environment[ENV] = value;
    info.Environment.Remove("SWIG_FEATURES");  // The options contain it.
    return info;
  }

  private static void Kill() {
    foreach (Process p in children) {
      try { p?.Kill(); } catch (InvalidOperationException) { }  // The child has ended.
    }
  }

  // Each process reads the input files again, and a file can change between two reads.
  public static void Input(string[] argv, Doh text) {
    if (Active)
      input = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\0', argv.Skip(1)) + "\0" + Char(text))));
  }

  // Only one process can read a pipe, thus a child must not open it. The size of a pipe is 0 or not known.
  // A child gets no data. If the file is not empty, the parent stops the child or finds a different `input`.
  internal static Stream OpenInput(string path) {
    if (!Active || !System.IO.File.Exists(path))
      return null;
    FileInfo file = new(path);
    file = (FileInfo)file.ResolveLinkTarget(true) ?? file;
    if (file.Exists && file.Length > 0)
      return null;
    if (emitting)
      Fail("a special input file in the generation");
    return child ? Stream.Null : null;
  }

  // The parent continues as a serial run if it opens a pipe in the front end.
  internal static void OpenedInput(Stream file) {
    if (!Active || child || file.CanSeek)
      return;
    Log("serial: an input file is a pipe");
    Kill();
    n = 1;
  }

  // Appends the result to the file in SWIG_JOBS_LOG. The tests use it to find each fallback.
  private static void Log(string text) {
    if (Environment.GetEnvironmentVariable("SWIG_JOBS_LOG") is not string log)
      return;
    for (int i = 0; i < 1000; i++) {
      try {
        // Different runs can write to the same file, thus lock it.
        using FileStream f = new(log, FileMode.Append, FileAccess.Write, FileShare.None);
        f.Write(Encoding.UTF8.GetBytes(text + "\t" + args.LastOrDefault() + "\n"));
        return;
      } catch (IOException) {
        System.Threading.Thread.Sleep(5);
      }
    }
  }

  // Ends the parallel run. The parent runs the program again without parallel generation. It does not return.
  public static void Fail(string reason) {
    emitting = false;
    if (child)
      Environment.Exit(3);
    Log("fallback: " + reason);
    Kill();
    for (int i = 0; i < sinks.Length; i++) {
      if (streams[i] != null)
        ((DohFile)sinks[i]).filep = streams[i];
    }
    CloseAllOpenFiles();
    // The user has the messages of the front end already. The rerun prints them again, thus skip them.
    using Process p = Process.Start(Command("serial"));
    children = [p];  // Kill stops it if a signal ends this process.
    var err = System.Threading.Tasks.Task.Run(() => CopyFrom(p.StandardError.BaseStream, ((DohFile)stderr).filep, err_written));
    CopyFrom(p.StandardOutput.BaseStream, ((DohFile)stdout).filep, out_written);
    err.Wait();
    p.WaitForExit();
    Environment.Exit(p.ExitCode);
  }

  private static void CopyFrom(Stream from, Stream to, long skip) {
    byte[] buffer = new byte[65536];
    while (skip > 0) {
      int count = from.Read(buffer, 0, (int)Math.Min(skip, buffer.Length));
      if (count == 0)
        return;
      skip -= count;
    }
    from.CopyTo(to);
  }

  // Call this before the program ends early. In the generation, the serial run replaces this run.
  public static void AtExit() {
    if (emitting)
      Fail("exit in the generation");
    if (child)
      Environment.Exit(3);
  }

  // A file that the program opens for output, or null for a real file. Only the parent writes files.
  internal static Stream Open(string path) {
    if (!child && !emitting)
      return null;
    MemoryStream data = new();
    if (emitting)
      files.Add((path, data));
    return data;
  }

  /* The plan: which process emits a unit. All processes make the same plan. */

  private static readonly List<int> group = new() { COMMON };
  private static readonly Dictionary<Doh, int> group_of = new(ReferenceEqualityComparer.Instance);

  private static int Root(int g) {
    while (group[g] != g)
      g = group[g] = group[group[g]];
    return g;
  }

  private static void Union(int a, int b) {
    (a, b) = (Root(a), Root(b));
    group[Math.Max(a, b)] = Math.Min(a, b);  // COMMON stays a root.
  }

  // All units that have a link to the same object are in one group. One process emits the group.
  private static void Link(int unit, Doh @object) {
    if (@object == null)
      return;
    if (group_of.TryGetValue(@object, out int other))
      Union(unit, other);
    else
      group_of[@object] = unit;
  }

  // SkipClass runs these directives.
  public static bool IsTypemapDirective(string type) => type is "typemap" or "typemapcopy" or "apply" or "clear";

  // `direct` is true for the members of a unit that SkipClass visits.
  private static void Plan(Node parent, int unit, bool direct, List<(Node node, int unit, int weight)> found) {
    for (Node node = firstChild(parent); node != null; node = nextSibling(node)) {
      if (GetFlag(node, "feature:ignore") && Getattr(node, "feature:onlychildren") == null)
        continue;
      string type = Char(nodeType(node));
      if (type == "template")  // Only the instances have an emission.
        continue;
      int u = unit;
      int start = visited++;
      bool top = unit == -1 && (type is "class" or "cdecl" or "enum" or "constant");
      if (top) {
        u = group.Count;
        group.Add(u);
      } else if (unit == -1 && type == "import") {
        u = COMMON;
      }
      if (u != -1) {
        // The overload check of a function reads the results of the other functions of the family.
        Link(u, Getattr(node, "sym:overloaded"));
        // A smart pointer class emits the nodes of the class that it points to.
        if (Getattr(node, "allocate:smartpointeraccess") != null)
          Link(u, node);
      }
      if (type == "class" && u != -1) {
        Link(u, node);
        for (Iterator i = First(Getattr(node, "allocate:smartpointer")); i.item != null; i = Next(i))
          Link(u, i.item);
        // A director class changes the parameters of the methods of its base classes. A handle class copies the text of its base methods.
        bool with_bases = class_kinds || Swig_directors_enabled() && GetFlag(node, "feature:director");
        foreach (string name in new[] { "bases", "allbases", "interface:bases" }) {
          for (Iterator i = First(Getattr(node, name)); i.item != null; i = Next(i)) {
            // SkipClass does not give a nested class its attributes.
            if (with_bases || Getattr(i.item, "nested:outer") != null)
              Link(u, i.item);
          }
        }
        // The class gets the flag feature:ignore after its emission.
        if (Getattr(node, "feature:onlychildren") != null)
          Union(u, COMMON);
      }
      // A different directive in a class can have an effect on the code after the class.
      if (u != -1 && !top && !(direct && IsTypemapDirective(type)) && type is not ("cdecl" or "constructor" or "destructor" or "access" or "using" or "enum" or "enumitem" or
          "constant" or "class" or "extend" or "classforward" or "enumforward" or "friend" or "insert" or "")) {
        Union(u, COMMON);
      }
      if (IsTypemapDirective(type))
        continue;
      Plan(node, u, top && type == "class" || direct && type == "extend", found);
      if (top)
        found.Add((node, u, visited - start));
    }
  }

  private static int visited;

  private static bool class_kinds;

  private static void MakePlan(Node top) {
    class_kinds = CSHARP.hasClassKinds(top);
    List<(Node node, int unit, int weight)> found = new();
    Plan(top, -1, false, found);
    long[] load = new long[n];
    var groups = found.GroupBy(f => Root(f.unit)).Where(g => g.Key != COMMON);
    foreach (var g in groups.OrderByDescending(g => g.Sum(f => f.weight)).ThenBy(g => g.Key)) {
      int least = Array.IndexOf(load, load.Min());
      load[least] += g.Sum(f => f.weight);
      foreach (var f in g)
        owner[f.node] = least;
    }
  }

  /* The emission */

  public static void Begin(Node top, params Doh[] shared) {
    if (!Active)
      return;
    MakePlan(top);
    sinks = [.. shared, stdout, stderr];
    streams = new Stream[sinks.Length];
    for (int i = 0; i < sinks.Length; i++) {
      if (sinks[i] is DohFile f) {
        f.filep.Flush();
        streams[i] = f.filep;
        f.filep = new MemoryStream();
      }
    }
    (first_warnings, first_errors) = (warnings, errors) = (nwarning, nerrors);
    current = new Segment();
    (out_written, err_written) = (((DohFile)stdout).written, ((DohFile)stderr).written);
    emitting = true;
  }

  // Starts a unit. False if a different process emits it. `unit` is true if the caller must call Leave.
  public static bool Enter(Node node, out bool unit) {
    unit = false;
    if (!emitting || in_unit || !owner.TryGetValue(node, out int process))
      return true;
    gaps.Add(Cut());
    unit_count++;
    if (process != k)
      return false;
    return in_unit = unit = true;
  }

  public static void Leave() {
    in_unit = false;
    Segment s = Cut();
    (s.file, s.line) = (Char(input_file), line_number);
    units[unit_count - 1] = s;
  }

  private static int Length(Doh sink) => sink is DohString s ? s.len : (int)((DohFile)sink).filep.Length;

  // Moves the text of the sinks and the other effects to a new segment.
  private static Segment Cut() {
    Segment s = current;
    current = new Segment();
    foreach ((string path, MemoryStream data) in files)
      s.files.Add((path, data.ToArray()));
    files.Clear();
    for (int i = 0; i < sinks.Length; i++) {
      string text;
      if (sinks[i] is DohString str) {
        if (str.len == 0 && !cuts.Exists(c => c.sink == i))
          continue;
        text = str.text.ToString();
        Clear(str);
      } else {
        MemoryStream data = (MemoryStream)((DohFile)sinks[i]).filep;
        text = Encoding.Latin1.GetString(data.GetBuffer(), 0, (int)data.Length);
        data.SetLength(0);
      }
      int pos = 0;
      foreach (var cut in cuts.Where(c => c.sink == i)) {
        s.pieces.Add(new(i, null, text[pos..cut.start], 0, 0));
        s.pieces.Add(new(i, cut.key, text[cut.start..cut.end], cut.warnings, cut.errors));
        pos = cut.end;
      }
      s.pieces.Add(new(i, null, text[pos..], 0, 0));
    }
    // The counts of the text that is not in a cut
    s.pieces.Add(new(0, null, "", nwarning - warnings - cuts.Sum(c => c.warnings), nerrors - errors - cuts.Sum(c => c.errors)));
    (warnings, errors) = (nwarning, nerrors);
    cuts.Clear();
    s.pieces.RemoveAll(p => p is { key: null, text: "", warnings: 0, errors: 0 });
    return s;
  }

  // The start of a text that the serial run emits only one time. `Once` is the end.
  public static Mark Here(Doh sink) => emitting ? new(Length(sink), nwarning, nerrors) : default;

  public static void Once(Doh sink, string key, Mark mark) {
    if (!emitting)
      return;
    int i = Array.IndexOf(sinks, sink);
    if (i < 0)
      Fail("a fragment in a section that is not shared");
    cuts.Add((i, key, mark.start, Length(sink), nwarning - mark.warnings, nerrors - mark.errors));
  }

  // The state of this process can be different from the serial state after this.
  public static void Unsafe(string reason) {
    if (emitting)
      Fail(reason);
  }

  public static void Symbol(Doh name, Doh scope) {
    if (in_unit)
      current.symbols.Add(Char(scope) + "\0" + Char(name));
  }

  public static void Type(Doh name, Doh type) {
    if (emitting)
      current.types.Add((Char(name), Char(type)));
  }

  /* The merge */

  public static void End(Hash types, List filenames) {
    if (!Active)
      return;
    gaps.Add(Cut());
    // The nodes that all processes emit must give the same text in all processes.
    string check = unit_count + " " + Digest();
    if (child) {
      emitting = false;
      using (BinaryWriter w = new(Console.OpenStandardOutput())) {
        w.Write(input);
        w.Write(check);
        w.Write(units.Count);
        foreach ((int index, Segment s) in units) {
          w.Write(index);
          Write(w, s);
        }
      }
      Environment.Exit(0);
    }
    Dictionary<string, int> symbol_owner = new();
    CheckSymbols(0, symbol_owner);
    for (int i = 1; i < n; i++) {
      int[] added = null;
      try {
        using BinaryReader r = new(new BufferedStream(children[i - 1].StandardOutput.BaseStream, 65536));
        if (r.ReadString() != input)
          Fail("the input is different in process " + i);
        if (r.ReadString() != check)
          Fail("the common code is different in process " + i);
        added = new int[r.ReadInt32()];
        for (int j = 0; j < added.Length; j++)
          units.Add(added[j] = r.ReadInt32(), Read(r));
      } catch (Exception e) when (e is IOException or ArgumentException or FormatException) {
        Fail("no result from process " + i);
      }
      foreach (int j in added)
        CheckSymbols(units[j], i, symbol_owner);
    }
    if (units.Count != unit_count)
      Fail("a unit is not there");
    Merge(types, filenames);
  }

  private static void CheckSymbols(int process, Dictionary<string, int> symbol_owner) {
    foreach (Segment s in units.Values)
      CheckSymbols(s, process, symbol_owner);
  }

  // A name clash is an error in the serial run, but one process sees only its own symbols.
  private static void CheckSymbols(Segment s, int process, Dictionary<string, int> symbol_owner) {
    foreach (string symbol in s.symbols) {
      if (symbol_owner.TryGetValue(symbol, out int other) && other != process)
        Fail("two processes use the symbol " + symbol.Replace('\0', ' '));
      symbol_owner[symbol] = process;
    }
  }

  private static void Merge(Hash types, List filenames) {
    Clear(types);
    Clear(filenames);
    HashSet<string> seen = new();
    (warnings, errors) = (first_warnings, first_errors);
    StringBuilder[] text = sinks.Select(_ => new StringBuilder()).ToArray();
    List<(string path, byte[] data)> output = new();
    for (int i = 0; i <= unit_count; i++) {
      foreach (Segment s in i < unit_count ? new[] { gaps[i], units[i] } : [gaps[i]]) {
        foreach (Piece p in s.pieces) {
          if (p.key != null && !seen.Add(p.key))
            continue;
          text[p.sink].Append(p.text);
          warnings += p.warnings;
          errors += p.errors;
        }
        output.AddRange(s.files);
        foreach ((string name, string type) in s.types)
          Setattr(types, name, NewString(type));
      }
    }
    emitting = false;
    foreach ((string path, byte[] data) in output) {
      File f = NewFile(path, "w", SWIG_output_files());
      if (f == null)
        Fail("cannot open the file " + path);
      ((DohFile)f).filep.Write(data);
      Delete(f);
      Append(filenames, path);
    }
    for (int i = 0; i < sinks.Length; i++) {
      if (streams[i] != null)
        ((DohFile)sinks[i]).filep = streams[i];
      sinks[i].doh_write(text[i].ToString());
    }
    (nwarning, nerrors) = (warnings, errors);
    Log($"parallel: {unit_count} units, {owner.Values.Distinct().Count()} of {n} processes");
    // The code after the generation reports the position of the last node.
    if (line_number == SKIPPED) {
      input_file = NewString(units[unit_count - 1].file);
      line_number = units[unit_count - 1].line;
    }
  }

  /* The data between the processes */

  // The common text without the parts that a process emits only at the first use
  private static string Digest() {
    using MemoryStream data = new();
    using BinaryWriter w = new(data);
    foreach (Segment s in gaps) {
      Segment t = new();
      foreach (var piece in s.pieces.Where(p => p.key == null).GroupBy(p => p.sink))
        t.pieces.Add(new(piece.Key, null, string.Concat(piece.Select(p => p.text)), piece.Sum(p => p.warnings), piece.Sum(p => p.errors)));
      t.files.AddRange(s.files);
      t.types.AddRange(s.types);
      Write(w, t);
    }
    return Convert.ToHexString(SHA256.HashData(data.GetBuffer().AsSpan(0, (int)data.Length)));
  }

  private static void Write(BinaryWriter w, Segment s) {
    w.Write(s.pieces.Count);
    foreach (Piece p in s.pieces) {
      w.Write(p.sink);
      w.Write(p.key != null);
      w.Write(p.key ?? "");
      w.Write(p.text);
      w.Write(p.warnings);
      w.Write(p.errors);
    }
    w.Write(s.files.Count);
    foreach ((string path, byte[] data) in s.files) {
      w.Write(path);
      w.Write(data.Length);
      w.Write(data);
    }
    w.Write(s.types.Count);
    foreach ((string name, string type) in s.types) {
      w.Write(name);
      w.Write(type);
    }
    w.Write(s.symbols.Count);
    foreach (string symbol in s.symbols)
      w.Write(symbol);
    w.Write(s.file);
    w.Write(s.line);
  }

  // C# evaluates the arguments from left to right, thus the order is that of Write.
  private static Segment Read(BinaryReader r) {
    Segment s = new();
    for (int i = r.ReadInt32(); i > 0; i--) {
      int sink = r.ReadInt32();
      bool once = r.ReadBoolean();
      string key = r.ReadString();
      s.pieces.Add(new(sink, once ? key : null, r.ReadString(), r.ReadInt32(), r.ReadInt32()));
    }
    for (int i = r.ReadInt32(); i > 0; i--)
      s.files.Add((r.ReadString(), r.ReadBytes(r.ReadInt32())));
    for (int i = r.ReadInt32(); i > 0; i--)
      s.types.Add((r.ReadString(), r.ReadString()));
    for (int i = r.ReadInt32(); i > 0; i--)
      s.symbols.Add(r.ReadString());
    s.file = r.ReadString();
    s.line = r.ReadInt32();
    return s;
  }
}
