global using static Swig.typesys_c;

namespace Swig;

public static partial class typesys_c {
  public static int Swig_value_wrapper_mode(int mode) => throw new NotImplementedException("Swig_value_wrapper_mode");
  public static void SwigType_typesystem_init() => throw new NotImplementedException("SwigType_typesystem_init");
  public static int SwigType_typedef(SwigType type, Doh name) => throw new NotImplementedException("SwigType_typedef");
  public static int SwigType_typedef_class(Doh name) => throw new NotImplementedException("SwigType_typedef_class");
  public static void SwigType_new_scope(Doh name) => throw new NotImplementedException("SwigType_new_scope");
  public static void SwigType_inherit_scope(Typetab scope) => throw new NotImplementedException("SwigType_inherit_scope");
  public static void SwigType_scope_alias(String aliasname, Typetab ttab) => throw new NotImplementedException("SwigType_scope_alias");
  public static void SwigType_using_scope(Typetab scope) => throw new NotImplementedException("SwigType_using_scope");
  public static Typetab SwigType_pop_scope() => throw new NotImplementedException("SwigType_pop_scope");
  public static Typetab SwigType_set_scope(Typetab t) => throw new NotImplementedException("SwigType_set_scope");
  public static void SwigType_attach_symtab(Symtab sym) => throw new NotImplementedException("SwigType_attach_symtab");
  public static void SwigType_print_scope() => throw new NotImplementedException("SwigType_print_scope");
  public static SwigType SwigType_typedef_resolve(SwigType t) => throw new NotImplementedException("SwigType_typedef_resolve");
  public static SwigType SwigType_typedef_resolve_all(SwigType t) => throw new NotImplementedException("SwigType_typedef_resolve_all");
  public static SwigType SwigType_typedef_qualified(SwigType t) => throw new NotImplementedException("SwigType_typedef_qualified");
  public static bool SwigType_istypedef(SwigType t) => throw new NotImplementedException("SwigType_istypedef");
  public static int SwigType_typedef_using(Doh name) => throw new NotImplementedException("SwigType_typedef_using");
  public static bool SwigType_isclass(SwigType t) => throw new NotImplementedException("SwigType_isclass");
  public static int SwigType_type(SwigType t) => throw new NotImplementedException("SwigType_type");
  public static SwigType SwigType_alttype(SwigType t, int local_tmap) => throw new NotImplementedException("SwigType_alttype");
  public static void SwigType_remember_mangleddata(String mangled, Doh clientdata) => throw new NotImplementedException("SwigType_remember_mangleddata");
  public static void SwigType_remember_clientdata(SwigType t, Doh clientdata) => throw new NotImplementedException("SwigType_remember_clientdata");
  public static void SwigType_remember(SwigType ty) => throw new NotImplementedException("SwigType_remember");
  public static Action<SwigType, String, String> SwigType_remember_trace(Action<SwigType, String, String> tf) => throw new NotImplementedException("SwigType_remember_trace");
  public static void SwigType_inherit(String derived, String @base, String cast, String conversioncode) => throw new NotImplementedException("SwigType_inherit");
  public static bool SwigType_issubtype(SwigType t1, SwigType t2) => throw new NotImplementedException("SwigType_issubtype");
  public static void SwigType_emit_type_table(File f_forward, File f_table) => throw new NotImplementedException("SwigType_emit_type_table");
}
