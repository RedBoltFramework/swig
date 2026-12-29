global using static Swig.parser_y;
using static Swig.parser_h;

namespace Swig;

public static partial class parser_y {
  public static String ModuleName;
  public static int ignore_nested_classes;
  public static int kwargs_supported;

  private static void yyerror(string e) {
  }

  public static void SWIG_cparse_set_compact_default_args(int defargs) => throw new NotImplementedException("SWIG_cparse_set_compact_default_args");
  public static int SWIG_cparse_template_reduce(int treduce) => throw new NotImplementedException("SWIG_cparse_template_reduce");
  public static Hash Swig_cparse_features() => throw new NotImplementedException("Swig_cparse_features");
  public static Node Swig_cparse(File f) => throw new NotImplementedException("Swig_cparse");
  public static SwigType Swig_cparse_type(String s) => throw new NotImplementedException("Swig_cparse_type");
  public static Parm Swig_cparse_parm(String s) => throw new NotImplementedException("Swig_cparse_parm");
  public static ParmList Swig_cparse_parms(String s, Node file_line_node) => throw new NotImplementedException("Swig_cparse_parms");
}
