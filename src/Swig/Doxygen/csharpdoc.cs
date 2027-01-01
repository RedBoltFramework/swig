global using static Swig.csharpdoc_cxx;
global using static Swig.csharpdoc_h;

using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Swig;

public static class csharpdoc_h {
  public const int DOC_STRING_LENGTH = 64; // characters per line allowed
  public const int DOC_PARAM_STRING_LENGTH = 30; // characters reserved for param name / type
}

// Helper class increasing the provided indent string in its ctor and decreasing
// it in its dtor.
public ref struct IndentGuard : IDisposable {
  // One indent level.
  public static string Level() {
    return "    ";
  }

  // The default value does nothing in Dispose(). Use it when the guard is conditional.

  // Ctor takes the output to determine the current indent and to remove the
  // extra indent added to it in the dtor and the variable containing the indent
  // to use, which must be used after every new line by the code actually
  // updating the output.
  public IndentGuard(ref string output, ref string indent) {
    m_output = ref output;
    m_indent = ref indent;
    m_firstLineIndent = 0;

    string trimmed = output.TrimEnd(' ');
    int lastNonSpace = trimmed.Length - 1;
    if (trimmed.Length == 0) {
      m_firstLineIndent = output.Length;
    } else if (trimmed[lastNonSpace] == '\n') {
      m_firstLineIndent = output.Length - (lastNonSpace + 1);
    } else {
      m_firstLineIndent = 0;
    }

    // Notice that the indent doesn't include the first line indent because it's
    // present in the input and so is copied into the
    // output anyhow.
    indent = Level();

    m_initialized = true;
  }

  // Get the indent for the first line of the paragraph, which is smaller than
  // the indent for the subsequent lines.
  public string getFirstLineIndent() {
    return new string(' ', m_firstLineIndent);
  }

  public void Dispose() {
    if (!m_initialized)
      return;

    m_indent = "";

    // Get rid of possible remaining extra indent, e.g. if there were any trailing
    // new lines: we shouldn't add the extra indent level to whatever follows
    // this paragraph.
    int lenIndentLevel = Level().Length;
    if (m_output.Length > lenIndentLevel) {
      int start = m_output.Length - lenIndentLevel;
      if (m_output.Substring(start) == Level())
        m_output = m_output.Substring(0, start);
    }
  }

  private ref string m_output;
  private ref string m_indent;
  private int m_firstLineIndent;
  private bool m_initialized;
}

public class CSharpDocConverter : DoxygenTranslator {
  // The table is per instance, because the delegates bind to the instance.
  protected delegate void tagHandler(DoxygenEntity tag, ref string translatedComment, string arg);

  private readonly SortedDictionary<string, (tagHandler, string)> tagHandlers = new(StringComparer.Ordinal);

  // temporary thing, should be refactored somehow
  private Node currentNode;

  // Extra indent for the current paragraph, must be output after each new line.
  private string m_indent = "";

  protected int m_tableLineLen;
  protected bool m_prevRowIsTH;
  protected string m_url = "";

  public CSharpDocConverter(int flags = 0) : base(flags) {
    m_tableLineLen = 0;
    m_prevRowIsTH = false;
    fillStaticTables();
  }

  protected override String makeDocumentation(Node node) {
    String documentation;
    string csharpDocString = "";

    // store the node, we may need it later
    currentNode = node;

    documentation = getDoxygenComment(node);
    if (documentation != null) {
      if (GetFlag(node, "feature:doxygen:notranslate")) {
        String comment = NewString("");
        Append(comment, documentation);
        Replaceall(comment, "\n *", "\n");
        csharpDocString = Char(comment);
        Delete(comment);
      } else {
        List<DoxygenEntity> entityList = parser.createTree(node, documentation);
        DoxygenEntity root = new DoxygenEntity("root", entityList);
        csharpDocString = translateSubtree(root);
      }
    }

    // if we got something log the result
    if (csharpDocString.Length != 0) {

      // remove the last spaces and '\n' since additional one is added during writing to file
      eraseTrailingSpaceNewLines(ref csharpDocString);

      if (CSharpFormat.enabled)
        csharpDocString = ToMicrosoft(csharpDocString);

      // ensure that a blank line occurs before code or math blocks
      csharpDocString = padCodeAndVerbatimBlocks(csharpDocString);

      if ((m_flags & debug_translator) != 0) {
        Printf(stdout, "\n---RESULT IN CSHARPDOC---\n");
        Printf(stdout, "%s", csharpDocString);
        Printf(stdout, "\n");
      }
    }

    return NewString(csharpDocString);
  }

  // In -msstyle mode, each text leaf is escaped. Otherwise a container escapes all its text, as upstream does.
  private static string Escape(string s) {
    if (CSharpFormat.enabled)
      escapeSpecificCharacters(ref s);
    return s;
  }

  private static void EscapeWhole(ref string s) {
    if (!CSharpFormat.enabled)
      escapeSpecificCharacters(ref s);
  }

