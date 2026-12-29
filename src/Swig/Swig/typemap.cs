global using static Swig.typemap_c;

namespace Swig;

public static partial class typemap_c {
  private static Hash typemaps;
  public static void Swig_typemap_init() {
    typemaps = NewHash();
  }
  public static void Swig_typemap_register(Doh tmap_method, ParmList parms, Doh code, ParmList locals, ParmList kwargs) => throw new NotImplementedException("Swig_typemap_register");
  public static int Swig_typemap_copy(Doh tmap_method, ParmList srcparms, ParmList parms) => throw new NotImplementedException("Swig_typemap_copy");
  public static void Swig_typemap_clear(Doh tmap_method, ParmList parms) => throw new NotImplementedException("Swig_typemap_clear");
  public static bool Swig_typemap_apply(ParmList src, ParmList dest) => throw new NotImplementedException("Swig_typemap_apply");
  public static void Swig_typemap_clear_apply(Parm parms) => throw new NotImplementedException("Swig_typemap_clear_apply");
  public static String Swig_typemap_lookup_out(Doh tmap_method, Node node, Doh lname, Wrapper f, String actioncode) => throw new NotImplementedException("Swig_typemap_lookup_out");
  public static String Swig_typemap_lookup(Doh tmap_method, Node node, Doh lname, Wrapper f) => throw new NotImplementedException("Swig_typemap_lookup");
  public static void Swig_typemap_attach_parms(Doh tmap_method, ParmList parms, Wrapper f) => throw new NotImplementedException("Swig_typemap_attach_parms");
  public static void Swig_typemap_replace_embedded_typemap(String s, Node file_line_node) => throw new NotImplementedException("Swig_typemap_replace_embedded_typemap");
  public static void Swig_typemap_debug() => throw new NotImplementedException("Swig_typemap_debug");
  public static void Swig_typemap_search_debug_set() => throw new NotImplementedException("Swig_typemap_search_debug_set");
  public static void Swig_typemap_used_debug_set() => throw new NotImplementedException("Swig_typemap_used_debug_set");
  public static void Swig_typemap_register_debug_set() => throw new NotImplementedException("Swig_typemap_register_debug_set");
}
