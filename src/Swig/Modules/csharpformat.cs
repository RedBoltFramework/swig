using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Swig;

// The option -msstyle: Allman braces and an indentation of 4 spaces. Only white space in the code changes.
public static class CSharpFormat {
  public static bool enabled;

  private const byte Code = 0, Comment = 1, Text = 2;

  private static readonly Regex Accessors = new(@"^\s*(((\[[^\]]*\]\s*)?((public|private|protected|internal|readonly)\s+)*(get|set|init|add|remove)\s*;\s*)*)$");

  public static void Apply(List files) {
    for (int i = 0; i < Len(files); i++) {
      string path = Char(Getitem(files, i));
      if (!path.EndsWith(".cs", StringComparison.Ordinal))
        continue;
      string old = System.IO.File.ReadAllText(path, Encoding.Latin1);   // Latin1 keeps each byte.
      string text = Format(old);
      if (text != old)
        System.IO.File.WriteAllText(path, text, Encoding.Latin1);
    }
  }

  public static string Format(string source) => Indent(Break(source));

  // Puts each brace on its own line. An empty pair and a list of accessors stay on one line.
  private static string Break(string s) {
    byte[] kind = Scan(s);
    var open = new Stack<int>();
    var keep = new HashSet<int>();
    for (int i = 0; i < s.Length; i++) {
      if (kind[i] != Code)
        continue;
      if (s[i] == '{') {
        open.Push(i);
      } else if (s[i] == '}' && open.Count > 0) {
        int j = open.Pop();
        string body = s[(j + 1)..i];
        // A one-line pair without ';' is an initializer or a pattern.
        if (!body.Contains('\n') && (!body.Contains(';') || Accessors.IsMatch(body))) {
          keep.Add(j);
          keep.Add(i);
        }
      }
    }
    var result = new StringBuilder(s.Length + s.Length / 16);
    bool pending = false;   // A new line is necessary before the next text.
    bool blank = true;      // The current line has only white space.
    for (int i = 0; i < s.Length; i++) {
      char c = s[i];
      bool space = kind[i] == Code && char.IsWhiteSpace(c);
      bool brace = kind[i] == Code && (c == '{' || c == '}') && !keep.Contains(i);
      if (pending && !space) {
        pending = false;
        // A comment and the punctuation after a '}' stay on the line of the brace.
        if (!(kind[i] == Comment || (kind[i] == Code && ";,)".Contains(c)))) {
          result.Append('\n');
          blank = true;
        }
      }
      if (brace && !blank) {
        result.Append('\n');
        blank = true;
      }
      result.Append(c);
      if (c == '\n' && kind[i] != Text) {
        pending = false;
        blank = true;
      } else if (!space) {
        blank = false;
      }
      if (brace)
        pending = true;
    }
    return result.ToString();
  }

  private sealed class Block {
    public bool isSwitch, inCase;
    public int parens;
  }

  private static string Indent(string s) {
    byte[] kind = Scan(s);
    var blocks = new Stack<Block>();
    blocks.Push(new Block());
    var result = new StringBuilder(s.Length + s.Length / 4);
    char last = ';';                       // The last code character of the lines before this line
    var statement = new StringBuilder();   // The code since the last brace or ';', to find a switch
    for (int start = 0; start < s.Length;) {
      int end = s.IndexOf('\n', start);
      if (end < 0)
        end = s.Length;
      int first = start;
      while (first < end && char.IsWhiteSpace(s[first]))
        first++;
      string line = s[start..end];
      string trimmed = s[first..end];
      bool inText = start > 0 && kind[start] == Text && kind[start - 1] == Text;
      bool inComment = start > 0 && kind[start] == Comment && kind[start - 1] == Comment;
      bool endsInText = end < s.Length && kind[end] == Text;
      if (!endsInText)
        trimmed = trimmed.TrimEnd(' ', '\t', '\r');   // The text is Latin1: TrimEnd() removes bytes of UTF-8 characters.
      if (inText) {
        result.Append(line);
      } else if (trimmed.Length == 0) {
        // An empty line has no indentation.
      } else if (trimmed[0] == '#' && !inComment) {
        result.Append(trimmed);
      } else {
        Block block = blocks.Peek();
        bool label = !inComment && Regex.IsMatch(trimmed, @"^(case\b|default\s*:)");
        bool close = !inComment && trimmed[0] == '}';
        int level = blocks.Count - 1;
        foreach (Block b in blocks)
          if (b.inCase)
            level++;
        if ((close || label) && block.inCase)
          level--;
        if (close)
          level--;
        else if (!label && trimmed[0] != '{' && (block.parens > 0 || !"{};,:]".Contains(last)))
          level++;
        if (inComment && trimmed[0] != '*')
          result.Append(line.TrimEnd(' ', '\t', '\r'));
        else
          result.Append(' ', 4 * Math.Max(level, 0)).Append(inComment ? " " : "").Append(trimmed);
        if (label && block.isSwitch)
          block.inCase = true;
      }
      // Update the state with the code of this line.
      for (int i = start; i < end; i++) {
        if (kind[i] == Comment)
          continue;
        char c = s[i];
        if (kind[i] == Code && (char.IsWhiteSpace(c) || (trimmed.Length > 0 && trimmed[0] == '#')))
          continue;
        last = c;
        if (kind[i] == Text) {
          last = '"';
          continue;
        }
        statement.Append(c);
        if (c == '{') {
          blocks.Push(new Block { isSwitch = Regex.IsMatch(statement.ToString(), @"\bswitch\b") });
          statement.Clear();
        } else if (c == '}') {
          if (blocks.Count > 1)
            blocks.Pop();
          statement.Clear();
        } else if (c == '(' || c == '[') {
          blocks.Peek().parens++;
        } else if (c == ')' || c == ']') {
          blocks.Peek().parens--;
        } else if (c == ';') {
          statement.Clear();
        }
      }
      statement.Append(' ');
      if (end < s.Length)
        result.Append('\n');
      start = end + 1;
    }
    return result.ToString();
  }