  // Puts all the text into the elements of a Microsoft XML comment. The text is escaped, thus each '<' is a tag.
  private static string ToMicrosoft(string doc) {
    doc = Regex.Replace(doc, @"[\x00-\x08\x0B-\x1F]", "");
    var elements = new Dictionary<string, List<(string attributes, string body)>>();
    string loose = Regex.Replace(doc, @"<(summary|remarks|param|returns)\b([^>]*)>(.*?)</\1>", m => {
      if (!elements.TryGetValue(m.Groups[1].Value, out var list))
        elements[m.Groups[1].Value] = list = new();
      list.Add((m.Groups[2].Value, m.Groups[3].Value.Trim(' ', '\t', '\r', '\n')));
      return "\n\n";
    }, RegexOptions.Singleline).Trim(' ', '\n');
    loose = Regex.Replace(loose, @"\n([ \t]*\n)+", "\n\n");
    string Join(string tag) => elements.TryGetValue(tag, out var list) ? string.Join("\n\n", list.ConvertAll(e => e.body)) : "";
    string summary = Join("summary"), remarks = Join("remarks");
    if (summary.Length == 0 && loose.Length != 0) {
      // The first paragraph is the summary. A code block is not divided.
      int pos = loose.IndexOf("\n\n", StringComparison.Ordinal);
      int code = loose.IndexOf("<code>", StringComparison.Ordinal);
      if (pos < 0 || (code >= 0 && code < pos))
        pos = loose.Length;
      summary = loose[..pos];
      loose = loose[pos..].Trim(' ', '\n');
    }
    if (loose.Length != 0)
      remarks = remarks.Length == 0 ? loose : loose + "\n\n" + remarks;
    var result = new StringBuilder();
    void Add(string tag, string attributes, string body) {
      if (body.Length == 0)
        return;
      // Remove the leading space of the comment lines. Keep the indentation of code.
      bool inCode = false;
      string[] lines = body.Split('\n');
      for (int i = 0; i < lines.Length; i++) {
        if (!inCode)
          lines[i] = lines[i].Trim(' ', '\t', '\r');
        inCode = (inCode || lines[i].Contains("<code>")) && !lines[i].Contains("</code>");
      }
      result.Append('<').Append(tag).Append(attributes).Append(">\n").Append(string.Join("\n", lines))
        .Append("\n</").Append(tag).Append(">\n");
    }
    Add("summary", "", summary);
    if (elements.TryGetValue("param", out var parameters)) {
      var names = new HashSet<string>();
      foreach (var (attributes, body) in parameters)
        if (names.Add(attributes))
          Add("param", attributes, body);
    }
    Add("returns", "", Join("returns"));
    Add("remarks", "", remarks);
    return result.ToString().TrimEnd('\n');
  }

  protected string translateSubtree(DoxygenEntity doxygenEntity) {
    string translatedComment = "";

    if (doxygenEntity.isLeaf)
      return translatedComment;

    for (int p = 0; p < doxygenEntity.entityList.Count; p++) {
      translateEntity(doxygenEntity.entityList[p], ref translatedComment);
      translateSubtree(doxygenEntity.entityList[p]);
    }

    return translatedComment;
  }

  protected void translateEntity(DoxygenEntity doxyEntity, ref string translatedComment) {
    // check if we have needed handler and call it
    if (tagHandlers.TryGetValue(getBaseCommand(doxyEntity.typeOfEntity), out var it))
      it.Item1(doxyEntity, ref translatedComment, it.Item2);
  }

  protected void handleIgnore(DoxygenEntity tag, ref string translatedComment, string arg = "") {
    if (tag.entityList.Count > 0) {
      tag.entityList.RemoveAt(0);
    }

    translatedComment += translateSubtree(tag);
  }

  protected void handleSummary(DoxygenEntity tag, ref string translatedComment, string arg = "") {

    translatedComment += "<summary>";
    string summary = translateSubtree(tag);

    eraseAllNewLine(ref summary);
    trimWhitespace(ref summary);
    // remove final newlines
    eraseTrailingSpaceNewLines(ref summary);
    EscapeWhole(ref summary);

    translatedComment += summary;

    translatedComment += "</summary>";
    translatedComment += "\n";
  }

  protected void handleLine(DoxygenEntity tag, ref string translatedComment, string tagName = "") {

    translatedComment += "<" + tagName + ">";
    if (tag.entityList.Count > 0) {
      translatedComment += Escape(tag.entityList[0].data);
      tag.entityList.RemoveAt(0);
    }
    translatedComment += "</" + tagName + ">";
  }

  protected void handleNotHandled(DoxygenEntity tag, ref string translatedComment, string tagName = "") {

    string paragraph = translateSubtree(tag);

    eraseLeadingNewLine(ref paragraph);
    eraseTrailingSpaceNewLines(ref paragraph);
    trimWhitespace(ref paragraph);
    EscapeWhole(ref paragraph);
    translatedComment += paragraph;
    translatedComment += CSharpFormat.enabled ? "\n\n" : "\n";   // ToMicrosoft() divides the paragraphs at an empty line
  }

  protected void handleAddList(DoxygenEntity tag, ref string translatedComment, string tagName = "") {
    string listItem = translateSubtree(tag);
    eraseAllNewLine(ref listItem);

    translatedComment += "* ";
    translatedComment += listItem;
    translatedComment += "\n";
  }

