global using static Swig.cscanner_c;
using static Swig.parser_h;

namespace Swig;

public static partial class cscanner_c {
  public static String cparse_file;
  public static int cparse_line = 1;
  public static int cparse_start_line;
  public static int cparse_cplusplus;
  public static int cparse_cplusplusout;
  public static String cparse_unknown_directive;
  public static int scan_doxygen_comments;
  public static String scanner_ccode;

  public static void Swig_cparse_cplusplus(int v) => throw new NotImplementedException("Swig_cparse_cplusplus");
  public static void Swig_cparse_cplusplusout(int v) => throw new NotImplementedException("Swig_cparse_cplusplusout");
  public static void scanner_file(File f) => throw new NotImplementedException("scanner_file");
  public static void scanner_start_inline(String text, int line) => throw new NotImplementedException("scanner_start_inline");
  public static int skip_balanced(int startchar, int endchar) => throw new NotImplementedException("skip_balanced");
  public static BracketDepth bracket_depth_outside(int startchar) => throw new NotImplementedException("bracket_depth_outside");
  public static int skip_to_bracket_depth(int startchar, int endchar, BracketDepth depth) => throw new NotImplementedException("skip_to_bracket_depth");
  public static String get_raw_text_balanced(int startchar, int endchar) => throw new NotImplementedException("get_raw_text_balanced");
  public static String get_raw_text_to_semicolon() => throw new NotImplementedException("get_raw_text_to_semicolon");
  public static String skip_to_initializer_end(int after_token) => throw new NotImplementedException("skip_to_initializer_end");
  public static int promote_type(int t) => throw new NotImplementedException("promote_type");
  public static int literal_type_code(String text) => throw new NotImplementedException("literal_type_code");
  public static int skip_balanced_to_semicolon() => throw new NotImplementedException("skip_balanced_to_semicolon");
  public static void skip_decl() => throw new NotImplementedException("skip_decl");
  public static Node parse_requirement_seq(String body_text) => throw new NotImplementedException("parse_requirement_seq");
  public static void scanner_set_location(String file, int line) => throw new NotImplementedException("scanner_set_location");
  public static void scanner_last_id(int x) => throw new NotImplementedException("scanner_last_id");
  public static void scanner_clear_rename() => throw new NotImplementedException("scanner_clear_rename");
  public static void scanner_next_token(int tok) => throw new NotImplementedException("scanner_next_token");
  public static void scanner_set_main_input_file(String file) => throw new NotImplementedException("scanner_set_main_input_file");
  public static String scanner_get_main_input_file() => throw new NotImplementedException("scanner_get_main_input_file");
  public static int yylex() => throw new NotImplementedException("yylex");
}
