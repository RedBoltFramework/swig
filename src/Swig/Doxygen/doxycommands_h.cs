global using static Swig.doxycommands_h;

namespace Swig;

public static class doxycommands_h {
  // doxy commands are not processed inside this block
  public const string CMD_HTML_ONLY = "htmlonly";
  // doxy commands are not processed inside this block
  public const string CMD_VERBATIM = "verbatim";
  public const string CMD_CODE = "code";
  public const string CMD_LATEX_1 = "f$";
  public const string CMD_LATEX_2 = "f{";
  public const string CMD_LATEX_3 = "f[";
  public const string CMD_END_HTML_ONLY = "endhtmlonly";
  public const string CMD_END_VERBATIM = "endverbatim";
  public const string CMD_END_CODE = "endcode";
  public const string CMD_END_LATEX_1 = "f$";
  public const string CMD_END_LATEX_2 = "f}";
  public const string CMD_END_LATEX_3 = "f]";

  public static readonly string[] sectionIndicators = {"attention", "author",  "authors", "brief",     "bug",    "cond",   "date",      "deprecated", "details", "else",
                                                       "elseif",    "endcond", "endif",   "exception", "if",     "ifnot",  "invariant", "note",       "par",     "param",
                                                       "tparam",    "post",    "pre",     "remarks",   "remark", "result", "return",    "returns",    "retval",  "sa",
                                                       "see",       "since",   "test",    "throw",     "throws", "todo",   "version",   "warning",    "xrefitem"};

  public static readonly int sectionIndicatorsSize = sectionIndicators.Length;

  /* All of the doxygen commands divided up by how they are parsed */
  public static readonly string[] simpleCommands = {
    // the first line are escaped chars, except \~, which is a language ID command.
    "n",
    "$",
    "@",
    "\\",
    "&",
    "~",
    "<",
    ">",
    "#",
    "%",
    "\"",
    ".",
    "::",
    // Member groups, which we currently ignore.
    "{",
    "}",
    "endcond",
    "callgraph",
    "callergraph",
    "showinitializer",
    "hideinitializer",
    "internal",
    "nosubgrouping",
    "public",
    "publicsection",
    "private",
    "privatesection",
    "protected",
    "protectedsection",
    "tableofcontents"};

  public static readonly int simpleCommandsSize = simpleCommands.Length;

  public static readonly string[] commandWords = {"a",           "b",           "c",           "e",       "em",          "p",        "def",           "enum",        "package",
                                                  "relates",     "namespace",   "relatesalso", "anchor",  "dontinclude", "include",  "includelineno", "copydoc",     "copybrief",
                                                  "copydetails", "verbinclude", "htmlinclude", "extends", "implements",  "memberof", "related",       "relatedalso", "cite"};

  public static readonly int commandWordsSize = commandWords.Length;

  public static readonly string[] commandLines = {"addindex", "fn", "name", "line", "var", "skipline", "typedef", "skip", "until", "property"};

  public static readonly int commandLinesSize = commandLines.Length;

  public static readonly string[] commandParagraph = {
    "partofdescription", "result",    "return",     "returns", "remarks", "remark",  "since",   "test", "sa",  "see",       "pre",   "post",
    "details",           "invariant", "deprecated", "date",    "note",    "warning", "version", "todo", "bug", "attention", "brief", "author",
    "authors",           "copyright", "short"};

  public static readonly int commandParagraphSize = commandParagraph.Length;

  public static readonly string[] commandEndCommands = {CMD_HTML_ONLY, "latexonly", "manonly", "xmlonly", "link", "rtfonly"};

  public static readonly int commandEndCommandsSize = commandEndCommands.Length;

  public static readonly string[] commandWordParagraphs = {"param", "tparam", "throw", "throws", "retval", "exception", "example"};

  public static readonly int commandWordParagraphsSize = commandWordParagraphs.Length;