  // Print only the content and strip original tag
  protected void handleParagraph(DoxygenEntity tag, ref string translatedComment, string tagName = "") {
    translatedComment += "<";
    translatedComment += tagName;
    translatedComment += ">";

    string paragraph = translateSubtree(tag);

    eraseAllNewLine(ref paragraph);
    trimWhitespace(ref paragraph);
    eraseTrailingSpaceNewLines(ref paragraph);
    EscapeWhole(ref paragraph);

    translatedComment += paragraph;

    translatedComment += "</";
    translatedComment += tagName;
    translatedComment += ">\n";
  }

  // Handle Doxygen verbatim tag
  protected void handleVerbatimBlock(DoxygenEntity tag, ref string translatedComment, string arg = "") {
    string verb = translateSubtree(tag);

    eraseLeadingNewLine(ref verb);

    // Remove the last newline to prevent doubling the newline already present after \endverbatim
    trimWhitespace(ref verb); // Needed to catch trailing newline below
    eraseTrailingSpaceNewLines(ref verb);
    EscapeWhole(ref verb);

    translatedComment += verb;
  }

  // Handle one of the Doxygen formula-related tags.
  protected void handleMath(DoxygenEntity tag, ref string translatedComment, string arg) {

    // Only \f$ is translated to inline formulae, \f[ and \f{ are for the block ones.
    bool inlineFormula = tag.typeOfEntity == "f$";

    using var indent = inlineFormula ? default : new IndentGuard(ref translatedComment, ref m_indent);

    string formulaNL = "";

    if (inlineFormula) {
      translatedComment += ":math:`";
    } else {
      trimWhitespace(ref translatedComment);

      string formulaIndent = indent.getFirstLineIndent();
      translatedComment += formulaIndent;
      translatedComment += ".. math::\n";

      formulaNL = "\n";
      formulaNL += formulaIndent;
      formulaNL += m_indent;
      translatedComment += formulaNL;
    }

    string formula = "";
    handleTagVerbatim(tag, ref formula, arg);

    // It is important to ensure that we have no spaces around the inline math
    // contents, so strip them.
    int start = 0;
    while (start < formula.Length && " \t\n".IndexOf(formula[start]) >= 0)
      start++;
    int end = formula.Length - 1;
    while (end >= 0 && " \t\n".IndexOf(formula[end]) >= 0)
      end--;
    if (start < formula.Length) {
      for (int n = start; n <= end; n++) {
        if (formula[n] == '\n') {
          // New lines must be suppressed in inline maths and indented in the block ones.
          if (!inlineFormula)
            translatedComment += formulaNL;
        } else {
          // Just copy everything else.
          translatedComment += formula[n];
        }
      }
    }

    if (inlineFormula) {
      translatedComment += "`";
    }
  }

  protected void handleCode(DoxygenEntity tag, ref string translatedComment, string arg) {
    using var indent = new IndentGuard(ref translatedComment, ref m_indent);

    trimWhitespace(ref translatedComment);

    translatedComment += "<code>";

    string code = "";
    handleTagVerbatim(tag, ref code, arg);

    // Try and remove leading newline, which is present for block \code
    // command:
    EscapeWhole(ref code);
    eraseLeadingNewLine(ref code);
    trimWhitespace(ref code);

    // Check for python doctest blocks, and treat them specially:
    bool isDocTestBlock = false;
    int startPos = 0;
    // ">>>" would normally appear at the beginning, but doxygen comment
    // style may have space in front, so skip leading whitespace
    while (startPos < code.Length && " \t".IndexOf(code[startPos]) >= 0)
      startPos++;
    if (startPos < code.Length && code.Substring(startPos).StartsWith(">>>", StringComparison.Ordinal))
      isDocTestBlock = true;

    string codeIndent = "";
    if (!isDocTestBlock) {
      // Use the current indent for the code-block line itself.
      translatedComment += indent.getFirstLineIndent();

      // Specify the level of extra indentation that will be used for
      // subsequent lines within the code block.  Note that the correct
      // "starting indentation" is already present in the input, so we
      // only need to add the desired code block indentation.
      codeIndent = m_indent;
    }

    translatedComment += codeIndent;
    for (int n = 0; n < code.Length; n++) {
      if (code[n] == '\n') {
        // Don't leave trailing white space, this results in PEP8 validation
        // errors in Python code (which are performed by our own unit tests).
        trimWhitespace(ref translatedComment);
        translatedComment += '\n';

        // Ensure that we indent all the lines by the code indent.
        translatedComment += codeIndent;
      } else {
        // Just copy everything else.
        translatedComment += code[n];
      }
    }

    trimWhitespace(ref translatedComment);

    // For block commands, the translator adds the newline after
    // \endcode, so try and compensate by removing the last newline from
    // the code text:
    eraseTrailingSpaceNewLines(ref translatedComment);

    translatedComment += "</code>";
    translatedComment += "\n";
  }

  protected void handlePlainString(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += Escape(tag.data);
  }

  protected void handleTagVerbatim(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += arg;
    foreach (DoxygenEntity it in tag.entityList) {
      translatedComment += Escape(it.data);
    }
  }

  protected void handleTagMessage(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += arg;
    handleParagraph(tag, ref translatedComment);
    translatedComment += "\">\n";
  }

