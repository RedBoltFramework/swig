global using static Swig.stype_c;

namespace Swig;

public static partial class stype_c {
  public static SwigType NewSwigType(int t) => throw new NotImplementedException("NewSwigType");
  public static void SwigType_push(SwigType t, String cons) => throw new NotImplementedException("SwigType_push");
  public static void SwigType_push_merge_qualifiers(SwigType t, String prefix) => throw new NotImplementedException("SwigType_push_merge_qualifiers");
  public static bool SwigType_ispointer_return(SwigType t) => throw new NotImplementedException("SwigType_ispointer_return");
  public static bool SwigType_isreference_return(SwigType t) => throw new NotImplementedException("SwigType_isreference_return");
  public static bool SwigType_isconst(SwigType t) => throw new NotImplementedException("SwigType_isconst");
  public static bool SwigType_ismutable(SwigType t) => throw new NotImplementedException("SwigType_ismutable");
  public static bool SwigType_isenum(SwigType t) => throw new NotImplementedException("SwigType_isenum");
  public static bool SwigType_isclasskey(SwigType t) => throw new NotImplementedException("SwigType_isclasskey");
  public static bool SwigType_issimple(SwigType t) => throw new NotImplementedException("SwigType_issimple");
  public static SwigType SwigType_default_create(SwigType ty) => throw new NotImplementedException("SwigType_default_create");
  public static SwigType SwigType_default_deduce(SwigType t) => throw new NotImplementedException("SwigType_default_deduce");
  public static String SwigType_namestr(SwigType t) => throw new NotImplementedException("SwigType_namestr");
  public static bool SwigType_remove_noexcept_qualifier(SwigType t) => throw new NotImplementedException("SwigType_remove_noexcept_qualifier");
  public static String SwigType_str(SwigType s, Doh id) => throw new NotImplementedException("SwigType_str");
  public static SwigType SwigType_ltype(SwigType s) => throw new NotImplementedException("SwigType_ltype");
  public static String SwigType_lstr(SwigType s, Doh id) => throw new NotImplementedException("SwigType_lstr");
  public static SwigType SwigType_decay_array(SwigType s) => throw new NotImplementedException("SwigType_decay_array");
  public static String SwigType_rcaststr(SwigType s, Doh name) => throw new NotImplementedException("SwigType_rcaststr");
  public static String SwigType_lcaststr(SwigType s, Doh name) => throw new NotImplementedException("SwigType_lcaststr");
  public static String SwigType_manglestr(SwigType s) => throw new NotImplementedException("SwigType_manglestr");
  public static void SwigType_typename_replace(SwigType t, String pat, String rep) => throw new NotImplementedException("SwigType_typename_replace");
  public static bool SwigType_variadic_expands(SwigType t, String pack_name) => throw new NotImplementedException("SwigType_variadic_expands");
  public static void SwigType_variadic_replace(SwigType t, Parm unexpanded_variadic_parm, ParmList expanded_variadic_parms) => throw new NotImplementedException("SwigType_variadic_replace");
  public static SwigType SwigType_remove_global_scope_prefix(SwigType t) => throw new NotImplementedException("SwigType_remove_global_scope_prefix");
  public static bool SwigType_check_decl(SwigType ty, SwigType decl) => throw new NotImplementedException("SwigType_check_decl");
}
