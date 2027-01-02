using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Swig;

// Local extension: the directive %foreach_class(MACRO, RULE). PORTING.md has the rules.
// It works on the preprocessed text, before the parser. Thus MACRO can contain each directive, as if the module named each class.
public static partial class ForEachClass {
  private sealed record Scope(string name, bool is_class);

  // The first alternatives match text that can contain the name of the directive. Group 1 matches only for a directive.
  private static readonly Regex directive = new(@"%\{.*?%\}|//[^\n]*|/\*.*?\*/|""(?:[^""\\]|\\.)*""|'(?:[^'\\\n]|\\.)*'|(?<!\w)[0-9][\w'.]*|%foreach_class\(\s*(\w+)\s*,\s*(?:(incomplete)|""((?:[^""\\]|\\.)*)"")\s*\)\s*;?",
    RegexOptions.Singleline | RegexOptions.CultureInvariant);
  // A "%{ %}" block and a comment are not SWIG declarations. A string can contain a brace.
  private static readonly Regex token = new(@"%\{.*?%\}|//[^\n]*|/\*.*?\*/|""(?:[^""\\]|\\.)*""|'(?:[^'\\\n]|\\.)*'|[0-9][\w'.]*|%?[A-Za-z_]\w*(?:::~?[A-Za-z_]\w*)*|::|\S",
    RegexOptions.Singleline | RegexOptions.CultureInvariant);

  public static String Expand(String text) {
    string source = Char(text);
    if (!source.Contains("%foreach_class", StringComparison.Ordinal))
      return text;
    var classes = new Dictionary<string, List<string>>();   // The full name and the bases of each definition
    var order = new List<string>();
    var mentions = new List<(string scope, string name, string full)>();   // Each "struct X" that is not a definition
    var typemapped = new HashSet<string>();                 // The names in the %typemap directives
    scan(source, classes, order, mentions, typemapped);

    // A nested class or a class of an outer namespace can have the definition.
    bool is_defined(string scope, string name) {
      for (; scope.Length != 0; scope = outer(scope)) {
        if (classes.ContainsKey(scope + "::" + name))
          return true;
      }
      return classes.ContainsKey(name);
    }

    string result = directive.Replace(source, m => {
      if (!m.Groups[1].Success)
        return m.Value;
      IEnumerable<string> names;
      if (m.Groups[2].Success) {
        names = mentions.Where(x => !is_defined(x.scope, x.name) && !typemapped.Contains(x.full)).Select(x => x.full).Distinct();
      } else {
        var rule = new Regex(m.Groups[3].Value, RegexOptions.CultureInvariant);
        var matches = new Dictionary<string, bool>();
        names = order.Where(name => match(name, rule, classes, matches));
      }
      String calls = NewStringEmpty();
      foreach (string name in names)
        Printf(calls, "%s(%s, %s)\n", m.Groups[1].Value, name, name[(name.LastIndexOf(':') + 1)..]);
      Setfile(calls, NewString("%foreach_class"));
      Setline(calls, 1);
      Seek(calls, 0, SEEK_SET);
      // The comment restores the line number, as for a macro.
      return "/*@SWIG:%foreach_class@*/" + Char(Preprocessor_parse(calls)) + "/*@SWIG@*/";
    });
    String expanded = NewString(result);
    Setfile(expanded, Getfile(text));
    Setline(expanded, Getline(text));
    return expanded;
  }

  private static string outer(string scope) => scope[..Math.Max(0, scope.LastIndexOf("::", StringComparison.Ordinal))];

  // The rule matches the full name of the class, the written name of a base class, or a base class that matches.
  private static bool match(string name, Regex rule, Dictionary<string, List<string>> classes, Dictionary<string, bool> matches) {
    if (matches.TryGetValue(name, out bool known))
      return known;
    matches[name] = false;
    bool result = rule.IsMatch(name);
    foreach (string written in classes[name]) {
      if (result)
        break;
      result = rule.IsMatch(written);
      for (string scope = name; !result && scope.Length != 0;) {
        scope = outer(scope);
        string full = scope.Length == 0 ? written : scope + "::" + written;
        if (classes.ContainsKey(full)) {
          result = match(full, rule, classes, matches);
          break;
        }
      }
    }
    return matches[name] = result;
  }