  protected void handleTagSee(DoxygenEntity tag, ref string translatedComment, string arg) {
    string seeAlso = translateSubtree(tag);
    EscapeWhole(ref seeAlso);
    replaceAll(ref seeAlso, "::", ".");

    if (CSharpFormat.enabled) {
      // A cref must name a C# symbol, and the text has C names.
      translatedComment += "See also: " + seeAlso.Trim(' ', '\t', '\r', '\n') + "\n";
      return;
    }

    // One <seealso> for each name in a list separated by spaces or commas, such as '\sa foo(int), bar'.
    // Parameter lists are removed. An alternative would be to try and convert them into C# types similar to the Java implementation.
    string name = "";
    int parens = 0;
    for (int i = 0; i <= seeAlso.Length; i++) {
      // The end of the text ends the last name
      char c = i < seeAlso.Length ? seeAlso[i] : ',';
      if (c == '(') {
        parens++;
      } else if (c == ')') {
        if (parens > 0)
          parens--;
      } else if (parens == 0) {
        if (isspace(c) || c == ',') {
          if (name.Length != 0) {
            translatedComment += "<seealso cref=\"" + name + "\"/>\n";
            name = "";
          }
        } else {
          name += c;
        }
      }
    }
  }

  protected void handleTagCharReplace(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += arg;
  }

  protected void handleTagChar(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += tag.typeOfEntity;
  }

  protected void handleTagIf(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += arg;
    if (tag.entityList.Count > 0) {
      translatedComment += Escape(tag.entityList[0].data);
      tag.entityList.RemoveAt(0);
      translatedComment += " {" + translateSubtree(tag) + "}";
    }
  }

  protected void handleTagWord(DoxygenEntity tag, ref string translatedComment, string arg) {
    translatedComment += arg + ": ";
    if (tag.entityList.Count > 0)
      translatedComment += Escape(tag.entityList[0].data);
    tag.entityList.RemoveAt(0);  // C++ is undefined for an empty list. C# throws.
    translatedComment += translateSubtree(tag);
    translatedComment += "\n";
  }

  protected void handleTagImage(DoxygenEntity tag, ref string translatedComment, string arg) {
    if (tag.entityList.Count < 2)
      return;
    tag.entityList.RemoveAt(0);
    translatedComment += "Image: ";
    translatedComment += Escape(tag.entityList[0].data);
    tag.entityList.RemoveAt(0);
    if (tag.entityList.Count > 0)
      translatedComment += "(" + Escape(tag.entityList[0].data) + ")";
  }

  protected void handleTagParam(DoxygenEntity tag, ref string translatedComment, string arg) {

    if (tag.entityList.Count < 2)
      return;

    if (!paramExists(tag.entityList[0].data))
      return;

    using var indent = new IndentGuard(ref translatedComment, ref m_indent);

    DoxygenEntity paramNameEntity = tag.entityList[0];
    tag.entityList.RemoveAt(0);

    string paramName = paramNameEntity.data;

    string paramValue = getParamValue(paramName);

    // The C# name of a keyword has a suffix, as in makeParameterName().
    string name = paramName;
    for (Node p = Getattr(currentNode, "parms"); CSharpFormat.enabled && p != null; p = nextSibling(p)) {
      if (Cmp(Getattr(p, "name"), paramName) == 0)
        name = Char(Swig_name_make(p, null, Getattr(p, "name"), null, null));
    }

    translatedComment += "<param name=\"" + name + "\">";

    translatedComment += translateSubtree(tag);
    eraseTrailingSpaceNewLines(ref translatedComment);

    translatedComment += "</param> \n";
  }

  protected void handleTagReturn(DoxygenEntity tag, ref string translatedComment, string arg) {
    using var indent = new IndentGuard(ref translatedComment, ref m_indent);

    translatedComment += "<returns>";
    translatedComment += translateSubtree(tag);
    eraseTrailingSpaceNewLines(ref translatedComment);
    translatedComment += "</returns> \n";
  }

  protected void handleTagException(DoxygenEntity tag, ref string translatedComment, string arg) {
    using var indent = new IndentGuard(ref translatedComment, ref m_indent);

    DoxygenEntity paramNameEntity = tag.entityList[0];  // C++ is undefined for an empty list. C# throws.
    tag.entityList.RemoveAt(0);

    string paramName = paramNameEntity.data;

    string paramType = getParamType(paramName);
    string paramValue = getParamValue(paramName);

    translatedComment += CSharpFormat.enabled ? "<remarks>Throws " + Escape(paramName) + ": " : "<exception cref=\"" + paramName + "\">";

    translatedComment += translateSubtree(tag);
    eraseTrailingSpaceNewLines(ref translatedComment);

    translatedComment += CSharpFormat.enabled ? "</remarks>\n" : "</exception> \n";
  }

  protected void handleTagRef(DoxygenEntity tag, ref string translatedComment, string arg) {

    if (tag.entityList.Count == 0)
      return;

    string anchor = tag.entityList[0].data;
    tag.entityList.RemoveAt(0);
    string anchorText = anchor;

    int pos = anchorText.IndexOf('#');
    if (pos >= 0) {
      anchorText = anchorText.Substring(pos + 1);
    }

    if (tag.entityList.Count != 0) {
      anchorText = tag.entityList[0].data;
    }
    translatedComment += "\\ref " + Escape(anchorText);
  }

