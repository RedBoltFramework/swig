global using static Swig.cscanner_c;
using static Swig.parser_h;

namespace Swig;

public static partial class cscanner_c {
  /* -----------------------------------------------------------------------------
   * This file is part of SWIG, which is licensed as a whole under version 3
   * (or any later version) of the GNU General Public License. Some additional
   * terms also apply to certain portions of SWIG. The full details of the SWIG
   * license and copyrights can be found in the LICENSE and COPYRIGHT files
   * included with the SWIG source code as distributed by the SWIG developers
   * and at https://www.swig.org/legal.html.
   *
   * cscanner.c
   *
   * SWIG tokenizer.  This file is a wrapper around the generic C scanner
   * found in Swig/scanner.c.   Extra logic is added both to accommodate the
   * bison-based grammar and certain peculiarities of C++ parsing (e.g.,
   * operator overloading, typedef resolution, etc.).  This code also splits
   * C identifiers up into keywords and SWIG directives.
   * ----------------------------------------------------------------------------- */

  /* Scanner object */
  private static Scanner scan = null; // REVIEW: Scanner type and its Scanner_* functions are not in DOH; no port file seen.

  /* Global string containing C code. Used by the parser to grab code blocks */
  public static Doh scanner_ccode = null;

  /* The main file being parsed */
  private static Doh main_input_file = null;

  /* Error reporting/location information */
  public static int cparse_line = 1;
  public static Doh cparse_file = null;
  public static int cparse_start_line = 0;

  /* C++ mode */
  public static int cparse_cplusplus = 0;

  /* Generate C++ compatible code when wrapping C code */
  public static int cparse_cplusplusout = 0;

  /* To allow better error reporting */
  public static Doh cparse_unknown_directive = null;

  // Default-initialised instances of token types to avoid uninitialised fields.
  // The compiler will initialise all fields to zero or NULL for us.

  private static Define default_dtype = new();

  /* Private vars */
  private static int scan_init = 0;
  private static int num_brace = 0;
  private static int num_paren = 0;
  private static int last_id = 0;
  private static int rename_active = 0;
  /* Set while the last tokens yylex() returned are an '=', optionally followed by the '::' of '::new', as the grammar
   * only parses a new-expression as the whole of an initialiser or a default argument. */
  private static int new_expression_can_start = 0;
  /* Set while the last tokens yylex() returned are a '[' optionally followed by array qualifiers, as C99 only allows
   * 'static' and type qualifiers at the start of an array declarator's brackets, as in 'int a[static const 3]'. */
  private static int array_qualifier_can_start = 0;

  /* Doxygen comments scanning */
  public static int scan_doxygen_comments = 0;

  /* The typedef enum of yylook(), moved to class scope because C# has no local enum. */
  private enum comment_kind_t { DOX_COMMENT_PRE = -1, DOX_COMMENT_NONE, DOX_COMMENT_POST }

  private static readonly string[] isStructuralDoxygen_structuralTags = {
    "addtogroup", "callgraph", "callergraph",   "category", "def",     "defgroup", "dir",      "example", "file",        "headerfile",      "internal",
    "mainpage",   "name",      "nosubgrouping", "overload", "package", "page",     "protocol", "relates", "relatesalso", "showinitializer", "weakgroup",
  };

