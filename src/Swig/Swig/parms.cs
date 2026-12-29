global using static Swig.parms_c;

namespace Swig;

public static partial class parms_c {
  public static Parm NewParm(SwigType type, Doh name, Node from_node) => throw new NotImplementedException("NewParm");
  public static Parm NewParmWithoutFileLineInfo(SwigType type, Doh name) => throw new NotImplementedException("NewParmWithoutFileLineInfo");
  public static Parm NewParmNode(SwigType type, Node from_node) => throw new NotImplementedException("NewParmNode");
  public static Parm CopyParm(Parm p) => throw new NotImplementedException("CopyParm");
  public static bool Parm_is_template_type_parm(Parm p) => throw new NotImplementedException("Parm_is_template_type_parm");
  public static ParmList CopyParmListMax(ParmList p, int count) => throw new NotImplementedException("CopyParmListMax");
  public static ParmList CopyParmList(ParmList p) => throw new NotImplementedException("CopyParmList");
  public static ParmList ParmList_join(ParmList p, ParmList p2) => throw new NotImplementedException("ParmList_join");
  public static ParmList ParmList_replace_at(ParmList p, int position, ParmList p2) => throw new NotImplementedException("ParmList_replace_at");
  public static Parm ParmList_nth_parm(ParmList p, uint n) => throw new NotImplementedException("ParmList_nth_parm");
  public static Parm ParmList_find_name(ParmList p, Doh name) => throw new NotImplementedException("ParmList_find_name");
  public static Parm ParmList_variadic_parm(ParmList p) => throw new NotImplementedException("ParmList_variadic_parm");
  public static Parm ParmList_find_variadic_parm(ParmList p, out int position) => throw new NotImplementedException("ParmList_find_variadic_parm");
  public static Parm ParmList_expanded_pack(ParmList packs, SwigType t) => throw new NotImplementedException("ParmList_expanded_pack");
  public static Parm ParmList_find_pack_expansion(ParmList p, String pack, out int position) => throw new NotImplementedException("ParmList_find_pack_expansion");
  public static int ParmList_numrequired(ParmList p) => throw new NotImplementedException("ParmList_numrequired");
  public static int ParmList_len(ParmList p) => throw new NotImplementedException("ParmList_len");
  public static int ParmList_len_nonvariadic(ParmList p) => throw new NotImplementedException("ParmList_len_nonvariadic");
  public static String ParmList_str(ParmList p) => throw new NotImplementedException("ParmList_str");
  public static String ParmList_str_defaultargs(ParmList p) => throw new NotImplementedException("ParmList_str_defaultargs");
  public static String ParmList_str_multibrackets(ParmList p) => throw new NotImplementedException("ParmList_str_multibrackets");
  public static String ParmList_protostr(ParmList p) => throw new NotImplementedException("ParmList_protostr");
  public static bool ParmList_has_defaultargs(ParmList p) => throw new NotImplementedException("ParmList_has_defaultargs");
  public static bool ParmList_has_varargs(ParmList p) => throw new NotImplementedException("ParmList_has_varargs");
  public static void ParmList_replace_names_positional(String s, ParmList p, Parm end) => throw new NotImplementedException("ParmList_replace_names_positional");
  public static void ParmList_replace_expression_names_positional(String s, ParmList p, Parm end) => throw new NotImplementedException("ParmList_replace_expression_names_positional");
  public static void ParmList_replace_positional(String s, ParmList p, Doh attribute) => throw new NotImplementedException("ParmList_replace_positional");
  public static Parm ParmList_find_name_in(ParmList p, Parm end, String s) => throw new NotImplementedException("ParmList_find_name_in");
}