  private static void scan(string source, Dictionary<string, List<string>> classes, List<string> order, List<(string, string, string)> mentions, HashSet<string> typemapped) {
    List<string> tokens = token.Matches(source).Select(m => m.Value).Where(t => !t.StartsWith("//", StringComparison.Ordinal)
      && !t.StartsWith("/*", StringComparison.Ordinal)).ToList();
    tokens.AddRange(Enumerable.Repeat("", 3));
    var scopes = new Stack<Scope>();
    Scope next = null;   // The scope that the next "{" opens
    string full(string name, bool in_class) => string.Join("::", scopes.Where(s => s.name != null && (in_class || !s.is_class)).Reverse().Select(s => s.name).Append(name));
    // The index after the bracket that closes the one at i
    int skip(int i, string open, string close) {
      for (int depth = 0; i < tokens.Count; i++) {
        if (tokens[i] == open)
          depth++;
        else if (tokens[i] == close && --depth == 0)
          return i + 1;
      }
      return i;
    }

    for (int i = 0; i < tokens.Count; i++) {
      string t = tokens[i];
      string previous = i > 0 ? tokens[i - 1] : "";
      if (t == "{") {
        scopes.Push(next ?? new Scope(null, false));
        next = null;
      } else if (t == "}") {
        scopes.TryPop(out _);
      } else if (t == ";") {
        next = null;
      } else if (t == "template" && tokens[i + 1] == "<") {
        i = skip(i + 1, "<", ">") - 1;   // "<class T>" is not a class
      } else if (t == "%typemap" && tokens[i + 1] == "(") {
        for (i = skip(i + 1, "(", ")"); i < tokens.Count && tokens[i] is not ("{" or ";") && !tokens[i].StartsWith('"') && !tokens[i].StartsWith("%{", StringComparison.Ordinal); i++)
          typemapped.Add(tokens[i]);
        i--;
      } else if (t == "namespace" && previous != "using") {
        next = new Scope(tokens[i + 1] == "{" ? null : tokens[i + 1], false);
      } else if (t is "struct" or "class" or "union" && previous is not ("enum" or "friend")) {
        int at = i + 1;
        while (tokens[at] is "alignas" or "__attribute__" or "__declspec" && tokens[at + 1] == "(")
          at = skip(at + 1, "(", ")");
        string name = tokens[at];
        if (name.Length == 0 || !(name[0] == '_' || char.IsAsciiLetter(name[0])))
          continue;   // "struct {"
        int after = at + 1;
        bool specialization = tokens[after] == "<";
        if (specialization)
          after = skip(after, "<", ">");
        if (tokens[after] == "final")
          after++;
        if (tokens[after] is "{" or ":") {
          bool is_template = previous == ">" || specialization;
          string full_name = full(name, true);
          var bases = new List<string>();
          string written = "";
          if (tokens[after] == ":") {
            int depth = 0;
            for (after++; after < tokens.Count && tokens[after] != "{"; after++) {
              string b = tokens[after];
              depth += b == "<" ? 1 : b == ">" ? -1 : 0;
              if (b == "," && depth == 0) {
                bases.Add(written);
                written = "";
              } else if (b is not ("public" or "protected" or "private" or "virtual")) {
                written += b;
              }
            }
            bases.Add(written);
          }
          if (classes.TryAdd(full_name, bases) && !is_template)
            order.Add(full_name);
          next = new Scope(name, true);
          i = after - 1;
        } else if (!specialization && previous != ">") {
          mentions.Add((full("", true).TrimEnd(':'), name, full(name, tokens[after] == ";")));
        }
      }
    }
  }
}