  protected void handleTagWrap(DoxygenEntity tag, ref string translatedComment, string arg) {
    if (tag.entityList.Count > 0) { // do not include empty tags
      string tagData = translateSubtree(tag);
      // wrap the thing, ignoring whitespace
      string trimmedData = tagData.TrimEnd('\n', '\t', ' ');
      if (trimmedData.Length > 0 && trimmedData.Length != tagData.Length)
        translatedComment += arg + tagData.Substring(0, trimmedData.Length) + arg + tagData.Substring(trimmedData.Length);
      else
        translatedComment += arg + tagData + arg;
    }
  }

  protected void handleDoxyHtmlTag(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    if (htmlTagArgs == "/") {
      // end html tag, for example "</ul>
      // translatedComment += "</" + arg.substr(1) + ">";
    } else {
      translatedComment += arg + Escape(htmlTagArgs);
    }
  }

  // Does not output params of HTML tag, for example in <table border='1'>
  // 'border=1' is not written to output.
  protected void handleDoxyHtmlTagNoParam(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    if (htmlTagArgs == "/") {
      // end html tag, for example "</ul>
    } else {
      translatedComment += arg;
    }
  }

  // Translates tag <a href = "url">text</a> to: text ("url").
  protected void handleDoxyHtmlTag_A(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    if (htmlTagArgs == "/") {
      // end html tag, "</a>
      translatedComment += " (" + Escape(m_url) + ')';
      m_url = "";
    } else {
      m_url = "";
      int pos = htmlTagArgs.IndexOf('=');
      if (pos >= 0) {
        m_url = htmlTagArgs.Substring(pos + 1);
      }
      translatedComment += arg;
    }
  }

  // Handles HTML tags, which are translated to markdown-like syntax, for example
  // <i>text</i>  -->  _text_. Appends arg for start HTML tag and end HTML tag.
  protected void handleDoxyHtmlTag2(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    if (htmlTagArgs == "/") {
      // end html tag, for example "</em>
      translatedComment += arg;
    } else {
      translatedComment += arg;
    }
  }

  // Handles HTML table, tag <tr>
  protected void handleDoxyHtmlTag_tr(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    int nlPos = translatedComment.LastIndexOf('\n');
    if (htmlTagArgs == "/") {
      // end tag, </tr> appends vertical table line '|'
      translatedComment += '|';
      if (nlPos >= 0) {
        int startOfTableLinePos = nlPos + 1;
        while (startOfTableLinePos < translatedComment.Length && " \t".IndexOf(translatedComment[startOfTableLinePos]) >= 0)
          startOfTableLinePos++;
        if (startOfTableLinePos < translatedComment.Length) {
          m_tableLineLen = translatedComment.Length - startOfTableLinePos;
        }
      }
    } else {
      if (m_prevRowIsTH) {
        // if previous row contained <th> tag, add horizontal separator
        // but first get leading spaces, because they'll be needed for the next row
        int numLeadingSpaces = translatedComment.Length - nlPos - 1;

        translatedComment += new string('-', m_tableLineLen) + '\n';

        if (nlPos >= 0) {
          translatedComment += new string(' ', numLeadingSpaces);
        }
        m_prevRowIsTH = false;
      }
    }
  }

  // Handles HTML table, tag <th>
  protected void handleDoxyHtmlTag_th(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    if (htmlTagArgs == "/") {
      // end tag, </th> is ignored
    } else {
      translatedComment += '|';
      m_prevRowIsTH = true;
    }
  }

  // Handles HTML table, tag <td>
  protected void handleDoxyHtmlTag_td(DoxygenEntity tag, ref string translatedComment, string arg) {
    string htmlTagArgs = tag.data;
    if (htmlTagArgs == "/") {
      // end tag, </td> is ignored
    } else {
      translatedComment += '|';
    }
  }

  // Handles HTML entities recognized by Doxygen, like &lt;, &copy;, ...
  protected void handleHtmlEntity(DoxygenEntity tag, ref string translatedComment, string arg) {
    // html entities
    translatedComment += Escape(arg);
  }

  protected void handleNewLine(DoxygenEntity tag, ref string translatedComment, string arg) {
    trimWhitespace(ref translatedComment);

    translatedComment += "\n";

    if (m_indent.Length != 0)
      translatedComment += m_indent;
  }

  /*
   * Simple helper function that calculates correct parameter type
   * of the node stored in 'currentNode'
   * If param with specified name is not found, empty string is returned
   */
  protected string getParamType(string name) {
    string type = "";

    ParmList plist = CopyParmList(Getattr(currentNode, "parms"));
    for (Parm p = plist; p != null; p = nextSibling(p)) {
      Doh pname = Getattr(p, "name");
      if (pname != null && Char(pname) == name) {
        type = getCSharpDocType(p, pname);
        break;
      }
    }
    Delete(plist);
    return type;
  }

