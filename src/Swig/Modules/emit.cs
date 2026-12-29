global using static Swig.emit_cxx;

namespace Swig;

public static partial class emit_cxx {
  public static void emit_return_variable(Node n, SwigType rt, Wrapper f) => throw new NotImplementedException("emit_return_variable");
  public static void emit_parameter_variables(ParmList l, Wrapper f) => throw new NotImplementedException("emit_parameter_variables");
  public static void emit_attach_parm_typemaps(ParmList l, Wrapper f) => throw new NotImplementedException("emit_attach_parm_typemaps");
  public static Parm emit_ignored_in_typemaps(Parm p, String code) => throw new NotImplementedException("emit_ignored_in_typemaps");
  public static int emit_num_arguments(ParmList parms) => throw new NotImplementedException("emit_num_arguments");
  public static void emit_output_summary(Node n, ParmList parms, bool warn_container_mismatch) => throw new NotImplementedException("emit_output_summary");
  public static void emit_isvoid_special_variables(Node n, String code, bool isvoid) => throw new NotImplementedException("emit_isvoid_special_variables");
  public static int emit_num_required(ParmList parms) => throw new NotImplementedException("emit_num_required");
  public static bool emit_isvarargs(ParmList p) => throw new NotImplementedException("emit_isvarargs");
  public static bool emit_isvarargs_function(Node n) => throw new NotImplementedException("emit_isvarargs_function");
  public static void emit_mark_varargs(ParmList l) => throw new NotImplementedException("emit_mark_varargs");
  public static bool emit_action_code(Node n, String wrappercode, String eaction) => throw new NotImplementedException("emit_action_code");
  public static String emit_action(Node n) => throw new NotImplementedException("emit_action");
}