  private static bool isStructuralDoxygen(Doh s) {
    int n;
    int slashPointer = Strchr(s, '\\');
    int atPointer = Strchr(s, '@');
    if (slashPointer < 0 && atPointer < 0)
      return false;
    else if (slashPointer < 0)
      slashPointer = atPointer;

    slashPointer++; /* skip backslash or at sign */
    string sp = Char(s).Substring(slashPointer);

    for (n = 0; n < isStructuralDoxygen_structuralTags.Length; n++) {
      int len = isStructuralDoxygen_structuralTags[n].Length;
      if (strncmp(sp, isStructuralDoxygen_structuralTags[n], len) == 0) {
        /* Take care to avoid false positives with prefixes of other tags. */
        if (At(sp, len) == '\0' || isspace(At(sp, len)))
          return true;
      }
    }

    return false;
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_cplusplus()
   * ----------------------------------------------------------------------------- */

  public static void Swig_cparse_cplusplus(int v) {
    cparse_cplusplus = v;
  }

  /* -----------------------------------------------------------------------------
   * Swig_cparse_cplusplusout()
   * ----------------------------------------------------------------------------- */

  public static void Swig_cparse_cplusplusout(int v) {
    cparse_cplusplusout = v;
  }

  /* ----------------------------------------------------------------------------
   * scanner_init()
   *
   * Initialize buffers
   * ------------------------------------------------------------------------- */

  private static void scanner_init() {
    scan = NewScanner(); // REVIEW: NewScanner is not in DOH.
    Scanner_idstart(scan, "%");
    scan_init = 1;
    scanner_ccode = NewStringEmpty();
  }

  /* ----------------------------------------------------------------------------
   * scanner_file(DOHFile *f)
   *
   * Start reading from new file
   * ------------------------------------------------------------------------- */
  public static void scanner_file(File f) {
    if (scan_init == 0)
      scanner_init();
    Scanner_clear(scan);
    Scanner_push(scan, f);
  }

  /* ----------------------------------------------------------------------------
   * scanner_start_inline(String *text, int line)
   *
   * Take a chunk of text and recursively feed it back into the scanner.  Used
   * by the %inline directive.
   * ------------------------------------------------------------------------- */

  public static void scanner_start_inline(Doh text, int line) {
    Doh stext = Copy(text);

    Seek(stext, 0, SEEK_SET); // REVIEW: SEEK_SET is a C constant, not in DOH; value 0 assumed.
    Setfile(stext, cparse_file);
    Setline(stext, line);
    Scanner_push(scan, stext);
    Delete(stext);
  }

  /* -----------------------------------------------------------------------------
   * skip_balanced()
   *
   * Skips a piece of code enclosed in begin/end symbols such as '{...}' or
   * (...).  Ignores symbols inside comments or strings.
   *
   * Returns 0 if successfully skipped, -1 if EOF found first.
   * ----------------------------------------------------------------------------- */

  public static int skip_balanced(int startchar, int endchar) {
    int start_line = Scanner_line(scan);
    Clear(scanner_ccode);

    if (Scanner_skip_balanced(scan, startchar, endchar) < 0) {
      Swig_error(cparse_file, start_line, "Missing '%c'. Reached end of input.\n", endchar); // REVIEW: Swig_error and Swig_warning are not in DOH.
      return -1;
    }

    cparse_line = Scanner_line(scan);
    cparse_file = Scanner_file(scan);
    /* The skipped code ends with endchar, so a '[' that yylex() returned is no longer the last token */
    array_qualifier_can_start = 0;

    Append(scanner_ccode, Scanner_text(scan));
    if (endchar == '}')
      num_brace--;
    else if (endchar == ')')
      num_paren--;
    return 0;
  }

  /* -----------------------------------------------------------------------------
   * bracket_depth_outside()
   *
   * Returns the bracket depth outside a group whose opening bracket, startchar,
   * is the last token the parser has read, for skip_to_bracket_depth().  Only the
   * difference between two counts of '(' brackets is meaningful.
   * ----------------------------------------------------------------------------- */

  public static BracketDepth bracket_depth_outside(int startchar) {
    BracketDepth depth;
    depth.paren = num_paren - (startchar == '(' ? 1 : 0); // REVIEW: struct BracketDepth is not in the port.
    depth.brace = num_brace - (startchar == '{' ? 1 : 0);
    return depth;
  }

  /* -----------------------------------------------------------------------------
   * skip_to_bracket_depth()
   *
   * Recovers from a syntax error inside a group enclosed in startchar/endchar by
   * skipping the rest of it, however deeply nested inside it the error was, until
   * the count of brackets endchar closes is back down to that in depth, taken by
   * bracket_depth_outside() at the group's opening bracket.  Nothing is skipped if
   * the group is closed.  As the code skipped may close brackets of the other
   * kind that the parser has read inside the group, such as a '{' the error was
   * found at, both counts are set back to depth.  The code skipped is not kept.
   *
   * Returns 0 if successfully skipped, -1 if EOF found first.
   * ----------------------------------------------------------------------------- */

  public static int skip_to_bracket_depth(int startchar, int endchar, BracketDepth depth) {
    ref int count = ref (endchar == '}' ? ref num_brace : ref num_paren);
    int outside = endchar == '}' ? depth.brace : depth.paren;
    while (count > outside) {
      if (skip_balanced(startchar, endchar) < 0)
        return -1;
    }
    num_paren = depth.paren;
    num_brace = depth.brace;
    Clear(scanner_ccode);
    return 0;
  }

  /* -----------------------------------------------------------------------------
   * get_raw_text_balanced()
   *
   * Returns raw text between 2 braces, or NULL when the closing bracket is missing
   * ----------------------------------------------------------------------------- */

  public static Doh get_raw_text_balanced(int startchar, int endchar) {
    int start_line = Scanner_line(scan);
    Doh code = Scanner_get_raw_text_balanced(scan, startchar, endchar);
    if (code == null)
      Swig_error(cparse_file, start_line, "Missing '%c'. Reached end of input.\n", endchar);
    return code;
  }

  /* -----------------------------------------------------------------------------
   * get_raw_text_to_semicolon()
   *
   * Returns the raw text up to, but not including, the semicolon ending the current declaration
   * ----------------------------------------------------------------------------- */

  public static Doh get_raw_text_to_semicolon() {
    return Scanner_get_raw_text_to_semicolon(scan);
  }

  /* -----------------------------------------------------------------------------
   * skip_to_initializer_end()
   *
   * Skips the rest of an initializer or default argument, up to but not including
   * the ',', ';' or ')' that ends it, and returns its raw text, or NULL after
   * reporting an error if the end of input is reached first.  If 'after_token' is
   * set, the rest starts with the token scanned last, which the parser read ahead
   * and discarded, and the text returned starts with that token's text.
   * ----------------------------------------------------------------------------- */

  public static Doh skip_to_initializer_end(int after_token) {
    int start_line = Scanner_line(scan);
    Doh token = after_token != 0 ? Copy(Scanner_text(scan)) : null;
    Doh code = Scanner_skip_to_initializer_end(scan);
    if (code == null) {
      Swig_error(cparse_file, start_line, "Missing ';' or ')'. Reached end of input.\n");
      Delete(token);
      return null;
    }
    if (token != null) {
      Insert(code, 0, token);
      Delete(token);
    }
    cparse_line = Scanner_line(scan);
    cparse_file = Scanner_file(scan);
    return code;
  }

  /* The literal tokens the scanner returns, each with the token the grammar is given for it and the T_* type code
   * of the literal.  yylook() needs the second column, yylex() the third and literal_type_code() the third given
   * the first, so the three are listed here once rather than as a switch statement in each of them. */

  private struct LiteralToken {
    public int scanner_token; /* SWIG_TOKEN_* the scanner returns */
    public int parser_token;  /* token yylook() returns to the grammar for it */
    public int type_code;     /* T_* type code of the literal */

    public LiteralToken(int scanner_token, int parser_token, int type_code) {
      this.scanner_token = scanner_token;
      this.parser_token = parser_token;
      this.type_code = type_code;
    }
  }

  private static readonly LiteralToken[] literal_tokens = {
    new LiteralToken(SWIG_TOKEN_INT,        NUM_INT,        T_INT       ), // REVIEW: SWIG_TOKEN_*, NUM_*, T_* constants are not in the port.
    new LiteralToken(SWIG_TOKEN_UINT,       NUM_UNSIGNED,   T_UINT      ),
    new LiteralToken(SWIG_TOKEN_LONG,       NUM_LONG,       T_LONG      ),
    new LiteralToken(SWIG_TOKEN_ULONG,      NUM_ULONG,      T_ULONG     ),
    new LiteralToken(SWIG_TOKEN_LONGLONG,   NUM_LONGLONG,   T_LONGLONG  ),
    new LiteralToken(SWIG_TOKEN_ULONGLONG,  NUM_ULONGLONG,  T_ULONGLONG ),
    new LiteralToken(SWIG_TOKEN_FLOAT,      NUM_FLOAT,      T_FLOAT     ),
    new LiteralToken(SWIG_TOKEN_DOUBLE,     NUM_DOUBLE,     T_DOUBLE    ),
    new LiteralToken(SWIG_TOKEN_LONGDOUBLE, NUM_LONGDOUBLE, T_LONGDOUBLE),
    new LiteralToken(SWIG_TOKEN_BOOL,       NUM_BOOL,       T_BOOL      ),
    new LiteralToken(SWIG_TOKEN_CHAR,       CHARCONST,      T_CHAR      ),
    new LiteralToken(SWIG_TOKEN_WCHAR,      WCHARCONST,     T_WCHAR     ),
    new LiteralToken(SWIG_TOKEN_STRING,     STRING,         T_STRING    ),
    new LiteralToken(SWIG_TOKEN_WSTRING,    WSTRING,        T_WSTRING   ),
  };

  /* The literal_tokens[] entry for the SWIG_TOKEN_* value 'tok', or 0 when the scanner token is not a literal. */

  private static LiteralToken? scanner_literal_token(int tok) {
    int i;
    for (i = 0; i < literal_tokens.Length; i++) {
      if (literal_tokens[i].scanner_token == tok)
        return literal_tokens[i];
    }
    return null;
  }

  /* The literal_tokens[] entry for the grammar token 'tok', or 0 when the token is not one a literal is passed to
   * the grammar as. */

  private static LiteralToken? parser_literal_token(int tok) {
    int i;
    for (i = 0; i < literal_tokens.Length; i++) {
      if (literal_tokens[i].parser_token == tok)
        return literal_tokens[i];
    }
    return null;
  }

  /* -----------------------------------------------------------------------------
   * promote_type()
   *
   * The C++ integral promotion of the T_* type code 't', which is the type an operand of an arithmetic
   * operator has after promotion.  Used by the expression grammar for its operators and by
   * literal_type_code() for a literal written with a unary '+' or '-'.
   * ----------------------------------------------------------------------------- */

  public static int promote_type(int t) {
    if ((t >= T_BOOL && t <= T_USHORT) || t == T_CHAR || t == T_WCHAR)
      return T_INT;
    return t;
  }

  /* -----------------------------------------------------------------------------
   * literal_type_code()
   *
   * Returns the T_* type code of 'text' when the text is a single literal, optionally preceded by a unary '+' or '-',
   * such as the '42' of the braced initialiser in 'auto v{42}'.  Returns T_UNKNOWN for anything else, including an
   * identifier, an empty text and an expression made up of more than one token.
   *
   * A unary '+' or '-' promotes its operand, so '+'a'' is an int rather than a char, in the same way as the
   * expression grammar's unary operators promote theirs.
   *
   * A private scanner is used so that reading the text cannot disturb the scanner the parser reads its input from.
   * ----------------------------------------------------------------------------- */

  public static int literal_type_code(Doh text) {
    Scanner literal = NewScanner(); // REVIEW: NewScanner and DelScanner are not in DOH.
    Doh copy = Copy(text);
    LiteralToken? entry;
    int code = T_UNKNOWN;
    int unary = 0;
    int tok;

    Seek(copy, 0, SEEK_SET);
    Scanner_push(literal, copy);
    tok = Scanner_token(literal);
    if (tok == SWIG_TOKEN_PLUS || tok == SWIG_TOKEN_MINUS) {
      unary = 1;
      tok = Scanner_token(literal);
    }
    entry = scanner_literal_token(tok);
    /* A token following the literal means the text is an expression rather than a text a type can be read off. */
    if (entry != null && Scanner_token(literal) <= 0)
      code = unary != 0 ? promote_type(entry.Value.type_code) : entry.Value.type_code;

    DelScanner(literal);
    Delete(copy);
    return code;
  }

  /* ----------------------------------------------------------------------------
   * int skip_balanced_to_semicolon(void)
   *
   * Skip the input up to and including the ';' that ends the current declaration.
   * A ';' nested inside '(...)', '[...]' or '{...}' does not end it, so an
   * initialiser containing one - the body of a lambda, say - is stepped over
   * rather than taken for the end of the declaration.
   *
   * Returns 0 on success and -1 when the end of input is reached first, which is
   * reported as a missing semicolon.
   * ------------------------------------------------------------------------- */

  public static int skip_balanced_to_semicolon() {
    int num_levels = 0;
    int start_line = Scanner_line(scan);

    while (true) {
      int tok = Scanner_token(scan);
      int delta = Scanner_bracket_depth_delta(tok);
      if (tok <= 0) {
        if (Swig_error_count() == 0)
          Swig_error(cparse_file, start_line, "Missing semicolon (';'). Reached end of input.\n");
        return -1;
      } else if (delta != 0) {
        num_levels += delta;
      } else if (tok == SWIG_TOKEN_SEMI && num_levels <= 0) {
        cparse_file = Scanner_file(scan);
        cparse_line = Scanner_line(scan);
        return 0;
      }
    }
  }

  /* ----------------------------------------------------------------------------
   * void skip_decl(void)
   *
   * This tries to skip over an entire declaration.   For example
   *
   *  friend ostream& operator<<(ostream&, const char *s);
   *
   * or
   *  friend ostream& operator<<(ostream&, const char *s) { }
   * ------------------------------------------------------------------------- */

  public static void skip_decl() {
    int tok;
    int done = 0;
    int start_line = Scanner_line(scan);

    while (done == 0) {
      tok = Scanner_token(scan);
      if (tok == 0) {
        if (Swig_error_count() == 0) {
          Swig_error(cparse_file, start_line, "Missing semicolon (';'). Reached end of input.\n");
        }
        return;
      }
      if (tok == SWIG_TOKEN_LBRACE) {
        if (Scanner_skip_balanced(scan, '{', '}') < 0) {
          Swig_error(cparse_file, start_line, "Missing closing brace ('}'). Reached end of input.\n");
        }
        break;
      }
      if (tok == SWIG_TOKEN_SEMI) {
        done = 1;
      }
    }
    cparse_file = Scanner_file(scan);
    cparse_line = Scanner_line(scan);
  }

  /* ----------------------------------------------------------------------------
   * static Node *parse_one_requirement(String *text)
   *
   * Build a single "requirement" Node from one body substring (already split at
   * the top level ';' by the caller).  text is mutated in place: leading and
   * trailing whitespace are stripped, and the leading kind keyword (if any) is
   * removed before the remainder is stored on the node.  Returns NULL if the
   * substring is empty.
   *
   * The leading non whitespace word selects the requirement kind:
   *
   *   typename ...  -> kind="type",     type    = the rest of the text
   *   requires ...  -> kind="nested",   value   = the rest of the text
   *   { ...         -> kind="compound", value   = expression inside the braces,
   *                                     noexcept flag if 'noexcept' follows,
   *                                     firstChild = atomic concept-id constraint
   *                                                  for the optional
   *                                                  return-type-requirement (-> Concept)
   *   anything else -> kind="simple",   value   = the rest of the text
   *
   * The body of compound and nested requirements is captured opaquely as text,
   * mirroring how the scanner level requires_body skipper has always treated
   * them.  A future enhancement could parse nested requirements into a real
   * constraint subtree, but this would require retokenising the captured text
   * since the parser is non-reentrant.
   * ------------------------------------------------------------------------- */

  /* Like Strncmp(s, word, strlen(word)) == 0, but only accepts a match at a word
   * boundary - the next character must not extend the identifier.  No DOH or
   * codebase equivalent exists; the closest is match_identifier_end in DOH/string.c
   * but that helper is internal to the Replace machinery. */
  private static bool starts_with_word(Doh s, string word) {
    int wlen = word.Length;
    int slen = Len(s);
    string c;
    if (wlen > slen)
      return false;
    if (Strncmp(s, word, wlen) != 0)
      return false;
    if (wlen == slen)
      return true;
    c = Char(s);
    return !(isalnum((byte)c[wlen]) || c[wlen] == '_');
  }

  private static void strip_leading_whitespace(Doh s) {
    string c = Char(s);
    int n = Len(s);
    int i = 0;
    while (i < n && isspace((byte)c[i]))
      i++;
    if (i > 0)
      Delslice(s, 0, i);
  }

  /* Consume a leading 'word' from s plus any whitespace that follows it.  Caller
   * has already verified starts_with_word(s, word). */
  private static void consume_keyword(Doh s, string word) {
    Delslice(s, 0, word.Length);
    strip_leading_whitespace(s);
  }

  private static Node parse_one_requirement(Doh text) {
    Node n;
    string c;
    int len;

    if (text == null)
      return null;
    Chop(text);
    strip_leading_whitespace(text);
    if (Len(text) == 0)
      return null;

    if (starts_with_word(text, "typename")) {
      consume_keyword(text, "typename");
      Chop(text);
      n = Constraint_new_requirement("type"); // REVIEW: Constraint_* and appendChild and set_nextSibling are not in the port.
      if (Len(text) > 0)
        Setattr(n, "type", text);
      return n;
    }

    if (starts_with_word(text, "requires")) {
      consume_keyword(text, "requires");
      Chop(text);
      n = Constraint_new_requirement("nested");
      if (Len(text) > 0)
        Setattr(n, "value", text);
      return n;
    }

    c = Char(text);
    len = Len(text);

    if (c[0] == '{') {
      /* Compound requirement: '{ expr } [noexcept] [-> Concept]'.  Walk the bytes
       * to find the matching '}' (no DOH brace balancer is exposed); slice the
       * body and the post brace tail into separate Strings for keyword/concept
       * extraction. */
      int depth = 1;
      int j = 1;
      int body_end = -1;
      while (j < len && depth > 0) {
        if (c[j] == '{')
          depth++;
        else if (c[j] == '}') {
          depth--;
          if (depth == 0) {
            body_end = j;
            break;
          }
        }
        j++;
      }
      if (body_end < 0)
        return null;
      n = Constraint_new_requirement("compound");
      {
        Doh body = NewStringWithSize(c.Substring(1), body_end - 1);
        Chop(body);
        strip_leading_whitespace(body);
        if (Len(body) > 0)
          Setattr(n, "value", body);
        Delete(body);
      }
      if (j + 1 < len) {
        Doh tail = NewStringWithSize(c.Substring(j + 1), len - j - 1);
        strip_leading_whitespace(tail);
        if (starts_with_word(tail, "noexcept")) {
          Setattr(n, "noexcept", "1");
          consume_keyword(tail, "noexcept");
        }
        if (Len(tail) >= 2) {
          string t = Char(tail);
          if (t[0] == '-' && t[1] == '>') {
            Delslice(tail, 0, 2);
            strip_leading_whitespace(tail);
            Chop(tail);
            if (Len(tail) > 0) {
              /* The return-type-requirement is a SwigType encoded concept-id - hold it on a "type" attribute. */
              Node ret_atom = Constraint_new_atom("concept-id");
              Setattr(ret_atom, "type", tail);
              appendChild(n, ret_atom);
            }
          }
        }
        Delete(tail);
      }
      return n;
    }

    /* Simple requirement: arbitrary expression text. */
    n = Constraint_new_requirement("simple");
    Setattr(n, "value", text);
    return n;
  }

  /* ----------------------------------------------------------------------------
   * Node *parse_requirement_seq(String *body_text)
   *
   * Walk the captured text of a requires-expression body (as recorded into
   * scanner_ccode by skip_balanced('{', '}'), so including the outer braces)
   * and return a chain of "requirement" Nodes joined via nextSibling.
   *
   * Requirements are separated by ';' at top level - while walking, the depth
   * of '(', '[' and '{' is tracked so that a ';' inside a balanced subspan
   * does not split the requirement.  An empty body produces a NULL chain.
   * ------------------------------------------------------------------------- */

  public static Node parse_requirement_seq(Doh body_text) {
    Node head = null;
    Node tail = null;
    string s;
    int len;
    int start;
    int paren = 0;
    int bracket = 0;
    int brace = 0;
    int i;

    if (body_text == null)
      return null;
    s = Char(body_text);
    len = Len(body_text);

    /* Strip outer braces: scanner_ccode for skip_balanced('{', '}') always
     * has '{' at index 0 and '}' at len-1. */
    if (len >= 2 && s[0] == '{' && s[len - 1] == '}') {
      s = s.Substring(1);
      len -= 2;
    }

    start = 0;
    for (i = 0; i < len; i++) {
      char c = s[i];
      if (c == '(')
        paren++;
      else if (c == ')')
        paren--;
      else if (c == '[')
        bracket++;
      else if (c == ']')
        bracket--;
      else if (c == '{')
        brace++;
      else if (c == '}')
        brace--;
      else if (c == ';' && paren == 0 && bracket == 0 && brace == 0) {
        Doh fragment = NewStringWithSize(s.Substring(start), i - start);
        Node r = parse_one_requirement(fragment);
        Delete(fragment);
        if (r != null) {
          if (head == null)
            head = r;
          else
            set_nextSibling(tail, r);
          tail = r;
        }
        start = i + 1;
      }
    }
    /* No trailing ';' is permitted in well-formed C++20, but tolerate text
     * after the last ';' just in case. */
    if (start < len) {
      Doh fragment = NewStringWithSize(s.Substring(start), len - start);
      Node r = parse_one_requirement(fragment);
      Delete(fragment);
      if (r != null) {
        if (head == null)
          head = r;
        else
          set_nextSibling(tail, r);
      }
    }
    return head;
  }

  /* ----------------------------------------------------------------------------
   * int yylook()
   *
   * Lexical scanner.
   * ------------------------------------------------------------------------- */

  private static int yylook() {

    int tok = 0;

    while (true) {
      if ((tok = Scanner_token(scan)) == 0)
        return 0;
      if (tok == SWIG_TOKEN_ERROR)
        return 0;
      cparse_start_line = Scanner_start_line(scan);
      cparse_line = Scanner_line(scan);
      cparse_file = Scanner_file(scan);

      switch (tok) {
      case SWIG_TOKEN_ID:
        return ID;
      case SWIG_TOKEN_LPAREN:
        num_paren++;
        return LPAREN;
      case SWIG_TOKEN_RPAREN:
        num_paren--;
        return RPAREN;
      case SWIG_TOKEN_SEMI:
        return SEMI;
      case SWIG_TOKEN_COMMA:
        return COMMA;
      case SWIG_TOKEN_STAR:
        return STAR;
      case SWIG_TOKEN_RBRACE:
        num_brace--;
        if (num_brace < 0) {
          Swig_error(cparse_file, cparse_line, "Syntax error. Extraneous closing brace ('}')\n");
          num_brace = 0;
        } else {
          return RBRACE;
        }
        break;
      case SWIG_TOKEN_LBRACE:
        num_brace++;
        return LBRACE;
      case SWIG_TOKEN_EQUAL:
        return EQUAL;
      case SWIG_TOKEN_EQUALTO:
        return EQUALTO;
      case SWIG_TOKEN_PLUS:
        return PLUS;
      case SWIG_TOKEN_MINUS:
        return MINUS;
      case SWIG_TOKEN_SLASH:
        return SLASH;
      case SWIG_TOKEN_AND:
        return AND;
      case SWIG_TOKEN_LAND:
        return LAND;
      case SWIG_TOKEN_OR:
        return OR;
      case SWIG_TOKEN_LOR:
        return LOR;
      case SWIG_TOKEN_XOR:
        return XOR;
      case SWIG_TOKEN_NOT:
        return NOT;
      case SWIG_TOKEN_LNOT:
        return LNOT;
      case SWIG_TOKEN_NOTEQUAL:
        return NOTEQUALTO;
      case SWIG_TOKEN_LBRACKET:
        return LBRACKET;
      case SWIG_TOKEN_RBRACKET:
        return RBRACKET;
      case SWIG_TOKEN_QUESTION:
        return QUESTIONMARK;
      case SWIG_TOKEN_LESSTHAN:
        return LESSTHAN;
      case SWIG_TOKEN_LTEQUAL:
        return LESSTHANOREQUALTO;
      case SWIG_TOKEN_LSHIFT:
        return LSHIFT;
      case SWIG_TOKEN_GREATERTHAN:
        return GREATERTHAN;
      case SWIG_TOKEN_GTEQUAL:
        return GREATERTHANOREQUALTO;
      case SWIG_TOKEN_RSHIFT:
        return RSHIFT;
      case SWIG_TOKEN_ARROW:
        return ARROW;
      case SWIG_TOKEN_PERIOD:
        return PERIOD;
      case SWIG_TOKEN_PERCENT:
        return MODULO;
      case SWIG_TOKEN_COLON:
        return COLON;
      case SWIG_TOKEN_DCOLONSTAR:
        return DSTAR;
      case SWIG_TOKEN_LTEQUALGT:
        return LESSEQUALGREATER;

      case SWIG_TOKEN_DCOLON:
        {
          int nexttok = Scanner_token(scan);
          if (nexttok == SWIG_TOKEN_STAR) {
            return DSTAR;
          } else if (nexttok == SWIG_TOKEN_NOT) {
            return DCNOT;
          } else {
            Scanner_pushtoken(scan, nexttok, Scanner_text(scan));
            if (last_id == 0) {
              scanner_next_token(DCOLON);
              return NONID;
            } else {
              return DCOLON;
            }
          }
        }


      case SWIG_TOKEN_ELLIPSIS:
        return ELLIPSIS;

      case SWIG_TOKEN_LLBRACKET:
        do {
          tok = Scanner_token(scan);
        } while ((tok != SWIG_TOKEN_RRBRACKET) && (tok > 0));
        if (tok <= 0) {
          Swig_error(cparse_file, cparse_line, "Unbalanced double brackets, missing closing (']]'). Reached end of input.\n");
        }
        break;

      case SWIG_TOKEN_RRBRACKET:
        /* Turn an unmatched ]] back into two ] - e.g. `a[a[0]]` */
        scanner_next_token(RBRACKET);
        return RBRACKET;

        /* Look for multi-character sequences */

      case SWIG_TOKEN_STRING:
      case SWIG_TOKEN_WSTRING:
        yylval.literal.text = NewString(Scanner_text(scan));
        /* The decoded text says nothing about which character type the literal has, so its encoding prefix goes with it,
           for the parser to read where the character type matters. */
        yylval.literal.prefix = Scanner_literal_prefix(scan); // REVIEW: yylval, its literal member and Scanner_literal_* are not in the port.
        yylval.literal.widetext = tok == SWIG_TOKEN_STRING ? Scanner_literal_wide_text(scan) : null;
        return scanner_literal_token(tok).Value.parser_token;

      case SWIG_TOKEN_CHAR:
      case SWIG_TOKEN_WCHAR:
        yylval.literal.text = NewString(Scanner_text(scan));
        if (Len(yylval.literal.text) == 0) {
          Swig_error(cparse_file, cparse_line, "Empty character constant\n");
        }
        /* Every prefixed character literal is scanned as a wide one, so its encoding prefix says which it is. */
        yylval.literal.prefix = Scanner_literal_prefix(scan);
        yylval.literal.widetext = null;
        return scanner_literal_token(tok).Value.parser_token;

        /* Numbers */

      case SWIG_TOKEN_INT:
      case SWIG_TOKEN_UINT:
      case SWIG_TOKEN_LONG:
      case SWIG_TOKEN_ULONG:
      case SWIG_TOKEN_LONGLONG:
      case SWIG_TOKEN_ULONGLONG:
      case SWIG_TOKEN_DOUBLE:
      case SWIG_TOKEN_FLOAT:
      case SWIG_TOKEN_LONGDOUBLE:
      case SWIG_TOKEN_BOOL:
        return scanner_literal_token(tok).Value.parser_token;

      case SWIG_TOKEN_POUND:
        Scanner_skip_line(scan);
        yylval.id = Swig_copy_string(Char(Scanner_text(scan))); // REVIEW: Swig_copy_string is not in DOH.
        return POUND;

      case SWIG_TOKEN_CODEBLOCK:
        yylval.str = NewString(Scanner_text(scan));
        return HBLOCK;

      case SWIG_TOKEN_COMMENT:
        {
          comment_kind_t existing_comment = comment_kind_t.DOX_COMMENT_NONE;
          int in_structural_block = 0; /* True when a @file (or similar) block is being skipped */

          /* Concatenate or skip all consecutive comments at once. */
          do {
            Doh cmt = Scanner_text(scan);
            Doh cmt_modified = null;
            string loc = Char(cmt);
            if ((strncmp(loc, "/*@SWIG", 7) == 0) && (loc[Len(cmt) - 3] == '@')) {
              Scanner_locator(scan, cmt);
            }
            if (scan_doxygen_comments != 0) { /* else just skip this node, to avoid crashes in parser module*/

              int slashStyle = 0; /* Flag for "///" style doxygen comments */
              if (strncmp(loc, "///", 3) == 0) {
                slashStyle = 1;
                if (Len(cmt) == 3) {
                  /* Modify to make length=4 to ensure that the empty comment does
                     get processed to preserve the newlines in the original comments. */
                  cmt_modified = NewStringf("%s ", cmt);
                  cmt = cmt_modified;
                  loc = Char(cmt);
                }
              }

              /* Check for all possible Doxygen comment start markers while ignoring
                 comments starting with a row of asterisks or slashes just as
                 Doxygen itself does.  Also skip empty comment (slash-star-star-slash),
                 which causes a crash due to begin > end. */
              if (Len(cmt) > 3 && loc[0] == '/' &&
                  ((loc[1] == '/' && ((loc[2] == '/' && loc[3] != '/') || loc[2] == '!')) ||
                   (loc[1] == '*' && ((loc[2] == '*' && loc[3] != '*' && loc[3] != '/') || loc[2] == '!')))) {
                comment_kind_t this_comment = loc[3] == '<' ? comment_kind_t.DOX_COMMENT_POST : comment_kind_t.DOX_COMMENT_PRE;
                if (existing_comment != comment_kind_t.DOX_COMMENT_NONE && this_comment != existing_comment) {
                  /* We can't concatenate together Doxygen pre- and post-comments. */
                  break;
                }

                if (this_comment == comment_kind_t.DOX_COMMENT_PRE && existing_comment == comment_kind_t.DOX_COMMENT_NONE && isStructuralDoxygen(loc)) {
                  /* @file and similar page-level commands mark the whole block as file-scope
                     documentation.  Set a flag; if a blank line follows, the accumulated
                     content will be discarded so it does not bleed into the next declaration's
                     docstring.  If no blank line follows (e.g. @name/@{), the content is
                     returned as usual - only the structural line itself is not accumulated. */
                  in_structural_block = 1;
                } else if (this_comment == comment_kind_t.DOX_COMMENT_POST || !isStructuralDoxygen(loc)) {
                  Doh str;

                  int begin = this_comment == comment_kind_t.DOX_COMMENT_POST ? 4 : 3;
                  int end = Len(cmt);
                  if (loc[end - 1] == '/' && loc[end - 2] == '*') {
                    end -= 2;
                  }

                  str = NewStringWithSize(loc.Substring(begin), end - begin);

                  if (existing_comment == comment_kind_t.DOX_COMMENT_NONE) {
                    yylval.str = str;
                    Setline(yylval.str, Scanner_start_line(scan));
                    Setfile(yylval.str, Scanner_file(scan));
                  } else {
                    if (slashStyle != 0) {
                      /* Add a newline to the end of each doxygen "///" comment,
                         since they are processed individually, unlike the
                         slash-star style, which gets processed as a block with
                         newlines included. */
                      Append(yylval.str, "\n");
                    }
                    Append(yylval.str, str);
                  }

                  existing_comment = this_comment;
                }
              }
            }

            int endlines = 0;
            for (;;) {
              tok = Scanner_token(scan);
              if (tok != SWIG_TOKEN_ENDLINE)
                break;

              endlines++;
            }

            if (scan_doxygen_comments != 0) {
              Delete(cmt_modified);
              /* A blank line (2+ newlines) after a structural block (@file, @page, ...) means
                 all accumulated content is file-scope and must be discarded, so that the next
                 declaration's own doc comment is not polluted. */
              if (in_structural_block != 0 && endlines >= 2) {
                if (existing_comment != comment_kind_t.DOX_COMMENT_NONE) {
                  Delete(yylval.str);
                  yylval.str = null;
                  existing_comment = comment_kind_t.DOX_COMMENT_NONE;
                }
                break;
              }
            }
          } while (tok == SWIG_TOKEN_COMMENT);

          Scanner_pushtoken(scan, tok, Scanner_text(scan));

          switch (existing_comment) {
          case comment_kind_t.DOX_COMMENT_PRE:
            return DOXYGENSTRING;
          case comment_kind_t.DOX_COMMENT_NONE:
            break;
          case comment_kind_t.DOX_COMMENT_POST:
            return DOXYGENPOSTSTRING;
          }
        }
        break;
      case SWIG_TOKEN_ENDLINE:
        break;
      case SWIG_TOKEN_BACKSLASH:
        break;
      default:
        Swig_error(cparse_file, cparse_line, "Unexpected token '%s'.\n", Scanner_text(scan));
        Exit(EXIT_FAILURE); // REVIEW: Exit is assumed not to return; the break is needed by C#.
        break;
      }
    }
  }

  public static void scanner_set_location(Doh file, int line) {
    Scanner_set_location(scan, file, line - 1);
  }

  public static void scanner_last_id(int x) {
    last_id = x;
  }

  public static void scanner_clear_rename() {
    rename_active = 0;
  }

  /* Used to push a fictitious token into the scanner */
  private static int next_token = 0;
  public static void scanner_next_token(int tok) {
    next_token = tok;
  }

  public static void scanner_set_main_input_file(Doh file) {
    main_input_file = file;
  }

  public static Doh scanner_get_main_input_file() {
    return main_input_file;
  }

  /* ----------------------------------------------------------------------------
   * int scan_token()
   *
   * Gets the lexene and returns tokens.
   * ------------------------------------------------------------------------- */

  private static int scan_token() {

    int l;
    string yytext;

    if (scan_init == 0) {
      scanner_init();
    }

    Delete(cparse_unknown_directive);
    cparse_unknown_directive = null;

    if (next_token != 0) {
      l = next_token;
      next_token = 0;
      return l;
    }

    l = yylook();

    /*   Swig_diagnostic(cparse_file, cparse_line, ":::%d: '%s'\n", l, Scanner_text(scan)); */

    if (l == NONID) {
      last_id = 1;
    } else {
      last_id = 0;
    }

    /* We got some sort of non-white space object.  We set the start_line
       variable unless it has already been set */

    if (cparse_start_line == 0) {
      cparse_start_line = cparse_line;
    }

    /* Copy the lexene */

    switch (l) {

    case NUM_INT:
    case NUM_DOUBLE:
    case NUM_FLOAT:
    case NUM_LONGDOUBLE:
    case NUM_ULONG:
    case NUM_LONG:
    case NUM_UNSIGNED:
    case NUM_LONGLONG:
    case NUM_ULONGLONG:
      {
        yylval.dtype = default_dtype;
        yylval.dtype.type = parser_literal_token(l).Value.type_code;
        yylval.dtype.val = NewString(Scanner_text(scan));
        string c = Char(yylval.dtype.val);
        if (c[0] == '0') {
          // Convert to base 10 using strtoull().
          ulong value;
          int e;
          errno = 0; // REVIEW: errno and ERANGE are C globals, not in the port.
          if (At(c, 1) == 'b' || At(c, 1) == 'B') {
            /* strtoull() doesn't handle binary literal prefixes so skip the prefix
             * and specify base 2 explicitly. */
            value = strtoull(c.Substring(2), out e, 2);
          } else {
            value = strtoull(c, out e, 0);
          }
          string cs = c.Substring(At(c, 1) == 'b' || At(c, 1) == 'B' ? 2 : 0);
          if (errno != ERANGE) {
            while (At(cs, e) != '\0' && strchr("ULul", At(cs, e)) >= 0)
              ++e;
          }
          if (errno != ERANGE && At(cs, e) == '\0') {
            yylval.dtype.numval = NewStringf("%llu", value);
          } else {
            // Our unsigned long long isn't wide enough or this isn't an integer.
          }
        } else {
          int e = 0;
          while (isdigit((byte)At(c, e)))
            ++e;
          int len = e;
          while (At(c, e) != '\0' && strchr("ULul", At(c, e)) >= 0)
            ++e;
          if (At(c, e) == '\0') {
            yylval.dtype.numval = NewStringWithSize(c, len);
          }
        }
        return l;
      }
    case NUM_BOOL:
      yylval.dtype = default_dtype;
      yylval.dtype.type = parser_literal_token(l).Value.type_code;
      yylval.dtype.val = NewString(Scanner_text(scan));
      yylval.dtype.numval = NewString(Equal(yylval.dtype.val, "false") ? "0" : "1");
      return l;

    case ID:
      yytext = Char(Scanner_text(scan));
      if (yytext[0] != '%') {
        /* Look for keywords now */

        /* A distinct token, as 'const' or 'volatile' would otherwise start a type in the expression for the dimension */
        if (array_qualifier_can_start != 0 && (strcmp(yytext, "static") == 0 || strcmp(yytext, "const") == 0 || strcmp(yytext, "volatile") == 0))
          return ARRAY_QUALIFIER;

        if (strcmp(yytext, "int") == 0) {
          yylval.type = NewSwigType(T_INT); // REVIEW: NewSwigType and the yylval type field are not in the port.
          return TYPE_INT;
        }
        if (strcmp(yytext, "double") == 0) {
          yylval.type = NewSwigType(T_DOUBLE);
          return TYPE_DOUBLE;
        }
        if (strcmp(yytext, "void") == 0) {
          yylval.type = NewSwigType(T_VOID);
          return TYPE_VOID;
        }
        if (strcmp(yytext, "char") == 0) {
          yylval.type = NewSwigType(T_CHAR);
          return TYPE_CHAR;
        }
        if (strcmp(yytext, "wchar_t") == 0) {
          yylval.type = NewSwigType(T_WCHAR);
          return TYPE_WCHAR;
        }
        if (strcmp(yytext, "short") == 0) {
          yylval.type = NewSwigType(T_SHORT);
          return TYPE_SHORT;
        }
        if (strcmp(yytext, "long") == 0) {
          yylval.type = NewSwigType(T_LONG);
          return TYPE_LONG;
        }
        if (strcmp(yytext, "float") == 0) {
          yylval.type = NewSwigType(T_FLOAT);
          return TYPE_FLOAT;
        }
        if (strcmp(yytext, "signed") == 0) {
          yylval.type = NewSwigType(T_INT);
          return TYPE_SIGNED;
        }
        if (strcmp(yytext, "unsigned") == 0) {
          yylval.type = NewSwigType(T_UINT);
          return TYPE_UNSIGNED;
        }
        if (strcmp(yytext, "bool") == 0) {
          yylval.type = NewSwigType(T_BOOL);
          return TYPE_BOOL;
        }

        /* Non ISO (Windows) C extensions */
        if (strcmp(yytext, "__int8") == 0) {
          yylval.type = NewString(yytext);
          return TYPE_NON_ISO_INT8;
        }
        if (strcmp(yytext, "__int16") == 0) {
          yylval.type = NewString(yytext);
          return TYPE_NON_ISO_INT16;
        }
        if (strcmp(yytext, "__int32") == 0) {
          yylval.type = NewString(yytext);
          return TYPE_NON_ISO_INT32;
        }
        if (strcmp(yytext, "__int64") == 0) {
          yylval.type = NewString(yytext);
          return TYPE_NON_ISO_INT64;
        }

        /* C++ keywords */
        if (cparse_cplusplus != 0) {
          if (strcmp(yytext, "class") == 0)
            return CLASS;
          if (strcmp(yytext, "private") == 0)
            return PRIVATE;
          if (strcmp(yytext, "public") == 0)
            return PUBLIC;
          if (strcmp(yytext, "protected") == 0)
            return PROTECTED;
          if (strcmp(yytext, "friend") == 0)
            return FRIEND;
          if (strcmp(yytext, "constexpr") == 0)
            return CONSTEXPR;
          if (strcmp(yytext, "thread_local") == 0)
            return THREAD_LOCAL;
          if (strcmp(yytext, "decltype") == 0)
            return DECLTYPE;
          if (strcmp(yytext, "virtual") == 0)
            return VIRTUAL;
          if (strcmp(yytext, "static_assert") == 0)
            return STATIC_ASSERT;
          if (strcmp(yytext, "operator") == 0) {
            int nexttok;
            Doh s = NewString("operator ");

            /* If we have an operator, we have to collect the operator symbol and attach it to
               the operator identifier.   To do this, we need to scan ahead by several tokens.
               Cases include:

               (1) If the next token is an operator as determined by Scanner_isoperator(),
                   it means that the operator applies to one of the standard C++ mathematical,
                   assignment, or logical operator symbols (e.g., '+','<=','==','&', etc.)
                   In this case, we merely append the symbol text to the operator string above.

               (2) If the next token is (, we look for ).  This is operator ().
               (3) If the next token is [, we look for ].  This is operator [].
               (4) If the next token is an identifier.  The operator is possibly a conversion operator.
                        (a) Must check for special case new[] and delete[]

               Error handling is somewhat tricky here.  We'll try to back out gracefully if we can.

            */

            do {
              nexttok = Scanner_token(scan);
            } while (nexttok == SWIG_TOKEN_ENDLINE || nexttok == SWIG_TOKEN_COMMENT);

            if (Scanner_isoperator(nexttok)) {
              /* One of the standard C/C++ symbolic operators */
              Append(s, Scanner_text(scan));
              yylval.str = s;
              return OPERATOR;
            } else if (nexttok == SWIG_TOKEN_LPAREN) {
              /* Function call operator.  The next token MUST be a RPAREN */
              nexttok = Scanner_token(scan);
              if (nexttok != SWIG_TOKEN_RPAREN) {
                Swig_error(Scanner_file(scan), Scanner_line(scan), "Syntax error. Bad operator name.\n");
              } else {
                Append(s, "()");
                yylval.str = s;
                return OPERATOR;
              }
            } else if (nexttok == SWIG_TOKEN_LBRACKET) {
              /* Array access operator.  The next token MUST be a RBRACKET */
              nexttok = Scanner_token(scan);
              if (nexttok != SWIG_TOKEN_RBRACKET) {
                Swig_error(Scanner_file(scan), Scanner_line(scan), "Syntax error. Bad operator name.\n");
              } else {
                Append(s, "[]");
                yylval.str = s;
                return OPERATOR;
              }
            } else if (nexttok == SWIG_TOKEN_STRING) {
              /* Operator "" or user-defined string literal ""_suffix */
              Append(s, "\"\"");
              yylval.str = s;
              return OPERATOR;
            } else if (nexttok == SWIG_TOKEN_ID) {
              /* We have an identifier.  It could be "new" or "delete",
               * potentially followed by "[]", or it could be a conversion
               * operator (it can't be "and_eq" or similar as those are returned
               * as SWIG_TOKEN_ANDEQUAL, etc by Scanner_token()).  To deal with
               * this we read tokens until we encounter a suitable terminating
               * token.  Some care is needed for formatting. */
              int needspace = 1;
              int termtoken = 0;
              string termvalue = null;
              /* Set while the last token read is the keyword 'decltype' itself, so that a parenthesis opening its
               * operand is told apart from the one opening the parameter list.  A type merely ending in those eight
               * characters, such as the user defined 'mydecltype', is not the keyword. */
              int after_decltype = strcmp(Char(Scanner_text(scan)), "decltype") == 0 ? 1 : 0;

              Append(s, Scanner_text(scan));
              while (true) {

                nexttok = Scanner_token(scan);
                if (nexttok <= 0) {
                  Swig_error(Scanner_file(scan), Scanner_line(scan), "Syntax error. Bad operator name.\n");
                }
                if (nexttok == SWIG_TOKEN_LPAREN && after_decltype != 0) {
                  /* A conversion function to a type written with decltype, such as 'operator decltype(auto)()'.
                   * This parenthesis opens the operand of decltype and belongs to the name, unlike the one that
                   * ends the name and opens the parameter list.  Consuming it into the name keeps a declaration
                   * and a %rename or %warnfilter naming it spelt the same way. */
                  int depth = 1;
                  Append(s, "(");
                  while (depth > 0) {
                    nexttok = Scanner_token(scan);
                    if (nexttok <= 0) {
                      Swig_error(Scanner_file(scan), Scanner_line(scan), "Syntax error. Bad operator name.\n");
                      break;
                    }
                    if (nexttok == SWIG_TOKEN_LPAREN)
                      depth++;
                    else if (nexttok == SWIG_TOKEN_RPAREN)
                      depth--;
                    Append(s, Scanner_text(scan));
                  }
                  needspace = 0;
                  after_decltype = 0;
                  continue;
                }
                if (nexttok == SWIG_TOKEN_LPAREN) {
                  termtoken = SWIG_TOKEN_LPAREN;
                  termvalue = "(";
                  break;
                } else if (nexttok == SWIG_TOKEN_CODEBLOCK) {
                  termtoken = SWIG_TOKEN_CODEBLOCK;
                  termvalue = Char(Scanner_text(scan));
                  break;
                } else if (nexttok == SWIG_TOKEN_LBRACE) {
                  termtoken = SWIG_TOKEN_LBRACE;
                  termvalue = "{";
                  break;
                } else if (nexttok == SWIG_TOKEN_SEMI) {
                  termtoken = SWIG_TOKEN_SEMI;
                  termvalue = ";";
                  break;
                } else if (nexttok == SWIG_TOKEN_STRING) {
                  termtoken = SWIG_TOKEN_STRING;
                  termvalue = Swig_copy_string(Char(Scanner_text(scan)));
                  break;
                } else if (nexttok == SWIG_TOKEN_ID) {
                  if (needspace != 0) {
                    Append(s, " ");
                  }
                  after_decltype = strcmp(Char(Scanner_text(scan)), "decltype") == 0 ? 1 : 0;
                  Append(s, Scanner_text(scan));
                } else if (nexttok == SWIG_TOKEN_ENDLINE) {
                } else if (nexttok == SWIG_TOKEN_COMMENT) {
                } else {
                  Append(s, Scanner_text(scan));
                  needspace = 0;
                  after_decltype = 0;
                }
              }
              yylval.str = s;
              if (rename_active == 0) {
                Doh cs;
                string t = Char(s).Substring(9);
                if (!((strcmp(t, "new") == 0) || (strcmp(t, "delete") == 0) || (strcmp(t, "new[]") == 0) || (strcmp(t, "delete[]") == 0))) {
                  /*              retract(strlen(t)); */

                  /* The operator is a conversion operator.   In order to deal with this, we need to feed the
                     type information back into the parser.  For now this is a hack.  Needs to be cleaned up later. */
                  cs = NewString(t);
                  if (termtoken != 0)
                    Append(cs, termvalue);
                  Seek(cs, 0, SEEK_SET);
                  Setline(cs, cparse_line);
                  Setfile(cs, cparse_file);
                  Scanner_push(scan, cs);
                  Delete(cs);
                  return CONVERSIONOPERATOR;
                }
              }
              if (termtoken != 0)
                Scanner_pushtoken(scan, termtoken, termvalue);
              return OPERATOR;
            }
          }
          if (strcmp(yytext, "throw") == 0)
            return THROW;
          if (strcmp(yytext, "noexcept") == 0)
            return NOEXCEPT;
          if (strcmp(yytext, "try") == 0)
            return yylex();
          if (strcmp(yytext, "catch") == 0)
            return CATCH;
          if (strcmp(yytext, "inline") == 0)
            return yylex();
          if (strcmp(yytext, "mutable") == 0)
            return yylex();
          if (strcmp(yytext, "explicit") == 0)
            return EXPLICIT;
          if (strcmp(yytext, "auto") == 0)
            return AUTO;
          /* Mostly reached as the C++23 explicit object parameter specifier, as a 'this' expression is nearly
             always inside a function body, which the parser skips over without tokenising.  The exception the
             expression grammar handles is a default member initialiser, such as 'Node *parent = this;'. */
          if (strcmp(yytext, "this") == 0)
            return THIS;
          if (strcmp(yytext, "export") == 0)
            return yylex();
          if (strcmp(yytext, "typename") == 0)
            return TYPENAME;
          if (strcmp(yytext, "template") == 0) {
            yylval.intvalue = cparse_line;
            return TEMPLATE;
          }
          if (strcmp(yytext, "delete") == 0)
            return DELETE_KW;
          /* 'new' is a keyword in C++ only, being an ordinary identifier in C.  Even in C++ it is only a keyword where
             a new-expression can start, so that it can still be a name elsewhere, as in '%rename(new) create;' or
             '%constant int new = 5;'.  The 'operator new' path above reads the word straight from the scanner rather
             than through yylex(), so it never sees this token. */
          if (strcmp(yytext, "new") == 0 && new_expression_can_start != 0)
            return NEW_KW;
          if (strcmp(yytext, "default") == 0)
            return DEFAULT;
          if (strcmp(yytext, "using") == 0)
            return USING;
          if (strcmp(yytext, "namespace") == 0)
            return NAMESPACE;
          if (strcmp(yytext, "alignof") == 0)
            return ALIGNOF;
          if (strcmp(yytext, "override") == 0) {
            last_id = 1;
            return OVERRIDE;
          }
          if (strcmp(yytext, "final") == 0) {
            last_id = 1;
            return FINAL;
          }
          if (strcmp(yytext, "concept") == 0) {
            last_id = 1;
            return CONCEPT;
          }
          if (strcmp(yytext, "requires") == 0) {
            last_id = 1;
            return REQUIRES;
          }
        } else {
          if (strcmp(yytext, "class") == 0) {
            Swig_warning(WARN_PARSE_CLASS_KEYWORD, cparse_file, cparse_line, "class keyword used, but not in C++ mode.\n");
          }
          if (strcmp(yytext, "_Bool") == 0) {
            /* C99 boolean type. */
            yylval.type = NewSwigType(T_BOOL);
            return TYPE_BOOL;
          }
          if (strcmp(yytext, "_Complex") == 0) {
            yylval.type = NewSwigType(T_COMPLEX);
            return TYPE_COMPLEX;
          }
          if (strcmp(yytext, "restrict") == 0)
            return yylex();
        }

        /* Misc keywords */

        if (strcmp(yytext, "extern") == 0)
          return EXTERN;
        if (strcmp(yytext, "const") == 0)
          return CONST_QUAL;
        if (strcmp(yytext, "static") == 0)
          return STATIC;
        if (strcmp(yytext, "struct") == 0)
          return STRUCT;
        if (strcmp(yytext, "union") == 0)
          return UNION;
        if (strcmp(yytext, "enum") == 0)
          return ENUM;
        if (strcmp(yytext, "sizeof") == 0)
          return SIZEOF;

        if (strcmp(yytext, "typedef") == 0) {
          return TYPEDEF;
        }

        /* Ignored keywords */

        if (strcmp(yytext, "volatile") == 0)
          return VOLATILE;
        if (strcmp(yytext, "register") == 0)
          return REGISTER;
        if (strcmp(yytext, "inline") == 0)
          return yylex();

      } else {
        /* SWIG directives */
        Doh stext = null;
        if (strcmp(yytext, "%module") == 0)
          return MODULE;
        if (strcmp(yytext, "%insert") == 0)
          return INSERT;
        if (strcmp(yytext, "%rename") == 0) {
          rename_active = 1;
          return RENAME;
        }
        if (strcmp(yytext, "%namewarn") == 0) {
          rename_active = 1;
          return NAMEWARN;
        }
        if (strcmp(yytext, "%includefile") == 0)
          return INCLUDE;
        if (strcmp(yytext, "%beginfile") == 0)
          return BEGINFILE;
        if (strcmp(yytext, "%endoffile") == 0)
          return ENDOFFILE;
        if (strcmp(yytext, "%constant") == 0)
          return CONSTANT;
        if (strcmp(yytext, "%typedef") == 0) {
          Swig_warning(WARN_DEPRECATED_TYPEDEF, cparse_file, cparse_line, "%%typedef directive is deprecated, use plain typedef instead\n");
          return TYPEDEF;
        }
        if (strcmp(yytext, "%native") == 0)
          return NATIVE;
        if (strcmp(yytext, "%pragma") == 0)
          return PRAGMA;
        if (strcmp(yytext, "%extend") == 0)
          return EXTEND;
        if (strcmp(yytext, "%fragment") == 0)
          return FRAGMENT;
        if (strcmp(yytext, "%inline") == 0)
          return INLINE;
        if (strcmp(yytext, "%typemap") == 0) {
          /* The location of a typemap is where its directive starts, not where its code ends */
          yylval.loc.filename = cparse_file;
          yylval.loc.line = cparse_start_line;
          return TYPEMAP;
        }
        if (strcmp(yytext, "%feature") == 0) {
          /* The rename_active indicates we don't need the information of the
           * following function's return type. This applied for %rename, so do
           * %feature.
           */
          rename_active = 1;
          return FEATURE;
        }
        if (strcmp(yytext, "%importfile") == 0)
          return IMPORT;
        if (strcmp(yytext, "%echo") == 0)
          return ECHO;
        if (strcmp(yytext, "%apply") == 0)
          return APPLY;
        if (strcmp(yytext, "%clear") == 0)
          return CLEAR;
        if (strcmp(yytext, "%types") == 0)
          return TYPES;
        if (strcmp(yytext, "%parms") == 0)
          return PARMS;
        if (strcmp(yytext, "%varargs") == 0)
          return VARARGS;
        if (strcmp(yytext, "%template") == 0) {
          return SWIGTEMPLATE;
        }
        if (strcmp(yytext, "%warn") == 0)
          return WARN;

        /* Note down the apparently unknown directive for error reporting - if
         * we end up reporting a generic syntax error we'll instead report an
         * error for this as an unknown directive.  Then we treat it as MODULO
         * (`%`) followed by an identifier and if that parses OK then
         * `cparse_unknown_directive` doesn't get used.
         *
         * This allows `a%b` to be handled in expressions without a space after
         * the operator.
         */
        cparse_unknown_directive = NewString(yytext);
        stext = NewString(yytext.Substring(1));
        Seek(stext, 0, SEEK_SET);
        Setfile(stext, cparse_file);
        Setline(stext, cparse_line);
        Scanner_push(scan, stext);
        Delete(stext);
        return MODULO;
      }

      yylval.id = Swig_copy_string(yytext);
      last_id = 1;
      return ID;
    case POUND:
      return yylex();
    default:
      return l;
    }
  }

  /* ----------------------------------------------------------------------------
   * int yylex()
   *
   * Returns the next token to the parser, noting whether a new-expression can start after it.
   * ------------------------------------------------------------------------- */

  public static int yylex() {
    int tok = scan_token();
    new_expression_can_start = (tok == EQUAL || (new_expression_can_start != 0 && (tok == NONID || tok == DCOLON))) ? 1 : 0;
    array_qualifier_can_start = (tok == LBRACKET || (array_qualifier_can_start != 0 && tok == ARRAY_QUALIFIER)) ? 1 : 0;
    return tok;
  }
}
