global using static Swig.templ_c;

namespace Swig;

public static partial class templ_c {
  public static void SwigType_template_init() {
    baselists[0] = "baselist";
    baselists[1] = "protectedbaselist";
    baselists[2] = "privatebaselist";
  }
  private static readonly string[] baselists = new string[3];
  public static void Swig_cparse_debug_templates(int x) => throw new NotImplementedException("Swig_cparse_debug_templates");
  public static int Swig_cparse_template_expand(Node n, String rname, ParmList tparms, Symtab tscope) => throw new NotImplementedException("Swig_cparse_template_expand");
  public static Node Swig_cparse_template_locate(String name, Parm instantiated_parms, String symname, Symtab tscope) => throw new NotImplementedException("Swig_cparse_template_locate");
  public static ParmList Swig_cparse_template_parms_expand(ParmList instantiated_parms, Node primary, Node templ) => throw new NotImplementedException("Swig_cparse_template_parms_expand");
  public static ParmList Swig_cparse_template_partialargs_expand(ParmList partially_specialized_parms, Node primary, ParmList templateparms) => throw new NotImplementedException("Swig_cparse_template_partialargs_expand");
}