  /*
   * Simple helper function to retrieve the parameter value
   */
  protected string getParamValue(string name) {
    string value = "";

    ParmList plist = CopyParmList(Getattr(currentNode, "parms"));
    for (Parm p = plist; p != null; p = nextSibling(p)) {
      Doh pname = Getattr(p, "name");
      if (pname != null && Char(pname) == name) {
        Doh pval = Getattr(p, "value");
        if (pval != null)
          value = Char(pval);
        break;
      }
    }
    Delete(plist);
    return value;
  }

  /*
   * Returns true, if the given parameter exists in the current node
   * (for example param is a name of function parameter). If feature
   * 'doxygen:nostripparams' is set, then this method always returns
   * true - parameters are copied to output regardless of presence in
   * function params list.
   */
  private bool paramExists(string param) {

    if (GetFlag(currentNode, "feature:doxygen:nostripparams")) {
      return true;
    }

    ParmList plist = CopyParmList(Getattr(currentNode, "parms"));

    for (Parm p = plist; p != null;) {

      if (Getattr(p, "name") != null && Char(Getattr(p, "name")) == param) {
        return true;
      }
      /* doesn't seem to work always: in some cases (especially for 'self' parameters)
       * tmap:in is present, but tmap:in:next is not and so this code skips all the parameters
       */
      // p = Getattr(p, "tmap:in") ? Getattr(p, "tmap:in:next") : nextSibling(p);
      p = nextSibling(p);
    }

    Delete(plist);

    return false;
  }