  public static readonly string[] commandWordLines = {"page", "subsection", "subsubsection", "section", "paragraph", "defgroup", "snippet", "mainpage"};

  public static readonly int commandWordLinesSize = commandWordLines.Length;

  public static readonly string[] commandWordOWordOWords = {"category", "class", "protocol", "interface", "struct", "union"};

  public static readonly int commandWordOWordOWordsSize = commandWordOWordOWords.Length;

  public static readonly string[] commandOWords = {"dir", "file", "cond"};

  public static readonly int commandOWordsSize = commandOWords.Length;

  public static readonly string[] commandErrorThrowings = {"annotatedclassstd::list",
                                                           "classhierarchy",
                                                           "define",
                                                           "functionindex",
                                                           "header",
                                                           "headerfilestd::list",
                                                           "inherit",
                                                           "l",
                                                           "postheader",
                                                           "endcode",
                                                           "enddot",
                                                           "endmsc",
                                                           "endhtmlonly",
                                                           "endlatexonly",
                                                           "endmanonly",
                                                           "endlink",
                                                           "endverbatim",
                                                           "endxmlonly",
                                                           "f]",
                                                           "f}",
                                                           "endif",
                                                           "else",
                                                           "endrtfonly"};

  public static readonly int commandErrorThrowingsSize = commandErrorThrowings.Length;

  public static readonly string[] commandUniques = {"xrefitem", "arg",        "ingroup",    "par", "headerfile", "overload", "weakgroup", "ref",  "subpage",
                                                    "dotfile",  "image",      "addtogroup", "li",  "if",         "ifnot",    "elseif",    "else", "mscfile",
                                                    "code",     CMD_VERBATIM, "f{",         "f[",  "f$",         "dot",      "msc"};

  public static readonly int commandUniquesSize = commandUniques.Length;

  // These HTML commands are transformed when producing output in other formats.
  // Other commands are left intact, but '<' and '> are replaced with entities in HTML
  // output. So <varName> appears as &lt;varName&gt; in HTML output. The same
  // behavior must be repeated by SWIG. See Doxygen doc for the list of commands.
  // '<' is prepended to distinguish HTML tags from Doxygen commands.
  public static readonly string[] commandHtml = {"<a",     "<b",    "<blockquote", "<body", "<br", "<center", "<caption", "<code", "<dd",     "<dfn",   "<div",
                                                 "<dl",    "<dt",   "<em",         "<form", "<hr", "<h1",     "<h2",      "<h3",   "<i",      "<input", "<img",
                                                 "<li",    "<meta", "<multicol",   "<ol",   "<p",  "<pre",    "<small",   "<span", "<strong", "<sub",   "<sup",
                                                 "<table", "<td",   "<th",         "<tr",   "<tt", "<kbd",    "<ul",      "<var"};

  public static readonly int commandHtmlSize = commandHtml.Length;

  // Only entities which are translatable to plain text are used here. Others
  // are copied unchanged to output.
  public static readonly string[] commandHtmlEntities = {
    "&copy",   // (C)
    "&trade",  // (TM)
    "&reg",    // (R)
    "&lt",     // less-than symbol
    "&gt",     // greater-than symbol
    "&amp",    // ampersand
    "&apos",   // single quotation mark (straight)
    "&quot",   // double quotation mark (straight)
    "&lsquo",  // left single quotation mark
    "&rsquo",  // right single quotation mark
    "&ldquo",  // left double quotation mark
    "&rdquo",  // right double quotation mark
    "&ndash",  // n-dash (for numeric ranges, e.g. 2–8)
    "&mdash",  // --
    "&nbsp",   //
    "&times",  // x
    "&minus",  // -
    "&sdot",   // .
    "&sim",    // ~
    "&le",     // <=
    "&ge",     // >=
    "&larr",   // <--
    "&rarr"    // -->
  };

  public static readonly int commandHtmlEntitiesSize = commandHtmlEntities.Length;
}