  // Marks each character as code, comment or text (string and character literals).
  private static byte[] Scan(string s) {
    var kind = new byte[s.Length];
    ScanCode(s, 0, kind, 0);
    return kind;
  }

  // Scans code up to the end, or up to the '}' that closes an interpolation hole.
  private static int ScanCode(string s, int i, byte[] kind, int hole) {
    int depth = 0;
    while (i < s.Length) {
      char c = s[i];
      char next = i + 1 < s.Length ? s[i + 1] : '\0';
      bool directive = c == '#' && s[(s.LastIndexOf('\n', i) + 1)..i].Trim(' ', '\t').Length == 0;   // #region can have an apostrophe
      if (directive || (c == '/' && (next == '/' || next == '*'))) {
        bool toLineEnd = directive || next == '/';
        int end = toLineEnd ? s.IndexOf('\n', i) : s.IndexOf("*/", i + 2, StringComparison.Ordinal);
        end = end < 0 ? s.Length : toLineEnd ? end : end + 2;
        while (i < end)
          kind[i++] = Comment;
      } else if (c is '"' or '\'' or '$' or '@') {
        i = ScanText(s, i, kind);
      } else {
        if (c == '{') {
          depth++;
        } else if (c == '}') {
          if (hole > 0 && depth == 0)
            return i;
          depth--;
        }
        i++;
      }
    }
    return i;
  }

  // Scans the literal at i. Returns the position after it.
  private static int ScanText(string s, int i, byte[] kind) {
    int dollars = 0;
    bool verbatim = false;
    while (i < s.Length && s[i] is '$' or '@') {
      if (s[i] == '$')
        dollars++;
      else
        verbatim = true;
      kind[i++] = Text;
    }
    if (i >= s.Length || s[i] is not ('"' or '\''))
      return i;   // An identifier such as @event
    char quote = s[i];
    int quotes = Run(s, i, '"');
    bool raw = !verbatim && quotes >= 3;
    if (!raw)
      quotes = 1;
    for (int j = 0; j < quotes; j++)
      kind[i++] = Text;
    while (i < s.Length) {
      char c = s[i];
      if (c == quote) {
        int n = raw ? Run(s, i, '"') : verbatim && Run(s, i, '"') >= 2 ? 2 : 1;
        for (int j = 0; j < n; j++)
          kind[i++] = Text;
        if (raw ? n >= quotes : !(verbatim && n == 2))
          return i;
      } else if (c == '\\' && !raw && !verbatim && i + 1 < s.Length) {
        kind[i++] = Text;
        kind[i++] = Text;
      } else if (c == '{' && dollars > 0) {
        int n = Run(s, i, '{');
        bool isHole = raw ? n >= dollars : n % 2 == 1;
        for (int j = 0; j < n; j++)
          kind[i++] = Text;
        if (isHole) {
          // The hole stays as it is: mark it as text also.
          int end = ScanCode(s, i, kind, 1);
          while (i < end)
            kind[i++] = Text;
        }
      } else {
        kind[i++] = Text;
      }
    }
    return i;
  }

  private static int Run(string s, int i, char c) {
    int n = 0;
    while (i + n < s.Length && s[i + n] == c)
      n++;
    return n;
  }
}