  private void fillStaticTables() {
    if (tagHandlers.Count > 0)  // fill only once
      return;

    tagHandlers["a"] = make_handler(handleTagWrap, "*");
    tagHandlers["b"] = make_handler(handleTagWrap, "**");
    // \c command is translated as single quotes around next word
    tagHandlers["c"] = make_handler(handleTagWrap, "``");
    tagHandlers["cite"] = make_handler(handleTagWrap, "'");
    tagHandlers["e"] = make_handler(handleTagWrap, "*");
    // these commands insert just a single char, some of them need to be escaped
    tagHandlers["$"] = make_handler(handleTagChar);
    tagHandlers["@"] = make_handler(handleTagChar);
    tagHandlers["\\"] = make_handler(handleTagChar);
    tagHandlers["<"] = make_handler(handleTagCharReplace, "&lt;");
    tagHandlers[">"] = make_handler(handleTagCharReplace, "&gt;");
    tagHandlers["&"] = make_handler(handleTagCharReplace, "&amp;");
    tagHandlers["#"] = make_handler(handleTagChar);
    tagHandlers["%"] = make_handler(handleTagChar);
    tagHandlers["~"] = make_handler(handleTagCharReplace, "\\~");
    tagHandlers["\""] = make_handler(handleTagChar);
    tagHandlers["."] = make_handler(handleTagChar);
    tagHandlers["::"] = make_handler(handleTagChar);
    // these commands are stripped out, and only their content is printed
    tagHandlers["attention"] = make_handler(handleParagraph, "remarks");
    tagHandlers["author"] = make_handler(handleTagWord, "Author");
    tagHandlers["authors"] = make_handler(handleTagWord, "Author");
    tagHandlers["brief"] = make_handler(handleSummary);
    tagHandlers["bug"] = make_handler(handleTagWord, "Bug:");
    tagHandlers["code"] = make_handler(handleCode);
    tagHandlers["copyright"] = make_handler(handleParagraph, "remarks");
    tagHandlers["date"] = make_handler(handleTagWord, "Date");
    tagHandlers["deprecated"] = make_handler(handleTagWord, "Deprecated");
    tagHandlers["details"] = make_handler(handleParagraph, "remarks");
    tagHandlers["em"] = make_handler(handleTagWrap, "*");
    tagHandlers["example"] = make_handler(handleTagWord, "Example");
    tagHandlers["exception"] = tagHandlers["throw"] = tagHandlers["throws"] = make_handler(handleTagException);
    tagHandlers["htmlonly"] = make_handler(handleNotHandled);
    tagHandlers["invariant"] = make_handler(handleNotHandled);
    tagHandlers["latexonly"] = make_handler(handleNotHandled);
    tagHandlers["link"] = make_handler(handleNotHandled);
    tagHandlers["manonly"] = make_handler(handleNotHandled);
    tagHandlers["note"] = make_handler(handleNotHandled);
    tagHandlers["p"] = make_handler(handleTagWrap, "``");
    tagHandlers["partofdescription"] = make_handler(handleNotHandled);
    tagHandlers["rtfonly"] = make_handler(handleNotHandled);
    tagHandlers["remark"] = make_handler(handleParagraph, "remarks");
    tagHandlers["remarks"] = make_handler(handleParagraph, "remarks");
    tagHandlers["sa"] = make_handler(handleTagSee);
    tagHandlers["see"] = make_handler(handleTagSee);
    tagHandlers["since"] = make_handler(handleNotHandled);
    tagHandlers["short"] = make_handler(handleNotHandled);
    tagHandlers["todo"] = make_handler(handleTagWord, "TODO");
    tagHandlers["version"] = make_handler(handleTagWord, "Version");
    tagHandlers["verbatim"] = make_handler(handleVerbatimBlock);
    tagHandlers["warning"] = make_handler(handleLine, "remarks");
    tagHandlers["xmlonly"] = make_handler(handleNotHandled);
    // these commands have special handlers
    tagHandlers["arg"] = make_handler(handleAddList);
    tagHandlers["cond"] = make_handler(handleIgnore);
    tagHandlers["else"] = make_handler(handleIgnore);
    tagHandlers["elseif"] = make_handler(handleIgnore);
    tagHandlers["endcond"] = make_handler(handleIgnore);
    tagHandlers["if"] = make_handler(handleIgnore);
    tagHandlers["ifnot"] = make_handler(handleIgnore);
    tagHandlers["image"] = make_handler(handleIgnore);
    tagHandlers["li"] = make_handler(handleIgnore);
    tagHandlers["overload"] = make_handler(handleIgnore);

    tagHandlers["par"] = make_handler(handleTagWord, "Title");
    tagHandlers["param"] = tagHandlers["tparam"] = make_handler(handleTagParam);
    tagHandlers["ref"] = make_handler(handleTagRef);
    tagHandlers["result"] = tagHandlers["return"] = tagHandlers["returns"] = make_handler(handleTagReturn);

    // this command just prints its contents
    // (it is internal command of swig's parser, contains plain text)
    tagHandlers["plainstd::string"] = make_handler(handlePlainString);
    tagHandlers["plainstd::endl"] = make_handler(handleNewLine);
    tagHandlers["n"] = make_handler(handleNewLine);

    // \f commands output literal Latex formula, which is still better than nothing.
    tagHandlers["f$"] = tagHandlers["f["] = tagHandlers["f{"] = make_handler(handleMath);

    // HTML tags
    tagHandlers["<a"] = make_handler(handleDoxyHtmlTag_A);
    tagHandlers["<b"] = make_handler(handleDoxyHtmlTag2, "**");
    tagHandlers["<blockquote"] = make_handler(handleDoxyHtmlTag_A, "Quote: ");
    tagHandlers["<body"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<br"] = make_handler(handleDoxyHtmlTag, "\n");

    // there is no formatting for this tag as it was deprecated in HTML 4.01 and
    // not used in HTML 5
    tagHandlers["<center"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<caption"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<code"] = make_handler(handleDoxyHtmlTag2, "``");

    tagHandlers["<dl"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<dd"] = make_handler(handleDoxyHtmlTag, "    ");
    tagHandlers["<dt"] = make_handler(handleDoxyHtmlTag);

    tagHandlers["<dfn"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<div"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<em"] = make_handler(handleDoxyHtmlTag2, "**");
    tagHandlers["<form"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<hr"] = make_handler(handleDoxyHtmlTag, "--------------------------------------------------------------------\n");
    tagHandlers["<h1"] = make_handler(handleDoxyHtmlTag, "# ");
    tagHandlers["<h2"] = make_handler(handleDoxyHtmlTag, "## ");
    tagHandlers["<h3"] = make_handler(handleDoxyHtmlTag, "### ");
    tagHandlers["<i"] = make_handler(handleDoxyHtmlTag2, "*");
    tagHandlers["<input"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<img"] = make_handler(handleDoxyHtmlTag, "Image:");
    tagHandlers["<li"] = make_handler(handleDoxyHtmlTag, "* ");
    tagHandlers["<meta"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<multicol"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<ol"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<p"] = make_handler(handleDoxyHtmlTag, "\n");
    tagHandlers["<pre"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<small"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<span"] = make_handler(handleDoxyHtmlTag2, "'");
    tagHandlers["<strong"] = make_handler(handleDoxyHtmlTag2, "**");

    // make a space between text and super/sub script.
    tagHandlers["<sub"] = make_handler(handleDoxyHtmlTag, " ");
    tagHandlers["<sup"] = make_handler(handleDoxyHtmlTag, " ");

    tagHandlers["<table"] = make_handler(handleDoxyHtmlTagNoParam);
    tagHandlers["<td"] = make_handler(handleDoxyHtmlTag_td);
    tagHandlers["<th"] = make_handler(handleDoxyHtmlTag_th);
    tagHandlers["<tr"] = make_handler(handleDoxyHtmlTag_tr);
    tagHandlers["<tt"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<kbd"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<ul"] = make_handler(handleDoxyHtmlTag);
    tagHandlers["<var"] = make_handler(handleDoxyHtmlTag2, "*");

    // HTML entities
    tagHandlers["&copy"] = make_handler(handleHtmlEntity, "(C)");
    tagHandlers["&trade"] = make_handler(handleHtmlEntity, " TM");
    tagHandlers["&reg"] = make_handler(handleHtmlEntity, "(R)");
    tagHandlers["&lt"] = make_handler(handleHtmlEntity, "<");
    tagHandlers["&gt"] = make_handler(handleHtmlEntity, ">");
    tagHandlers["&amp"] = make_handler(handleHtmlEntity, "&");
    tagHandlers["&apos"] = make_handler(handleHtmlEntity, "'");
    tagHandlers["&quot"] = make_handler(handleHtmlEntity, "\"");
    tagHandlers["&lsquo"] = make_handler(handleHtmlEntity, "`");
    tagHandlers["&rsquo"] = make_handler(handleHtmlEntity, "'");
    tagHandlers["&ldquo"] = make_handler(handleHtmlEntity, "\"");
    tagHandlers["&rdquo"] = make_handler(handleHtmlEntity, "\"");
    tagHandlers["&ndash"] = make_handler(handleHtmlEntity, "-");
    tagHandlers["&mdash"] = make_handler(handleHtmlEntity, "--");
    tagHandlers["&nbsp"] = make_handler(handleHtmlEntity, " ");
    tagHandlers["&times"] = make_handler(handleHtmlEntity, "x");
    tagHandlers["&minus"] = make_handler(handleHtmlEntity, "-");
    tagHandlers["&sdot"] = make_handler(handleHtmlEntity, ".");
    tagHandlers["&sim"] = make_handler(handleHtmlEntity, "~");
    tagHandlers["&le"] = make_handler(handleHtmlEntity, "<=");
    tagHandlers["&ge"] = make_handler(handleHtmlEntity, ">=");
    tagHandlers["&larr"] = make_handler(handleHtmlEntity, "<--");
    tagHandlers["&rarr"] = make_handler(handleHtmlEntity, "-->");
  }

  private static (tagHandler, string) make_handler(tagHandler handler) {
    return (handler, "");
  }

  private static (tagHandler, string) make_handler(tagHandler handler, string arg) {
    return (handler, arg);
  }
}

// The functions are internal, because CSharpDocConverter uses them.
public static partial class csharpdoc_cxx {
  // Return the type as it should appear in the output documentation.
  internal static string getCSharpDocType(Node n, Doh lname) {
    string type = "";

    Doh s = Swig_typemap_lookup("doctype", n, lname, null);
    if (s == null) {
      Doh t = Getattr(n, "type");
      if (t != null)
        s = SwigType_str(t, "");
    }

    if (s == null)
      return type;

    type = Char(s);

    Delete(s);

    return type;
  }

  internal static void replaceAll(ref string src, string token, string replace) {
    int pos = src.IndexOf(token, StringComparison.Ordinal);

    while (pos >= 0) {
      src = src.Remove(pos, token.Length).Insert(pos, replace);
      pos = src.IndexOf(token, pos + replace.Length, StringComparison.Ordinal);
    }
  }

  internal static void trimWhitespace(ref string s) {
    s = s.TrimEnd(' ');
  }

  // Erase the first character in the string if it is a newline
  internal static void eraseLeadingNewLine(ref string s) {
    if (s.Length != 0 && s[0] == '\n')
      s = s.Substring(1);
  }

  // Erase the first character in the string if it is a newline
  internal static void eraseAllNewLine(ref string str) {
    for (int i = 0; i < str.Length; i++) {
      // if the character is a newline character
      if (str[i] == '\n') {
        // remove the character
        str = str.Remove(i, 1);
        // decrement the index to account for the removed character
        i--;
      }
    }
  }

  // Erase last characters in the string if it is a newline or a space
  internal static void eraseTrailingSpaceNewLines(ref string s) {
    while (s.Length != 0 && (s[s.Length - 1] == '\n' || s[s.Length - 1] == ' '))
      s = s.Substring(0, s.Length - 1);
  }

  // escape some characters which cannot appear as it in C# comments
  internal static void escapeSpecificCharacters(ref string str) {
    for (int i = 0; i < str.Length; i++) {
      if (str[i] == '<') {
        str = str.Remove(i, 1).Insert(i, "&lt;");
      } else if (str[i] == '>') {
        str = str.Remove(i, 1).Insert(i, "&gt;");
      } else if (str[i] == '&') {
        str = str.Remove(i, 1).Insert(i, "&amp;");
      }
    }
  }

  // Check the generated docstring line by line and make sure that any
  // code and verbatim blocks have an empty line preceding them, which
  // is necessary for Sphinx.  Additionally, this strips any empty lines
  // appearing at the beginning of the docstring.
  internal static string padCodeAndVerbatimBlocks(string docString) {
    string result = "";

    int lineStart = 0;

    // Initialize to false because there is no previous line yet
    bool lastLineWasNonBlank = false;

    while (lineStart < docString.Length) {
      int nl = docString.IndexOf('\n', lineStart);
      string line = nl < 0 ? docString.Substring(lineStart) : docString.Substring(lineStart, nl - lineStart);
      lineStart = nl < 0 ? docString.Length : nl + 1;

      if (result.Length != 0) {
        // Terminate the previous line
        result += '\n';
      }

      int pos = 0;
      while (pos < line.Length && (line[pos] == ' ' || line[pos] == '\t'))
        pos++;
      if (pos == line.Length) {
        lastLineWasNonBlank = false;
      } else {
        string rest = line.Substring(pos);
        if (lastLineWasNonBlank && (rest.StartsWith(".. code-block", StringComparison.Ordinal) || rest.StartsWith(".. math", StringComparison.Ordinal) || rest.StartsWith(">>>", StringComparison.Ordinal))) {
          // Must separate code or math blocks from the previous line
          result += '\n';
        }
        lastLineWasNonBlank = true;
      }

      result += line;
    }
    return result;
  }
}
