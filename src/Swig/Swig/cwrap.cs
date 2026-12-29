global using static Swig.cwrap_c;

namespace Swig;

public static partial class cwrap_c {
  public static void Swig_cresult_name_set(string new_name) => throw new NotImplementedException("Swig_cresult_name_set");
  public static string Swig_cresult_name() => throw new NotImplementedException("Swig_cresult_name");
  public static String Swig_cparm_name(Parm p, int i) => throw new NotImplementedException("Swig_cparm_name");
  public static SwigType Swig_full_type(Node n) => throw new NotImplementedException("Swig_full_type");
  public static SwigType Swig_function_return_type(Node n) => throw new NotImplementedException("Swig_function_return_type");
  public static String Swig_wrapped_var_type(SwigType t, int varcref) => throw new NotImplementedException("Swig_wrapped_var_type");
  public static int Swig_cargs(Wrapper w, ParmList p) => throw new NotImplementedException("Swig_cargs");
  public static String Swig_cresult(SwigType t, Doh name, Doh decl) => throw new NotImplementedException("Swig_cresult");
  public static String Swig_cfunction_call(Doh name, ParmList parms) => throw new NotImplementedException("Swig_cfunction_call");
  public static String Swig_cconstructor_call(Doh name) => throw new NotImplementedException("Swig_cconstructor_call");
  public static String Swig_cppconstructor_call(Doh name, ParmList parms) => throw new NotImplementedException("Swig_cppconstructor_call");
  public static String Swig_unref_call(Node n) => throw new NotImplementedException("Swig_unref_call");
  public static String Swig_ref_call(Node n, String lname) => throw new NotImplementedException("Swig_ref_call");
  public static String Swig_cdestructor_call(Node n) => throw new NotImplementedException("Swig_cdestructor_call");
  public static String Swig_cppdestructor_call(Node n) => throw new NotImplementedException("Swig_cppdestructor_call");
  public static String Swig_cmemberset_call(Doh name, SwigType type, String self, int varcref) => throw new NotImplementedException("Swig_cmemberset_call");
  public static String Swig_cmemberget_call(Doh name, SwigType t, String self, int varcref) => throw new NotImplementedException("Swig_cmemberget_call");
  public static void Swig_replace_special_variables(Node n, Node parentnode, String code) => throw new NotImplementedException("Swig_replace_special_variables");
  public static int Swig_add_extension_code(Node n, String function_name, ParmList parms, SwigType return_type, String code, int cplusplus, String self) => throw new NotImplementedException("Swig_add_extension_code");
  public static int Swig_MethodToFunction(Node n, Doh nspace, String classname, int flags, SwigType director_type, int is_director) => throw new NotImplementedException("Swig_MethodToFunction");
  public static Node Swig_methodclass(Node n) => throw new NotImplementedException("Swig_methodclass");
  public static bool Swig_directorclass(Node n) => throw new NotImplementedException("Swig_directorclass");
  public static Node Swig_directormap(Node module, String type) => throw new NotImplementedException("Swig_directormap");
  public static int Swig_ConstructorToFunction(Node n, Doh nspace, String classname, String none_comparison, String director_ctor, int cplus, int flags, String directorname) => throw new NotImplementedException("Swig_ConstructorToFunction");
  public static int Swig_DestructorToFunction(Node n, Doh nspace, String classname, int cplus, int flags) => throw new NotImplementedException("Swig_DestructorToFunction");
  public static int Swig_MembersetToFunction(Node n, String classname, int flags) => throw new NotImplementedException("Swig_MembersetToFunction");
  public static int Swig_MembergetToFunction(Node n, String classname, int flags) => throw new NotImplementedException("Swig_MembergetToFunction");
  public static int Swig_VarsetToFunction(Node n, int flags) => throw new NotImplementedException("Swig_VarsetToFunction");
  public static int Swig_VargetToFunction(Node n, int flags) => throw new NotImplementedException("Swig_VargetToFunction");
}
