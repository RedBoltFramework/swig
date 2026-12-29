global using static Swig.scanner_c;

namespace Swig;

public sealed class Scanner {
  public String text;
  public int prefix;
  public List scanobjs;
  public String str;
  public string idstart;
  public int nexttoken;
  public int start_line;
  public int line;
  public int yylen;
  public String error;
  public int error_line;
  public int freeze_line;
  public List brackets;
  public String widetext;
  public int widetext_pos;
}

public static partial class scanner_c {
  public static Scanner NewScanner() => throw new NotImplementedException("NewScanner");
  public static void DelScanner(Scanner s) => throw new NotImplementedException("DelScanner");
  public static void Scanner_clear(Scanner s) => throw new NotImplementedException("Scanner_clear");
  public static void Scanner_push(Scanner s, String txt) => throw new NotImplementedException("Scanner_push");
  public static void Scanner_pushtoken(Scanner s, int nt, Doh val) => throw new NotImplementedException("Scanner_pushtoken");
  public static void Scanner_set_location(Scanner s, String file, int line) => throw new NotImplementedException("Scanner_set_location");
  public static String Scanner_file(Scanner s) => throw new NotImplementedException("Scanner_file");
  public static int Scanner_line(Scanner s) => throw new NotImplementedException("Scanner_line");
  public static int Scanner_start_line(Scanner s) => throw new NotImplementedException("Scanner_start_line");
  public static void Scanner_idstart(Scanner s, string id) => throw new NotImplementedException("Scanner_idstart");
  public static String Scanner_errmsg(Scanner s) => throw new NotImplementedException("Scanner_errmsg");
  public static int Scanner_errline(Scanner s) => throw new NotImplementedException("Scanner_errline");
  public static int Scanner_token(Scanner s) => throw new NotImplementedException("Scanner_token");
  public static String Scanner_text(Scanner s) => throw new NotImplementedException("Scanner_text");
  public static int Scanner_literal_prefix(Scanner s) => throw new NotImplementedException("Scanner_literal_prefix");
  public static String Scanner_literal_wide_text(Scanner s) => throw new NotImplementedException("Scanner_literal_wide_text");
  public static void Scanner_skip_line(Scanner s) => throw new NotImplementedException("Scanner_skip_line");
  public static int Scanner_skip_balanced(Scanner s, int startchar, int endchar) => throw new NotImplementedException("Scanner_skip_balanced");
  public static String Scanner_get_raw_text_balanced(Scanner s, int startchar, int endchar) => throw new NotImplementedException("Scanner_get_raw_text_balanced");
  public static String Scanner_get_raw_text_to_semicolon(Scanner s) => throw new NotImplementedException("Scanner_get_raw_text_to_semicolon");
  public static String Scanner_skip_to_initializer_end(Scanner s) => throw new NotImplementedException("Scanner_skip_to_initializer_end");
  public static bool Scanner_isoperator(int tokval) => throw new NotImplementedException("Scanner_isoperator");
  public static int Scanner_bracket_depth_delta(int tok) => throw new NotImplementedException("Scanner_bracket_depth_delta");
  public static void Scanner_locator(Scanner s, String loc) => throw new NotImplementedException("Scanner_locator");
  public static void Swig_cparse_follow_locators(int v) => throw new NotImplementedException("Swig_cparse_follow_locators");
}
